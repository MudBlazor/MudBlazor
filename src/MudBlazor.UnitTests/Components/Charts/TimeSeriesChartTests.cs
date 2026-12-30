// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.
using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using MudBlazor.Charts;
using MudBlazor.Interop;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Charts
{
    public class TimeSeriesChartTests : BunitTest
    {
        /// <summary>
        /// With every series hidden the time axis uses the default window and ignores the hidden values.
        /// </summary>
        [TestCase(86400, 2)]
        [TestCase(30, 3)]
        public void TimeSeries_HiddenDataUsesDefaultWindow(int seconds, int labels)
        {
            Context.AddFakeTimeProvider();
            SetupBBoxInterop();
            var series = BuildSeries(new DateTime(2025, 1, 1), value: 80);
            series[0].Visible = false;
            var chart = Context.Render<MudChart<double>>(p => p
                .Add(x => x.ChartType, ChartType.Timeseries)
                .Add(x => x.ChartSeries, series)
                .Add(x => x.ChartOptions, new TimeSeriesChartOptions { TimeLabelSpacing = TimeSpan.FromSeconds(seconds) }));

            chart.FindAll(".mud-charts-xaxis text").Should().HaveCount(labels);
            chart.FindAll(".mud-charts-yaxis text").Select(t => t.TextContent).Should().Equal("0");
        }

        /// <summary>
        /// Daily labels cover the entire local range even when a second series extends it to the left.
        /// </summary>
        [Test]
        public void LocalDailyTicks_PadBothEndsOfTheVisibleRange()
        {
            SetupBBoxInterop();
            var start = new DateTime(2025, 1, 10, 12, 0, 0, DateTimeKind.Local);
            var chart = Context.Render<MudChart<double>>(p => p
                .Add(x => x.ChartType, ChartType.Timeseries)
                .Add(x => x.ChartSeries, [
                    .. BuildSeries(start.AddDays(1), count: 2),
                    .. BuildSeries(start, count: 2)
                ])
                .Add(x => x.ChartOptions, new TimeSeriesChartOptions
                {
                    TimeLabelSpacing = TimeSpan.FromDays(1),
                    TimeLabelSpacingRounding = true,
                    TimeLabelSpacingRoundingPadSeries = true,
                    TimeLabelFormat = "MM-dd HH:mm"
                }));

            chart.FindAll("g.mud-charts-xaxis text").Select(t => t.TextContent)
                .Should().Equal("01-10 00:00", "01-11 00:00", "01-12 00:00");
        }

        /// <summary>
        /// The tick limit widens the interval without cropping the requested Y range.
        /// </summary>
        [Test]
        public void TimeSeriesTickLimit_PreservesSuggestedMaximum()
        {
            SetupBBoxInterop();
            var chart = Context.Render<MudChart<double>>(p => p
                .Add(x => x.ChartType, ChartType.Timeseries)
                .Add(x => x.ChartSeries, BuildSeries(new DateTime(2025, 1, 1), value: 8))
                .Add(x => x.ChartOptions, new TimeSeriesChartOptions
                {
                    TimeLabelSpacing = TimeSpan.FromHours(1),
                    YAxisRequireZeroPoint = true,
                    YAxisTicks = 1,
                    YAxisSuggestedMax = 16,
                    MaxNumYAxisTicks = 5
                }));

            chart.FindAll("g.mud-charts-yaxis text").Select(t => t.TextContent).Should().Equal("0", "4", "8", "12", "16");
        }

        /// <summary>
        /// Malformed timestamps identify the offending value when data comes from a string column.
        /// </summary>
        [Test]
        public async Task TimeSeriesInvalidTimestamp_ReportsTheBadValue()
        {
            SetupBBoxInterop();
            var point = new ChartPoint<double>(new DateTime(2025, 1, 2), 8);
            var data = new ChartData<double>([new ChartPoint<double>(new DateTime(2025, 1, 1), 4), point]);
            var chart = Context.Render<MudChart<double>>(p => p
                .Add(x => x.ChartType, ChartType.Timeseries)
                .Add(x => x.ChartSeries, [new() { Name = "Readings", Data = data }]));

            point.X = "bad-date";
            var rebuild = () => chart.InvokeAsync(chart.Instance.RebuildChart);
            await rebuild.Should().ThrowAsync<InvalidOperationException>().WithMessage("*bad-date*DateTime*");
        }

        [SetUp]
        public void Init()
        {

        }

        // Mirrors the X/Y axis label measurement that the chart requests via JS during layout so
        // that the line/area paths are produced with realistic geometry in a headless test.
        private void SetupBBoxInterop()
        {
            var mockYAxisLabelSize = new ElementSize { Width = 27.5, Height = 14.8 };
            var mockXAxisLabelSize = new ElementSize { Width = 670.5, Height = 14.8 };
            var counter = 1;

            Context.JSInterop.Setup<ElementSize>("mudGetSvgBBox", _ =>
            {
                if (counter % 2 == 0)
                {
                    counter++;
                    return true;
                }
                return false;
            }).SetResult(mockXAxisLabelSize);

            Context.JSInterop.Setup<ElementSize>("mudGetSvgBBox", _ =>
            {
                if (counter % 2 == 1)
                {
                    counter++;
                    return true;
                }
                return false;
            }).SetResult(mockYAxisLabelSize);
        }

        private static List<ChartSeries<double>> BuildSeries(DateTime time, int count = 4, double value = 1000, double spacingHours = 1)
        {
            return new List<ChartSeries<double>>
            {
                new()
                {
                    Name = "Series 1",
                    Data = Enumerable.Range(0, count)
                        .Select(x => new TimeValue<double>(time.AddHours(x * spacingHours), value))
                        .ToList(),
                    Visible = true,
                }
            };
        }

        /// <summary>
        /// Local timestamps remain ordered and evenly spaced across clock changes (#12916).
        /// </summary>
        [NonParallelizable]
        [TestCase(3, 29, "00:30,02:00,02:30,03:00")]
        [TestCase(10, 25, "01:30,01:00,01:30,02:00")]
        [TestCase(2, 1, "00:30,01:00,01:30,02:00")]
        public void LocalTimeSeriesUsesElapsedTimeForPointSpacing(int month, int day, string labels)
        {
            InLondonTimeZone(() =>
            {
                var start = new DateTime(2026, month, day, 0, 30, 0, DateTimeKind.Utc);
                var dates = Enumerable.Range(0, 4).Select(i => start.AddMinutes(30 * i).ToLocalTime());
                // A different provider zone must not affect DateTimeKind.Local samples or labels.
                Context.AddFakeTimeProvider().SetLocalTimeZone(TimeZoneInfo.Utc);
                var chart = RenderLocalTimeSeries(dates, TimeSpan.FromMinutes(30), "HH:mm");

                chart.Find("path.mud-chart-serie.mud-chart-line").GetAttribute("d").Should()
                    .Be("M 38 320 L 248.6667 320 L 459.3333 320 L 670 320");
                chart.FindAll("g.mud-charts-xaxis text").Select(t => t.TextContent).Should().Equal(labels.Split(','));
            });
        }

        /// <summary>
        /// Daily labels stay at midnight and align with their points across 23- and 25-hour days (#12916).
        /// </summary>
        [NonParallelizable]
        [TestCase(3, 28, "03-28 00:00,03-29 00:00,03-30 00:00,03-31 00:00", "M 38 320 L 251.6338 320 L 456.3662 320 L 670 320")]
        [TestCase(10, 24, "10-24 00:00,10-25 00:00,10-26 00:00,10-27 00:00", "M 38 320 L 245.7808 320 L 462.2192 320 L 670 320")]
        public void LocalTimeSeriesDailyTicksFollowTheCalendar(int month, int day, string labels, string path)
        {
            InLondonTimeZone(() =>
            {
                var start = new DateTime(2026, month, day, 0, 0, 0, DateTimeKind.Local);
                var dates = Enumerable.Range(0, 4).Select(i => start.AddDays(i));
                var chart = RenderLocalTimeSeries(dates, TimeSpan.FromDays(1), "MM-dd HH:mm");

                chart.Find("path.mud-chart-serie.mud-chart-line").GetAttribute("d").Should().Be(path);
                var ticks = chart.FindAll("g.mud-charts-xaxis text");
                ticks.Select(t => t.TextContent).Should().Equal(labels.Split(','));
                ticks.Select(t => t.GetAttribute("x")).Should().Equal(path.Split(' ').Where((_, i) => i % 3 == 1));
            });
        }

        private IRenderedComponent<MudChart<double>> RenderLocalTimeSeries(IEnumerable<DateTime> dates, TimeSpan spacing, string format)
        {
            SetupBBoxInterop();
            return Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, [new() { Name = "Readings", Data = dates.Select(date => new TimeValue<double>(date, 1000)).ToList() }])
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions { TimeLabelSpacing = spacing, TimeLabelFormat = format, YAxisTicks = 20 }));
        }

        /// <summary>
        /// Runs <paramref name="test"/> with London as the local time zone, or skips it on Windows unless the machine is already on London time.
        /// </summary>
        private static void InLondonTimeZone(Action test)
        {
            if (OperatingSystem.IsWindows())
            {
                // Windows does not honor the process TZ override used by Unix.
                if (!TimeZoneInfo.Local.HasSameRules(TimeZoneInfo.FindSystemTimeZoneById("Europe/London")))
                {
                    Assert.Ignore("This test requires London local time on Windows.");
                }

                test();
                return;
            }

            var original = Environment.GetEnvironmentVariable("TZ");
            try
            {
                Environment.SetEnvironmentVariable("TZ", "Europe/London");
                TimeZoneInfo.ClearCachedData();
                test();
            }
            finally
            {
                Environment.SetEnvironmentVariable("TZ", original);
                TimeZoneInfo.ClearCachedData();
            }
        }

        [Test]
        public void TimeSeriesChartBasicExample()
        {
            SetupBBoxInterop();

            var time = new DateTime(2000, 1, 1);

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, [
                    new ()
                    {
                        Name = "Series 1",
                        Data = new[] {-1, 0, 1, 2}.Select(x => new TimeValue<double>(time.AddHours(x), 1000)).ToList(),
                        Visible = true,
                    }
                ])
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions() { TimeLabelSpacing = TimeSpan.FromHours(1), YAxisTicks = 20 }));

            // check the line path
            comp.Markup.Should().ContainEquivalentOf("<path class=\"mud-chart-serie mud-chart-line\" blazor:onclick=\"1\" fill=\"none\" stroke=\"#2979FF\" stroke-opacity=\"1\" stroke-width=\"3\" d=\"M 38 320 L 248.6667 320 L 459.3333 320 L 670 320\"></path>");

            // check the axis
            comp.Markup.Should().ContainEquivalentOf("<g class=\"mud-charts-gridlines-yaxis\"><path d=\"M 38 320 L 670 320\"></path></g></g>");
            comp.Markup.Should().ContainEquivalentOf("<text x='28' y='325' font-size='12px' text-anchor='end' dominant-baseline='auto'>1000</text></g>");
            comp.Markup.Should().ContainEquivalentOf("<text x='38' y='342.5' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 38 342.5)'>23:00</text><text x='248.6667' y='342.5' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 248.6667 342.5)'>00:00</text><text x='459.3333' y='342.5' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 459.3333 342.5)'>01:00</text><text x='670' y='342.5' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 670 342.5)'>02:00</text></g>");
        }

        [Test]
        public void TimeSeriesChartRendersWithIntData()
        {
            SetupBBoxInterop();

            var time = new DateTime(2000, 1, 1);

            var comp = Context.Render<MudChart<int>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, [
                    new ()
                    {
                        Name = "Series 1",
                        Data = new[] {-1, 0, 1, 2}.Select(x => new TimeValue<int>(time.AddHours(x), 1000)).ToList(),
                        Visible = true,
                    }
                ])
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions() { TimeLabelSpacing = TimeSpan.FromHours(1), YAxisTicks = 20 }));

            // check the line path
            comp.Markup.Should().ContainEquivalentOf("<path class=\"mud-chart-serie mud-chart-line\" blazor:onclick=\"1\" fill=\"none\" stroke=\"#2979FF\" stroke-opacity=\"1\" stroke-width=\"3\" d=\"M 38 320 L 248.6667 320 L 459.3333 320 L 670 320\"></path>");

            // check the axis
            comp.Markup.Should().ContainEquivalentOf("<g class=\"mud-charts-gridlines-yaxis\"><path d=\"M 38 320 L 670 320\"></path></g></g>");
            comp.Markup.Should().ContainEquivalentOf("<text x='28' y='325' font-size='12px' text-anchor='end' dominant-baseline='auto'>1000</text></g>");
            comp.Markup.Should().ContainEquivalentOf("<text x='38' y='342.5' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 38 342.5)'>23:00</text><text x='248.6667' y='342.5' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 248.6667 342.5)'>00:00</text><text x='459.3333' y='342.5' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 459.3333 342.5)'>01:00</text><text x='670' y='342.5' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 670 342.5)'>02:00</text></g>");
        }

        [Test]
        public void TimeSeriesChartMatchBounds()
        {
            SetupBBoxInterop();

            var time = new DateTime(2000, 1, 1);

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, [
                    new ()
                    {
                        Name = "Series 1",
                        Data = new[] {-1, 0, 1, 2}.Select(x => new TimeValue<double>(time.AddHours(x), 1000)).ToList(),
                        Visible = true,
                    }
                ])
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions() { TimeLabelSpacing = TimeSpan.FromHours(1), LineDisplayType = LineDisplayType.Line })
                .Add(p => p.Width, "1000px")
                .Add(p => p.Height, "400px")
                .Add(p => p.MatchBoundsToSize, true));

            // check the size/bounds
            comp.Markup.Should().ContainEquivalentOf("<svg class=\"mud-chart-line mud-ltr\" width=\"100%\" height=\"400px\" viewBox=\"0 0 1000 400\"");
        }

        [Test]
        public void TimeSeriesChartTimeLabelSpacingRounding()
        {
            var time = new DateTime(2000, 1, 1);

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, [
                    new ()
                    {
                        Name = "Series 1",
                        Data = new[] {-1, 0, 1, 2}.Select(x => new TimeValue < double >(time.AddHours(x).AddMinutes(10), 1000)).ToList(),
                        Visible = true,
                    }
                ])
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions()
                {
                    TimeLabelSpacing = TimeSpan.FromHours(1),
                    LineDisplayType = LineDisplayType.Line,
                    TimeLabelSpacingRounding = true,
                    YAxisTicks = 20
                }));

            // check the axis
            comp.Markup.Should().ContainEquivalentOf("<text x='20' y='325' font-size='12px' text-anchor='end' dominant-baseline='auto'>1000</text>");
            comp.Markup.Should().ContainEquivalentOf("<text x='207.7778' y='340' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 207.7778 340)'>00:00</text><text x='421.1111' y='340' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 421.1111 340)'>01:00</text><text x='634.4444' y='340' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 634.4444 340)'>02:00</text>");
        }

        [Test]
        public void TimeSeriesChartTimeLabelSpacingRoundingPadSeries()
        {
            var time = new DateTime(2000, 1, 1);

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, [
                    new ()
                    {
                        Name = "Series 1",
                        Data = new[] {-1, 0, 1, 2}.Select(x => new TimeValue<double>(time.AddHours(x).AddMinutes(10), 1000)).ToList(),
                        Visible = true,
                    }
                ])
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions()
                {
                    TimeLabelSpacingRoundingPadSeries = true,
                    TimeLabelSpacing = TimeSpan.FromHours(1),
                    LineDisplayType = LineDisplayType.Line,
                    TimeLabelSpacingRounding = true,
                    YAxisTicks = 20
                }));

            // check the axis
            comp.Markup.Should().ContainEquivalentOf("<text x='20' y='325' font-size='12px' text-anchor='end' dominant-baseline='auto'>1000</text>");
            comp.Markup.Should().ContainEquivalentOf("<text x='30' y='340' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 30 340)'>23:00</text><text x='190' y='340' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 190 340)'>00:00</text><text x='350' y='340' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 350 340)'>01:00</text><text x='510' y='340' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 510 340)'>02:00</text><text x='670' y='340' font-size='12px' text-anchor='middle' dominant-baseline='middle' transform='rotate(0 670 340)'>03:00</text>");

            // check the line path
            comp.Markup.Should().ContainEquivalentOf("d=\"M 30 320 L 670 320\"");
        }

        [Test]
        public void TimeSeriesChartEmptyData()
        {
            var comp = Context.Render<TimeSeries<double>>();
            comp.Markup.Should().Contain("mud-chart-line mud-ltr");
        }

        [Test]
        public void TimeSeriesChartLabelFormats()
        {
            var time = new DateTime(2000, 1, 1);
            var format = "dd/MM HH:mm";

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, new() {
                    new ChartSeries<double>()
                    {
                        Name = "Series 1",
                        Data = new[] {-1, 0, 1, 2}.Select(x => new TimeValue<double>(time.AddDays(x), 1000)).ToList(),
                        Visible = true,
                    }
                })
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions()
                {
                    TimeLabelSpacing = TimeSpan.FromDays(1),
                    LineDisplayType = LineDisplayType.Line,
                    TimeLabelFormat = format
                }));

            for (var i = -1; i < 2; i++)
            {
                var expectedTimeString = time.AddDays(i).ToString(format);
                comp.Markup.Should().Contain(expectedTimeString);
            }
        }

        [Test]
        public async Task TimeSeriesChart_AsOverlay_NestedInLineChart_BecomesOverlayAndRenders()
        {
            SetupBBoxInterop();
            var time = new DateTime(2000, 1, 1);

            var hostSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Host", Data = new double[] { 100, 200, 300, 250 }, Visible = true }
            };
            var overlaySeries = BuildSeries(time, value: 500);

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, hostSeries)
                .Add(p => p.ChartOptions, new ChartOptions())
                .AddChildContent<TimeSeries<double>>(cp => cp
                    .Add(l => l.ChartSeries, overlaySeries)
                    .Add(l => l.ChartOptions, new TimeSeriesChartOptions { TimeLabelSpacing = TimeSpan.FromHours(1) })));

            // The nested TimeSeries registers itself as an overlay child of the Line host.
            var overlay = comp.FindComponents<TimeSeries<double>>()
                .Select(c => c.Instance)
                .First(i => i.IsOverlayChart);

            overlay.IsOverlayChart.Should().BeTrue();

            // Re-rendering the host re-runs RebuildChart, which now propagates SharedData to the
            // overlay and renders its line alongside the host line.
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, hostSeries)
                .Add(p => p.ChartOptions, new ChartOptions())
                .AddChildContent<TimeSeries<double>>(cp => cp
                    .Add(l => l.ChartSeries, overlaySeries)
                    .Add(l => l.ChartOptions, new TimeSeriesChartOptions { TimeLabelSpacing = TimeSpan.FromHours(1) })));

            overlay.SharedData.Should().NotBeNull();
            comp.FindAll("path.mud-chart-line").Count.Should().BeGreaterThan(1);
        }

        [Test]
        public void TimeSeriesChart_AreaDisplayType_RequiresZeroPoint_RendersAreaPath()
        {
            SetupBBoxInterop();
            var time = new DateTime(2000, 1, 1);

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, BuildSeries(time, value: 1000))
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions
                {
                    TimeLabelSpacing = TimeSpan.FromHours(1),
                    LineDisplayType = LineDisplayType.Area,
                }));

            // Area display closes the path back to the zero baseline (" Z") and adds a second
            // mud-chart-line path (the fill) on top of the stroke path.
            comp.Markup.Should().Contain(" Z");
            comp.FindAll("path.mud-chart-line").Count.Should().BeGreaterThanOrEqualTo(2);
        }

        /// <summary>
        /// The area of a series with negative values is filled up to the 0 grid line.
        /// </summary>
        [Test]
        public void TimeSeriesChart_AreaWithNegativeValues_EndsAtZeroGridLine()
        {
            SetupBBoxInterop();

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, BuildSeries(new DateTime(2000, 1, 1), value: -1000))
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions
                {
                    TimeLabelSpacing = TimeSpan.FromHours(1),
                    LineDisplayType = LineDisplayType.Area,
                }));

            // Every value is negative, so 0 is the top grid line.
            var zeroGridLine = comp.FindAll("g.mud-charts-gridlines-yaxis path")[^1].GetAttribute("d")!.Split(' ')[2];
            var area = comp.FindAll("path.mud-chart-line").Select(x => x.GetAttribute("d")!).Single(d => d.EndsWith(" Z"));
            area.Split(' ')[^5].Should().Be(zeroGridLine);
        }

        [Test]
        public async Task TimeSeriesChart_HoverDataPoint_ShowsTooltip()
        {
            SetupBBoxInterop();
            var time = new DateTime(2000, 1, 1);

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, BuildSeries(time, count: 4))
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions
                {
                    TimeLabelSpacing = TimeSpan.FromHours(1),
                    ShowToolTips = true,
                }));

            comp.FindComponents<ChartTooltip>().Count.Should().Be(0);

            var point = comp.FindAll("circle.mud-chart-point").First();
            await point.MouseOverAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

            comp.FindComponents<ChartTooltip>().Count.Should().BeGreaterThan(0);

            await point.MouseOutAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
            comp.FindComponents<ChartTooltip>().Count.Should().Be(0);
        }

        /// <summary>
        /// Verifies that the tooltip of a hovered data point is only shown once its text has been measured, on every hover (#13422).
        /// </summary>
        [Test]
        public async Task TimeSeriesChart_HoverDataPoint_ShowsTooltipOnceMeasured()
        {
            SetupBBoxInterop();
            var tooltipMeasurement = Context.JSInterop.Setup<ChartTooltip.BBox>("mudGetSvgBBox", _ => true);
            var time = new DateTime(2000, 1, 1);

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, BuildSeries(time, count: 4))
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions
                {
                    TimeLabelSpacing = TimeSpan.FromHours(1),
                    ShowToolTips = true,
                }));

            var point = comp.FindAll("circle.mud-chart-point").First();
            await point.MouseOverAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

            // until the text is measured the tooltip has no background and would sit at the origin
            comp.Find("g.svg-tooltip").GetAttribute("visibility").Should().Be("hidden");

            tooltipMeasurement.SetResult(new ChartTooltip.BBox(Width: 120, Height: 28));

            comp.WaitForAssertion(() => comp.Find("g.svg-tooltip").HasAttribute("visibility").Should().BeFalse());
            comp.Find("g.svg-tooltip rect").GetAttribute("width").Should().Be("130");

            // leaving the point removes the tooltip, so hovering the next one renders a new tooltip that has to be measured again
            await comp.FindAll("circle.mud-chart-point").First().MouseOutAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
            comp.FindComponents<ChartTooltip>().Should().BeEmpty();

            var nextTooltipMeasurement = Context.JSInterop.Setup<ChartTooltip.BBox>("mudGetSvgBBox", _ => true);
            await comp.FindAll("circle.mud-chart-point")[1].MouseOverAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

            comp.Find("g.svg-tooltip").GetAttribute("visibility").Should().Be("hidden");

            nextTooltipMeasurement.SetResult(new ChartTooltip.BBox(Width: 80, Height: 28));

            comp.WaitForAssertion(() => comp.Find("g.svg-tooltip").HasAttribute("visibility").Should().BeFalse());
            comp.Find("g.svg-tooltip rect").GetAttribute("width").Should().Be("90");
        }

        [Test]
        public async Task TimeSeriesChart_CanHideSeries()
        {
            var mockYAxisLabelSize = new ElementSize { Width = 27.5, Height = 14.8 };
            var mockXAxisLabelSize = new ElementSize { Width = 50.5, Height = 14.8 }; // Adjusted width slightly
            var jsInteropCounter = 1; // Use a different name to avoid conflict if other tests run in parallel context

            Context.JSInterop.Setup<ElementSize>("mudGetSvgBBox", args =>
            {
                // This logic attempts to mimic distinct calls for X and Y, though it's a simplification.
                // The core idea is to provide *some* valid ElementSize for the chart to proceed.
                if (jsInteropCounter % 2 == 0)
                {
                    jsInteropCounter++;
                    return true; // Should match the specific call if the args were inspected
                }
                return false;
            }).SetResult(mockXAxisLabelSize);

            Context.JSInterop.Setup<ElementSize>("mudGetSvgBBox", args =>
            {
                if (jsInteropCounter % 2 == 1)
                {
                    jsInteropCounter++;
                    return true;
                }
                return false;
            }).SetResult(mockYAxisLabelSize);

            var time = new DateTime(2023, 1, 1);
            var chartSeries = new List<ChartSeries<double>>()
            {
                new () {
                    Name = "Temperature",
                    Data = new List<TimeValue<double>>() {
                        new(time, 20), new(time.AddHours(1), 22), new(time.AddHours(2), 21)
                    }
                },
                new () {
                    Name = "Humidity",
                    Data = new List<TimeValue<double>>() {
                        new(time, 60), new(time.AddHours(1), 65), new(time.AddHours(2), 62)
                    }
                },
                new () {
                    Name = "Pressure",
                    Data = new List<TimeValue<double>>() {
                        new(time, 1012), new(time.AddHours(1), 1010), new(time.AddHours(2), 1011)
                    },
                    Visible = false // Initially hidden
                }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.Height, "350px")
                .Add(p => p.Width, "100%")
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.CanHideSeries, true)
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions { TimeLabelSpacing = TimeSpan.FromHours(1), ChartPalette = ["#2979FF", "#1DE9B6", "#FFC400"] })
            );

            // Initial state assertions
            var seriesCheckboxes = comp.FindAll(".mud-checkbox-input");
            seriesCheckboxes.Count.Should().Be(chartSeries.Count, "Number of checkboxes should match number of series");

            seriesCheckboxes[0].IsChecked().Should().BeTrue("Temperature checkbox should be initially checked");
            seriesCheckboxes[1].IsChecked().Should().BeTrue("Humidity checkbox should be initially checked");
            seriesCheckboxes[2].IsChecked().Should().BeFalse("Pressure checkbox should be initially unchecked");

            var series1 = "[stroke='#2979FF']";
            var series2 = "[stroke='#1DE9B6']";
            var series3 = "[stroke='#FFC400']";

            comp.FindAll($"path.mud-chart-line{series1}").Count.Should().Be(1, "Temperature series path should initially be visible");
            comp.FindAll($"path.mud-chart-line{series2}").Count.Should().Be(1, "Humidity series path should initially be visible");
            comp.FindAll($"path.mud-chart-line{series3}").Count.Should().Be(0, "Pressure series path should initially be hidden");

            // Hide Temperature series
            await seriesCheckboxes[0].ChangeAsync(false);
            seriesCheckboxes = comp.FindAll(".mud-checkbox-input"); // Re-find
            seriesCheckboxes[0].IsChecked().Should().BeFalse("Temperature checkbox should be unchecked after hiding");
            chartSeries[0].Visible.Should().BeFalse("Temperature Visible property should be false after hiding");
            comp.FindAll($"path.mud-chart-line{series1}").Count.Should().Be(0, "Temperature series path should be hidden");

            // Show Temperature series again
            await seriesCheckboxes[0].ChangeAsync(true);
            seriesCheckboxes = comp.FindAll(".mud-checkbox-input"); // Re-find
            seriesCheckboxes[0].IsChecked().Should().BeTrue("Temperature checkbox should be checked after re-showing");
            chartSeries[0].Visible.Should().BeTrue("Temperature Visible property should be true after re-showing");
            comp.FindAll($"path.mud-chart-line{series1}").Count.Should().Be(1, "Temperature series path should be visible again");

            // Hide Humidity series
            await seriesCheckboxes[1].ChangeAsync(false);
            seriesCheckboxes = comp.FindAll(".mud-checkbox-input"); // Re-find
            seriesCheckboxes[1].IsChecked().Should().BeFalse("Humidity checkbox should be unchecked after hiding");
            chartSeries[1].Visible.Should().BeFalse("Humidity Visible property should be false after hiding");
            comp.FindAll($"path.mud-chart-line{series2}").Count.Should().Be(0, "Humidity series path should be hidden");
            comp.FindAll($"path.mud-chart-line{series1}").Count.Should().Be(1, "Temperature series path should remain visible");

            // Show Pressure series
            await seriesCheckboxes[2].ChangeAsync(true);
            seriesCheckboxes = comp.FindAll(".mud-checkbox-input"); // Re-find
            seriesCheckboxes[2].IsChecked().Should().BeTrue("Pressure checkbox should be checked after showing");
            chartSeries[2].Visible.Should().BeTrue("Pressure Visible property should be true after showing");
            comp.FindAll($"path.mud-chart-line{series3}").Count.Should().Be(1, "Pressure series path should be visible");
        }

        /// <summary>
        /// A time series holding a single reading draws that reading as a dot.
        /// </summary>
        [Test]
        public void TimeSeriesChartLonePointRendersAsDot()
        {
            SetupBBoxInterop();

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, BuildSeries(new DateTime(2000, 1, 1), count: 1))
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions { TimeLabelSpacing = TimeSpan.FromHours(1) }));

            // One reading leaves the series line as a bare move, which paints nothing.
            comp.Find("path.mud-chart-line:not(.mud-chart-dots)").GetAttribute("d").Should().NotContain("L");

            var dots = comp.Find("path.mud-chart-dots");
            (dots.GetAttribute("d")!.Split('L').Length - 1).Should().Be(1, because: "the lone reading gets drawn");
            dots.GetAttribute("stroke-linecap").Should().Be("round", because: "a zero-length segment only paints under a round cap");
        }

        /// <summary>
        /// Data markers are drawn as rings, and when tooltips are turned off.
        /// </summary>
        [Test]
        public void TimeSeriesChartDataMarkersAreRingsAndRenderWithoutTooltips()
        {
            SetupBBoxInterop();

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, BuildSeries(new DateTime(2000, 1, 1)))
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions
                {
                    TimeLabelSpacing = TimeSpan.FromHours(1),
                    ShowDataMarkers = true,
                    ShowToolTips = false
                }));

            // With tooltips off the hover targets are left out, so each point is drawn exactly once.
            var markers = comp.FindAll("circle.mud-chart-point");

            markers.Should().HaveCount(4);
            markers.Should().OnlyContain(x => x.GetAttribute("fill") == "none");
        }

        /// <summary>
        /// Hovering a point keeps its marker under the hover circle instead of taking it out of the chart.
        /// </summary>
        [Test]
        public async Task TimeSeriesChartHoverKeepsEveryMarker()
        {
            SetupBBoxInterop();
            var time = new DateTime(2000, 1, 1);

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, BuildSeries(time, count: 4))
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions
                {
                    TimeLabelSpacing = TimeSpan.FromHours(1),
                    ShowDataMarkers = true,
                    ShowToolTips = true,
                }));

            int MarkerCount() => comp.FindAll("circle.mud-chart-point").Count(x => !x.HasAttribute("opacity"));
            MarkerCount().Should().Be(4);

            await comp.FindAll("circle.mud-chart-point[opacity]")[1].MouseOverAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

            // Leaving the hovered marker out shifted the sequence numbers of every point drawn after it, so each hover rebuilt all of them.
            MarkerCount().Should().Be(4);
        }

        /// <summary>
        /// A hover point has a fill only while it is hovered, set to its series color.
        /// </summary>
        [Test]
        public async Task TimeSeriesChartHoverFillsOnlyTheHoveredPoint()
        {
            SetupBBoxInterop();
            var time = new DateTime(2000, 1, 1);
            var palette = new[] { "#2979FF" };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, BuildSeries(time, count: 4))
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions
                {
                    TimeLabelSpacing = TimeSpan.FromHours(1),
                    ChartPalette = palette,
                    ShowToolTips = true,
                }));

            // Browsers parse SVG presentation attributes as CSS, and Firefox logs every empty fill as a parse error in the console.
            // Leaving the attribute out keeps the same default fill, which "none" would not: the circle's inside would stop catching the mouse.
            comp.FindAll("circle.mud-chart-hover-point").Should().HaveCount(4)
                .And.OnlyContain(x => !x.HasAttribute("fill"), "no point is hovered yet");

            await comp.FindAll("circle.mud-chart-hover-point")[1].MouseOverAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

            var points = comp.FindAll("circle.mud-chart-hover-point");
            points[1].GetAttribute("fill").Should().Be(palette[0], "the hovered point is filled with its series color");
            points.Where((_, i) => i != 1).Should().OnlyContain(x => !x.HasAttribute("fill"), "only the hovered point gets a fill");

            await points[1].MouseOutAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

            comp.FindAll("circle.mud-chart-hover-point").Should()
                .OnlyContain(x => !x.HasAttribute("fill"), "mousing out takes the fill off again rather than leaving it empty");
        }

        /// <summary>
        /// YAxisTicks = 0 picks a round step that fits the values.
        /// </summary>
        [Test]
        public void TimeSeriesChartAutomaticYAxisStepIsRound()
        {
            SetupBBoxInterop();

            var time = new DateTime(2000, 1, 1);

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, [
                    new()
                    {
                        Name = "Series 1",
                        Data = new double[] { 3, 7, 5, 2, 6 }.Select((y, i) => new TimeValue<double>(time.AddHours(i), y)).ToList(),
                    }
                ])
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions { TimeLabelSpacing = TimeSpan.FromHours(1), YAxisTicks = 0 }));

            comp.FindAll("g.mud-charts-yaxis text").Select(x => x.TextContent).Should().Equal("2", "3", "4", "5", "6", "7");
        }

        /// <summary>
        /// {{Y_AXIS_VALUE}} writes the hovered value with YAxisToStringFunc, while {{Y_VALUE}} stays as it was.
        /// </summary>
        [Test]
        public async Task TimeSeriesChartTooltipYAxisValueUsesTheAxisFormatter()
        {
            SetupBBoxInterop();
            var time = new DateTime(2000, 1, 1);

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Timeseries)
                .Add(p => p.ChartSeries, BuildSeries(time, count: 4))
                .Add(p => p.ChartOptions, new TimeSeriesChartOptions
                {
                    TimeLabelSpacing = TimeSpan.FromHours(1),
                    ShowToolTips = true,
                    YAxisToStringFunc = value => $"{value / 1000}k",
                    TooltipTitleFormat = "{{Y_AXIS_VALUE}} ({{Y_VALUE}})",
                }));

            await comp.FindAll("circle.mud-chart-point[opacity]")[1].MouseOverAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

            comp.Find("g.svg-tooltip").TextContent.Should().Contain("1k (1000)");
        }
    }
}
