// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Globalization;
using System.Numerics;
using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using MudBlazor.Charts;
using MudBlazor.UnitTests.TestComponents.Charts;
using MudBlazor.Utilities;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class ChartTests : BunitTest
    {
        /// <summary>
        /// Series tooltip overrides work without axis labels and missing column labels resolve to empty text.
        /// </summary>
        [Test]
        public async Task HeatMap_SeriesTooltipWithPartialLabels()
        {
            var chart = Context.Render<MudChart<double>>(p => p
                .Add(x => x.ChartType, ChartType.HeatMap)
                .Add(x => x.ChartLabels, ["Monday"])
                .Add(x => x.ChartSeries, [new()
                {
                    Name = "Visits",
                    Data = new([12, 18]),
                    TooltipTitleFormat = "{{SERIES_NAME}}={{Y_VALUE}}",
                    TooltipSubtitleFormat = "Day [{{X_VALUE}}]"
                }])
                .Add(x => x.ChartOptions, new HeatMapChartOptions
                {
                    ShowToolTips = true,
                    ShowLegend = false,
                    XAxisLabelPosition = XAxisLabelPosition.None,
                    YAxisLabelPosition = YAxisLabelPosition.None
                }));

            chart.FindAll(".mud-charts-xaxis, .mud-charts-yaxis, .mud-chart-heatmap-legend").Should().BeEmpty();
            await chart.Find(".mud-chart-cell rect").MouseOverAsync();
            chart.FindComponent<ChartTooltip>().Instance.Subtitle.Should().Be("Day [Monday]");
            await chart.FindAll(".mud-chart-cell rect")[1].MouseOverAsync();
            var tooltip = chart.FindComponent<ChartTooltip>().Instance;
            tooltip.Title.Should().Be("Visits=18");
            tooltip.Subtitle.Should().Be("Day []");
        }

        /// <summary>
        /// A five-color heat map keeps the supplied scale and exposes its endpoints on hover.
        /// </summary>
        [TestCase(Position.Start)]
        [TestCase(Position.End)]
        [TestCase(Position.Top)]
        [TestCase(Position.Bottom)]
        public async Task HeatMap_LegendShowsScaleEndpoints(Position position)
        {
            string[] palette = ["rgb(16,32,64)", "rgb(32,64,128)", "rgb(48,96,144)", "rgb(64,128,160)", "rgb(80,160,192)"];
            var chart = Context.Render<MudChart<double>>(p => p
                .Add(x => x.ChartType, ChartType.HeatMap)
                .Add(x => x.LegendPosition, position)
                .Add(x => x.ChartSeries, [new() { Name = "Visits", Data = new([10, 50]) }])
                .Add(x => x.ChartOptions, new HeatMapChartOptions
                {
                    ShowToolTips = true,
                    ShowLegend = true,
                    ShowLegendLabels = false,
                    ChartPalette = palette
                }));

            const string Rect = ".mud-chart-heatmap-legend rect";
            chart.FindAll(Rect).Select(r => r.GetAttribute("fill")).Should().Equal(palette);
            await chart.Find(Rect).MouseOverAsync();
            chart.FindComponent<ChartTooltip>().Instance.Title.Should().Be("10");
            await chart.Find(Rect).MouseOutAsync();
            chart.FindComponents<ChartTooltip>().Should().BeEmpty();
            await chart.FindAll(Rect).Last().MouseOverAsync();
            chart.FindComponent<ChartTooltip>().Instance.Title.Should().Be("50");
        }

        /// <summary>
        /// Converting shared chart options preserves the palette when the chart type changes.
        /// </summary>
        [TestCase(ChartType.Timeseries)]
        [TestCase(ChartType.Rose)]
        [TestCase(ChartType.Radar)]
        [TestCase(ChartType.Sankey)]
        [TestCase(ChartType.ScatterPlot)]
        public async Task ChartTypeChange_RetainsSharedPalette(ChartType type)
        {
            var chart = Context.Render<MudChart<double>>(p => p.Add(x => x.ChartType, ChartType.Radar));
            var previous = chart.Instance.ChartReference;
            var palette = new[] { "#abc123", "#def456" };
            await chart.SetParametersAndRenderAsync(p => p
                .Add(x => x.ChartType, type)
                .Add(x => x.ChartOptions, new ChartOptions { ChartPalette = palette }));

            chart.Instance.ChartReference.LegendPalette.Should().Equal(palette);
            if (type != ChartType.Radar)
                chart.Instance.ChartReference.Should().NotBeSameAs(previous);
        }

        /// <summary>
        /// A partially sized cell uses the available space for its other dimension and stays clickable.
        /// </summary>
        [TestCase(32, null)]
        [TestCase(null, 24)]
        public async Task HeatMap_ScaledCellPreservesSelection(int? width, int? height)
        {
            var chart = Context.Render<MudChart<double>>(p => p
                .Add(x => x.ChartType, ChartType.HeatMap)
                .Add(x => x.ChartSeries, [new() { Name = "Energy", Data = new([1, 2]) }])
                .AddChildContent<MudHeatMapCell<double>>(cell => cell
                    .Add(x => x.Row, 0).Add(x => x.Column, 1)
                    .Add(x => x.Width, width).Add(x => x.Height, height)
                    .AddChildContent("<text>Peak</text>")));

            var svg = chart.Find(".mud-chart-cell svg");
            var expectedWidth = width?.ToString(CultureInfo.InvariantCulture) ?? svg.GetAttribute("width");
            var expectedHeight = height?.ToString(CultureInfo.InvariantCulture) ?? svg.GetAttribute("height");
            svg.GetAttribute("viewBox").Should().Be($"0 0 {expectedWidth} {expectedHeight}");
            svg.TextContent.Trim().Should().Be("Peak");
            await svg.ClickAsync();
            chart.FindComponent<HeatMap<double>>().Instance.SelectedCell.Should().Be((0, 1));
        }

        /// <summary>
        /// A custom tooltip uses the hovered column, its value and the position supplied by the caller.
        /// </summary>
        [Test]
        public async Task HeatMap_CustomTooltipUsesHoveredCell()
        {
            var chart = Context.Render<MudChart<double>>(p => p
                .Add(x => x.ChartType, ChartType.HeatMap)
                .Add(x => x.ChartSeries, [new() { Name = "Energy", Data = new([4, 7]) }])
                .Add(x => x.ChartLabels, ["Mon", "Tue"])
                .Add(x => x.ChartOptions, new HeatMapChartOptions { ShowToolTips = true })
                .Add(x => x.TooltipPositionFunc, _ => (15, 25))
                .Add(x => x.TooltipTemplate, context => builder =>
                    builder.AddContent(0, $"{context.Segment.LabelXValue} {context.Segment.LabelYValue}")));

            await chart.FindAll(".mud-chart-cell rect")[1].MouseOverAsync();
            var tooltip = chart.Find(".mud-chart-tooltip");
            tooltip.GetAttribute("transform").Should().Be("translate(15, 25)");
            tooltip.TextContent.Trim().Should().Be("Tue 7");
            await chart.FindAll(".mud-chart-cell rect")[1].MouseOutAsync();
            chart.FindAll(".mud-chart-tooltip").Should().BeEmpty();
        }

        /// <summary>
        /// Clicking pie slices updates the selected index from its unselected state.
        /// </summary>
        [Test]
        public async Task PieChartSelection()
        {
            var comp = Context.Render<PieChartSelectionTest>();
            comp.Find("h6").InnerHtml.Trim().Should().Be("Selected portion of the chart: -1");
            // now click something and see that the selected index changes:
            await comp.FindAll("path.mud-chart-serie")[0].ClickAsync();
            comp.Find("h6").InnerHtml.Trim().Should().Be("Selected portion of the chart: 0");
            await comp.FindAll("path.mud-chart-serie")[3].ClickAsync();
            comp.Find("h6").InnerHtml.Trim().Should().Be("Selected portion of the chart: 3");
        }

        [Test]
        public async Task DonutChartSelection()
        {
            var comp = Context.Render<DonutChartSelectionTest>();
            // print the generated html
            comp.Find("h6").InnerHtml.Trim().Should().Be("Selected portion of the chart: -1");
            // now click something and see that the selected index changes:
            await comp.FindAll("path.mud-chart-serie")[0].ClickAsync();
            comp.Find("h6").InnerHtml.Trim().Should().Be("Selected portion of the chart: 0");
            await comp.FindAll("path.mud-chart-serie")[3].ClickAsync();
            comp.Find("h6").InnerHtml.Trim().Should().Be("Selected portion of the chart: 3");
        }

        [Test]
        public async Task LineChartSelection()
        {
            var comp = Context.Render<LineChartSelectionTest>();
            // print the generated html
            comp.Find("h6").InnerHtml.Trim().Should().Be("Selected portion of the chart: -1");
            // now click something and see that the selected index changes:
            await comp.FindAll("path.mud-chart-line")[0].ClickAsync();
            comp.Find("h6").InnerHtml.Trim().Should().Be("Selected portion of the chart: 0");
            await comp.FindAll("path.mud-chart-line")[1].ClickAsync();
            comp.Find("h6").InnerHtml.Trim().Should().Be("Selected portion of the chart: 1");
        }

        [Test]
        public async Task BarChartSelection()
        {
            var comp = Context.Render<BarChartSelectionTest>();
            // print the generated html
            comp.Find("h6").InnerHtml.Trim().Should().Be("Selected portion of the chart: -1");

            //check tooltip
            comp.FindAll("path.mud-chart-bar")[0].MouseOver();
            comp.Find("tspan").InnerHtml.Trim().Should().Be("40");

            // now click something and see that the selected index changes:
            await comp.FindAll("path.mud-chart-bar")[0].ClickAsync();
            comp.Find("h6").InnerHtml.Trim().Should().Be("Selected portion of the chart: 0");

            comp.FindAll("path.mud-chart-bar")[10].MouseOver();
            comp.Find("tspan").InnerHtml.Trim().Should().Be("24");

            await comp.FindAll("path.mud-chart-bar")[10].ClickAsync();
            comp.Find("h6").InnerHtml.Trim().Should().Be("Selected portion of the chart: 1");
        }

        [Test]
        [TestCase(ChartType.Bar)]
        [TestCase(ChartType.Line)]
        [TestCase(ChartType.StackedBar)]
        public async Task ChartYAxisFormat(ChartType chartType)
        {
            DefaultAxisChartOptions options = chartType switch
            {
                ChartType.Bar => new BarChartOptions(),
                ChartType.Line => new LineChartOptions(),
                ChartType.StackedBar => new StackedBarChartOptions(),
                _ => throw new NotImplementedException()
            };

            var series = new List<ChartSeries<double>>()
            {
                new() { Name = "Series 1", Data = new([90, 79, 72, 69, 62, 62, 55, 65, 70]) },
                new() { Name = "Series 2", Data = new([10, 41, 35, 51, 49, 62, 69, 91, 148]) },
            };
            var xAxis = new string[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep" };
            var width = "100%";
            var height = "350px";

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, chartType)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartLabels, xAxis)
                .Add(p => p.ChartOptions, options)
                .Add(p => p.Width, width)
                .Add(p => p.Height, height)
            );

            // check the first Y Axis value without any format
            var yaxis = comp.FindAll("g.mud-charts-yaxis");
            yaxis.Should().NotBeNull();
            yaxis[0].Children[0].InnerHtml.Trim().Should().Be("0");

            // now, we will apply currency format
            options.YAxisFormat = "c2";
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.ChartType, chartType)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartLabels, xAxis)
                .Add(p => p.ChartOptions, options)
                .Add(p => p.Width, width)
                .Add(p => p.Height, height)
            );
            yaxis = comp.FindAll("g.mud-charts-yaxis");
            yaxis.Should().NotBeNull();
            yaxis[0].Children[0].InnerHtml.Trim().Should().Be($"{0:c2}");

            //number format
            options.YAxisFormat = "n6";
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.ChartType, chartType)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartLabels, xAxis)
                .Add(p => p.ChartOptions, options)
                .Add(p => p.Width, width)
                .Add(p => p.Height, height)
            );
            yaxis = comp.FindAll("g.mud-charts-yaxis");
            yaxis.Should().NotBeNull();
            yaxis[0].Children[0].InnerHtml.Trim().Should().Be($"{0:n6}");
        }

        /// <summary>
        /// Using only one x-axis value should not throw an exception
        /// this is from issue #7736
        /// </summary>
        [Test]
        public void BarChartWithSingleXAxisValue()
        {
            var comp = Context.Render<BarChartWithSingleXAxisTest>();

            comp.Markup.Should().NotContain("NaN");
        }

        /// <summary>
        /// High values should not lead to millions of horizontal grid lines
        /// this is from issue #1591 "Line chart is not able to plot big Double values"
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public void LineChartWithBigValues()
        {
            // the test should run through instantly (max 5s for a slow build server). 
            // without the fix it took minutes on a fast computer
            var comp = Context.Render<LineChartWithBigValuesTest>();
        }

        /// <summary>
        /// Zero values should not case an exception
        /// this is from issue #8282 "Line chart is not able to plot all zeroes"
        /// </summary>
        [Test]
        public void LineChartWithZeroValues()
        {
            var comp = Context.Render<LineChartWithZeroValuesTest>();

            comp.Markup.Should().NotContain("NaN");
        }

        ///// <summary> 
        ///// Checks if the element is added to the CustomGraphics RenderFragment
        ///// </summary>
        [Test]
        [TestCase(ChartType.Line, "Hello")]
        [TestCase(ChartType.Bar, "123")]
        [TestCase(ChartType.Donut, "Garderoben")]
        [TestCase(ChartType.Pie, "henon")]
        public void ChartCustomGraphics(ChartType chartType, string text)
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
              .Add(p => p.ChartType, chartType)
              .Add(p => p.Width, "100%")
              .Add(p => p.Height, "300px")
              .Add(p => p.CustomGraphics, "<text class='text-ref'>" + text + "</text>")
            );

            //Checks if the innerHtml of the added text element matches the text parameter
            comp.Find("text.text-ref").InnerHtml.Should().Be(text);
        }

        /// <summary>
        /// Verifies that a chart takes its tooltip away when the last series is hovered and then removed, and that the tooltip doesn't return with the series.
        /// </summary>
        [Test]
        [TestCase(ChartType.Bar, "path.mud-chart-bar")]
        [TestCase(ChartType.StackedBar, "path.mud-chart-bar")]
        [TestCase(ChartType.Line, "circle.mud-chart-hover-point")]
        [TestCase(ChartType.HeatMap, ".mud-chart-cell rect")]
        public async Task HoveredSeriesRemoved_RemovesTooltip(ChartType chartType, string hoverTarget)
        {
            var sales = new ChartSeries<double> { Name = "Sales", Data = new double[] { 10, 20, 30 } };
            var returns = new ChartSeries<double> { Name = "Returns", Data = new double[] { 1, 2, 3 } };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, chartType)
                .Add(p => p.ChartSeries, new List<ChartSeries<double>> { sales, returns })
                .Add(p => p.ChartLabels, new[] { "Jan", "Feb", "Mar" })
                .Add(p => p.ChartOptions, new ChartOptions { ShowToolTips = true }));

            await comp.FindAll(hoverTarget)[^1].MouseOverAsync();
            comp.FindComponents<ChartTooltip>().Should().ContainSingle();

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.ChartSeries, new List<ChartSeries<double>> { sales }));
            comp.FindComponents<ChartTooltip>().Should().BeEmpty();

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.ChartSeries, new List<ChartSeries<double>> { sales, returns }));
            comp.FindComponents<ChartTooltip>().Should().BeEmpty();
        }

        /// <summary>
        /// Verifies that hovering an overlay bar the main chart still draws after its series was removed shows no tooltip instead of throwing.
        /// </summary>
        [Test]
        public async Task OverlayBarOfRemovedSeries_ShowsNoTooltip()
        {
            var sales = new ChartSeries<double> { Name = "Sales", Data = new double[] { 10, 20 } };
            var returns = new ChartSeries<double> { Name = "Returns", Data = new double[] { 1, 2 } };
            const string OverlayBars = "g.mud-charts-bar-series path.mud-chart-bar";

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.StackedBar)
                .Add(p => p.ChartSeries, new List<ChartSeries<double>> { sales })
                .Add(p => p.ChartOptions, new StackedBarChartOptions { ShowLegend = false })
                .AddChildContent<Bar<double>>(overlay => overlay
                    .Add(p => p.ChartSeries, new List<ChartSeries<double>> { sales, returns })));
            comp.Render();

            await comp.FindComponent<Bar<double>>().SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.ChartSeries, new List<ChartSeries<double>> { sales }));
            comp.FindAll(OverlayBars).Should().HaveCount(4, because: "the main chart hasn't rendered since");

            await comp.FindAll(OverlayBars)[^1].MouseOverAsync();
            comp.FindComponents<ChartTooltip>().Should().BeEmpty();
        }

        [Test]
        public void HeatMap_ShouldInitializeCorrectly()
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1, 2, 3]) },
                new() { Name = "Series 2", Data = new([4, 5, 6]) }
            };
            var options = new HeatMapChartOptions { ShowLegend = true, ShowLegendLabels = true };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartOptions, options)
            );

            comp.Instance.Should().NotBeNull();
            comp.Instance.ChartSeries.Count.Should().Be(2);
            comp.Instance.ChartOptions.Should().NotBeNull();
        }

        [Test]
        public void HeatMap_ShouldBuildLegendsCorrectly()
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1, 2, 3]) },
                new() { Name = "Series 2", Data = new([4, 5, 6]) }
            };
            var options = new ChartOptions() { ShowLegend = true };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartOptions, options)
            );

            var legends = comp.FindAll(".mud-chart-heatmap-legend");
            legends.Count.Should().Be(5);
        }

        [Test]
        public void HeatMap_ShouldFormatValueForDisplayCorrectly()
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1.176, 2, 3]) },
                new() { Name = "Series 2", Data = new([4.152, 5, 6]) }
            };

            var options = new HeatMapChartOptions() { ValueFormatString = "F2" };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartOptions, options)
            );

            var formattedValues = comp.FindAll(".mud-chart-cell");

            formattedValues.Count.Should().Be(6);

            var cellTexts = formattedValues.Select(cell => cell.QuerySelector("text")?.TextContent?.Trim()).ToList();

            cellTexts[0].Should().Be("1.18");
            cellTexts[3].Should().Be("4.15");
        }

        [Test]
        public void HeatMap_ShouldHandleEmptyAndNullData()
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Empty Series", Data = [] },
                new() { Name = "Null Series", Data = null },
                new() { Name = "Valid Series", Data = new([1.0, 2.0]) }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
            );

            // Should render without errors and only show cells for valid data
            var cells = comp.FindAll(".mud-chart-cell");
            cells.Count.Should().Be(2); // Only the valid series should render cells
        }

        [Test]
        public void HeatMap_ShouldHandleSeriesVisibility()
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1, 2]), Visible = false },
                new() { Name = "Series 2", Data = new([3, 4]), Visible = true }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
            );

            var cells = comp.FindAll(".mud-chart-cell");
            cells.Count.Should().Be(2); // Only visible series should render
        }

        /// <summary>
        /// The entire legend sits outside the heatmap cells on the requested side.
        /// </summary>
        [TestCase(Position.Top)]
        [TestCase(Position.Bottom)]
        [TestCase(Position.Left)]
        [TestCase(Position.Right)]
        public void HeatMap_ShouldRenderLegendInCorrectPosition(Position position)
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1, 2, 3]) }
            };

            var options = new HeatMapChartOptions
            {
                ShowLegend = true,
                ShowLegendLabels = true
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartOptions, options)
                .Add(p => p.LegendPosition, position)
            );

            var vertical = position is Position.Top or Position.Bottom;
            var cells = comp.FindAll(".mud-chart-cell rect").Select(Bounds).ToArray();
            var legend = comp.FindAll(".mud-chart-heatmap-legend rect").Select(Bounds).ToArray();
            cells.Should().NotBeEmpty();
            legend.Should().NotBeEmpty();
            if (position is Position.Top or Position.Left)
                legend.Max(box => box.End).Should().BeLessThan(cells.Min(box => box.Start));
            else
                legend.Min(box => box.Start).Should().BeGreaterThan(cells.Max(box => box.End));

            var labels = comp.FindAll("svg text").Select(label => label.TextContent.Trim());
            labels.Should().Contain("Less").And.Contain("More");

            // Each swatch is translated within the legend, which is itself translated within the chart.
            (double Start, double End) Bounds(IElement rect)
            {
                var start = double.Parse(rect.GetAttribute(vertical ? "y" : "x")!, CultureInfo.InvariantCulture);
                var length = double.Parse(rect.GetAttribute(vertical ? "height" : "width")!, CultureInfo.InvariantCulture);
                for (var group = rect.ParentElement; group?.LocalName == "g"; group = group.ParentElement)
                {
                    if (group.GetAttribute("transform") is { } transform)
                        start += double.Parse(transform.Split('(', ',', ')')[vertical ? 2 : 1], CultureInfo.InvariantCulture);
                }

                return (start, start + length);
            }
        }

        [Test]
        public void HeatMap_ShouldHandleSmoothGradients()
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1, 2, 3]) },
                new() { Name = "Series 2", Data = new([4, 5, 6]) }
            };

            var options = new HeatMapChartOptions { EnableSmoothGradient = true };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartOptions, options)
            );

            // Verify gradient definitions exist
            comp.Markup.Should().Contain("linearGradient");

            // Check for gradient overlays
            var gradientRects = comp.FindAll("rect[fill^='url(#gradient-']");
            gradientRects.Should().NotBeEmpty();
        }

        /// <summary>
        /// Verifies that each heat map cell shows its own value and its neighbors' colors when series have different lengths.
        /// </summary>
        [Test]
        public void HeatMap_ShouldMatchCellsToValuesWithJaggedSeries()
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1, 2, 3]) },
                new() { Name = "Series 2", Data = new([4]) },
                new() { Name = "Series 3", Data = new([5, 6]) }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartOptions, new HeatMapChartOptions { ValueFormatString = "F0" })
            );

            comp.FindAll(".mud-chart-cell")
                .Select(cell => cell.QuerySelector("text")?.TextContent?.Trim())
                .Should().Equal("1", "2", "3", "4", "5", "6");

            var gradientComp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartOptions, new HeatMapChartOptions { EnableSmoothGradient = true })
            );

            string StopColor(string gradientId, int stop) =>
                gradientComp.Find($"linearGradient#{gradientId}").QuerySelectorAll("stop")[stop].GetAttribute("style");

            // Series 2 has no second value, so its right neighbor is the missing-data color.
            StopColor("gradient-right-1-0", 0).Should().Be("stop-color:#fff");
            // Series 2's own cell has a value, so it gets a palette color.
            StopColor("gradient-right-1-0", 1).Should().NotBe("stop-color:#fff");
            // Neighboring cells in series 3 point at each other's colors.
            StopColor("gradient-left-2-1", 0).Should().Be(StopColor("gradient-right-2-0", 1));
            StopColor("gradient-left-2-1", 1).Should().Be(StopColor("gradient-right-2-0", 0));
        }

        /// <summary>
        /// Verifies that heat map cells added by changing series in place render empty until the chart rebuilds.
        /// </summary>
        [Test]
        public void HeatMap_ShouldRenderSeriesChangedInPlaceBeforeRebuild()
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1, 2]) }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartOptions, new HeatMapChartOptions { ValueFormatString = "F0" })
            );

            // A longer row and a new row, neither of which RebuildChart has laid out yet.
            series[0].Data = new([1, 2, 3]);
            series.Add(new() { Name = "Series 2", Data = new([4]) });

            // Hovering re-renders the heat map without setting parameters, so it draws from the old cells.
            comp.FindAll(".mud-chart-cell rect")[0].MouseOver();

            comp.FindAll(".mud-chart-cell")
                .Select(cell => cell.QuerySelector("text")?.TextContent?.Trim())
                .Should().Equal("1", "2", null, null);
        }

        /// <summary>
        /// Verifies that a heat map switching between two series lists shows each one without emptying the other.
        /// </summary>
        [Test]
        public async Task HeatMap_ShouldNotEmptyReplacedSeriesList()
        {
            var thisWeek = new List<ChartSeries<double>> { new() { Name = "This week", Data = new([1, 2]) } };
            var lastWeek = new List<ChartSeries<double>> { new() { Name = "Last week", Data = new([3, 4]) } };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, thisWeek)
                .Add(p => p.ChartOptions, new HeatMapChartOptions { ValueFormatString = "F0" })
            );

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ChartSeries, lastWeek));
            comp.FindAll(".mud-chart-cell text").Select(text => text.TextContent.Trim()).Should().Equal("3", "4");
            thisWeek.Should().ContainSingle();

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ChartSeries, thisWeek));
            comp.FindAll(".mud-chart-cell text").Select(text => text.TextContent.Trim()).Should().Equal("1", "2");
            lastWeek.Should().ContainSingle();
        }

        /// <summary>
        /// Verifies that a heat map, which keeps showing its last cells when the series list becomes empty, still shows their tooltips.
        /// </summary>
        [Test]
        public async Task HeatMap_ShouldShowTooltipsAfterSeriesListBecomesEmpty()
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, new List<ChartSeries<double>> { new() { Name = "Sales", Data = new([1, 2]) } })
                .Add(p => p.ChartOptions, new ChartOptions { ShowToolTips = true }));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ChartSeries, new List<ChartSeries<double>>()));
            await comp.Find(".mud-chart-cell rect").MouseOverAsync();

            comp.FindComponents<ChartTooltip>().Should().ContainSingle();
        }

        /// <summary>
        /// Verifies that a heat map series without data gets no smooth gradients and shows as missing data to its neighbors.
        /// </summary>
        [Test]
        public void HeatMap_ShouldSkipGradientsForSeriesWithoutData()
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1, 2]) },
                new() { Name = "Series 2", Data = null },
                new() { Name = "Series 3", Data = new([3]) }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartOptions, new HeatMapChartOptions { EnableSmoothGradient = true })
            );

            comp.FindAll("linearGradient[id^='gradient-right-1-']").Should().BeEmpty();
            comp.Find("linearGradient#gradient-bottomcenter-0-0").QuerySelectorAll("stop")[0].GetAttribute("style")
                .Should().Be("stop-color:#fff");
        }

        [Test]
        [TestCase(XAxisLabelPosition.Top)]
        [TestCase(XAxisLabelPosition.Bottom)]
        [TestCase(YAxisLabelPosition.Left)]
        [TestCase(YAxisLabelPosition.Right)]
        public void HeatMap_ShouldRenderAxisLabelsInCorrectPosition(Enum position)
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1, 2]) }
            };
            var xAxisLabels = new[] { "Label 1", "Label 2" };

            var options = new HeatMapChartOptions();
            if (position is XAxisLabelPosition xPos)
            {
                options.XAxisLabelPosition = xPos;
            }
            else if (position is YAxisLabelPosition yPos)
            {
                options.YAxisLabelPosition = yPos;
            }

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartLabels, xAxisLabels)
                .Add(p => p.ChartOptions, options)
            );

            // Verify axis labels exist
            var axisLabels = comp.FindAll("g text.mud-charts-xaxis, g text.mud-charts-yaxis");
            axisLabels.Should().NotBeEmpty();
        }

        /// <summary>
        /// Verifies negative heat map axis label offsets are written with an ASCII minus sign when the current culture uses U+2212.
        /// </summary>
        [Test]
        [SetCulture("sv-SE")]
        public void HeatMap_AxisLabelOffsetsUseInvariantMinusSign()
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1, 2]) }
            };
            var options = new HeatMapChartOptions
            {
                XAxisLabelPosition = XAxisLabelPosition.Top,
                YAxisLabelPosition = YAxisLabelPosition.Left
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartLabels, new[] { "Monday", "Tuesday" })
                .Add(p => p.ChartOptions, options)
            );

            comp.Find("text.mud-charts-xaxis").GetAttribute("y").Should().Be("-5");
            comp.Find("text.mud-charts-yaxis").GetAttribute("x").Should().Be("-5");
        }

        [Test]
        public void HeatMap_ShouldShowTooltipsWhenEnabled()
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1, 2]) }
            };

            var options = new ChartOptions { ShowToolTips = true };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartOptions, options)
            );

            comp.FindAll("rect[fill]")[0].MouseOver();
            comp.Find("tspan").InnerHtml.Trim().Should().Be("1");
        }

        [Test]
        public void HeatMap_ShouldCalculateDynamicFontSize()
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1]) }
            };

            // Test with different dimensions
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.Width, "200px") // Smaller width to test font size adaptation
                .Add(p => p.Height, "200px")
            );

            var cellText = comp.Find(".mud-chart-cell text");
            var fontSize = cellText.GetAttribute("font-size");

            // Font size should be calculated based on cell dimensions
            fontSize.Should().NotBeNull();
            double.Parse(fontSize, CultureInfo.InvariantCulture).Should().BeGreaterThan(0);
        }

        [Test]
        public void HeatMap_ShouldGenerateCorrectColorPaletteForDifferentInputs()
        {
            // Single color palette
            var singleColorOptions = new ChartOptions { ChartPalette = ["#587934"] };
            var singleColorComp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartOptions, singleColorOptions)
                .Add(p => p.ChartSeries, [
                    new() { Name = "Series 1", Data = new([1, 2, 3]) }
                ])
            );

            var singleColorPalette = singleColorComp.Instance.ChartOptions.ChartPalette;
            singleColorPalette.Should().HaveCount(1);
            singleColorPalette.Should().AllBeOfType<string>();

            // Multi-color palette
            var multiColorOptions = new ChartOptions { ChartPalette = ["#587934", "#FF0000", "#00FF00"] };
            var multiColorComp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartOptions, multiColorOptions)
                .Add(p => p.ChartSeries, [
                    new() { Name = "Series 1", Data = new([1, 2, 3]) }
                ])
            );

            var multiColorPalette = multiColorComp.Instance.ChartOptions.ChartPalette;
            multiColorPalette.Should().HaveCount(3);
            multiColorPalette.Should().AllBeOfType<string>();
        }

        [Test]
        [TestCase(null, "")]
        [TestCase(0, "0")]
        [TestCase(1.23456, "1.234")]
        [TestCase(1000.123, "1000.")]
        public void HeatMap_ShouldFormatValuesCorrectly(double? input, string expected)
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = input.HasValue ? new([input.Value]) : [] }
            };

            var options = new HeatMapChartOptions { ValueFormatString = "G" };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartOptions, options)
            );

            var cellTexts = comp.FindAll(".mud-chart-cell text");

            if (input.HasValue)
            {
                cellTexts.Should().NotBeEmpty();
                cellTexts[0].TextContent.Trim().Should().Be(expected);
            }
            else
            {
                cellTexts.Should().BeEmpty();
            }
        }

        [Test]
        [SetCulture("en-US")]
        public void HeatMap_ShouldHandleCustomHeatMapCellOverrides()
        {
            static void CellFragment(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
            {
                builder.OpenComponent<MudHeatMapCell<double>>(0);
                builder.AddAttribute(1, "Row", 0);
                builder.AddAttribute(2, "Column", 0);
                builder.AddAttribute(3, "Value", 10.05);
                builder.AddAttribute(6, "MudColor", new MudColor("#FF5733"));
                builder.AddAttribute(7, "ChildContent", (RenderFragment)(childBuilder =>
                {
                    childBuilder.AddContent(0, "Custom Content");
                }));
                builder.CloseComponent();
            }

            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1, 2, 3]) },
                new() { Name = "Series 2", Data = new([4, 5, 6]) }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartOptions, new ChartOptions() { ShowToolTips = true })
                .AddChildContent(CellFragment) // Add custom cells as child content
            );

            // Verify that the custom cell content is rendered
            var customContent = comp.Find(".mud-chart-cell div");
            customContent.TextContent.Trim().Should().Be("Custom Content");

            // Verify that the custom cell has the correct color
            var customCell = comp.Find(".mud-chart-cell rect");
            customCell.GetAttribute("fill").Should().Contain(new MudColor("#FF5733").ToString(MudColorOutputFormats.RGBA));

            // Verify custom value override
            customCell.MouseOver(); //value is shown via the tooltip
            comp.Find("tspan").InnerHtml.Trim().Should().Be("10.05");
        }

        [Test]
        public void MudHeatMapCell_ShouldThrowExceptionIfNotInMudChart()
        {
            // Attempt to render MudHeatMapCell outside of MudChart
            var exception = Assert.Throws<InvalidOperationException>(() =>
                Context.Render<MudHeatMapCell<double>>(parameters => parameters
                    .Add(p => p.Row, 0)
                    .Add(p => p.Column, 0)
                )
            );

            // Verify that the exception message is appropriate
            exception.Message.Should().Contain("MudHeatMapCell must be used inside a MudChart component.");
        }

        [TestCase(Position.Top)]
        [TestCase(Position.Bottom)]
        [TestCase(Position.Left)]
        [TestCase(Position.Right)]
        [TestCase(Position.Start)]
        [TestCase(Position.End)]
        [TestCase(Position.Center)]
        [Test]
        public void HeatMap_ShouldCorrectBadPositions(Position pos)
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.LegendPosition, pos)
                .Add(p => p.ChartSeries, [
                    new() { Name = "Series 1", Data = new([1, 2, 3]) }
                ])
            );

            var heatMap = comp.FindComponent<HeatMap<double>>();
            heatMap.Instance._legendPosition.Should().BeOneOf(Position.Top, Position.Bottom, Position.Left, Position.Right);
        }

        [TestCase(null, null)]
        [TestCase(0, 100)]
        [TestCase(0, .95)]
        public void HeatMap_Override_Min_Max(double? min, double? max)
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, new List<ChartSeries<double>>
                {
                    new() { Name = "Series 1", Data = new([-0.5, .5, .98]) }
                })
                .Add(p => p.ChildContent, (RenderFragment)(builder =>
                {
                    builder.OpenComponent<MudHeatMapCell<double>>(0);
                    builder.AddAttribute(1, "Row", 0);
                    builder.AddAttribute(2, "Column", 0);
                    builder.AddAttribute(3, "MinValue", min);
                    builder.AddAttribute(4, "MaxValue", max);
                    builder.CloseComponent();
                }))
            );
            var heatmap = comp.FindComponent<HeatMap<double>>();
            heatmap.Instance._minValue.Should().Be(min.HasValue ? min : -0.5);
            heatmap.Instance._maxValue.Should().Be(max.HasValue ? max : .98);
        }

        [Test]
        public async Task HeatMap_CellMouseOver_SetsAndClearsHoveredCellTooltip()
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1, 2, 3]) },
                new() { Name = "Series 2", Data = new([4, 5, 6]) }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartOptions, new ChartOptions { ShowToolTips = true })
            );

            // Hovering toggles the svg overflow to visible and surfaces the cell tooltip; OnCellMouseOut clears both.
            var firstCellRect = comp.FindAll(".mud-chart-cell rect")[0];
            await firstCellRect.MouseOverAsync();

            comp.Find("svg.mud-chart-heat").GetAttribute("style").Should().Contain("overflow:visible");

            await firstCellRect.MouseOutAsync();
            comp.Find("svg.mud-chart-heat").GetAttribute("style").Should().NotContain("overflow:visible");
            comp.FindAll("tspan").Count.Should().Be(0);
        }

        [Test]
        public async Task HeatMap_LegendMouseOver_SetsAndClearsHoveredLegend()
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1, 2, 3]) },
                new() { Name = "Series 2", Data = new([4, 5, 6]) }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartOptions, new ChartOptions { ShowLegend = true, ShowToolTips = true })
            );

            comp.Find("svg.mud-chart-heat").GetAttribute("style").Should().NotContain("overflow:visible");

            // Hovering a legend swatch sets _hoveredLegend, flipping the style and rendering the legend tooltip.
            var legendRect = comp.FindAll(".mud-chart-heatmap-legend rect")[0];
            await legendRect.MouseOverAsync();

            comp.Find("svg.mud-chart-heat").GetAttribute("style").Should().Contain("overflow:visible");
            comp.FindAll("tspan").Count.Should().BeGreaterThan(0);

            await legendRect.MouseOutAsync();
            comp.Find("svg.mud-chart-heat").GetAttribute("style").Should().NotContain("overflow:visible");
        }

        [Test]
        public async Task HeatMap_ClickCell_SetsSelectedCellAndSelectedIndex()
        {
            var series = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new([1, 2, 3]) },
                new() { Name = "Series 2", Data = new([4, 5, 6]) }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, series)
            );

            var hm = comp.FindComponent<HeatMap<double>>().Instance;

            // Pre-seed a non-zero selection so the click is proven to mutate state, not merely match the default.
            await comp.InvokeAsync(() => hm.SetSelectedCellAsync(1, 2));
            hm.SelectedCell.Should().Be((1, 2));

            // Click a cell on the second row (rect index 3 == row 1, column 0).
            var rects = comp.FindAll(".mud-chart-cell rect");
            await rects[3].ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

            hm.SelectedCell.Should().Be((1, 0));
            // SelectedIndex is driven by the row through SetSelectedIndexAsync.
            hm.SelectedIndex.Should().Be(1);
        }

        [TestCase("400px", "300px", "0 0 400 300")]
        [TestCase("100%", "100%", "0 0 800 350")]
        public void HeatMap_MatchBoundsToSize_ProducesExpectedViewBox(string width, string height, string expectedViewBox)
        {
            // With MatchBoundsToSize and no JS-provided element size, SetBounds parses px Width/Height;
            // non-px values cannot be parsed and fall back to the default 800x350 bounds.
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, new List<ChartSeries<double>>
                {
                    new() { Name = "Series 1", Data = new([1, 2, 3]) },
                    new() { Name = "Series 2", Data = new([4, 5, 6]) }
                })
                .Add(p => p.MatchBoundsToSize, true)
                .Add(p => p.Width, width)
                .Add(p => p.Height, height)
            );

            comp.Find("svg.mud-chart-heat").GetAttribute("viewBox").Should().Be(expectedViewBox);
        }

        [TestCase(ChartType.Donut)]
        [TestCase(ChartType.Line)]
        [TestCase(ChartType.Pie)]
        [TestCase(ChartType.Bar)]
        [TestCase(ChartType.StackedBar)]
        [TestCase(ChartType.HeatMap)]
        [TestCase(ChartType.Timeseries)]
        [Test]
        public void NoLabel_Chart_IsValid(ChartType chart)
        {
            var series = new List<ChartSeries<double>>()
            {
                new() { Name = "Series 1", Data = new([90, 79, 72, 69, 62, 62, 55, 65, 70]) },
                new() { Name = "Series 2", Data = new([10, 41, 35, 51, 49, 62, 69, 91, 148]) },
            };

            IChartOptions options = new ChartOptions();

            if (chart == ChartType.Line)
            {
                options = new LineChartOptions() { InterpolationOption = InterpolationOption.Periodic };
            }
            else if (chart == ChartType.Timeseries)
            {
                options = new TimeSeriesChartOptions() { InterpolationOption = InterpolationOption.Periodic };
            }

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                              .Add(p => p.ChartType, chart)
                              .Add(p => p.ChartOptions, options)
                              .Add(p => p.ChartSeries, series));

        }

        [Test]
        public async Task HeatmapChart_CanHideSeries()
        {
            var chartSeries = new List<ChartSeries<double>>()
            {
                new () { Name = "Sensor Alpha", Data = new double[] { 10, 20, 30, 25 } }, // Row 1
                new () { Name = "Sensor Beta", Data = new double[] { 15, 25, 35, 20 } },  // Row 2
                new () { Name = "Sensor Gamma", Data = new double[] { 5, 10, 15, 12 }, Visible = false } // Row 3, initially hidden
            };
            string[] xAxisLabels = { "Time 1", "Time 2", "Time 3", "Time 4" }; // Columns

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.Height, "300px")
                .Add(p => p.Width, "400px")
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, xAxisLabels) // X-axis labels for columns
                .Add(p => p.CanHideSeries, true)
            );

            // Initial state assertions for checkboxes
            var seriesCheckboxes = comp.FindAll(".mud-checkbox-input");
            seriesCheckboxes.Count.Should().Be(chartSeries.Count, "Number of checkboxes should match number of series");

            seriesCheckboxes[0].IsChecked().Should().BeTrue("Sensor Alpha checkbox should be initially checked");
            seriesCheckboxes[1].IsChecked().Should().BeTrue("Sensor Beta checkbox should be initially checked");
            seriesCheckboxes[2].IsChecked().Should().BeFalse("Sensor Gamma checkbox should be initially unchecked");

            // Initial state assertions for heatmap cells (rects)
            comp.FindAll(".mud-chart-cell").Count.Should().Be(chartSeries.Where(x => x.Visible).Sum(x => x.Data.Count), "should equal count of visible cells");

            // Hide Sensor Alpha series
            await seriesCheckboxes[0].ChangeAsync(false);
            seriesCheckboxes = comp.FindAll(".mud-checkbox-input"); // Re-find
            seriesCheckboxes[0].IsChecked().Should().BeFalse("Sensor Alpha checkbox should be unchecked after hiding");
            chartSeries[0].Visible.Should().BeFalse("Sensor Alpha Visible property should be false after hiding");
            comp.FindAll(".mud-chart-cell").Count.Should().Be(chartSeries.Where(x => x.Visible).Sum(x => x.Data.Count), "should equal count of visible cells");

            // Show Sensor Alpha series again
            await seriesCheckboxes[0].ChangeAsync(true);
            seriesCheckboxes = comp.FindAll(".mud-checkbox-input"); // Re-find
            seriesCheckboxes[0].IsChecked().Should().BeTrue("Sensor Alpha checkbox should be checked after re-showing");
            chartSeries[0].Visible.Should().BeTrue("Sensor Alpha Visible property should be true after re-showing");
            comp.FindAll(".mud-chart-cell").Count.Should().Be(chartSeries.Where(x => x.Visible).Sum(x => x.Data.Count), "should equal count of visible cells");

            // Show Sensor Gamma series (initially hidden)
            await seriesCheckboxes[2].ChangeAsync(true);
            seriesCheckboxes = comp.FindAll(".mud-checkbox-input"); // Re-find
            seriesCheckboxes[2].IsChecked().Should().BeTrue("Sensor Gamma checkbox should be checked after showing");
            chartSeries[2].Visible.Should().BeTrue("Sensor Gamma Visible property should be true after showing");
            comp.FindAll(".mud-chart-cell").Count.Should().Be(chartSeries.Where(x => x.Visible).Sum(x => x.Data.Count), "should equal count of visible cells");

            // Hide Sensor Gamma series again
            await seriesCheckboxes[2].ChangeAsync(false);
            seriesCheckboxes = comp.FindAll(".mud-checkbox-input"); // Re-find
            seriesCheckboxes[2].IsChecked().Should().BeFalse("Sensor Gamma checkbox should be unchecked after hiding again");
            chartSeries[2].Visible.Should().BeFalse("Sensor Gamma Visible property should be false after hiding again");
            comp.FindAll(".mud-chart-cell").Count.Should().Be(chartSeries.Where(x => x.Visible).Sum(x => x.Data.Count), "should equal count of visible cells");
        }

        public record YAxisTestCase(Func<double, string> YAxisToStringFunc, string ExpectedValue);

        private const double YAxisTestValue = 20;

        private static IEnumerable<YAxisTestCase> YAxisFuncs()
        {
            yield return new YAxisTestCase(x => "hardcoded", "hardcoded");
            yield return new YAxisTestCase(x => $"{x}/tCO2e", "20/tCO2e");
            yield return new YAxisTestCase(x => x.ToString("0.00", CultureInfo.InvariantCulture), "20.00");
            yield return new YAxisTestCase(null!, "20");
        }

        [Test, TestCaseSource(nameof(YAxisFuncs))]
        [SetCulture("en-US")]
        public void YAxisToStringFunc(YAxisTestCase testCase)
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartLabels, [""])
                .Add(p => p.ChartOptions, new LineChartOptions() { YAxisToStringFunc = testCase.YAxisToStringFunc, YAxisTicks = 20 })
                .Add(p => p.ChartSeries, [new() { Data = new([YAxisTestValue]) }])
            );

            var yaxis = comp.FindAll("g.mud-charts-yaxis");
            yaxis.Should().NotBeNull();
            yaxis[0].Children[0].InnerHtml.Trim().Should().Be(testCase.ExpectedValue);
        }

        [Test]
        public void RadarChart_FillOpacity_Should_RenderInvariant_InDifferentCultures()
        {
            var originalCulture = CultureInfo.CurrentCulture;
            var originalUiCulture = CultureInfo.CurrentUICulture;

            try
            {
                var noNbCulture = new CultureInfo("nb-NO");
                CultureInfo.CurrentCulture = noNbCulture;
                CultureInfo.CurrentUICulture = noNbCulture;

                var noNbComp = Context.Render<MudChart<double>>(parameters => parameters
                    .Add(p => p.ChartType, ChartType.Radar)
                    .Add(p => p.ChartSeries, new List<ChartSeries<double>>
                    {
                        new() { Name = "Series 1", Data = new([10, 20, 30]) }
                    })
                    .Add(p => p.ChartLabels, new[] { "A", "B", "C" })
                    .Add(p => p.ChartOptions, new RadarChartOptions
                    {
                        FillOpacity = 0.4,
                        AggregationOption = AggregationOption.GroupByDataSet
                    })
                );

                var noNbOpacity = noNbComp.Find("path.mud-chart-serie").GetAttribute("fill-opacity");

                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

                var invariantComp = Context.Render<MudChart<double>>(parameters => parameters
                    .Add(p => p.ChartType, ChartType.Radar)
                    .Add(p => p.ChartSeries, new List<ChartSeries<double>>
                    {
                        new() { Name = "Series 1", Data = new([10, 20, 30]) }
                    })
                    .Add(p => p.ChartLabels, new[] { "A", "B", "C" })
                    .Add(p => p.ChartOptions, new RadarChartOptions
                    {
                        FillOpacity = 0.4,
                        AggregationOption = AggregationOption.GroupByDataSet
                    })
                );

                var invariantOpacity = invariantComp.Find("path.mud-chart-serie").GetAttribute("fill-opacity");

                noNbOpacity.Should().Be("0.4");
                invariantOpacity.Should().Be("0.4");
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
                CultureInfo.CurrentUICulture = originalUiCulture;
            }
        }

        [Test]
        public void BarChart_LongValues_ShouldNotRoundDown()
        {
            var chartSeries = new List<ChartSeries<long>>()
            {
                new() { Name = "A", Data = new long[] { 3 } },
                new() { Name = "B", Data = new long[] { 324 } },
            };
            string[] xAxisLabels = { "DataPoint" };

            var comp = Context.Render<MudChart<long>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Bar)
                .Add(p => p.Height, "550px")
                .Add(p => p.Width, "100%")
                .Add(p => p.ChartOptions, new BarChartOptions
                {
                    YAxisTicks = 10,
                    YAxisLines = true,
                    MaxNumYAxisTicks = 50
                })
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, xAxisLabels));

            var bars = comp.FindAll("path.mud-chart-bar");
            bars.Count.Should().Be(2);

            var barA = bars[0];
            var dA = barA.GetAttribute("d").Split(' ');

            dA[2].Should().NotBe(dA[5], "Bar A should have a non-zero height for value 3");

            var yAxisLabels = comp.FindAll(".mud-charts-yaxis text");
            yAxisLabels.Select(x => x.TextContent).Should().Contain("330", "Y-axis should extend to 330 for value 324 with ticks of 10");
        }

        [Test]
        public void LineChart_LongValues_ShouldNotRoundDown()
        {
            var chartSeries = new List<ChartSeries<long>>()
            {
                new() { Name = "A", Data = new long[] { 3, 324 } },
            };
            string[] xAxisLabels = { "D1", "D2" };

            var comp = Context.Render<MudChart<long>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.Height, "550px")
                .Add(p => p.Width, "100%")
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    YAxisTicks = 10,
                    MaxNumYAxisTicks = 50
                })
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, xAxisLabels));

            var yAxisLabels = comp.FindAll(".mud-charts-yaxis text");
            yAxisLabels.Select(x => x.TextContent).Should().Contain("330");

            var circles = comp.FindAll("circle.mud-chart-point");
            circles.Count.Should().Be(2);

            var cyValues = circles
                .Select(c => double.Parse(c.GetAttribute("cy")!, CultureInfo.InvariantCulture))
                .ToList();

            cyValues[0].Should().NotBe(cyValues[1]);
            cyValues[0].Should().BeGreaterThan(cyValues[1]);
        }

        [Test]
        public void StackedBarChart_LongValues_ShouldNotRoundDown()
        {
            var chartSeries = new List<ChartSeries<long>>()
            {
                new() { Name = "A", Data = new long[] { 3 } },
                new() { Name = "B", Data = new long[] { 324 } },
            };
            string[] xAxisLabels = { "DataPoint" };

            var comp = Context.Render<MudChart<long>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.StackedBar)
                .Add(p => p.Height, "550px")
                .Add(p => p.Width, "100%")
                .Add(p => p.ChartOptions, new StackedBarChartOptions
                {
                    YAxisTicks = 10,
                    MaxNumYAxisTicks = 50
                })
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, xAxisLabels));

            var yAxisLabels = comp.FindAll(".mud-charts-yaxis text");
            yAxisLabels.Select(x => x.TextContent).Should().Contain("330");

            var barPaths = comp.FindAll("path.mud-chart-bar");
            barPaths.Should().NotBeEmpty("stacked bar chart should render bar paths");
            var smallSegmentPath = barPaths.First();
            var dAttribute = smallSegmentPath.GetAttribute("d");
            dAttribute.Should().NotBeNullOrWhiteSpace("bar path should have a valid 'd' attribute");

            var numericChars = dAttribute!
                .Select(c => char.IsDigit(c) || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E' ? c : ' ')
                .ToArray();
            var numericParts = new string(numericChars)
                .Split((char[])null!, StringSplitOptions.RemoveEmptyEntries);
            var coordinates = numericParts
                .Select(p => double.Parse(p, CultureInfo.InvariantCulture))
                .ToList();
            var yCoordinates = coordinates
                .Skip(1)
                .Where((_, index) => index % 2 == 0)
                .ToList();

            yCoordinates.Count.Should().BeGreaterThan(0, "bar path should contain Y coordinates");
            yCoordinates.Distinct().Count().Should().BeGreaterThan(1, "small stacked segment should have non-zero height (different Y coordinates)");
        }

        /// <summary>
        /// HeatMap row labels and formatted legend labels containing markup characters are HTML-encoded rather than parsed as raw SVG.
        /// </summary>
        [Test]
        [TestCase(YAxisLabelPosition.Left, Position.Bottom)]
        [TestCase(YAxisLabelPosition.Right, Position.Right)]
        public void HeatMap_HtmlEncodesRowAndLegendLabels(YAxisLabelPosition yAxisPosition, Position legendPosition)
        {
            const string rowPayload = "Row</text><g data-injected='row'></g><text>";
            var series = new List<ChartSeries<double>>
            {
                new() { Name = rowPayload, Data = new double[] { 1, 2 } }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.LegendPosition, legendPosition)
                .Add(p => p.ChartSeries, series)
                .Add(p => p.ChartOptions, new HeatMapChartOptions
                {
                    YAxisLabelPosition = yAxisPosition,
                    ShowLegend = true,
                    ShowLegendLabels = true,
                    ValueFormatString = "<0&"
                }));

            comp.FindAll("g[data-injected]").Should().BeEmpty();
            comp.Find("text.mud-charts-yaxis").TextContent.Should().Be(rowPayload);
            var legendLabels = comp.FindAll("g.mud-chart-heatmap-legend text");
            legendLabels.Should().NotBeEmpty();
            legendLabels.Should().AllSatisfy(x => x.TextContent.Should().StartWith("<").And.EndWith("&"));
        }

        /// <summary>
        /// Renders a one-row heat map with legend labels and returns its cell colors and its legend.
        /// </summary>
        private (string[] CellColors, string[] LegendColors, string[] LegendLabels) RenderHeatMap<T>(params T[] values) where T : struct, INumber<T>, IMinMaxValue<T>
        {
            var comp = Context.Render<MudChart<T>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.HeatMap)
                .Add(p => p.ChartSeries, new List<ChartSeries<T>> { new() { Name = "Series", Data = values } })
                .Add(p => p.ChartOptions, new HeatMapChartOptions { ShowLegend = true, ShowLegendLabels = true, ValueFormatString = "F0" }));

            return (
                comp.FindAll(".mud-chart-cell rect").Select(x => x.GetAttribute("fill")).ToArray(),
                comp.FindAll(".mud-chart-heatmap-legend rect").Select(x => x.GetAttribute("fill")).ToArray(),
                comp.FindAll(".mud-chart-heatmap-legend text").Select(x => x.TextContent).ToArray());
        }

        /// <summary>
        /// A heat map of whole numbers gets the same cell colors as the same numbers as doubles, even when their range doesn't fit the type.
        /// </summary>
        [Test]
        public void HeatMap_WholeNumbersAreColoredLikeDoubles()
        {
            var expected = RenderHeatMap<double>(-100, -60, -50, -10, 0, 49, 50, 99, 100).CellColors;

            expected.Distinct().Should().HaveCount(5);
            RenderHeatMap<int>(-100, -60, -50, -10, 0, 49, 50, 99, 100).CellColors.Should().Equal(expected);
            RenderHeatMap<sbyte>(-100, -60, -50, -10, 0, 49, 50, 99, 100).CellColors.Should().Equal(expected);
        }

        /// <summary>
        /// The legend of a whole number heat map shows the lowest value that gets each color.
        /// </summary>
        [Test]
        public void HeatMap_WholeNumberLegendShowsLowestValueOfEachColor()
        {
            var (cellColors, legendColors, legendLabels) = RenderHeatMap(0, 3, 5, 8, 10);

            cellColors.Should().Equal(legendColors);
            legendLabels.Should().Equal("0", "3", "5", "8", "10");
            RenderHeatMap<sbyte>(-128, 127).LegendLabels.Should().Equal("-128", "-64", "0", "64", "127");
        }

        /// <summary>
        /// A decimal exactly on the edge of a color gets that color, which converting it to double first would miss.
        /// </summary>
        [Test]
        public void HeatMap_DecimalsKeepTheirPrecision()
        {
            var (cellColors, legendColors, _) = RenderHeatMap(0.1m, 0.3m, 0.9m);

            cellColors.Should().Equal(legendColors[0], legendColors[1], legendColors[4]);
        }

        /// <summary>
        /// A heat map whose values are all equal renders them in the first color, also for types that throw when divided by zero.
        /// </summary>
        [Test]
        public void HeatMap_EqualValuesUseFirstColor()
        {
            var expected = RenderHeatMap(7d, 7d);

            expected.CellColors.Should().AllBe(expected.LegendColors[0]);
            RenderHeatMap(7, 7).Should().BeEquivalentTo(expected);
            RenderHeatMap(7m, 7m).Should().BeEquivalentTo(expected);
        }
    }
}
