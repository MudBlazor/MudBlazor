// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Text;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Extensions;

namespace MudBlazor.Charts;

/// <summary>
/// Radar (spider) chart that plots each series as a polygon across shared radial axes, one axis per category.
/// </summary>
/// <typeparam name="T">The numeric type of the values being plotted.</typeparam>
/// <seealso cref="Rose{T}"/>
/// <seealso cref="Pie{T}"/>
/// <seealso cref="Donut{T}"/>
public partial class Radar<T> : MudRadialChartBase<T, RadarChartOptions> where T : struct, INumber<T>, IMinMaxValue<T>, IFormattable
{
    protected List<SvgPath> _gridLines = [];
    protected List<SvgPath> _axisLines = [];
    protected List<SvgPath> _axisValues = [];

    public int? SelectedPointIndex { get; set; }
    public int? HoveredPathIndex { get; set; }

    protected override void OnInitialized()
    {
        ChartType = ChartType.Radar;
        ChartOptions ??= new RadarChartOptions();
        base.OnInitialized();
    }

    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        // The browser doesn't raise mouseout for an element that is removed, so a hovered marker that is gone is cleared here.
        if (_hoveredSegment is SvgPathPoint hovered
            && !_paths.OfType<SvgPolygon>().Any(x => x.Index == hovered.Index && hovered.PointIndex < x.Points.Count))
        {
            OnSegmentMouseOut();
        }
    }

    public override void RebuildChart()
    {
        _paths.Clear();
        _legends.Clear();
        _gridLines.Clear();
        _axisLines.Clear();
        _axisValues.Clear();

        SetBounds();

        if (!HasValidData())
        {
            return;
        }

        var normalizedData = GetNormalizedData();
        var (seriesData, labelData) = GroupDataSet(ChartLabels ?? [], ChartSeries, ChartOptions!.AggregationOption == AggregationOption.GroupByDataSet);
        var numAxes = labelData.Length;

        var angleStep = 2 * Math.PI / numAxes;
        var currentAngle = (-Math.PI / 2) + (ChartOptions.AngleOffset * (Math.PI / 180)); // Convert offset to radians
        var radius = CalculateRadius();

        var axisMaxValue = CalculateAxisMaxValue(
            seriesData
                .Where((x, i) => x.Visible && !HiddenIndices.Contains(i))
                .SelectMany(s => s.Data ?? T.Zero)
                .DefaultIfEmpty(T.Zero)
                .Max()
        );

        if (ChartOptions.ShowGridLines)
        {
            GenerateGridLines(numAxes, angleStep, currentAngle, radius);
        }

        if (ChartOptions.ShowAxisValues)
        {
            GenerateAxisValues(currentAngle, axisMaxValue, radius);
        }

        GenerateAxisLines(numAxes, angleStep, currentAngle, radius, labelData);
        GenerateSvgPaths(seriesData, normalizedData, numAxes, angleStep, currentAngle, radius, axisMaxValue);

        BuildLegends([.. seriesData.Select(x => x.Name)]);
    }

    private bool HasValidData() =>
        ChartSeries is { Count: > 0 } &&
        ChartSeries.Any(s => s.Data is { Count: > 0 });

    private double CalculateRadius()
    {
        Debug.Assert(ChartOptions is not null);
        if (!ChartOptions.ShowAxisLabels)
        {
            return Radius;
        }

        var padding = MatchBoundsToSize ? 60 : 40;
        var maxR = Math.Min((_boundWidth - padding) / 2.0, (_boundHeight - padding) / 2.0);

        return Math.Min(Radius, maxR);
    }

    private void GenerateSvgPaths(List<ChartSeries<T>> seriesData, double[] normalizedData, int numAxes,
                                  double angleStep, double currentAngle, double radius, double axisMaxValue)
    {
        Debug.Assert(ChartOptions is not null);
        for (var seriesIndex = 0; seriesIndex < seriesData.Count; seriesIndex++)
        {
            var series = seriesData[seriesIndex];

            if (series.Data == null || series.Data.Count == 0 || !series.Visible || HiddenIndices.Contains(seriesIndex))
            {
                continue;
            }

            var (pathString, points) = GeneratePolygonPath(series, seriesIndex, numAxes, angleStep, currentAngle, radius, axisMaxValue);

            var path = new SvgPolygon
            {
                Index = seriesIndex,
                Data = pathString,
                Points = points,
                LabelXValue = ChartOptions.ShowAsPercentage
                    ? ToS((normalizedData[seriesIndex] * 100).RoundToDigits(1)) + "%"
                    : series.Data.Aggregate(T.Zero, static (sum, value) => sum + value).ToString(null, CultureInfo.InvariantCulture),
                LabelYValue = series.Name
            };

            _paths.Add(path);
        }
    }

    private static (string Path, List<SvgPathPoint> Points) GeneratePolygonPath(ChartSeries<T> series, int seriesIndex, int numAxes,
                                              double angleStep, double currentAngle, double radius, double axisMaxValue)
    {
        var path = new StringBuilder("M ");
        var points = new List<SvgPathPoint>();

        for (var i = 0; i < Math.Min(series.Data.Count, numAxes); i++)
        {
            var value = series.Data[i].Y;
            var scale = radius * (axisMaxValue == 0 ? 0 : double.CreateSaturating(value) / axisMaxValue);
            scale = Math.Max(0, scale);

            var angle = currentAngle + (i * angleStep);
            var x = Math.Cos(angle) * scale;
            var y = Math.Sin(angle) * scale;

            path.Append($"{ToS(x)} {ToS(y)} L ");
            points.Add(new SvgPathPoint
            {
                Index = seriesIndex,
                PointIndex = i,
                LabelX = x,
                LabelY = y,
                LabelXValue = value.ToString(null, CultureInfo.InvariantCulture),
                LabelYValue = series.Name
            });
        }

        path.Length -= 2;
        path.Append('Z');

        return (path.ToString(), points);
    }

    private void GenerateAxisValues(double currentAngle, double axisMaxValue, double radius)
    {
        Debug.Assert(ChartOptions is not null);
        var axisAngle = currentAngle;
        var gridLevelsOption = ChartOptions.GridLevels;

        if (gridLevelsOption <= 0)
        {
            return;
        }

        var gridLevels = (double)gridLevelsOption;
        var stepValue = axisMaxValue / gridLevels;

        for (var i = 1; i <= gridLevelsOption; i++)
        {
            var value = i * stepValue;
            var valueRadius = radius * (i / gridLevels);
            var x = Math.Cos(axisAngle) * valueRadius;
            var y = Math.Sin(axisAngle) * valueRadius;

            _axisValues.Add(new SvgPath
            {
                LabelX = x + 5,
                LabelY = y - 1,
                LabelYValue = BuildAxisValueString(value),
            });
        }
    }

    private string BuildAxisValueString(double value)
    {
        return ChartOptions?.AxisToStringFunc is null
            ? ToS(value, ChartOptions?.AxisFormat)
            : ChartOptions.AxisToStringFunc(value);
    }

    private void GenerateAxisLines(int numAxes, double angleStep, double currentAngle, double radius, string[] labelData)
    {
        for (var i = 0; i < numAxes; i++)
        {
            var angle = currentAngle + (i * angleStep);
            var xOuter = Math.Cos(angle) * radius;
            var yOuter = Math.Sin(angle) * radius;

            _axisLines.Add(new SvgPath
            {
                Data = $"M 0 0 L {ToS(xOuter)} {ToS(yOuter)}",
                LabelX = Math.Cos(angle) * (radius * 1.06),
                LabelY = Math.Sin(angle) * (radius * 1.08),
                LabelYValue = labelData.Length > i ? labelData[i] : $"Axis {i + 1}"
            });
        }
    }

    private void GenerateGridLines(int numAxes, double angleStep, double currentAngle, double radius)
    {
        Debug.Assert(ChartOptions is not null);
        var gridLevels = ChartOptions.GridLevels;
        for (var i = 1; i <= gridLevels; i++)
        {
            var gridRadius = radius * (i / (double)gridLevels);
            var pathStringBuilder = new StringBuilder("M ");

            for (var j = 0; j < numAxes; j++)
            {
                var angle = currentAngle + (j * angleStep);
                var x = Math.Cos(angle) * gridRadius;
                var y = Math.Sin(angle) * gridRadius;
                pathStringBuilder.Append($"{ToS(x)} {ToS(y)} L ");
            }

            pathStringBuilder.Length -= 2;
            pathStringBuilder.Append('Z');

            _gridLines.Add(new SvgPath { Data = pathStringBuilder.ToString() });
        }
    }

    private double CalculateAxisMaxValue(T actualMaxValue)
    {
        Debug.Assert(ChartOptions is not null);

        var maxValue = ChartOptions.AxisSuggestedMax is null
            ? double.CreateSaturating(actualMaxValue)
            : Math.Max(ChartOptions.AxisSuggestedMax.Value, double.CreateSaturating(actualMaxValue));

        if (maxValue <= 0)
        {
            return 0;
        }

        var gridLevels = Math.Max(1, ChartOptions.GridLevels);
        var minStep = maxValue / gridLevels;
        var step = FindNextNiceStep(minStep);

        return step * gridLevels;
    }

    private static double FindNextNiceStep(double minStep)
    {
        if (minStep <= 0 || !double.IsFinite(minStep))
        {
            return 0;
        }

        var exponent = Math.Floor(Math.Log10(minStep));
        var fraction = minStep / Math.Pow(10, exponent);
        var niceFraction = fraction switch
        {
            <= 1.0 => 1.0,
            <= 2.0 => 2.0,
            <= 2.5 => 2.5,
            <= 5.0 => 5.0,
            _ => 10.0
        };

        return niceFraction * Math.Pow(10, exponent);
    }

    private static (List<ChartSeries<T>> Series, string[] Labels) GroupDataSet(string[] labels, List<ChartSeries<T>> dataSet, bool groupByDataSet = false)
    {
        if (groupByDataSet)
        {
            return (dataSet, labels);
        }

        var groupedData = new List<ChartSeries<T>>();
        var dataLength = dataSet.Count != 0
                            ? dataSet.Max(series => series.Data.Count)
                            : 0;

        for (var i = 0; i < dataLength; i++)
        {
            var data = dataSet.Select(series => i < series.Data.Count ? series.Data.GetValue(i) : T.Zero).ToArray();
            var label = i < labels.Length ? labels[i] : $"Axis {i + 1}";

            groupedData.Add(new ChartSeries<T>
            {
                Name = label,
                Data = data
            });
        }

        var newLabels = dataSet.Select(ds => ds.Name).ToArray();

        return (groupedData, newLabels);
    }

    internal override void OnSegmentMouseOver(MouseEventArgs args, SvgPath segment)
    {
        base.OnSegmentMouseOver(args, segment);

        HoveredPathIndex = segment.Index;
    }

    internal override void OnSegmentMouseOut()
    {
        base.OnSegmentMouseOut();

        HoveredPathIndex = null;
    }

    internal async Task SetSelectedPointAsync(SvgPathPoint point)
    {
        SelectedPointIndex = point.PointIndex;

        await SetSelectedIndexAsync(point.Index);
    }
}
