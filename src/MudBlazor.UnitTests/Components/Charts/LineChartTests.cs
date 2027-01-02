// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.
using System.Globalization;
using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using MudBlazor.Charts;
using MudBlazor.Interop;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Charts
{
    public class LineChartTests : BunitTest
    {
        /// <summary>
        /// Clamping prevents a spline between nonnegative samples from crossing the zero baseline.
        /// </summary>
        [Test]
        public void Spline_ClampsOvershootBetweenZeroSamples()
        {
            double BelowZero(bool clamp)
            {
                var chart = Context.Render<MudChart<double>>(p => p
                    .Add(x => x.ChartType, ChartType.Line)
                    .Add(x => x.ChartSeries, [new() { Name = "Sales", Data = new double[] { 10, 0, 0, 10 } }])
                    .Add(x => x.ChartOptions, new LineChartOptions
                    {
                        ClampToZero = clamp,
                        InterpolationOption = InterpolationOption.NaturalSpline
                    }));
                var zero = double.Parse(GetZeroGridLineY(chart), CultureInfo.InvariantCulture);
                var path = chart.Find("path.mud-chart-line").GetAttribute("d")!;
                var coordinates = path.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                return coordinates.Chunk(3).Max(point => double.Parse(point[2], CultureInfo.InvariantCulture)) - zero;
            }

            BelowZero(false).Should().BePositive();
            BelowZero(true).Should().BeApproximately(0, 0.001);
        }

        /// <summary>
        /// Limiting tick count still displays both ends of a range that crosses zero.
        /// </summary>
        [Test]
        public void LineChart_TickLimitKeepsBothExtremes()
        {
            var chart = Context.Render<MudChart<double>>(p => p
                .Add(x => x.ChartType, ChartType.Line)
                .Add(x => x.ChartSeries, [new() { Name = "Temperature", Data = new([-8, 8]) }])
                .Add(x => x.ChartOptions, new LineChartOptions { YAxisTicks = 1, MaxNumYAxisTicks = 5 }));

            chart.FindAll("g.mud-charts-yaxis text").Select(t => double.Parse(t.TextContent, CultureInfo.CurrentCulture))
                .Should().Equal(-8, -4, 0, 4, 8);
        }

        private readonly string[] _baseChartPalette =
        {
            "#2979FF", "#1DE9B6", "#FFC400", "#FF9100", "#651FFF", "#00E676", "#00B0FF", "#26A69A", "#FFCA28",
            "#FFA726", "#EF5350", "#EF5350", "#7E57C2", "#66BB6A", "#29B6F6", "#FFA000", "#F57C00", "#D32F2F",
            "#512DA8", "#616161"
        };

        private readonly string[] _modifiedPalette =
        {
            "#264653", "#2a9d8f", "#e9c46a", "#f4a261", "#e76f51"
        };

        private readonly string[] _customPalette =
        {
            "#015482", "#CC1512", "#FFE135", "#087830", "#D70040", "#B20931", "#202E54", "#F535AA", "#017B92",
            "#FA4224", "#062A78", "#56B4BE", "#207000", "#FF43A4", "#FB8989", "#5E9B8A", "#FFB7CE", "#C02B18",
            "#01153E", "#2EE8BB", "#EBDDE2"
        };

        private static Array GetInterpolationOptions()
        {
            return Enum.GetValues(typeof(InterpolationOption));
        }

        [SetUp]
        public void Init()
        {

        }

        [Test]
        public void LineChartEmptyData()
        {
            var comp = Context.Render<Bar<double>>();
            comp.Markup.Should().Contain("mud-chart");
        }

        [Theory]
        [TestCaseSource("GetInterpolationOptions")]
        public async Task LineChartExampleData(InterpolationOption opt)
        {
            var chartSeries = new List<ChartSeries<double>>()
            {
                new ChartSeries<double>() { Name = "Series 1", Data = new double[] { 90, 79, -72, 69, 62, 62, -55, 65, 70 } },
                new ChartSeries<double>() { Name = "Series 2", Data = new double[] { 10, 41, 35, 51, 49, 62, -69, 91, -148 } },
                new ChartSeries<double>() { Name = "Series 3", Data = new double[] { 10, 41, 35, 51, 49, 62, -69, 91, -148 }, Visible = false }
            };
            string[] xAxisLabels = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep" };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.Height, "350px")
                .Add(p => p.Width, "100%")
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, xAxisLabels)
                .Add(p => p.ChartOptions, new LineChartOptions { ChartPalette = _baseChartPalette, InterpolationOption = opt, YAxisTicks = 20 }));

            comp.Instance.ChartSeries.Should().NotBeEmpty();

            comp.Markup.Should().Contain("class=\"mud-charts-xaxis\"");
            comp.Markup.Should().Contain("class=\"mud-charts-yaxis\"");
            comp.Markup.Should().Contain("mud-chart-legend-item");

            if (chartSeries.Count <= 3)
            {
                comp.Markup.Should().
                    Contain("Series 1").And.Contain("Series 2");
            }

            if (chartSeries.FirstOrDefault(x => x.Name == "Series 1") is not null)
            {
                var path = comp.Find("path.mud-chart-line");
                var d = path.GetAttribute("d");

                switch (opt)
                {
                    case InterpolationOption.NaturalSpline:
                        d.Should().Contain("M 30 36.3462 L 38 30.6726 L 46 25.4186 L 54 21.0035 L 62 17.8469 L 70 16.3683 L 78 16.9872 L 86 20.123 L 94 26.1952 L 102 35.6233 L 110 48.8269 L 118 65.9648 L 126 86.1532 L 134 108.2477 L 142 131.104 L 150 153.5777 L 158 174.5244 L 166 192.7998 L 174 207.2594 L 182 216.7589 L 190 220.1538 L 198 216.6935 L 206 207.2014 L 214 192.8946 L 222 174.9902 L 230 154.7054 L 238 133.2572 L 246 111.8628 L 254 91.7392 L 262 74.1036 L 270 60.1731 L 278 50.8404 L 286 45.7013 L 294 44.027 L 302 45.0889 L 310 48.1584 L 318 52.5067 L 326 57.4052 L 334 62.1253 L 342 65.9382 L 350 68.1154 L 358 68.1566 L 366 66.4757 L 374 63.7151 L 382 60.5171 L 390 57.524 L 398 55.3783 L 406 54.7222 L 414 56.1981 L 422 60.4484 L 430 68.1154 L 438 79.5683 L 446 94.0837 L 454 110.6649 L 462 128.3155 L 470 146.0388 L 478 162.8382 L 486 177.7171 L 494 189.679 L 502 197.7273 L 510 200.8654 L 518 198.4184 L 526 190.9987 L 534 179.5404 L 542 164.9775 L 550 148.244 L 558 130.2741 L 566 112.0019 L 574 94.3613 L 582 78.2865 L 590 64.7115 L 598 54.3576 L 606 47.0941 L 614 42.5778 L 622 40.4653 L 630 40.4131 L 638 42.0778 L 646 45.1161 L 654 49.1846 L 662 53.9398 L 670 59.0385");
                        break;
                    case InterpolationOption.Straight:
                        d.Should().Contain("M 30 36.3462 L 110 48.8269 L 190 220.1538 L 270 60.1731 L 350 68.1154 L 430 68.1154 L 510 200.8654 L 590 64.7115 L 670 59.0385");
                        break;
                    case InterpolationOption.EndSlope:
                        d.Should().Contain("M 30 36.3462 L 38 35.4633 L 46 33.2625 L 54 30.4156 L 62 27.5944 L 70 25.4707 L 78 24.7163 L 86 26.0029 L 94 30.0023 L 102 37.3864 L 110 48.8269 L 118 64.6817 L 126 84.0526 L 134 105.7275 L 142 128.4946 L 150 151.1415 L 158 172.4564 L 166 191.2272 L 174 206.2417 L 182 216.2879 L 190 220.1538 L 198 217.0353 L 206 207.7599 L 214 193.5631 L 222 175.6805 L 230 155.3477 L 238 133.8001 L 246 112.2733 L 254 92.0029 L 262 74.2243 L 270 60.1731 L 278 50.7564 L 286 45.568 L 294 43.8732 L 302 44.9372 L 310 48.0254 L 318 52.4031 L 326 57.3356 L 334 62.0883 L 342 65.9265 L 350 68.1154 L 358 68.1508 L 366 66.4504 L 374 63.6621 L 382 60.4338 L 390 57.4137 L 398 55.2498 L 406 54.59 L 414 56.0823 L 422 60.3747 L 430 68.1154 L 438 79.6753 L 446 94.3182 L 454 111.0309 L 462 128.8002 L 470 146.6129 L 478 163.4558 L 486 178.3157 L 494 190.1794 L 502 198.0337 L 510 200.8654 L 518 197.996 L 526 190.0857 L 534 178.1293 L 542 163.1217 L 550 146.0577 L 558 127.9322 L 566 109.7399 L 574 92.4759 L 582 77.1348 L 590 64.7115 L 598 55.9402 L 606 50.5117 L 614 47.8561 L 622 47.4035 L 630 48.5841 L 638 50.828 L 646 53.5652 L 654 56.226 L 662 58.2404 L 670 59.0385");
                        break;
                    case InterpolationOption.Periodic:
                        d.Should().Contain("M 30 36.3462 L 38 36.1646 L 46 34.4108 L 54 31.7935 L 62 29.0214 L 70 26.8032 L 78 25.8477 L 86 26.8636 L 94 30.5596 L 102 37.6445 L 110 48.8269 L 118 64.4939 L 126 83.7452 L 134 105.3589 L 142 128.1129 L 150 150.7853 L 158 172.1541 L 166 190.9974 L 174 206.093 L 182 216.2192 L 190 220.1538 L 198 217.085 L 206 207.841 L 214 193.66 L 222 175.7803 L 230 155.4402 L 238 133.878 L 246 112.3319 L 254 92.0402 L 262 74.2412 L 270 60.1731 L 278 50.7452 L 286 45.5508 L 294 43.8542 L 302 44.9196 L 310 48.0114 L 318 52.3938 L 326 57.3311 L 334 62.0877 L 342 65.9276 L 350 68.1154 L 358 68.146 L 366 66.4381 L 374 63.641 L 382 60.4042 L 390 57.3771 L 398 55.209 L 406 54.5494 L 414 56.0476 L 422 60.3532 L 430 68.1154 L 438 79.7058 L 446 94.3846 L 454 111.134 L 462 128.9363 L 470 146.7736 L 478 163.6283 L 486 178.4825 L 494 190.3186 L 502 198.1188 L 510 200.8654 L 518 197.8788 L 526 189.8324 L 534 177.738 L 542 162.6071 L 550 145.4516 L 558 127.283 L 566 109.113 L 574 91.9533 L 582 76.8156 L 590 64.7115 L 598 56.3787 L 606 51.4586 L 614 49.3185 L 622 49.3258 L 630 50.848 L 638 53.2522 L 646 55.9061 L 654 58.1768 L 662 59.4318 L 670 59.0385");
                        break;
                }
            }

            if (comp.Instance.ChartReference is Line<double> { ChartOptions.InterpolationOption: InterpolationOption.Straight } && chartSeries.FirstOrDefault(x => x.Name == "Series 2") is not null)
            {
                var path = comp.FindAll("path.mud-chart-line").Skip(1).First();
                var d = path.GetAttribute("d");

                d.Should().Contain("M 30 127.1154 L 110 91.9423 L 190 98.75 L 270 80.5962 L 350 82.8654 L 430 68.1154 L 510 216.75 L 590 35.2115 L 670 306.3846");
            }

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.ChartOptions, new ChartOptions() { ChartPalette = _modifiedPalette }));

            comp.Markup.Should().Contain(_modifiedPalette[0]);

            comp.Markup.Should().Contain("class=\"mud-charts-xaxis\"");
            comp.Markup.Should().Contain("class=\"mud-charts-yaxis\"");
            comp.Markup.Should().Contain("mud-chart-legend-item");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.CanHideSeries, true)
                .Add(p => p.ChartOptions, new LineChartOptions() { ChartPalette = _baseChartPalette, InterpolationOption = opt }));

            if (comp.Instance.CanHideSeries)
            {
                var seriesCheckboxes = comp.FindAll(".mud-checkbox-input");
                seriesCheckboxes[0].IsChecked().Should().BeTrue("Series 1 checkbox initially checked");
                seriesCheckboxes[1].IsChecked().Should().BeTrue("Series 2 checkbox initially checked");
                seriesCheckboxes[2].IsChecked().Should().BeFalse("Series 3 checkbox initially unchecked");

                var series1 = "[stroke='#2979FF']";
                var series2 = "[stroke='#1DE9B6']";
                var series3 = "[stroke='#FFC400']";

                comp.FindAll($"path.mud-chart-line{series1}").Count.Should().Be(1, "Series 1 path expected to be visible");
                comp.FindAll($"path.mud-chart-line{series2}").Count.Should().Be(1, "Series 2 path expected to be visible");
                comp.FindAll($"path.mud-chart-line{series3}").Count.Should().Be(0, "Series 3 path expected to be hidden");

                // Hide Series 1
                await seriesCheckboxes[0].ChangeAsync(false);

                seriesCheckboxes = comp.FindAll(".mud-checkbox-input");
                seriesCheckboxes[0].IsChecked().Should().BeFalse("Series 1 checkbox hidden");
                chartSeries[0].Visible.Should().BeFalse("Series 1 data Visible false");

                comp.FindAll($"path.mud-chart-line{series1}").Count.Should().Be(0, "Series 1 path hidden");
                comp.FindAll($"path.mud-chart-line{series2}").Count.Should().Be(1, "Series 2 path still visible");
                comp.FindAll($"path.mud-chart-line{series3}").Count.Should().Be(0, "Series 3 path still hidden");

                // Show Series 1 again
                await seriesCheckboxes[0].ChangeAsync(true);

                seriesCheckboxes = comp.FindAll(".mud-checkbox-input");
                seriesCheckboxes[0].IsChecked().Should().BeTrue("Series 1 checkbox visible again");
                chartSeries[0].Visible.Should().BeTrue("Series 1 data Visible true");
                comp.FindAll($"path.mud-chart-line{series1}").Count.Should().Be(1, "Series 1 path visible again");

                // Show Series 3 (was initially hidden)
                await seriesCheckboxes[2].ChangeAsync(true);

                seriesCheckboxes = comp.FindAll(".mud-checkbox-input");
                seriesCheckboxes[2].IsChecked().Should().BeTrue("Series 3 checkbox visible");
                chartSeries[2].Visible.Should().BeTrue("Series 3 data Visible true");

                comp.FindAll($"path.mud-chart-line{series3}").Count.Should().Be(1, "Series 3 path visible");
                comp.FindAll($"path.mud-chart-line{series1}").Count.Should().Be(1, "Series 1 path still visible (after Series 3 shown)");
                comp.FindAll($"path.mud-chart-line{series2}").Count.Should().Be(1, "Series 2 path still visible (after Series 3 shown)");

                // Hide Series 3 again
                await seriesCheckboxes[2].ChangeAsync(false);

                seriesCheckboxes = comp.FindAll(".mud-checkbox-input");
                seriesCheckboxes[2].IsChecked().Should().BeFalse("Series 3 checkbox hidden again");
                chartSeries[2].Visible.Should().BeFalse("Series 3 data Visible false again");
                comp.FindAll($"path.mud-chart-line{series3}").Count.Should().Be(0, "Series 3 path hidden again");

                // Final checkbox states
                seriesCheckboxes[0].IsChecked().Should().BeTrue(); // Series 1 is visible
                seriesCheckboxes[1].IsChecked().Should().BeTrue(); // Series 2 was untouched and visible
                seriesCheckboxes[2].IsChecked().Should().BeFalse(); // Series 3 is hidden
            }
        }

        [Theory]
        [TestCaseSource("GetInterpolationOptions")]
        public async Task LineChartExampleZeroValues(InterpolationOption opt)
        {
            var chartSeries = new List<ChartSeries<double>>()
            {
                new() { Name = "Series 1", Data = new double[] { 0, 0, 0, 0, 0, 0, 0, 0, 0 } }
            };
            string[] xAxisLabels = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep" };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.Height, "350px")
                .Add(p => p.Width, "100%")
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, xAxisLabels)
                .Add(p => p.ChartOptions, new LineChartOptions { ChartPalette = _baseChartPalette, InterpolationOption = opt }));

            comp.Instance.ChartSeries.Should().NotBeEmpty();

            comp.Markup.Should().Contain("class=\"mud-charts-xaxis\"");
            comp.Markup.Should().Contain("class=\"mud-charts-yaxis\"");
            comp.Markup.Should().Contain("mud-chart-legend-item");
            comp.Markup.Should().Contain("Series 1");

            var path = comp.Find("path.mud-chart-line");
            var d = path.GetAttribute("d");

            switch (opt)
            {
                case InterpolationOption.NaturalSpline:
                    d.Should().Contain("M 30 320 L 38 320 L 46 320 L 54 320 L 62 320 L 70 320 L 78 320 L 86 320 L 94 320 L 102 320 L 110 320 L 118 320 L 126 320 L 134 320 L 142 320 L 150 320 L 158 320 L 166 320 L 174 320 L 182 320 L 190 320 L 198 320 L 206 320 L 214 320 L 222 320 L 230 320 L 238 320 L 246 320 L 254 320 L 262 320 L 270 320 L 278 320 L 286 320 L 294 320 L 302 320 L 310 320 L 318 320 L 326 320 L 334 320 L 342 320 L 350 320 L 358 320 L 366 320 L 374 320 L 382 320 L 390 320 L 398 320 L 406 320 L 414 320 L 422 320 L 430 320 L 438 320 L 446 320 L 454 320 L 462 320 L 470 320 L 478 320 L 486 320 L 494 320 L 502 320 L 510 320 L 518 320 L 526 320 L 534 320 L 542 320 L 550 320 L 558 320 L 566 320 L 574 320 L 582 320 L 590 320 L 598 320 L 606 320 L 614 320 L 622 320 L 630 320 L 638 320 L 646 320 L 654 320 L 662 320 L 670 320");
                    break;
                case InterpolationOption.Straight:
                    d.Should().Contain("M 30 320 L 110 320 L 190 320 L 270 320 L 350 320 L 430 320 L 510 320 L 590 320 L 670 320");
                    break;
                case InterpolationOption.EndSlope:
                    d.Should().Contain("M 30 320 L 38 320 L 46 320 L 54 320 L 62 320 L 70 320 L 78 320 L 86 320 L 94 320 L 102 320 L 110 320 L 118 320 L 126 320 L 134 320 L 142 320 L 150 320 L 158 320 L 166 320 L 174 320 L 182 320 L 190 320 L 198 320 L 206 320 L 214 320 L 222 320 L 230 320 L 238 320 L 246 320 L 254 320 L 262 320 L 270 320 L 278 320 L 286 320 L 294 320 L 302 320 L 310 320 L 318 320 L 326 320 L 334 320 L 342 320 L 350 320 L 358 320 L 366 320 L 374 320 L 382 320 L 390 320 L 398 320 L 406 320 L 414 320 L 422 320 L 430 320 L 438 320 L 446 320 L 454 320 L 462 320 L 470 320 L 478 320 L 486 320 L 494 320 L 502 320 L 510 320 L 518 320 L 526 320 L 534 320 L 542 320 L 550 320 L 558 320 L 566 320 L 574 320 L 582 320 L 590 320 L 598 320 L 606 320 L 614 320 L 622 320 L 630 320 L 638 320 L 646 320 L 654 320 L 662 320 L 670 320");
                    break;
                case InterpolationOption.Periodic:
                    d.Should().Contain("M 30 320 L 38 320 L 46 320 L 54 320 L 62 320 L 70 320 L 78 320 L 86 320 L 94 320 L 102 320 L 110 320 L 118 320 L 126 320 L 134 320 L 142 320 L 150 320 L 158 320 L 166 320 L 174 320 L 182 320 L 190 320 L 198 320 L 206 320 L 214 320 L 222 320 L 230 320 L 238 320 L 246 320 L 254 320 L 262 320 L 270 320 L 278 320 L 286 320 L 294 320 L 302 320 L 310 320 L 318 320 L 326 320 L 334 320 L 342 320 L 350 320 L 358 320 L 366 320 L 374 320 L 382 320 L 390 320 L 398 320 L 406 320 L 414 320 L 422 320 L 430 320 L 438 320 L 446 320 L 454 320 L 462 320 L 470 320 L 478 320 L 486 320 L 494 320 L 502 320 L 510 320 L 518 320 L 526 320 L 534 320 L 542 320 L 550 320 L 558 320 L 566 320 L 574 320 L 582 320 L 590 320 L 598 320 L 606 320 L 614 320 L 622 320 L 630 320 L 638 320 L 646 320 L 654 320 L 662 320 L 670 320");
                    break;
            }

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ChartOptions, new ChartOptions() { ChartPalette = _modifiedPalette }));

            comp.Markup.Should().Contain(_modifiedPalette[0]);
            comp.Markup.Should().Contain("class=\"mud-charts-xaxis\"");
            comp.Markup.Should().Contain("class=\"mud-charts-yaxis\"");
            comp.Markup.Should().Contain("mud-chart-legend-item");
        }

        [Test]
        public async Task LineChartColoring()
        {
            var chartSeries = new List<ChartSeries<double>>()
            {
                new ChartSeries<double>() { Name = "Deep Sea Blue", Data = new double[] { 40, 20, 25, 27, 46 } },
                new ChartSeries<double>() { Name = "Venetian Red", Data = new double[] { 19, 24, 35, 13, 28 } },
                new ChartSeries<double>() { Name = "Banana Yellow", Data = new double[] { 8, 6, 11, 13, 4 } },
                new ChartSeries<double>() { Name = "La Salle Green", Data = new double[] { 18, 9, 7, 10, 7 } },
                new ChartSeries<double>() { Name = "Rich Carmine", Data = new double[] { 9, 14, 6, 15, 20 } },
                new ChartSeries<double>() { Name = "Shiraz", Data = new double[] { 9, 4, 11, 5, 19 } },
                new ChartSeries<double>() { Name = "Cloud Burst", Data = new double[] { 14, 9, 20, 16, 6 } },
                new ChartSeries<double>() { Name = "Neon Pink", Data = new double[] { 14, 8, 4, 14, 8 } },
                new ChartSeries<double>() { Name = "Ocean", Data = new double[] { 11, 20, 13, 5, 5 } },
                new ChartSeries<double>() { Name = "Orangey Red", Data = new double[] { 6, 6, 19, 20, 6 } },
                new ChartSeries<double>() { Name = "Catalina Blue", Data = new double[] { 3, 2, 20, 3, 10 } },
                new ChartSeries<double>() { Name = "Fountain Blue", Data = new double[] { 3, 18, 11, 12, 3 } },
                new ChartSeries<double>() { Name = "Irish Green", Data = new double[] { 20, 5, 15, 16, 13 } },
                new ChartSeries<double>() { Name = "Wild Strawberry", Data = new double[] { 15, 9, 12, 12, 1 } },
                new ChartSeries<double>() { Name = "Geraldine", Data = new double[] { 5, 13, 19, 15, 8 } },
                new ChartSeries<double>() { Name = "Grey Teal", Data = new double[] { 12, 16, 20, 16, 17 } },
                new ChartSeries<double>() { Name = "Baby Pink", Data = new double[] { 1, 18, 10, 19, 8 } },
                new ChartSeries<double>() { Name = "Thunderbird", Data = new double[] { 15, 16, 10, 8, 5 } },
                new ChartSeries<double>() { Name = "Navy", Data = new double[] { 16, 2, 3, 5, 5 } },
                new ChartSeries<double>() { Name = "Aqua Marina", Data = new double[] { 17, 6, 11, 19, 6 } },
                new ChartSeries<double>() { Name = "Lavender Pinocchio", Data = new double[] { 1, 11, 4, 18, 1 } },
                new ChartSeries<double>() { Name = "Deep Sea Blue", Data = new double[] { 1, 11, 4, 18, 1 } }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.Height, "350px")
                .Add(p => p.Width, "100%")
                .Add(p => p.ChartOptions, new ChartOptions { ChartPalette = new string[] { "#1E9AB0" } })
                .Add(p => p.ChartSeries, chartSeries));

            var paths1 = comp.FindAll("path");

            int count;
            count = paths1.Count(p => p.OuterHtml.Contains($"stroke=\"{"#1E9AB0"}\""));
            count.Should().Be(22);

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.ChartOptions, new ChartOptions() { ChartPalette = _customPalette }));

            var paths2 = comp.FindAll("path");

            foreach (var color in _customPalette)
            {
                count = paths2.Count(p => p.OuterHtml.Contains($"stroke=\"{color}\""));
                if (color == _customPalette[0])
                {
                    count.Should().Be(2, because: "the number of series defined exceeds the number of colors in the chart palette, thus, any new defined series takes the color from the chart palette in the same fashion as the previous series starting from the beginning");
                }
                else
                {
                    count.Should().Be(1);
                }
            }
        }

        private static List<ChartSeries<double>> PositiveSeries() => new()
        {
            new ChartSeries<double> { Name = "Series 1", Data = new double[] { 10, 40, 25, 60, 35, 80 } }
        };

        private static readonly string[] _sixLabels = { "A", "B", "C", "D", "E", "F" };

        [Test]
        public void LineChart_AreaDisplayType_RendersAreaPath()
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, PositiveSeries())
                .Add(p => p.ChartLabels, _sixLabels)
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    LineDisplayType = LineDisplayType.Area
                }));

            comp.FindComponent<Line<double>>().Should().NotBeNull();

            // The area path is filled with the series color and closes with "Z".
            var areaPaths = comp.FindAll("path.mud-chart-line[fill='#2979FF']");
            areaPaths.Count.Should().Be(1, "the Area display type renders exactly one filled area path");
            areaPaths[0].GetAttribute("d").Should().EndWith(" Z", "the area path is a closed shape");
            areaPaths[0].GetAttribute("fill-opacity").Should().Be("0.4");
        }

        /// <summary>
        /// The area of a series with negative values is filled up to the 0 grid line.
        /// </summary>
        [TestCase(InterpolationOption.Straight)]
        [TestCase(InterpolationOption.NaturalSpline)]
        public void LineChart_AreaWithNegativeValues_EndsAtZeroGridLine(InterpolationOption interpolation)
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, [new ChartSeries<double> { Name = "Profit", Data = new double[] { 12, -7, 25, -33 } }])
                .Add(p => p.ChartOptions, new LineChartOptions { LineDisplayType = LineDisplayType.Area, InterpolationOption = interpolation }));

            GetAreaBaseline(comp).Should().Be(GetZeroGridLineY(comp));
        }

        /// <summary>
        /// The area of an overlay is filled up to the 0 grid line of the chart below it.
        /// </summary>
        [Test]
        public async Task LineChart_OverlayAreaOnNegativeValues_EndsAtZeroGridLine()
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Bar)
                .Add(p => p.ChartSeries, [new ChartSeries<double> { Name = "Profit", Data = new double[] { 60, -45, 30 } }])
                .AddChildContent<Line<double>>(overlay => overlay
                    .Add(p => p.ChartSeries, [new ChartSeries<double> { Name = "Average", Data = new double[] { 12, -7, 25 } }])
                    .Add(p => p.ChartOptions, new LineChartOptions { LineDisplayType = LineDisplayType.Area })));
            await comp.InvokeAsync(comp.FindComponent<Bar<double>>().Instance.RebuildChart);

            GetAreaBaseline(comp).Should().Be(GetZeroGridLineY(comp));
        }

        /// <summary>
        /// A smoothed series clamped to zero keeps its values when another series is negative.
        /// </summary>
        [Test]
        public void LineChart_ClampToZeroBesideNegativeSeries_KeepsPositiveValues()
        {
            IReadOnlyList<string> GetMarkers(bool clampToZero) => Context.Render<MudChart<double>>(parameters => parameters
                    .Add(p => p.ChartType, ChartType.Line)
                    .Add(p => p.ChartSeries,
                    [
                        new ChartSeries<double> { Name = "Sales", Data = new double[] { 20, 35, 30, 45 } },
                        new ChartSeries<double> { Name = "Profit", Data = new double[] { 5, -10, -20, 10 } }
                    ])
                    .Add(p => p.ChartOptions, new LineChartOptions { ClampToZero = clampToZero, InterpolationOption = InterpolationOption.NaturalSpline }))
                .FindAll("circle.mud-chart-point").Select(x => x.GetAttribute("cy")!).ToList();

            GetMarkers(clampToZero: true).Should().Equal(GetMarkers(clampToZero: false));
        }

        /// <summary>
        /// Gets the height at which the filled area ends, from the point its path draws below or above the last reading.
        /// </summary>
        private static string GetAreaBaseline(IRenderedComponent<MudChart<double>> comp) =>
            comp.FindAll("path.mud-chart-line").Select(x => x.GetAttribute("d")!).Single(d => d.EndsWith(" Z")).Split(' ')[^5];

        /// <summary>
        /// Gets the height of the grid line labeled 0.
        /// </summary>
        private static string GetZeroGridLineY(IRenderedComponent<MudChart<double>> comp)
        {
            var zeroIndex = comp.FindAll("g.mud-charts-yaxis text").Select(x => x.TextContent).ToList().IndexOf("0");
            return comp.FindAll("g.mud-charts-gridlines-yaxis path")[zeroIndex].GetAttribute("d")!.Split(' ')[2];
        }

        [TestCase(true, 6)]
        [TestCase(false, 0)]
        public void LineChart_ShowToolTips_GatesDataPointCircles(bool showToolTips, int expectedCircles)
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, PositiveSeries())
                .Add(p => p.ChartLabels, _sixLabels)
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    ShowToolTips = showToolTips,
                    ShowDataMarkers = false
                }));

            // The line path always renders; only the hoverable data-point circles are gated by ShowToolTips.
            comp.FindAll("path.mud-chart-line").Count.Should().BeGreaterThan(0);
            comp.FindAll("circle.mud-chart-point").Count.Should().Be(expectedCircles);
        }

        [Test]
        public async Task OverlayLine_HoverDataPoint_TogglesHoveredPath()
        {
            var stacked = new List<ChartSeries<double>>
            {
                new() { Name = "Stack 1", Data = new double[] { 100, 120, 90, 140, 110, 130 } }
            };
            var overlay = new List<ChartSeries<double>>
            {
                new() { Name = "Overlay", Data = new double[] { 50, 60, 40, 70, 55, 65 } }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.StackedBar)
                .Add(p => p.ChartSeries, stacked)
                .Add(p => p.ChartLabels, _sixLabels)
                .Add(p => p.ChartOptions, new StackedBarChartOptions { ChartPalette = _baseChartPalette })
                .AddChildContent<Line<double>>(cp => cp
                    .Add(l => l.ChartSeries, overlay)
                    .Add(l => l.ChartOptions, new LineChartOptions
                    {
                        ChartPalette = new[] { "#000000" },
                        ShowToolTips = true
                    })));

            var line = comp.FindComponent<Line<double>>().Instance;
            line.IsOverlayChart.Should().BeTrue("the nested Line is the overlay chart");

            // A no-op parameter set re-runs the outer chart's RebuildChart -> RenderOverlay, settling the overlay.
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.CanHideSeries, false));

            var circles = comp.FindAll("circle.mud-chart-point");
            circles.Count.Should().BeGreaterThan(0, "the overlay line renders data point circles");

            // Initially nothing is hovered.
            comp.FindAll("path.mud-chart-serie-hovered").Count.Should().Be(0);

            // Hovering the first data point marks the overlay line as hovered.
            await circles[0].MouseOverAsync(new());
            comp.FindAll("path.mud-chart-serie-hovered").Count.Should().Be(1, "hovering marks the overlay line as hovered");

            // Mousing out clears the hovered state.
            await comp.FindAll("circle.mud-chart-point")[0].MouseOutAsync(new());
            comp.FindAll("path.mud-chart-serie-hovered").Count.Should().Be(0, "mousing out clears the hovered state");
        }

        /// <summary>
        /// The legend checkbox of an overlay series hides and shows only that series.
        /// </summary>
        [Test]
        public async Task OverlayLegendCheckboxTogglesItsOwnSeries()
        {
            var overlay = new List<ChartSeries<double>>
            {
                new() { Name = "Target", Data = new double[] { 50, 60, 40 } },
                new() { Name = "Average", Data = new double[] { 70, 80, 90 } }
            };
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.StackedBar)
                .Add(p => p.CanHideSeries, true)
                .Add(p => p.ChartSeries, [new() { Name = "Sales", Data = new double[] { 100, 120, 90 } }])
                .AddChildContent<Line<double>>(line => line
                    .Add(p => p.ChartSeries, overlay)
                    .Add(p => p.ChartOptions, new LineChartOptions { ChartPalette = ["#111111", "#222222"] })));

            // Without the browser's size measurements, the outer chart has to rebuild once to pick up its overlay.
            await comp.InvokeAsync(() => comp.FindComponent<StackedBar<double>>().Instance.RebuildChart());

            string[] LineColors() => comp.FindAll("path.mud-chart-line").Select(line => line.GetAttribute("stroke")!).ToArray();
            LineColors().Should().Equal("#111111", "#222222");

            // The first checkbox belongs to the bars.
            await comp.FindAll(".mud-checkbox-input")[1].ChangeAsync(false);
            LineColors().Should().Equal("#222222");
            overlay.Select(series => series.Visible).Should().Equal(false, true);

            await comp.FindAll(".mud-checkbox-input")[2].ChangeAsync(false);
            LineColors().Should().BeEmpty();

            await comp.FindAll(".mud-checkbox-input")[1].ChangeAsync(true);
            LineColors().Should().Equal("#111111");
            overlay.Select(series => series.Visible).Should().Equal(true, false);
        }

        /// <summary>
        /// When bars and an overlay line share a series, the line's legend checkbox hides both and unchecks both.
        /// </summary>
        [Test]
        public async Task OverlayLegendCheckboxUpdatesBarsSharingTheSeries()
        {
            var sales = new List<ChartSeries<double>> { new() { Name = "Sales", Data = new double[] { 100, 120, 90 } } };
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Bar)
                .Add(p => p.CanHideSeries, true)
                .Add(p => p.ChartSeries, sales)
                .AddChildContent<Line<double>>(line => line.Add(p => p.ChartSeries, sales)));
            await comp.InvokeAsync(() => comp.FindComponent<Bar<double>>().Instance.RebuildChart());

            await comp.FindAll(".mud-checkbox-input")[1].ChangeAsync(false);

            comp.FindAll("path.mud-chart-bar, path.mud-chart-line").Should().BeEmpty();
            comp.FindAll(".mud-checkbox-input").Select(checkbox => checkbox.IsChecked()).Should().Equal(false, false);
        }

        /// <summary>
        /// The legend marks bars and overlay lines with the colors they are drawn in, however many colors each palette has.
        /// </summary>
        [Test]
        public async Task OverlayLegendUsesTheDrawnColors([Values] bool canHideSeries, [Values(0, 1, 2, 5)] int barColors, [Values(0, 1, 3, 5)] int lineColors)
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Bar)
                .Add(p => p.CanHideSeries, canHideSeries)
                .Add(p => p.ChartOptions, new BarChartOptions { ChartPalette = Enumerable.Range(0, barColors).Select(i => $"#B{i}B{i}B{i}").ToArray() })
                .Add(p => p.ChartSeries, [new() { Name = "Coffee", Data = new double[] { 100 } }, new() { Name = "Tea", Data = new double[] { 120 } }])
                .AddChildContent<Line<double>>(line => line
                    .Add(p => p.ChartSeries, [new() { Name = "Target", Data = new double[] { 50, 60 } }, new() { Name = "Average", Data = new double[] { 70, 80 } }, new() { Name = "Last year", Data = new double[] { 90, 85 } }])
                    .Add(p => p.ChartOptions, new LineChartOptions { ChartPalette = Enumerable.Range(0, lineColors).Select(i => $"#A{i}A{i}A{i}").ToArray() })));
            await comp.InvokeAsync(() => comp.FindComponent<Bar<double>>().Instance.RebuildChart());

            var drawn = comp.FindAll("path.mud-chart-bar, path.mud-chart-line").Select(path => path.GetAttribute("stroke")!).ToArray();
            var legend = comp.FindAll(".mud-chart-legend-marker, .mud-chart-legend-checkbox").Select(entry => entry.GetAttribute("style")!.Split(':')[1].Trim(' ', ';'));

            drawn.Should().HaveCount(5);
            legend.Should().Equal(drawn);
        }

        /// <summary>
        /// The legend shows an overlay's new colors, names and visibility in the same render that draws them.
        /// </summary>
        [Test]
        public async Task OverlayLegendFollowsNewOverlayParameters()
        {
            var mainRebuilds = 0;
            var barOptions = new BarChartOptions { YAxisToStringFunc = value => { mainRebuilds += value == 0 ? 1 : 0; return $"{value}"; } };
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Bar)
                .Add(p => p.CanHideSeries, true)
                .Add(p => p.ChartOptions, barOptions)
                .Add(p => p.ChartSeries, [new() { Name = "Coffee", Data = new double[] { 100 } }]));

            Task SetOverlayAsync(string[] palette, params (string Name, bool Visible)[] series) => comp.SetParametersAndRenderAsync(parameters => parameters
                .AddChildContent<Line<double>>(line => line
                    .Add(p => p.ChartSeries, series.Select(x => new ChartSeries<double> { Name = x.Name, Visible = x.Visible, Data = new double[] { 50, 60 } }).ToList())
                    .Add(p => p.ChartOptions, new LineChartOptions { ChartPalette = palette })));
            string[] Legend() => comp.FindAll(".mud-chart-legend-checkbox").Skip(1)
                .Select(entry => $"{entry.TextContent.Trim()} {entry.GetAttribute("style")!.Split(' ')[1]} {entry.QuerySelector("input")!.IsChecked()}").ToArray();

            // The main chart lists an overlay that was added later from the second render on.
            await SetOverlayAsync(["#111111"], ("Target", true));
            await SetOverlayAsync(["#111111"], ("Target", true));
            Legend().Should().Equal("Target #111111; True");

            await SetOverlayAsync(["#222222"], ("Target", true));
            Legend().Should().Equal("Target #222222; True");

            await SetOverlayAsync(["#222222"], ("Goal", true));
            Legend().Should().Equal("Goal #222222; True");

            await SetOverlayAsync(["#222222"], ("Goal", false));
            Legend().Should().Equal("Goal #222222; False");

            await SetOverlayAsync(["#222222"], ("Goal", false), ("Average", true));
            Legend().Should().Equal("Goal #222222; False", "Average #222222; True");

            // New objects that look the same in the legend don't draw the main chart twice.
            mainRebuilds = 0;
            await SetOverlayAsync(["#222222"], ("Goal", false), ("Average", true));
            mainRebuilds.Should().Be(1);

            // A hidden legend has nothing to catch up with.
            mainRebuilds = 0;
            barOptions.ShowLegend = false;
            await SetOverlayAsync(["#333333"], ("Target", true));
            mainRebuilds.Should().Be(1);
        }

        /// <summary>
        /// Changing the chart type together with the overlay doesn't rebuild the old chart, which can't read the new data.
        /// </summary>
        [Test]
        public async Task ChangingChartTypeAndOverlayLeavesTheOldChartAlone()
        {
            static void AddTarget(ComponentParameterCollectionBuilder<MudChart<double>> parameters, string name) => parameters
                .AddChildContent<Line<double>>(line => line.Add(p => p.ChartSeries, [new() { Name = name, Data = new double[] { 5, 8 } }]));

            var comp = Context.Render<MudChart<double>>(parameters =>
            {
                parameters.Add(p => p.ChartType, ChartType.ScatterPlot).Add(p => p.ChartSeries, [new() { Name = "Sales", Data = new (double, double)[] { (1, 5), (2, 8) } }]);
                AddTarget(parameters, "Target");
            });
            await comp.SetParametersAndRenderAsync(parameters => AddTarget(parameters, "Target"));
            comp.FindAll(".mud-chart-legend-item").Should().HaveCount(2);

            await comp.SetParametersAndRenderAsync(parameters =>
            {
                parameters.Add(p => p.ChartType, ChartType.Line).Add(p => p.ChartSeries, [new() { Name = "Sales", Data = new double[] { 5, 8 } }]);
                AddTarget(parameters, "Goal");
            });

            comp.FindAll("path.mud-chart-line").Should().NotBeEmpty();
        }

        /// <summary>
        /// A line chart with no overlay draws its inner chart without the extra mount render that only overlays need.
        /// </summary>
        [Test]
        public void LineChartWithoutOverlaySkipsTheOverlayRender()
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, [new() { Name = "Series 1", Data = new double[] { 90, 79, 72, 69, 62, 62 } }])
                .Add(p => p.ChartLabels, _sixLabels)
                .Add(p => p.ChartOptions, new LineChartOptions { ChartPalette = _baseChartPalette }));

            comp.FindComponent<Line<double>>().RenderCount.Should().BeLessThan(7, "MudChart renders a second time on mount only for overlay charts, which this chart has none of");
            comp.FindAll("path.mud-chart-line").Count.Should().Be(1);
        }

        /// <summary>
        /// An overlay line inside another chart still receives the outer chart on mount.
        /// </summary>
        [Test]
        public void OverlayLineReceivesTheOuterChartOnMount()
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.StackedBar)
                .Add(p => p.ChartSeries, [new() { Name = "Stack 1", Data = new double[] { 100, 120, 90, 140, 110, 130 } }])
                .Add(p => p.ChartLabels, _sixLabels)
                .Add(p => p.ChartOptions, new StackedBarChartOptions { ChartPalette = _baseChartPalette })
                .AddChildContent<Line<double>>(cp => cp
                    .Add(l => l.ChartSeries, [new() { Name = "Overlay", Data = new double[] { 50, 60, 40, 70, 55, 65 } }])
                    .Add(l => l.ChartOptions, new LineChartOptions { ChartPalette = ["#000000"], ShowToolTips = true })));

            comp.FindComponent<Line<double>>().Instance.IsOverlayChart.Should().BeTrue();
        }

        [Test]
        public void LineChartNullDataPointsCreateGaps()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double?[] { 10, 20, null, 40, 50 } }
            };
            string[] xAxisLabels = { "A", "B", "C", "D", "E" };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.Height, "350px")
                .Add(p => p.Width, "100%")
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, xAxisLabels)
                .Add(p => p.ChartOptions, new LineChartOptions { ChartPalette = _baseChartPalette }));

            var path = comp.Find("path.mud-chart-line");
            var d = path.GetAttribute("d");
            d.Should().NotBeNull();

            var moveToCount = d!.Split('M').Length - 1;
            moveToCount.Should().Be(2, because: "null data point should split the line into two segments");
        }

        [Test]
        public void LineChartConnectNullPointsBridgesGaps()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double?[] { 10, 20, null, 40, 50 } }
            };
            string[] xAxisLabels = { "A", "B", "C", "D", "E" };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.Height, "350px")
                .Add(p => p.Width, "100%")
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, xAxisLabels)
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    ConnectNullPoints = true
                }));

            var path = comp.Find("path.mud-chart-line");
            var d = path.GetAttribute("d");
            d.Should().NotBeNull();

            var moveToCount = d!.Split('M').Length - 1;
            moveToCount.Should().Be(1, because: "ConnectNullPoints should produce a single continuous line");
        }

        [Test]
        public void LineChartNullAtStartAndEnd()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double?[] { null, 20, 30, 40, null } }
            };
            string[] xAxisLabels = { "A", "B", "C", "D", "E" };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.Height, "350px")
                .Add(p => p.Width, "100%")
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, xAxisLabels)
                .Add(p => p.ChartOptions, new LineChartOptions { ChartPalette = _baseChartPalette }));

            var path = comp.Find("path.mud-chart-line");
            var d = path.GetAttribute("d");

            var moveToCount = d!.Split('M').Length - 1;
            moveToCount.Should().Be(1, because: "nulls at edges should not create extra segments");
        }

        [Test]
        public void LineChartAllNullsRendersNoLine()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double?[] { null, null, null } }
            };
            string[] xAxisLabels = { "A", "B", "C" };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.Height, "350px")
                .Add(p => p.Width, "100%")
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, xAxisLabels)
                .Add(p => p.ChartOptions, new LineChartOptions { ChartPalette = _baseChartPalette }));

            var paths = comp.FindAll("path.mud-chart-line");
            paths.Count.Should().Be(0);
        }

        [Test]
        public void LineChartInterpolatedNullDataPointsCreateGaps()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double?[] { 10, 20, null, 40, 50 } }
            };
            string[] xAxisLabels = { "A", "B", "C", "D", "E" };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.Height, "350px")
                .Add(p => p.Width, "100%")
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, xAxisLabels)
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    InterpolationOption = InterpolationOption.NaturalSpline
                }));

            var path = comp.Find("path.mud-chart-line");
            var d = path.GetAttribute("d");

            var moveToCount = d!.Split('M').Length - 1;
            moveToCount.Should().Be(2, because: "a null point splits the interpolated line into two segments");
        }

        [Test]
        public void LineChartInterpolatedConnectNullPointsBridgesGaps()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double?[] { 10, 20, null, 40, 50 } }
            };
            string[] xAxisLabels = { "A", "B", "C", "D", "E" };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.Height, "350px")
                .Add(p => p.Width, "100%")
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, xAxisLabels)
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    InterpolationOption = InterpolationOption.NaturalSpline,
                    ConnectNullPoints = true
                }));

            var path = comp.Find("path.mud-chart-line");
            var d = path.GetAttribute("d");

            var moveToCount = d!.Split('M').Length - 1;
            moveToCount.Should().Be(1, because: "ConnectNullPoints joins the interpolated segments into one line");
        }

        /// <summary>
        /// An interpolated series draws each reading that has a gap either side as a dot.
        /// </summary>
        [Test]
        public void LineChartInterpolatedIsolatedPointsRenderAsDots()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double?[] { 10, null, 30, null, 50 } }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, ["A", "B", "C", "D", "E"])
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    InterpolationOption = InterpolationOption.NaturalSpline,
                    YAxisTicks = 20
                }));

            var line = comp.Find("path.mud-chart-line:not(.mud-chart-dots)");
            var d = line.GetAttribute("d");

            // Each non-null point is isolated by nulls, so no segment can be interpolated into line commands.
            (d!.Split('M').Length - 1).Should().Be(3, because: "each isolated point starts its own subpath");
            d.Should().NotContain("L", because: "single-point segments produce move commands only");
            line.GetAttribute("stroke-linecap").Should().BeNull(because: "the series line keeps the cap it had");

            // The points themselves are drawn apart from it, as zero-length segments under a round cap.
            var dots = comp.Find("path.mud-chart-dots");
            dots.GetAttribute("d").Should().Be("M 30 270.8333 L 30 270.8333 M 350 172.5 L 350 172.5 M 670 74.1667 L 670 74.1667");
            dots.GetAttribute("stroke-linecap").Should().Be("round");
        }

        /// <summary>
        /// A straight series draws a reading that has a gap either side as a dot.
        /// </summary>
        [Test]
        public void LineChartStraightIsolatedPointRendersAsDot()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double?[] { 10, null, 30, null, 50 } }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, ["A", "B", "C", "D", "E"])
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    InterpolationOption = InterpolationOption.Straight
                }));

            var d = comp.Find("path.mud-chart-line:not(.mud-chart-dots)").GetAttribute("d");

            // Nothing but moves, which is why these readings painted nothing at all before.
            (d!.Split('M').Length - 1).Should().Be(3, because: "each isolated point starts its own subpath");
            d.Should().NotContain("L");

            var dots = comp.Find("path.mud-chart-dots").GetAttribute("d");
            (dots!.Split('L').Length - 1).Should().Be(3, because: "every isolated point gets drawn");
        }

        /// <summary>
        /// Only the readings with no neighbour to draw a segment to go on the dots path.
        /// </summary>
        [Test]
        public void LineChartOnlyLonePointsReachTheDotsPath()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double?[] { 10, 20, null, 50 } }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, ["A", "B", "C", "D"])
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    InterpolationOption = InterpolationOption.Straight
                }));

            var d = comp.Find("path.mud-chart-line:not(.mud-chart-dots)").GetAttribute("d");

            // The pair has a real segment of its own and is left alone.
            (d!.Split('M').Length - 1).Should().Be(2, because: "the gap splits the series into two subpaths");
            (d.Split('L').Length - 1).Should().Be(1, because: "only the pair has a segment to draw");

            var dots = comp.Find("path.mud-chart-dots").GetAttribute("d");
            (dots!.Split('L').Length - 1).Should().Be(1, because: "only the trailing lone point needs drawing");
        }

        /// <summary>
        /// A series that draws every point renders no dots path and keeps its own line cap.
        /// </summary>
        [Test]
        public void LineChartWithoutLonePointsIsLeftAlone()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double[] { 10, 20, 30 } }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, ["A", "B", "C"])
                .Add(p => p.ChartOptions, new LineChartOptions { ChartPalette = _baseChartPalette }));

            // Nothing is added to a chart that was already drawing every point, caps included.
            comp.FindAll("path.mud-chart-dots").Should().BeEmpty();
            comp.Find("path.mud-chart-line").GetAttribute("stroke-linecap").Should().BeNull();
        }

        [Test]
        public void LineChartBlankLabelsDoNotReachTheDocument()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double[] { 10, 20, 30 } }
            };
            string[] xAxisLabels = { "A", "", "C" };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, xAxisLabels)
                .Add(p => p.ChartOptions, new LineChartOptions { ChartPalette = _baseChartPalette }));

            // An empty label paints nothing, so it has no business taking up a node.
            comp.FindAll("g.mud-charts-xaxis text").Select(x => x.TextContent).Should().Equal("A", "C");
        }

        /// <summary>
        /// Data markers are drawn when tooltips are turned off.
        /// </summary>
        [Test]
        public void LineChartDataMarkersRenderWithoutTooltips()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double[] { 10, 20, 30 } }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, ["A", "B", "C"])
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    ShowDataMarkers = true,
                    ShowToolTips = false
                }));

            // Markers are built from the same data points as tooltips, so they used to vanish with them.
            comp.FindAll("circle.mud-chart-point").Should().HaveCount(3);
        }

        /// <summary>
        /// Data markers are drawn when tooltips are turned off and the line is interpolated.
        /// </summary>
        [Test]
        [TestCaseSource("GetInterpolationOptions")]
        public void LineChartDataMarkersRenderWithoutTooltipsWhenInterpolated(InterpolationOption opt)
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double[] { 10, 20, 30, 25 } }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, ["A", "B", "C", "D"])
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    InterpolationOption = opt,
                    ShowDataMarkers = true,
                    ShowToolTips = false
                }));

            // The interpolated builder collects its data points at its own gates, which the straight one does not go through.
            comp.FindAll("circle.mud-chart-point").Should().HaveCount(4);
        }

        /// <summary>
        /// The invisible hover targets are only drawn when tooltips are on.
        /// </summary>
        [Test]
        public void LineChartHoverTargetsOnlyRenderWithTooltips()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double[] { 10, 20, 30 } }
            };

            var withTooltips = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, ["A", "B", "C"])
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    ShowDataMarkers = true
                }));

            // Each point gets a marker, and a larger invisible circle over it to catch the hover.
            withTooltips.FindAll("circle.mud-chart-point[opacity]").Should().HaveCount(3);

            var withoutTooltips = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, ["A", "B", "C"])
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    ShowDataMarkers = true,
                    ShowToolTips = false
                }));

            // There is no tooltip for it to open, and it would still swallow the hover and flip the chart's overflow.
            withoutTooltips.FindAll("circle.mud-chart-point[opacity]").Should().BeEmpty();
        }

        /// <summary>
        /// Data markers are drawn as rings rather than filled discs.
        /// </summary>
        [Test]
        public void LineChartDataMarkersAreNotFilled()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double[] { 10, 20, 30 } }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, ["A", "B", "C"])
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    ShowDataMarkers = true
                }));

            // An unset fill falls back to SVG's initial black, which paints every marker as a solid dot.
            comp.FindAll("circle.mud-chart-point")
                .Where(x => x.GetAttribute("opacity") is null)
                .Should().OnlyContain(x => x.GetAttribute("fill") == "none");
        }

        /// <summary>
        /// XAxisLabelInterval leaves out the axis labels in between and nothing else.
        /// </summary>
        [Test]
        public async Task LineChartXAxisLabelIntervalThinsTheAxisOnly()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double[] { 10, 20, 30, 40, 50 } }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartLabels, ["A", "B", "C", "D", "E"])
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    XAxisLabelInterval = 2,
                    ShowToolTips = true,
                    TooltipTitleFormat = "{{Y_VALUE}} - {{X_VALUE}}"
                }));

            // A label that was left out is empty, and an empty label is skipped rather than rendered.
            comp.FindAll("g.mud-charts-xaxis text").Select(x => x.TextContent).Should().Equal("A", "C", "E");

            // B has no label on the axis, but its own point still names it on hover.
            await comp.FindAll("circle.mud-chart-point")[1].MouseOverAsync(new());
            comp.Find("g.svg-tooltip").TextContent.Should().Contain("20 - B");
        }

        /// <summary>
        /// A point at the top of the chart has no room for its tooltip above it, so the tooltip is drawn below the point instead of hanging off the chart.
        /// A ChartTooltip written into a TooltipTemplate is placed by the chart too, so it has to flip the same way.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public async Task LineChartTooltipFlipsBelowAPointWithNoRoomAbove(bool useTemplate)
        {
            Context.JSInterop.Setup<ChartTooltip.BBox>("mudGetSvgBBox", _ => true).SetResult(new ChartTooltip.BBox(Width: 40, Height: 16));

            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double[] { 10, 50, 30 } }
            };

            var comp = Context.Render<MudChart<double>>(parameters =>
            {
                parameters
                    .Add(p => p.ChartType, ChartType.Line)
                    .Add(p => p.MatchBoundsToSize, true)
                    .Add(p => p.ChartSeries, chartSeries)
                    .Add(p => p.ChartLabels, ["A", "B", "C"])
                    .Add(p => p.ChartOptions, new LineChartOptions
                    {
                        ChartPalette = _baseChartPalette,
                        ShowToolTips = true,
                        TooltipTitleFormat = "{{Y_VALUE}}",
                        TooltipSubtitleFormat = "{{X_VALUE}}",
                    });

                if (useTemplate)
                {
                    parameters.Add(p => p.TooltipTemplate, context => builder =>
                    {
                        builder.OpenComponent<ChartTooltip>(0);
                        builder.AddComponentParameter(1, nameof(ChartTooltip.Title), context.Segment.LabelYValue);
                        builder.AddComponentParameter(2, nameof(ChartTooltip.Subtitle), context.Segment.LabelXValue);
                        builder.AddComponentParameter(3, nameof(ChartTooltip.X), 0d);
                        builder.AddComponentParameter(4, nameof(ChartTooltip.Y), 0d);
                        builder.CloseComponent();
                    });
                }
            });

            // A short chart like a dashboard tile, where the top gridline is close to the edge.
            MudAxisChartBase<double, LineChartOptions> line = comp.FindComponent<Line<double>>().Instance;
            await comp.InvokeAsync(() => line.OnElementSizeChanged(new ElementSize { Width = 390, Height = 160, Timestamp = 1 }));
            comp.WaitForAssertion(() => comp.Find("svg.mud-chart-line").GetAttribute("viewBox").Should().Be("0 0 390 160"));

            // The tooltip is laid out against the chart's own coordinates, so a template's offset is added back on.
            (double Top, double Bottom, double TipY, double BaseY) Tooltip()
            {
                var offsetY = useTemplate ? double.Parse(comp.Find("g.mud-chart-tooltip").GetAttribute("transform")!.Split(',', ')')[1], CultureInfo.InvariantCulture) : 0;
                var rect = comp.Find("g.svg-tooltip rect");
                var top = offsetY + double.Parse(rect.GetAttribute("y")!, CultureInfo.InvariantCulture);
                var bottom = top + double.Parse(rect.GetAttribute("height")!, CultureInfo.InvariantCulture);
                var triangle = comp.Find("g.svg-tooltip polygon").GetAttribute("points")!.Split(' ')
                    .Select(point => offsetY + double.Parse(point.Split(',')[1], CultureInfo.InvariantCulture)).ToArray();
                return (top, bottom, triangle[2], triangle[0]);
            }

            double PointY(int index) => double.Parse(comp.FindAll("circle.mud-chart-point")[index].GetAttribute("cy")!, CultureInfo.InvariantCulture);

            // The highest reading sits on the top gridline, with less room above it than the tooltip is tall.
            var topPointY = PointY(1);
            await comp.FindAll("circle.mud-chart-point")[1].MouseOverAsync(new());
            comp.WaitForAssertion(() => comp.Find("g.svg-tooltip").HasAttribute("visibility").Should().BeFalse());

            var flipped = Tooltip();
            flipped.Top.Should().BeGreaterThan(topPointY, "the tooltip should sit below the point it describes");
            flipped.TipY.Should().BeLessThan(flipped.BaseY, "the triangle should point up at the point");

            // The lowest reading has plenty of room, so its tooltip stays above it.
            var lowPointY = PointY(0);
            await comp.FindAll("circle.mud-chart-point")[0].MouseOverAsync(new());
            comp.WaitForAssertion(() => Tooltip().Bottom.Should().BeLessThan(lowPointY));
            Tooltip().TipY.Should().BeGreaterThan(Tooltip().BaseY, "the triangle should point down at the point");
        }

        /// <summary>
        /// YAxisTicks = 0 picks a round step that fits the values, including a step past a series that never changes.
        /// </summary>
        [TestCase(new double[] { 3, 7, 5, 2, 6 }, new[] { "2", "3", "4", "5", "6", "7" })]
        [TestCase(new double[] { 0, 1000 }, new[] { "0", "200", "400", "600", "800", "1000" })]
        [TestCase(new double[] { 5, 5, 5 }, new[] { "0", "10" })]
        [TestCase(new double[] { 0, 0, 0 }, new[] { "0" })]
        public void LineChartAutomaticYAxisStepIsRound(double[] data, string[] expectedLabels)
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, [new ChartSeries<double> { Name = "Series 1", Data = data }])
                .Add(p => p.ChartLabels, data.Select((_, i) => i.ToString(CultureInfo.InvariantCulture)).ToArray())
                .Add(p => p.ChartOptions, new LineChartOptions { YAxisTicks = 0 }));

            comp.FindAll("g.mud-charts-yaxis text").Select(x => x.TextContent).Should().Equal(expectedLabels);
        }

        /// <summary>
        /// The automatic step moves up to the next round number when the extra lines at each end would go over MaxNumYAxisTicks.
        /// </summary>
        [TestCase(new double[] { 0, 1000 }, 3, new[] { "0", "500", "1000" })]
        [TestCase(new double[] { 3, 7 }, 3, new[] { "0", "5", "10" })]
        [TestCase(new double[] { 3, 7 }, 2, new[] { "0", "10" })]
        public void LineChartAutomaticYAxisStepStaysRoundWithinMaxNumYAxisTicks(double[] data, int maxTicks, string[] expectedLabels)
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, [new ChartSeries<double> { Name = "Series 1", Data = data }])
                .Add(p => p.ChartLabels, data.Select((_, i) => i.ToString(CultureInfo.InvariantCulture)).ToArray())
                .Add(p => p.ChartOptions, new LineChartOptions { YAxisTicks = 0, MaxNumYAxisTicks = maxTicks }));

            comp.FindAll("g.mud-charts-yaxis text").Select(x => x.TextContent).Should().Equal(expectedLabels);
        }

        /// <summary>
        /// Without YAxisTicks set the axis picks a round step that fits the values instead of a step of 20 (#14182).
        /// </summary>
        [Test]
        public void LineChartDefaultYAxisStepIsRound()
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, [new ChartSeries<double> { Name = "Series 1", Data = new double[] { 3, 7, 5, 2, 6 } }])
                .Add(p => p.ChartLabels, ["A", "B", "C", "D", "E"]));

            comp.FindAll("g.mud-charts-yaxis text").Select(x => x.TextContent).Should().Equal("2", "3", "4", "5", "6", "7");
        }

        /// <summary>
        /// A wide tooltip on the first or last point slides inside the chart while its triangle stays on the point.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public async Task LineChartTooltipStaysInsideTheSideEdges(bool useTemplate)
        {
            // A long title makes the tooltip wider than the room beside the first and last points.
            Context.JSInterop.Setup<ChartTooltip.BBox>("mudGetSvgBBox", _ => true).SetResult(new ChartTooltip.BBox(Width: 120, Height: 16));

            var comp = Context.Render<MudChart<double>>(parameters =>
            {
                parameters
                    .Add(p => p.ChartType, ChartType.Line)
                    .Add(p => p.ChartSeries, [new ChartSeries<double> { Name = "Series 1", Data = new double[] { 10, 50, 30 } }])
                    .Add(p => p.ChartLabels, ["A", "B", "C"])
                    .Add(p => p.ChartOptions, new LineChartOptions
                    {
                        ChartPalette = _baseChartPalette,
                        ShowToolTips = true,
                        TooltipTitleFormat = "{{SERIES_NAME}}: {{Y_VALUE}}",
                        TooltipSubtitleFormat = "{{X_VALUE}}",
                    });

                if (useTemplate)
                {
                    parameters.Add(p => p.TooltipTemplate, context => builder =>
                    {
                        builder.OpenComponent<ChartTooltip>(0);
                        builder.AddComponentParameter(1, nameof(ChartTooltip.Title), context.Segment.LabelYValue);
                        builder.AddComponentParameter(2, nameof(ChartTooltip.Subtitle), context.Segment.LabelXValue);
                        builder.AddComponentParameter(3, nameof(ChartTooltip.X), 0d);
                        builder.AddComponentParameter(4, nameof(ChartTooltip.Y), 0d);
                        builder.CloseComponent();
                    });
                }
            });

            var width = double.Parse(comp.Find("svg.mud-chart-line").GetAttribute("viewBox")!.Split(' ')[2], CultureInfo.InvariantCulture);

            // The tooltip is laid out against the chart's own coordinates, so a template's offset is added back on.
            (double Left, double Right, double TipX) Tooltip()
            {
                var offsetX = useTemplate ? double.Parse(comp.Find("g.mud-chart-tooltip").GetAttribute("transform")!.Split('(', ',')[1], CultureInfo.InvariantCulture) : 0;
                var rect = comp.Find("g.svg-tooltip rect");
                var left = offsetX + double.Parse(rect.GetAttribute("x")!, CultureInfo.InvariantCulture);
                var right = left + double.Parse(rect.GetAttribute("width")!, CultureInfo.InvariantCulture);
                var tipX = offsetX + double.Parse(comp.Find("g.svg-tooltip polygon").GetAttribute("points")!.Split(' ')[2].Split(',')[0], CultureInfo.InvariantCulture);
                return (left, right, tipX);
            }

            double PointX(int index) => double.Parse(comp.FindAll("circle.mud-chart-point")[index].GetAttribute("cx")!, CultureInfo.InvariantCulture);

            var firstX = PointX(0);
            await comp.FindAll("circle.mud-chart-point")[0].MouseOverAsync(new());
            comp.WaitForAssertion(() => comp.Find("g.svg-tooltip").HasAttribute("visibility").Should().BeFalse());
            var first = Tooltip();
            first.Left.Should().BeGreaterThanOrEqualTo(0, "the tooltip should not hang off the left edge");
            first.TipX.Should().BeApproximately(firstX, 0.001, "the triangle should still point at the point");

            var lastX = PointX(2);
            await comp.FindAll("circle.mud-chart-point")[2].MouseOverAsync(new());
            comp.WaitForAssertion(() => Tooltip().Right.Should().BeLessThanOrEqualTo(width, "the tooltip should not hang off the right edge"));
            Tooltip().TipX.Should().BeApproximately(lastX, 0.001, "the triangle should still point at the point");

            // A point in the middle has room either side, so its tooltip stays centred on it.
            var middleX = PointX(1);
            await comp.FindAll("circle.mud-chart-point")[1].MouseOverAsync(new());
            comp.WaitForAssertion(() => ((Tooltip().Left + Tooltip().Right) / 2).Should().BeApproximately(middleX, 0.001));
        }

        /// <summary>
        /// Hovering a point keeps its marker under the hover circle instead of taking it out of the chart.
        /// </summary>
        [Test]
        public async Task LineChartHoverKeepsEveryMarker()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double[] { 10, 20, 30, 40 } }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartOptions, new LineChartOptions { ChartPalette = _baseChartPalette, ShowDataMarkers = true, ShowToolTips = true }));

            int MarkerCount() => comp.FindAll("circle.mud-chart-point").Count(x => !x.HasAttribute("opacity"));
            MarkerCount().Should().Be(4);

            await comp.FindAll("circle.mud-chart-point[opacity]")[1].MouseOverAsync(new());

            // Leaving the hovered marker out shifted the sequence numbers of every point drawn after it, so each hover rebuilt all of them.
            MarkerCount().Should().Be(4);
        }

        /// <summary>
        /// A hover point has a fill only while it is hovered, set to its series color.
        /// </summary>
        [Test]
        public async Task LineChartHoverFillsOnlyTheHoveredPoint()
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, PositiveSeries())
                .Add(p => p.ChartLabels, _sixLabels)
                .Add(p => p.ChartOptions, new LineChartOptions { ChartPalette = _baseChartPalette }));

            // Browsers parse SVG presentation attributes as CSS, and Firefox logs every empty fill as a parse error in the console.
            // Leaving the attribute out keeps the same default fill, which "none" would not: the circle's inside would stop catching the mouse.
            comp.FindAll("circle.mud-chart-hover-point").Should().NotBeEmpty()
                .And.OnlyContain(x => !x.HasAttribute("fill"), "no point is hovered yet");

            await comp.FindAll("circle.mud-chart-hover-point")[1].MouseOverAsync(new());

            var points = comp.FindAll("circle.mud-chart-hover-point");
            points[1].GetAttribute("fill").Should().Be(_baseChartPalette[0], "the hovered point is filled with its series color");
            points.Where((_, i) => i != 1).Should().OnlyContain(x => !x.HasAttribute("fill"), "only the hovered point gets a fill");

            await points[1].MouseOutAsync(new());

            comp.FindAll("circle.mud-chart-hover-point").Should()
                .OnlyContain(x => !x.HasAttribute("fill"), "mousing out takes the fill off again rather than leaving it empty");
        }

        /// <summary>
        /// {{Y_AXIS_VALUE}} writes the hovered value with YAxisToStringFunc, while {{Y_VALUE}} stays as it was.
        /// </summary>
        [Test]
        public async Task LineChartTooltipYAxisValueUsesTheAxisFormatter()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double[] { 10, 20, 30, 40 } }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    YAxisToStringFunc = value => $"{value}h",
                    TooltipTitleFormat = "{{Y_AXIS_VALUE}} ({{Y_VALUE}})",
                }));

            await comp.FindAll("circle.mud-chart-point[opacity]")[1].MouseOverAsync(new());

            comp.Find("g.svg-tooltip").TextContent.Should().Contain("20h (20)");
        }

        /// <summary>
        /// {{Y_AXIS_VALUE}} falls back to YAxisFormat when there's no YAxisToStringFunc, in the subtitle as well as the title.
        /// </summary>
        [Test]
        public async Task LineChartTooltipYAxisValueUsesTheAxisFormat()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double[] { 10, 20, 30, 40 } }
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartOptions, new LineChartOptions
                {
                    ChartPalette = _baseChartPalette,
                    YAxisFormat = "0.0",
                    TooltipTitleFormat = "{{Y_VALUE}}",
                    TooltipSubtitleFormat = "{{Y_AXIS_VALUE}}",
                }));

            await comp.FindAll("circle.mud-chart-point[opacity]")[1].MouseOverAsync(new());

            comp.FindAll("g.svg-tooltip tspan").Select(x => x.TextContent).Should().Equal("20", "20.0");
        }

        /// <summary>
        /// A tooltip writes the value with the series' TooltipYValueFormat for every numeric type a chart takes.
        /// </summary>
        [Test]
        public async Task LineChartTooltipValueFormatWorksForEveryNumberType()
        {
            (await HoveredTooltip<int>([10, 20, 30])).Should().Contain("020");
            (await HoveredTooltip<long>([10, 20, 30])).Should().Contain("020");
            (await HoveredTooltip<float>([10, 20.4f, 30])).Should().Contain("020");
            (await HoveredTooltip<decimal>([10, 20.4m, 30])).Should().Contain("020");
            (await HoveredTooltip<double>([10, 19.6, 30])).Should().Contain("020");

            async Task<string> HoveredTooltip<T>(T[] values) where T : struct, System.Numerics.INumber<T>, System.Numerics.IMinMaxValue<T>, IFormattable
            {
                var comp = Context.Render<MudChart<T>>(parameters => parameters
                    .Add(p => p.ChartType, ChartType.Line)
                    .Add(p => p.ChartSeries, [new ChartSeries<T> { Name = "Series 1", Data = values, TooltipYValueFormat = "000" }])
                    .Add(p => p.ChartOptions, new LineChartOptions { TooltipTitleFormat = "{{Y_VALUE}}" }));

                await comp.FindAll("circle.mud-chart-point[opacity]")[1].MouseOverAsync(new());

                return comp.Find("g.svg-tooltip").TextContent;
            }
        }

        /// <summary>
        /// The Y axis spans the lowest and highest readings across every visible series, skipping gaps and hidden series.
        /// </summary>
        [Test]
        public void LineChartYAxisSpansTheVisibleReadings()
        {
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries,
                [
                    new ChartSeries<double> { Name = "Series 1", Data = new double?[] { null, -15, 40, null } },
                    new ChartSeries<double> { Name = "Series 2", Data = new double?[] { 5, null, 55 } },
                    new ChartSeries<double> { Name = "Hidden", Data = new double[] { -500, 900 }, Visible = false },
                ])
                .Add(p => p.ChartOptions, new LineChartOptions { YAxisTicks = 10 }));

            var labels = comp.FindAll("g.mud-charts-yaxis text").Select(x => x.TextContent).ToArray();

            labels.First().Should().Be("-20");
            labels.Last().Should().Be("60");
        }

        /// <summary>
        /// Hovering keeps the event handlers of the points it doesn't touch, so a hover only sends the circles that change.
        /// </summary>
        [Test]
        public async Task LineChartHoverKeepsTheOtherPointsHandlers()
        {
            var chartSeries = new List<ChartSeries<double>>
            {
                new() { Name = "Series 1", Data = new double[] { 10, 20, 30, 40 } },
                new() { Name = "Series 2", Data = new double[] { 5, 15, 25, 35 } },
            };

            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, chartSeries)
                .Add(p => p.ChartOptions, new LineChartOptions { ChartPalette = _baseChartPalette, ShowDataMarkers = true }));

            string[] HandlerIds() => comp.FindAll("path.mud-chart-line, circle.mud-chart-point")
                .SelectMany(x => new[] { x.GetAttribute("blazor:onclick"), x.GetAttribute("blazor:onmouseover"), x.GetAttribute("blazor:onmouseout") })
                .Where(x => x is not null)
                .ToArray()!;

            var before = HandlerIds();

            await comp.FindAll("circle.mud-chart-point[opacity]")[1].MouseOverAsync(new());
            await comp.FindAll("circle.mud-chart-point[opacity]")[1].MouseOutAsync(new());

            HandlerIds().Should().Equal(before);
        }

        /// <summary>
        /// A point hovered after the data changed describes the new data, not what was at its position before.
        /// </summary>
        [Test]
        public async Task LineChartHoverAfterNewDataDescribesTheNewData()
        {
            var options = new LineChartOptions { ChartPalette = _baseChartPalette, TooltipTitleFormat = "{{Y_VALUE}}" };
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries, [new ChartSeries<double> { Name = "Series 1", Data = new double[] { 10, 20, 30 } }])
                .Add(p => p.ChartOptions, options));

            await comp.FindAll("circle.mud-chart-point[opacity]")[1].MouseOverAsync(new());
            comp.Find("g.svg-tooltip").TextContent.Should().Contain("20");
            await comp.FindAll("circle.mud-chart-point[opacity]")[1].MouseOutAsync(new());

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.ChartSeries, [new ChartSeries<double> { Name = "Series 1", Data = new double[] { 11, 21, 31, 41 } }]));

            await comp.FindAll("circle.mud-chart-point[opacity]")[1].MouseOverAsync(new());
            comp.Find("g.svg-tooltip").TextContent.Should().Contain("21");
            comp.FindAll("circle.mud-chart-point[opacity='1']").Should().ContainSingle();
            await comp.FindAll("circle.mud-chart-point[opacity]")[1].MouseOutAsync(new());

            await comp.FindAll("circle.mud-chart-point[opacity]")[3].MouseOverAsync(new());
            comp.Find("g.svg-tooltip").TextContent.Should().Contain("41");
        }

        /// <summary>
        /// Clicking a point, the line or the area of a series selects that series.
        /// </summary>
        [TestCase("circle.mud-chart-point")]
        [TestCase("path.mud-chart-line")]
        public async Task LineChartClickSelectsTheSeries(string selector)
        {
            var selected = -1;
            var comp = Context.Render<MudChart<double>>(parameters => parameters
                .Add(p => p.ChartType, ChartType.Line)
                .Add(p => p.ChartSeries,
                [
                    new ChartSeries<double> { Name = "Series 1", Data = new double[] { 10, 20, 30 } },
                    new ChartSeries<double> { Name = "Series 2", Data = new double[] { 5, 15, 25 } },
                ])
                .Add(p => p.SelectedIndexChanged, i => selected = i)
                .Add(p => p.ChartOptions, new LineChartOptions { ChartPalette = _baseChartPalette, LineDisplayType = LineDisplayType.Area }));

            var targets = comp.FindAll(selector);
            await targets[^1].ClickAsync(new());
            selected.Should().Be(1);

            await comp.FindAll(selector)[0].ClickAsync(new());
            selected.Should().Be(0);
        }
    }
}
