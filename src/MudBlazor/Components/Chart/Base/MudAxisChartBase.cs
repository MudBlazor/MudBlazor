using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor.Interop;
using MudBlazor.Utilities.Debounce;

namespace MudBlazor.Charts;

/// <summary>
/// Serves as the base class for axis-based charts, providing core functionality for rendering and managing chart
/// elements such as axes, grids, and legends.
/// </summary>
/// <remarks>
/// Provides foundational features for axis-based charts, including support for shared data
/// regions, overlay charts, and dynamic resizing.
/// </remarks>
/// <typeparam name="T">The type of numeric values used by the chart</typeparam>
/// <typeparam name="TOptions">The type of chart options used to configure the chart's behavior and appearance.</typeparam>
public abstract class MudAxisChartBase<T, TOptions> : MudChartBase<T, TOptions>, IMudAxisChart<T>, IMudOverlayHost, IDisposable
    where T : struct, INumber<T>, IMinMaxValue<T>, IFormattable
    where TOptions : IAxisChartOptions
{
    // Written in a tooltip format, this is the Y value the way the axis labels it.
    private const string YAxisValuePlaceholder = "{{Y_AXIS_VALUE}}";

    [Inject]
    private IJSRuntime JsRuntime { get; init; } = null!;

    /// <summary>
    /// Gets the rectangle that defines the plot area of the chart.
    /// </summary>
    /// <remarks>
    /// The plot area is the region of the chart where data is visualized, excluding axes, labels, and other chart elements.
    /// Values are shared between the overlay and the main chart.
    /// </remarks>
    [CascadingParameter]
    public AxisGridData<T>? SharedData { get; set; }

    /// <summary>
    /// The chart, if any, containing this component.
    /// </summary>
    [CascadingParameter]
    public MudChart<T>? ChartContainer { get; set; }

    /// <summary>
    /// The chart to be overlaid on top of the current chart.
    /// </summary>
    public IMudChart<T>? OverlayChart { get; set; }

    /// <summary>
    /// Indicates whether the current chart is an overlay chart.
    /// </summary>
    public bool IsOverlayChart => ChartReference is IMudAxisChart<T>;

    /// <summary>
    /// The list of chart series.
    /// </summary>
    protected List<ChartSeries<T>> Series { get; set; } = [];

    /// <summary>
    /// The horizontal lines of the grid.
    /// </summary>
    protected readonly List<SvgPath> HorizontalLines = [];

    /// <summary>
    /// The horizontal values of the grid.
    /// </summary>
    protected readonly List<SvgText> HorizontalValues = [];

    /// <summary>
    /// The vertical lines of the grid.
    /// </summary>
    protected readonly List<SvgPath> VerticalLines = [];

    /// <summary>
    /// The vertical values of the grid.
    /// </summary>
    protected readonly List<SvgText> VerticalValues = [];

    /// <summary>
    /// Whether the X-axis label at this index is drawn, which <see cref="IAxisChartOptions.XAxisLabelInterval"/> decides.
    /// </summary>
    /// <remarks>
    /// Only the axis is thinned out.
    /// The label a tooltip shows is read separately, so a point whose axis label was skipped still names itself on hover.
    /// </remarks>
    /// <param name="index">The index of the vertical grid line.</param>
    protected bool ShouldLabelVerticalGridLine(int index) =>
        index % Math.Max(1, ChartOptions?.XAxisLabelInterval ?? 1) == 0;

    /// <summary>
    /// The legends of the chart.
    /// </summary>
    protected readonly List<SvgLegend> Legends = [];

    // How many legend entries this chart and its overlay have.
    private int _ownLegendCount;
    private int _overlayLegendCount;

    // What the overlay's legend entries were made from, or null when the legend was made without an overlay.
    private (string Name, bool Visible, string Color)[]? _overlayLegend;

    /// <summary>
    /// Wraps a tooltip so the <see cref="ChartTooltip"/> inside it, including one from a <c>TooltipTemplate</c>, knows the room around the hovered point.
    /// </summary>
    /// <param name="tooltip">The tooltip to wrap.</param>
    /// <param name="point">The hovered point the tooltip describes.</param>
    /// <param name="labelOffset">How far above the point the tooltip is anchored.</param>
    private protected RenderFragment WithTooltipRoom(RenderFragment tooltip, SvgPath? point, double labelOffset) => builder =>
    {
        // A tooltip placed by TooltipPositionFunc goes wherever the caller put it, so it gets no room to move into.
        var room = point is not null && TooltipPositionFunc is null
            ? new ChartTooltipRoom(
                Above: point.LabelY - labelOffset,
                Below: _boundHeight - point.LabelY - labelOffset,
                FlipOffset: labelOffset * 2,
                Left: point.LabelX,
                Right: _boundWidth - point.LabelX)
            : null;

        builder.OpenComponent<CascadingValue<ChartTooltipRoom>>(0);
        builder.AddComponentParameter(1, nameof(CascadingValue<ChartTooltipRoom>.Value), room);
        builder.AddComponentParameter(2, nameof(CascadingValue<ChartTooltipRoom>.ChildContent), tooltip);
        builder.CloseComponent();
    };

    protected const double Epsilon = 1e-6;

    // How many gaps between gridlines an axis aims for when it picks its own step.
    private const int AutoGridGaps = 5;

    private static ReadOnlySpan<double> RoundGridStepMultiples => [1, 2, 5, 10, 20];

    // The gridline limit an axis keeps to when the chart has no options, the same one new options start with.
    private protected const int DefaultMaxGridLines = 20;

    /// <summary>
    /// The default width of the chart bounds.
    /// </summary>
    protected const double BoundWidthDefault = 700.0;
    /// <summary>
    /// The default height of the chart bounds.
    /// </summary>
    protected const double BoundHeightDefault = 350.0;
    /// <summary>
    /// The horizontal start space buffer for the chart.
    /// </summary>
    protected const double HorizontalStartSpaceBuffer = 10.0;
    protected const double MinHorizontalStartSpace = 30.0;
    protected const double YAxisTitleSpace = 20.0;
    protected const double MinVerticalStartSpace = 30.0;
    protected const double DefaultXAxisLabelHeight = 20.0;
    protected const double DefaultYAxisLabelWidth = 0.0;
    protected const double RotatedXAxisLabelBuffer = 10.0;
    protected const double YAxisLabelXOffset = 10.0;
    protected const double YAxisLabelYOffset = 5.0;

    /// <summary>
    /// The horizontal start space for the chart.
    /// </summary>
    protected double HorizontalStartSpace => IsOverlayChart && SharedData?.HorizontalStartSpace is { } horizontalStartSpace
        ? horizontalStartSpace
        : Math.Max(HorizontalStartSpaceBuffer + Math.Ceiling(YAxisLabelSize?.Width ?? DefaultYAxisLabelWidth), MinHorizontalStartSpace)
            + (!string.IsNullOrWhiteSpace(ChartOptions?.YAxisTitle) ? YAxisTitleSpace : 0);
    /// <summary>
    /// The horizontal end space for the chart.
    /// </summary>
    protected const double HorizontalEndSpace = 30.0;
    /// <summary>
    /// The vertical start space buffer for the chart.
    /// </summary>
    protected const double VerticalStartSpaceBuffer = 10.0;

    /// <summary>
    /// The vertical start space for the chart.
    /// </summary>
    protected double VerticalStartSpace
    {
        get
        {
            if (IsOverlayChart && SharedData?.VerticalStartSpace is { } verticalStartSpace)
            {
                return verticalStartSpace;
            }

            var rotation = ChartOptions?.XAxisLabelRotation ?? 0;
            var height = XAxisLabelSize?.Height ?? DefaultXAxisLabelHeight;
            if (Math.Abs(rotation % 360) < Epsilon)
            {
                return Math.Max(VerticalStartSpaceBuffer + height, MinVerticalStartSpace);
            }

            return Math.Max(VerticalStartSpaceBuffer + height + RotatedXAxisLabelBuffer, MinVerticalStartSpace);
        }
    }

    /// <summary>
    /// The vertical end space for the chart.
    /// </summary>
    protected const double VerticalEndSpace = 25.0;

    /// <summary>
    /// Gets the offset for the X-axis labels.
    /// </summary>
    protected double XAxisLabelOffset
    {
        get
        {
            var rotation = ChartOptions?.XAxisLabelRotation ?? 0;
            var height = Math.Ceiling(XAxisLabelSize?.Height ?? DefaultXAxisLabelHeight);
            if (Math.Abs(rotation % 360) < Epsilon)
            {
                return height / 2;
            }

            return height + RotatedXAxisLabelBuffer;
        }
    }

    /// <summary>
    /// The palette used for the legends.
    /// </summary>
    /// <remarks>
    /// When the chart has an overlay, this holds one color per legend entry.
    /// </remarks>
    public override string[] LegendPalette
    {
        get
        {
            var palette = ChartOptions?.ChartPalette ?? [];
            var overlayPalette = OverlayChart?.LegendPalette ?? [];

            if (OverlayChart is null || _ownLegendCount + _overlayLegendCount == 0)
            {
                return [.. palette, .. overlayPalette];
            }

            // The legend picks colors by entry, but an overlay draws its series from the start of its own palette.
            // One color per entry keeps both charts in step with the legend, however many colors their palettes have.
            return [.. GetSeriesColors(palette, _ownLegendCount), .. GetSeriesColors(overlayPalette, _overlayLegendCount)];
        }
    }

    private static IEnumerable<string> GetSeriesColors(string[]? palette, int seriesCount) =>
        Enumerable.Range(0, seriesCount).Select(index => palette?.Length > 0 ? palette[index % palette.Length] : string.Empty);

    private (string Name, bool Visible, string Color)[]? GetOverlayLegend() => OverlayChart is IMudAxisChart<T> overlay
        ? [.. overlay.ChartSeries.Zip(GetSeriesColors(overlay.LegendPalette, overlay.ChartSeries.Count), (series, color) => (series.Name, series.Visible, color))]
        : null;

    /// <summary>
    /// Gets or sets the content to be rendered as an overlay.
    /// </summary>
    public abstract RenderFragment? OverlayContent { get; set; }

    protected double _boundWidth = BoundWidthDefault;
    protected double _boundHeight = BoundHeightDefault;
    private ElementSize? _elementSize;

    /// <summary>
    /// The size of the Y-axis labels.
    /// </summary>
    protected ElementSize? YAxisLabelSize { get; set; }

    /// <summary>
    /// The size of the X-axis labels.
    /// </summary>
    protected ElementSize? XAxisLabelSize { get; set; }

    private readonly DotNetObjectReference<MudAxisChartBase<T, TOptions>> _dotNetObjectReference;

    /// <summary>
    /// The reference to the chart element.
    /// </summary>
    protected ElementReference _elementReference;

    /// <summary>
    /// The reference to the X-axis group element.
    /// </summary>
    protected ElementReference? _xAxisGroupElementReference;

    /// <summary>
    /// The reference to the Y-axis group element.
    /// </summary>
    protected ElementReference? _yAxisGroupElementReference;

    private readonly DebounceDispatcher _debouncer = new(DebounceIntervalMs, leading: true);
    private const int DebounceIntervalMs = 200;

    [DynamicDependency(nameof(OnElementSizeChanged))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(ElementSize))]
    protected MudAxisChartBase()
    {
        _dotNetObjectReference = DotNetObjectReference.Create(this);
    }

    /// <summary>
    /// Called when the component's parameters are set.
    /// </summary>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        if (!MatchBoundsToSize || _elementSize is not null)
        {
            RebuildChart();
        }

        if (ChartReference is IMudOverlayHost host)
        {
            host.OnOverlayParametersSet();
        }
    }

    void IMudOverlayHost.OnOverlayParametersSet()
    {
        if (_overlayLegend is null || ChartOptions?.ShowLegend is false)
        {
            return;
        }

        // This chart renders before its overlay gets new parameters, so its legend can still describe the old ones.
        // Catching up draws the chart a second time, so it's only done when a legend entry changed.
        if (GetOverlayLegend() is { } overlayLegend && !overlayLegend.SequenceEqual(_overlayLegend))
        {
            _overlayLegend = overlayLegend;
            RebuildChart();
            StateHasChanged();
        }
    }

    /// <summary>
    /// Renders the overlay chart.
    /// </summary>
    protected void RenderOverlay()
    {
        if (OverlayChart is IMudAxisChart<T> overlay)
        {
            if (SharedData is { } sharedData)
            {
                SharedData = sharedData with
                {
                    HorizontalStartSpace = HorizontalStartSpace,
                    VerticalStartSpace = VerticalStartSpace
                };
            }

            overlay.SharedData = SharedData;
            overlay.RebuildChart();
            StateHasChanged();
        }
    }

    /// <summary>
    /// Sets the element reference and observes its size.
    /// </summary>
    /// <param name="elementRef">The element reference.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    protected async Task SetElementReference(ElementReference elementRef)
    {
        var (success, elementSize) = await JsRuntime.InvokeAsyncWithErrorHandling<ElementSize>("mudObserveElementSize", _dotNetObjectReference, elementRef);
        if (success && elementSize is not null)
        {
            OnElementSizeChanged(elementSize);
        }
    }

    /// <summary>
    /// Handles the change of an axis.
    /// </summary>
    protected void AxisChanged()
    {
        DebouncedRebuild();
    }

    /// <summary>
    /// Sets the bounds of the chart.
    /// </summary>
    protected void SetBounds()
    {
        if (ChartReference is IMudAxisChart<T> chart && chart.SharedData is { } data)
        {
            _boundWidth = data.BoundWidth;
            _boundHeight = data.BoundHeight;
            return;
        }

        _boundWidth = BoundWidthDefault;
        _boundHeight = BoundHeightDefault;

        if (MatchBoundsToSize)
        {
            if (_elementSize is not null)
            {
                _boundWidth = _elementSize.Width > 0
                    ? _elementSize.Width
                    : BoundWidthDefault;

                _boundHeight = _elementSize.Height > 0
                    ? _elementSize.Height
                    : BoundHeightDefault;
            }
            else if (Width.AsSpan().Trim().EndsWith("px", StringComparison.OrdinalIgnoreCase)
                && Height.AsSpan().Trim().EndsWith("px", StringComparison.OrdinalIgnoreCase)
                && double.TryParse(Width.AsSpan(0, Width.Length - 2), NumberStyles.Float, CultureInfo.InvariantCulture, out var width)
                && double.TryParse(Height.AsSpan(0, Height.Length - 2), NumberStyles.Float, CultureInfo.InvariantCulture, out var height))
            {
                _boundWidth = width;
                _boundHeight = height;
            }
        }
    }

    /// <summary>
    /// Gets the spacing between horizontal gridlines from the chart's options, or picks a round one when the chart has none.
    /// </summary>
    /// <param name="min">The lowest value the axis has to reach.</param>
    /// <param name="max">The highest value the axis has to reach.</param>
    /// <returns>The spacing between gridlines.</returns>
    private protected T GetGridYUnits(T min, T max) =>
        GetGridUnits(ChartOptions?.YAxisTicks ?? 0, ChartOptions?.MaxNumYAxisTicks ?? DefaultMaxGridLines, min, max);

    /// <summary>
    /// Gets the spacing between gridlines on an axis.
    /// </summary>
    /// <param name="ticks">The spacing set in the options, where <c>0</c> picks a round one that fits the values.</param>
    /// <param name="maxTicks">The most gridlines the axis may draw.</param>
    /// <param name="min">The lowest value the axis has to reach.</param>
    /// <param name="max">The highest value the axis has to reach.</param>
    /// <returns>The spacing between gridlines.</returns>
    private protected static T GetGridUnits(int ticks, int maxTicks, T min, T max)
    {
        if (ticks > 0)
        {
            return T.CreateSaturating(ticks);
        }

        var low = double.CreateSaturating(min);
        var high = double.CreateSaturating(max);

        if (high > low)
        {
            // Aim for about five gaps, or fewer when the axis may not draw that many lines.
            var gaps = Math.Clamp(maxTicks - 1, 1, AutoGridGaps);
            var step = RoundGridStep((high - low) / gaps, strictlyAbove: false);

            // Lines start and end on whole steps, which can add one at each end, so move up through the round steps until they fit.
            // Once the step is past every value the count can't shrink, and the chart's own limit takes over.
            var reach = Math.Max(Math.Abs(low), Math.Abs(high));
            while (step <= reach && Math.Ceiling(high / step) - Math.Floor(low / step) + 1 > maxTicks)
            {
                step = RoundGridStep(step, strictlyAbove: true);
            }

            return T.CreateSaturating(step);
        }

        // A series that never changes has no range to split, so the step goes past its value, which puts it between zero and one step instead of on the edge.
        var value = Math.Max(Math.Abs(low), Math.Abs(high));

        return T.CreateSaturating(value > 0 ? RoundGridStep(value, strictlyAbove: true) : 1);
    }

    // Steps are 1, 2 or 5 times a power of ten, and whole numbers because that's all the tick options can hold.
    private static double RoundGridStep(double atLeast, bool strictlyAbove)
    {
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(atLeast)));

        // 10 and 20 cover a logarithm that rounds just under a whole power of ten.
        foreach (var multiple in RoundGridStepMultiples)
        {
            var step = multiple * magnitude;
            if (strictlyAbove ? step > atLeast : step >= atLeast)
            {
                return Math.Max(1, Math.Round(step));
            }
        }

        // Only an infinite value gets here.
        return Math.Max(1, atLeast);
    }

    /// <summary>
    /// Generates the horizontal grid lines for the chart.
    /// </summary>
    /// <param name="numHorizontalLines">The number of horizontal lines.</param>
    /// <param name="lowestHorizontalLine">The lowest horizontal line.</param>
    /// <param name="gridYUnits">The Y-axis grid units.</param>
    /// <param name="verticalSpace">The vertical space between lines.</param>
    protected void GenerateHorizontalGridLines(int numHorizontalLines, int lowestHorizontalLine, T gridYUnits, double verticalSpace)
    {
        HorizontalLines.Clear();
        HorizontalValues.Clear();

        for (var i = 0; i < numHorizontalLines; i++)
        {
            var y = VerticalStartSpace + (i * verticalSpace);
            var line = new SvgPath()
            {
                Index = i,
                Data = $"M {ToS(HorizontalStartSpace)} {ToS(_boundHeight - y)} L {ToS(_boundWidth - HorizontalEndSpace)} {ToS(_boundHeight - y)}"
            };
            HorizontalLines.Add(line);

            var startGridY = T.CreateSaturating(lowestHorizontalLine + i) * gridYUnits;
            var lineValue = new SvgText()
            {
                X = HorizontalStartSpace - YAxisLabelXOffset,
                Y = _boundHeight - y + YAxisLabelYOffset,
                Value = BuildYAxisValueString(startGridY)
            };
            HorizontalValues.Add(lineValue);
        }
    }

    /// <summary>
    /// Generates the legends for the chart.
    /// </summary>
    protected void GenerateLegends()
    {
        Legends.Clear();
        for (var i = 0; i < Series.Count; i++)
        {
            var series = Series[i];
            var legend = new SvgLegend()
            {
                Index = i,
                Labels = series.Name,
                Visible = series.Visible,
                OnVisibilityChanged = EventCallback.Factory.Create<SvgLegend>(this, HandleLegendVisibilityChanged)
            };
            Legends.Add(legend);
        }

        _ownLegendCount = Legends.Count;

        if (OverlayChart is IMudAxisChart<T> overlay)
        {
            for (var i = 0; i < overlay.ChartSeries.Count; i++)
            {
                // The handler runs after the loop has ended, so it needs its own copy of the index.
                var index = i;
                var series = overlay.ChartSeries[i];
                var legend = new SvgLegend()
                {
                    Index = Series.Count + i,
                    Labels = series.Name,
                    Visible = series.Visible,
                    OnVisibilityChanged = EventCallback.Factory.Create<SvgLegend>(this, args => HandleOverlayChartLegendVisibility(overlay, index, args.Visible))
                };
                Legends.Add(legend);
            }
        }

        _overlayLegendCount = Legends.Count - _ownLegendCount;
        _overlayLegend = GetOverlayLegend();
    }

    /// <summary>
    /// Builds the string for a Y-axis value.
    /// </summary>
    /// <param name="value">The value to build the string for.</param>
    /// <returns>The string representation of the Y-axis value.</returns>
    protected string BuildYAxisValueString(T value) => FormatYAxisValue(double.CreateSaturating(value));

    private string FormatYAxisValue(double doubleValue)
    {
        return ChartOptions?.YAxisToStringFunc is null
            ? ToS(doubleValue, ChartOptions?.YAxisFormat)
            : ChartOptions.YAxisToStringFunc(doubleValue);
    }

    /// <summary>
    /// Formats the tooltip text.
    /// </summary>
    /// <param name="format">The format string.</param>
    /// <param name="series">The chart series.</param>
    /// <param name="path">The SVG path.</param>
    /// <returns>The formatted tooltip text.</returns>
    protected static string FormatTooltipText(string? format, ChartSeries<T> series, SvgPath path)
    {
        if (string.IsNullOrWhiteSpace(format))
        {
            return string.Empty;
        }

        return format
            .Replace("{{SERIES_NAME}}", series.Name)
            .Replace("{{X_VALUE}}", path.LabelXValue)
            .Replace("{{Y_VALUE}}", path.LabelYValue);
    }

    /// <summary>
    /// Formats the tooltip text, including <c>{{Y_AXIS_VALUE}}</c> written the way the Y axis labels it.
    /// </summary>
    /// <param name="format">The format string.</param>
    /// <param name="series">The chart series.</param>
    /// <param name="path">The SVG path.</param>
    /// <returns>The formatted tooltip text.</returns>
    private protected string FormatTooltip(string? format, ChartSeries<T> series, SvgPath path)
    {
        // Only run the axis formatter when the format asks for it, since YAxisToStringFunc is the app's own code.
        if (format?.Contains(YAxisValuePlaceholder, StringComparison.Ordinal) is true)
        {
            format = format.Replace(YAxisValuePlaceholder, FormatYAxisValue(path.YValue));
        }

        return FormatTooltipText(format, series, path);
    }

    /// <summary>
    /// Called when the element size changes.
    /// </summary>
    /// <param name="elementSize">The new element size.</param>
    [JSInvokable]
    public void OnElementSizeChanged(ElementSize elementSize)
    {
        if (elementSize is null || elementSize.Timestamp <= _elementSize?.Timestamp)
        {
            return;
        }

        _elementSize = elementSize;

        if (!MatchBoundsToSize)
        {
            return;
        }

        if (Math.Abs(_boundWidth - _elementSize.Width) < Epsilon &&
            Math.Abs(_boundHeight - _elementSize.Height) < Epsilon)
        {
            return;
        }

        // Debounce the chart update logic
        DebouncedRebuild();
    }

    private void DebouncedRebuild()
    {
        _debouncer.DebounceAsync(async () =>
        {
            await InvokeAsync(() =>
            {
                RebuildChart();
                StateHasChanged();
            });
        }).CatchAndLog();
    }

    /// <summary>
    /// Handles the visibility change of a legend.
    /// </summary>
    /// <param name="legend">The legend whose visibility changed.</param>
    protected virtual void HandleLegendVisibilityChanged(SvgLegend legend)
    {
        var series = Series[legend.Index];
        series.Visible = legend.Visible;
        RebuildChart();
    }

    /// <summary>
    /// Handles the visibility of an overlay chart legend.
    /// </summary>
    /// <param name="overlayChart">The overlay chart.</param>
    /// <param name="index">The index of the series.</param>
    /// <param name="isVisible">Whether the series is visible.</param>
    protected void HandleOverlayChartLegendVisibility(IMudChart<T> overlayChart, int index, bool isVisible)
    {
        if (overlayChart?.ChartSeries != null && index >= 0 && index < overlayChart.ChartSeries.Count)
        {
            overlayChart.ChartSeries[index].Visible = isVisible;
            RebuildChart();
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _debouncer.Dispose();

            // When the chart type changes, the overlay reports to this chart once more.
            // Its container already holds data for the new type, which this one may not be able to read.
            _overlayLegend = null;
        }

        _dotNetObjectReference.Dispose();
    }
}
