using System.Globalization;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Rendering;
using MudBlazor.UnitTests.TestComponents.Slider;
using NUnit.Framework;

#nullable enable
namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class SliderTests : BunitTest
    {
        [Test]
        public void DefaultValues()
        {
            var slider = new MudSlider<double>();

            slider.Min.Should().Be(0.0);
            slider.Max.Should().Be(100.0);
            slider.Step.Should().Be(1.0);
            slider.Value.Should().Be(0.0);

            slider.TickMarks.Should().BeFalse();
            slider.Vertical.Should().BeFalse();
            slider.Disabled.Should().BeFalse();
            slider.Immediate.Should().BeTrue();
            slider.TickMarkLabels.Should().BeNull();

            slider.Color.Should().Be(Color.Primary);

            slider.Variant.Should().Be(Variant.Text);
            slider.Variant.Should().Be(Variant.Text);

            slider.Size.Should().Be(Size.Small);
            slider.Culture.Should().Be(CultureInfo.InvariantCulture);
            slider.ValueLabelFormat.Should().BeNull();
            slider.ValueLabelContent.Should().BeNull();
        }

        [Test]
        [TestCase(Size.Small, "small")]
        [TestCase(Size.Medium, "medium")]
        [TestCase(Size.Large, "large")]
        public void CheckSizeCssClass(Size size, string expectedSizeClass)
        {
            var comp = Context.Render<MudSlider<int>>(x => x.Add(p => p.Size, size));

            IElement Slider() => comp.Find(".mud-slider");
            Slider().ClassList.Should().ContainInOrder(new[] { "mud-slider", $"mud-slider-{expectedSizeClass}" });
        }

        [Test]
        public void CheckVerticalClass()
        {
            var verticalSliderComponent = Context.Render<MudSlider<int>>(x => x.Add(p => p.Vertical, true));

            IElement VerticalSlider() => verticalSliderComponent.Find(".mud-slider");
            VerticalSlider().ClassList.Should().ContainInOrder(new[] { "mud-slider", "mud-slider-small", "mud-slider-vertical" });

            var horizontalSliderComponent = Context.Render<MudSlider<int>>(x => x.Add(p => p.Vertical, true));

            IElement HorizontalSlider() => horizontalSliderComponent.Find(".mud-slider");
            HorizontalSlider().ClassList.Should().ContainInOrder(new[] { "mud-slider", "mud-slider-small" });
        }

        [Test]
        [TestCase(Size.Small, "small")]
        [TestCase(Size.Medium, "medium")]
        [TestCase(Size.Large, "large")]
        public void CheckInputSizeCssClass(Size size, string expectedSizeClass)
        {
            var comp = Context.Render<MudSlider<int>>(x => x.Add(p => p.Size, size));

            IElement Slider() => comp.Find(".mud-slider");
            Slider().ClassList.Should().ContainInOrder(new[] { "mud-slider", $"mud-slider-{expectedSizeClass}", "mud-slider-primary" });
        }

        [Test]
        [TestCase(Color.Default, "default")]
        [TestCase(Color.Primary, "primary")]
        [TestCase(Color.Secondary, "secondary")]
        [TestCase(Color.Tertiary, "tertiary")]
        [TestCase(Color.Info, "info")]
        [TestCase(Color.Success, "success")]
        [TestCase(Color.Warning, "warning")]
        [TestCase(Color.Error, "error")]
        [TestCase(Color.Dark, "dark")]
        [TestCase(Color.Transparent, "transparent")]
        [TestCase(Color.Inherit, "inherit")]
        [TestCase(Color.Surface, "surface")]
        public void CheckColorCssClass(Color color, string expectedColorClass)
        {
            var comp = Context.Render<MudSlider<int>>(x => x.Add(p => p.Color, color));

            IElement Slider() => comp.Find(".mud-slider");
            Slider().ClassList.Should().ContainInOrder(new[] { "mud-slider", "mud-slider-small", $"mud-slider-{expectedColorClass}" });
        }

        [Test]
        public void GeneralStructure()
        {
            var comp = Context.Render<MudSlider<double>>(x =>
            {
                x.Add(p => p.Min, 100.0);
                x.Add(p => p.Max, 200.0);
                x.Add(p => p.Step, 10.0);
                x.Add(p => p.Value, 120.0);

            });

            comp.Nodes.Should().ContainSingle();

            IElement RootElement() => comp.Find(".mud-slider");
            (comp.Nodes.First() as IHtmlElement)?.InnerHtml.Should().Be(RootElement().InnerHtml);

            RootElement().Children.Should().ContainSingle();

            var container = RootElement().Children.First();
            container.ClassList.Should().Contain("mud-slider-container");

            container.Children.Should().HaveCount(1);

            var input = container.Children.ElementAt(0);

            input.ClassList.Should().Contain("mud-slider-input");
            (input as IHtmlInputElement)?.Value.Should().Be("120");

            var expectedAttributes = new Dictionary<string, string>()
            {
                { "min","100" },
                { "max","200" },
                { "step","10" },
            };

            foreach (var item in expectedAttributes)
            {
                input.GetAttribute(item.Key).Should().Be(item.Value);
            }
        }

        [Test]
        public void Structure_WithChildContent()
        {
            var comp = Context.Render<SliderWithContentTest>(x => x.Add(p => p.Text, "my text"));

            comp.Nodes.Should().ContainSingle();

            IElement RootElement() => comp.Find(".mud-slider");

            (comp.Nodes.First() as IHtmlElement)?.InnerHtml.Should().Be(RootElement().InnerHtml);

            RootElement().Children.Should().HaveCount(2);

            var childContent = RootElement().Children.ElementAt(0);
            childContent.TextContent.Should().Be("my text");
            var container = RootElement().Children.ElementAt(1);
            container.ClassList.Should().Contain("mud-slider-container");

            container.Children.Should().HaveCount(1);

            container.Children.ElementAt(0).ClassList.Should().Contain("mud-slider-input");
        }

        [Test]
        public void Structure_WithFilled()
        {
            var comp = Context.Render<MudSlider<double>>(x =>
            {
                x.Add(p => p.Value, 20.0);
                x.Add(p => p.Variant, Variant.Filled);
            });

            comp.Nodes.Should().ContainSingle();

            IElement RootElement() => comp.Find(".mud-slider");
            (comp.Nodes.First() as IHtmlElement)?.InnerHtml.Should().Be(RootElement().InnerHtml);

            RootElement().Children.Should().ContainSingle();

            var container = RootElement().Children.First();
            container.ClassList.Should().Contain("mud-slider-container");

            container.Children.Should().HaveCount(2);

            var containerInner = container.Children.ElementAt(0);
            containerInner.ClassList.Should().Contain("mud-slider-inner-container");

            var filling = containerInner.Children.ElementAt(0);
            filling.ClassList.Should().Contain("mud-slider-filled");

            container.Children.ElementAt(1).ClassList.Should().Contain("mud-slider-input");
        }

        [Test]
        public void TickMarksEnabled_ButNoLabels()
        {
            var comp = Context.Render<MudSlider<double>>(x =>
            {
                x.Add(p => p.Value, 20.0);
                x.Add(p => p.Step, 25.0);
                x.Add(p => p.TickMarks, true);
            });

            comp.Nodes.Should().ContainSingle();

            IElement RootElement() => comp.Find(".mud-slider");
            (comp.Nodes.First() as IHtmlElement)?.InnerHtml.Should().Be(RootElement().InnerHtml);

            RootElement().Children.Should().ContainSingle();

            var container = RootElement().Children.First();
            container.ClassList.Should().Contain("mud-slider-container");

            container.Children.Should().HaveCount(2);

            var filling = container.Children.ElementAt(0);

            filling.ClassList.Should().Contain("mud-slider-inner-container");
            filling.Children.Should().ContainSingle();

            var tickMarks = filling.Children.First();
            tickMarks.ClassList.Should().Contain("mud-slider-tickmarks");
            tickMarks.Children.Should().HaveCount(5);

            foreach (var item in tickMarks.Children)
            {
                item.ClassList.Should().Contain(new[] { "d-flex", "flex-column", "relative" });
                item.Children.Should().ContainSingle();

                item.Children.First().ClassList.Should().Contain("mud-slider-track-tick");
            }

            container.Children.ElementAt(1).ClassList.Should().Contain("mud-slider-input");
        }

        [Test]
        public void TickMarksEnabled_ButLabels()
        {
            var labels = new[] { "red", "green", "yellow", "blue", "black" };

            var comp = Context.Render<MudSlider<double>>(x =>
            {
                x.Add(p => p.Value, 20.0);
                x.Add(p => p.Step, 25.0);
                x.Add(p => p.TickMarks, true);
                x.Add(p => p.TickMarkLabels, labels);
            });

            comp.Nodes.Should().ContainSingle();

            IElement RootElement() => comp.Find(".mud-slider");
            (comp.Nodes.First() as IHtmlElement)?.InnerHtml.Should().Be(RootElement().InnerHtml);

            RootElement().Children.Should().ContainSingle();

            var container = RootElement().Children.First();
            container.ClassList.Should().Contain("mud-slider-container");

            container.Children.Should().HaveCount(2);

            var filling = container.Children.ElementAt(0);

            filling.ClassList.Should().Contain("mud-slider-inner-container");
            filling.Children.Should().ContainSingle();

            var tickMarks = filling.Children.First();
            tickMarks.ClassList.Should().Contain("mud-slider-tickmarks");
            tickMarks.Children.Should().HaveCount(5);

            var itemCounter = 0;
            foreach (var item in tickMarks.Children)
            {
                item.ClassList.Should().Contain(new[] { "d-flex", "flex-column", "relative" });
                item.Children.Should().HaveCount(2);

                item.Children.First().ClassList.Should().Contain("mud-slider-track-tick");

                var content = item.Children.ElementAt(1);
                content.ClassList.Should().Contain("mud-slider-track-tick-label");
                content.TextContent.Should().Be(labels[itemCounter++]);
            }

            container.Children.ElementAt(1).ClassList.Should().Contain("mud-slider-input");
        }

        [Test]
        [TestCase(0.0, 100.0, 25.0, 5)]
        [TestCase(0.0, 100.0, 10.0, 11)]
        [TestCase(0.0, 100.0, 1.0, 101)]

        [TestCase(100.0, 200.0, 25.0, 5)]
        [TestCase(-200.0, -100.0, 25.0, 5)]
        [TestCase(0.0, 1.0, 0.1, 11)]
        [TestCase(0.0, 1.0, 0.2, 6)]
        [TestCase(0.1, 0.9, 0.1, 9)]
        public void TickMarksEnabled_CheckAmount(double min, double max, double step, int expectedAmount)
        {
            var comp = Context.Render<MudSlider<double>>(x =>
            {
                x.Add(p => p.Min, min);
                x.Add(p => p.Max, max);
                x.Add(p => p.Step, step);
                x.Add(p => p.TickMarks, true);
            });

            comp.Nodes.Should().ContainSingle();

            IElement TickMarks() => comp.Find(".mud-slider-tickmarks");
            TickMarks().Children.Should().HaveCount(expectedAmount);
        }

        [Test]
        [TestCase(0.0, 100.0, 0, "0")]
        [TestCase(0.0, 100.0, 20, "20")]
        [TestCase(0.0, 100.0, 22.5, "22.5")]
        [TestCase(0.0, 100.0, 50, "50")]
        [TestCase(0.0, 100.0, 100, "100")]

        [TestCase(0.0, 1.0, 0.0, "0")]
        [TestCase(0.0, 1.0, 0.2, "20")]
        [TestCase(0.0, 1.0, 0.5, "50")]
        [TestCase(0.0, 1.0, 1, "100")]

        [TestCase(1.0, 2.0, 1.0, "0")]
        [TestCase(1.0, 2.0, 1.2, "20")]
        [TestCase(1.0, 2.0, 1.5, "50")]
        [TestCase(1.0, 2.0, 2, "100")]

        [TestCase(-100.0, 100.0, -100.0, "0")]
        [TestCase(-100.0, 100.0, -50, "25")]
        [TestCase(-100.0, 100.0, 0, "50")]
        [TestCase(-100.0, 100.0, 50, "75")]
        [TestCase(-100.0, 100.0, 100, "100")]

        [TestCase(0.0, 100.0, 110, "100")]
        [TestCase(0.0, 100.0, -10, "0")]
        [TestCase(-200.0, -100.0, -90, "100")]
        [TestCase(-200.0, -100.0, -210, "0")]
        public void Percentage(double min, double max, double value, string expectedPercentage)
        {
            var cultures = new[] {
                new CultureInfo("en-us", false),
                new CultureInfo("de-DE", false),
                new CultureInfo("he-IL", false),
                new CultureInfo("ar-ER", false),
            };

            foreach (var culture in cultures)
            {
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = culture;

                var comp = Context.Render<MudSlider<double>>(x =>
                {
                    x.Add(p => p.Max, max);
                    x.Add(p => p.Min, min);
                    x.Add(p => p.Value, value);
                    x.Add(p => p.Variant, Variant.Filled);
                    x.Add(p => p.ValueLabel, true);
                });

                IElement Thumb() => comp.Find(".mud-slider-value-label");
                Thumb().GetAttribute("style").Should().Be($"left:{expectedPercentage}%;");

                IElement Filling() => comp.Find(".mud-slider-filled");
                Filling().GetAttribute("style").Should().Be($"width:{expectedPercentage}%;");
            }
        }

        [Test]
        [TestCase(0.0, 100.0, 50, "50")]
        [TestCase(0.0, 100.0, 25, "25")]
        [TestCase(0.0, 100.0, 0, "0")]
        [TestCase(0.0, 100.0, 100, "100")]
        public void ValueLabelPosition_Rtl(double min, double max, double value, string expectedPercentage)
        {
            var comp = Context.Render<MudSlider<double>>(x =>
            {
                x.Add(p => p.Max, max);
                x.Add(p => p.Min, min);
                x.Add(p => p.Value, value);
                x.Add(p => p.ValueLabel, true);
                x.AddCascadingValue("RightToLeft", true);
            });

            IElement ValueLabel() => comp.Find(".mud-slider-value-label");
            ValueLabel().GetAttribute("style").Should().Be($"right:{expectedPercentage}%;");
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public async Task CheckInput(bool immediate)
        {
            var comp = Context.Render<MudSlider<double>>(x =>
            {
                x.Add(p => p.Max, 200);
                x.Add(p => p.Min, 100);
                x.Add(p => p.Value, 150);
                x.Add(p => p.Immediate, immediate);
                x.Add(p => p.Variant, Variant.Filled);
            });

            IElement Input() => comp.Find(".mud-slider-input");
            IElement Filling() => comp.Find(".mud-slider-filled");
            var value = "180";

            await Input().InputAsync(value);
            Filling().GetAttribute("style").Should().Be(immediate ? "width:80%;" : "width:50%;");

            await Input().ChangeAsync(value);
            Filling().GetAttribute("style").Should().Be($"width:80%;");
        }

        /// <summary>
        /// Input text sets int, decimal and long values without T.TryParse, keeping every digit (#14134).
        /// </summary>
        [Test]
        public async Task InputSetsExactValues()
        {
            var intValue = 0;
            var intSlider = Context.Render<MudSlider<int>>(x => x
                .Add(p => p.Max, 360)
                .Add(p => p.ValueChanged, value => intValue = value));
            await intSlider.Find(".mud-slider-input").InputAsync(new ChangeEventArgs { Value = "181" });
            intValue.Should().Be(181);

            var decimalValue = 0m;
            var decimalSlider = Context.Render<MudSlider<decimal>>(x => x
                .Add(p => p.Step, 0.1m)
                .Add(p => p.ValueChanged, value => decimalValue = value));
            await decimalSlider.Find(".mud-slider-input").InputAsync(new ChangeEventArgs { Value = "0.3" });
            decimalValue.Should().Be(0.3m);

            // Converting a double to decimal keeps only 15 significant digits, so this 16-digit value would become 1234567890123460.
            var largeValue = 0m;
            var largeSlider = Context.Render<MudSlider<decimal>>(x => x
                .Add(p => p.Min, 1234567890123450m)
                .Add(p => p.Max, 1234567890123456m)
                .Add(p => p.Step, 1m)
                .Add(p => p.ValueChanged, value => largeValue = value));
            await largeSlider.Find(".mud-slider-input").InputAsync(new ChangeEventArgs { Value = "1234567890123456" });
            largeValue.Should().Be(1234567890123456m);

            // A double would read this as 1000000000000000128, so the slider's maximum would publish Max + 28.
            var longValue = 0L;
            var longSlider = Context.Render<MudSlider<long>>(x => x
                .Add(p => p.Min, 1000000000000000000L)
                .Add(p => p.Max, 1000000000000000100L)
                .Add(p => p.Step, 100L)
                .Add(p => p.ValueChanged, value => longValue = value));
            await longSlider.Find(".mud-slider-input").InputAsync(new ChangeEventArgs { Value = "1000000000000000100" });
            longValue.Should().Be(1000000000000000100L);
        }

        /// <summary>
        /// Input beyond decimal's range falls back to a double, so an Int128 slider still reaches its maximum.
        /// </summary>
        [Test]
        public async Task InputBeyondDecimalRangeSetsValue()
        {
            // The browser holds the maximum as a double and sends it as "1e+30".
            var max = Int128.CreateSaturating(1e30);
            var value = Int128.Zero;
            var slider = Context.Render<MudSlider<Int128>>(x => x
                .Add(p => p.Max, max)
                .Add(p => p.ValueChanged, v => value = v));
            await slider.Find(".mud-slider-input").InputAsync(new ChangeEventArgs { Value = "1e+30" });
            value.Should().Be(max);
        }

        /// <summary>
        /// Input text that isn't a number leaves int and decimal values unchanged.
        /// </summary>
        [Test]
        public async Task InputIgnoresUnparsableText()
        {
            var intChanged = false;
            var intSlider = Context.Render<MudSlider<int>>(x => x
                .Add(p => p.Value, 5)
                .Add(p => p.ValueChanged, _ => intChanged = true));
            await intSlider.Find(".mud-slider-input").InputAsync(new ChangeEventArgs { Value = "abc" });
            intChanged.Should().BeFalse();
            intSlider.Find(".mud-slider-input").GetAttribute("value").Should().Be("5");

            var decimalChanged = false;
            var decimalSlider = Context.Render<MudSlider<decimal>>(x => x
                .Add(p => p.Value, 5m)
                .Add(p => p.ValueChanged, _ => decimalChanged = true));
            await decimalSlider.Find(".mud-slider-input").InputAsync(new ChangeEventArgs { Value = "abc" });
            decimalChanged.Should().BeFalse();
            decimalSlider.Find(".mud-slider-input").GetAttribute("value").Should().Be("5");
        }

        [Test]
        [TestCase(null)]
        [TestCase(0.0)]
        [TestCase(20.5)]
        [TestCase(75.5)]
        [TestCase(100.0)]
        [SetCulture("en-US")]
        public async Task NullableBinding(double? value)
        {
            var comp = Context.Render<SliderWithNullable>();
            comp.Instance.NullableValue.Should().BeNull();

            IElement Input() => comp.Find(".mud-slider-input");
            await Input().InputAsync(new ChangeEventArgs { Value = value.ToString() });
            comp.Instance.NullableValue.Should().Be(value);
        }

        [Test]
        [TestCase(null)]
        [TestCase(0.0)]
        [TestCase(20.5)]
        [TestCase(75.5)]
        [TestCase(100.0)]
        [SetCulture("en-US")]
        public async Task TwoBindValues1(double? value)
        {
            var comp = Context.Render<SliderWithTwoBindValues>();
            comp.Instance.NullableValue.Should().BeNull();
            comp.Instance.Value.Should().Be(0);

            IElement Input() => comp.Find(".mud-slider-input");
            await Input().InputAsync(new ChangeEventArgs { Value = value.ToString() });
            comp.Instance.NullableValue.Should().Be(value);
            comp.Instance.Value.Should().Be(value.GetValueOrDefault(0));
        }

        [Test]
        public void TwoBindValues2()
        {
            var comp = Context.Render<SliderWithTwoBindValues>();
            comp.Instance.NullableValue.Should().BeNull();
            comp.Instance.Value.Should().Be(0);

            comp.Instance.Value = 1.5;
            comp.Render();
            comp.Instance.NullableValue.Should().Be(1.5);
            comp.Instance.Value.Should().Be(1.5);

            comp.Instance.Value = 0;
            comp.Render();
            comp.Instance.NullableValue.Should().Be(0);
            comp.Instance.Value.Should().Be(0);

            comp.Instance.NullableValue = 75.5;
            comp.Render();
            comp.Instance.NullableValue.Should().Be(75.5);
            comp.Instance.Value.Should().Be(75.5);

            comp.Instance.NullableValue = null;
            comp.Render();
            comp.Instance.NullableValue.Should().Be(null);
            comp.Instance.Value.Should().Be(0);
        }

        [Test]
        [TestCase(0.0, "$0.00")]
        [TestCase(20.5, "$20.50")]
        [TestCase(75.5, "$75.50")]
        [TestCase(100.0, "$100.00")]
        public void CustomCultureAndFormatting(decimal value, string expectedValueLabel)
        {
            var customCulture = (CultureInfo)CultureInfo.GetCultureInfo("en").Clone();
            customCulture.NumberFormat.CurrencySymbol = "$";
            var comp = Context.Render<MudSlider<decimal>>(x =>
            {
                x.Add(p => p.Value, value);
                x.Add(p => p.Step, 0.5m);
                x.Add(p => p.ValueLabel, true);
                x.Add(p => p.Culture, customCulture);
                x.Add(p => p.ValueLabelFormat, "C");
            });

            IElement ValueLabel() => comp.Find(".mud-slider-value-label");
            ValueLabel().TextContent.Should().Be(expectedValueLabel);
        }

        [Test]
        public void CustomValueLabelContent()
        {
            var comp = Context.Render<SliderWithCustomValueLabelContentTest>();
            IElement AlertText() => MudAlert().Find("div.mud-alert-message");
            IRenderedComponent<MudAlert> MudAlert() => comp.FindComponent<MudAlert>();
            AlertText().InnerHtml.Should().Be("20");
        }

        /// <summary>
        /// The range input is named by the visible label rendered from <c>ChildContent</c> (#13973).
        /// </summary>
        [Test]
        public void ChildContent_LabelsInput()
        {
            var comp = Context.Render<MudSlider<double>>(x => x.AddChildContent("Volume"));

            var label = comp.Find(".mud-slider > .mud-typography");
            var input = comp.Find("input.mud-slider-input");

            label.Id.Should().NotBeNullOrWhiteSpace();
            input.GetAttribute("aria-labelledby").Should().Be(label.Id);
        }

        /// <summary>
        /// Without <c>ChildContent</c> the range input does not reference a label.
        /// </summary>
        [Test]
        public void NoChildContent_NoAriaLabelledBy()
        {
            var comp = Context.Render<MudSlider<double>>();

            comp.Find("input.mud-slider-input").HasAttribute("aria-labelledby").Should().BeFalse();
        }

        /// <summary>
        /// A caller-provided <c>aria-label</c> names the input instead of the visible label.
        /// </summary>
        [Test]
        public void AriaLabel_TakesPrecedenceOverChildContent()
        {
            var comp = Context.Render<MudSlider<double>>(x => x
                .AddChildContent("Volume")
                .AddUnmatched("aria-label", "Master volume"));

            var input = comp.Find("input.mud-slider-input");

            input.GetAttribute("aria-label").Should().Be("Master volume");
            input.HasAttribute("aria-labelledby").Should().BeFalse();
        }

        /// <summary>
        /// A caller-provided <c>aria-labelledby</c> is kept instead of the generated label reference.
        /// </summary>
        [Test]
        public void AriaLabelledBy_TakesPrecedenceOverChildContent()
        {
            var comp = Context.Render<MudSlider<double>>(x => x
                .AddChildContent("Volume")
                .AddUnmatched("aria-labelledby", "external-label"));

            comp.Find("input.mud-slider-input").GetAttribute("aria-labelledby").Should().Be("external-label");
        }

        /// <summary>
        /// Verifies drag callbacks for supported pointer interactions and disabled sliders.
        /// </summary>
        [Test]
        public async Task DragEvents()
        {
            bool? dragging = null;
            var comp = Context.Render<MudSlider<int>>(x =>
            {
                x.Add(p => p.OnDragStart, () => dragging = true);
                x.Add(p => p.OnDragEnd, () => dragging = false);
            });

            var slider = comp.Find(".mud-slider-input");
            await slider.PointerDownAsync();
            dragging.Should().Be(true);
            await slider.PointerUpAsync();
            dragging.Should().Be(false);

            dragging = null;
            await slider.PointerDownAsync();
            await slider.PointerCancelAsync();
            dragging.Should().Be(false);

            dragging = null;
            comp.Render(p =>
            {
                p.Add(x => x.Immediate, false);
            });
            await slider.PointerDownAsync();
            dragging.Should().Be(true);
            await slider.PointerCancelAsync();
            dragging.Should().Be(false);

            dragging = null;
            await slider.PointerDownAsync();
            dragging.Should().Be(true);
            comp.Render(p =>
            {
                p.Add(x => x.Disabled, true);
            });
            dragging.Should().Be(false);

            var touched = false;
            comp = Context.Render<MudSlider<int>>(x =>
            {
                x.Add(p => p.OnDragStart, () => touched = true);
                x.Add(p => p.OnDragEnd, () => touched = true);
                x.Add(p => p.Disabled, true);
            });

            slider = comp.Find(".mud-slider-input");
            await slider.PointerDownAsync();
            touched.Should().BeFalse();
            await slider.PointerUpAsync();
            touched.Should().BeFalse();
            await slider.PointerCancelAsync();
            touched.Should().BeFalse();
        }

        /// <summary>
        /// A touch or pen press marks the slider as pressed until it is released or cancelled, so the value label can show without <c>:active</c> (#11760).
        /// </summary>
        [TestCase("touch", "onpointerup")]
        [TestCase("touch", "onpointercancel")]
        [TestCase("pen", "onpointerup")]
        public async Task TouchPressMarksSliderAsPressed(string pointerType, string releaseEvent)
        {
            var comp = Context.Render<MudSlider<double>>(x => x.Add(p => p.ValueLabel, true));
            comp.Find(".mud-slider").ClassList.Should().NotContain("mud-slider-pressed");

            await comp.Find(".mud-slider-input").TriggerEventAsync("onpointerdown", new PointerEventArgs { PointerType = pointerType });
            comp.Find(".mud-slider").ClassList.Should().Contain("mud-slider-pressed");

            await comp.Find(".mud-slider-input").TriggerEventAsync(releaseEvent, new PointerEventArgs { PointerType = pointerType });
            comp.Find(".mud-slider").ClassList.Should().NotContain("mud-slider-pressed");
        }

        /// <summary>
        /// A mouse press does not mark the slider as pressed, because <c>:active</c> already covers it and the release can happen outside the input (#11760).
        /// </summary>
        [Test]
        public async Task MousePressDoesNotMarkSliderAsPressed()
        {
            var comp = Context.Render<MudSlider<double>>(x => x.Add(p => p.ValueLabel, true));

            await comp.Find(".mud-slider-input").TriggerEventAsync("onpointerdown", new PointerEventArgs { PointerType = "mouse" });

            comp.Find(".mud-slider").ClassList.Should().NotContain("mud-slider-pressed");
        }

        /// <summary>
        /// A release without a press and a repeated touch press leave the pressed state unchanged (#11760).
        /// </summary>
        [Test]
        public async Task RepeatedPointerEventsKeepPressedState()
        {
            var comp = Context.Render<MudSlider<double>>(x => x.Add(p => p.ValueLabel, true));
            var touch = new PointerEventArgs { PointerType = "touch" };

            await comp.Find(".mud-slider-input").TriggerEventAsync("onpointerup", touch);
            comp.Find(".mud-slider").ClassList.Should().NotContain("mud-slider-pressed");

            await comp.Find(".mud-slider-input").TriggerEventAsync("onpointerdown", touch);
            await comp.Find(".mud-slider-input").TriggerEventAsync("onpointerdown", touch);
            comp.Find(".mud-slider").ClassList.Should().Contain("mud-slider-pressed");
        }

        private const string SliderInput = ".mud-slider-input";
        private readonly List<string> _callbacks = [];
        private int _value = 20;

        /// <summary>
        /// A primary (left) button press.
        /// </summary>
        private static PointerEventArgs PrimaryPress => new() { PointerId = 1, PointerType = "mouse", IsPrimary = true, Button = 0, Buttons = 1 };

        /// <summary>
        /// A secondary (right) button press.
        /// </summary>
        private static PointerEventArgs SecondaryPress => new() { PointerId = 1, PointerType = "mouse", IsPrimary = true, Button = 2, Buttons = 2 };

        /// <summary>
        /// Releases <paramref name="button"/> with no buttons left pressed.
        /// </summary>
        private static PointerEventArgs Release(int button) => new() { PointerId = 1, PointerType = "mouse", IsPrimary = true, Button = button, Buttons = 0 };

        /// <summary>
        /// A touch contact, which is primary only for the first pointer.
        /// </summary>
        private static PointerEventArgs Touch(long pointerId, long buttons) => new() { PointerId = pointerId, PointerType = "touch", IsPrimary = pointerId == 1, Button = 0, Buttons = buttons };

        /// <summary>
        /// Records a callback in the order it was raised and writes it to the test output.
        /// </summary>
        private void Record(string callback)
        {
            _callbacks.Add(callback);
            NUnit.Framework.TestContext.Out.WriteLine($"callback: {callback}");
        }

        /// <summary>
        /// Renders a slider from 0 to 100 whose drag callbacks record the bound value at the time they are raised.
        /// </summary>
        private IRenderedComponent<MudSlider<int>> RenderSlider(bool immediate, Func<int, Task>? valueChanged = null)
        {
            return Context.Render<MudSlider<int>>(p =>
            {
                p.Add(x => x.Value, _value);
                p.Add(x => x.Min, 0);
                p.Add(x => x.Max, 100);
                p.Add(x => x.Immediate, immediate);
                p.Add(x => x.ValueChanged, valueChanged ?? (v =>
                {
                    _value = v;
                    Record($"ValueChanged({v})");
                    return Task.CompletedTask;
                }));
                p.Add(x => x.OnDragStart, () => Record($"DragStart({_value})"));
                p.Add(x => x.OnDragEnd, () => Record($"DragEnd({_value})"));
            });
        }

        /// <summary>
        /// Delivers a native <paramref name="eventName"/> event the way Blazor does, dispatching it only when the input has a listener for it.
        /// </summary>
        private Task NativeEventAsync(IRenderedComponent<MudSlider<int>> comp, string eventName, Func<IElement, Task> dispatch)
        {
            var input = comp.Find(SliderInput);
            if (!input.HasAttribute($"blazor:on{eventName}"))
            {
                NUnit.Framework.TestContext.Out.WriteLine($"native: {eventName} (no Blazor listener, not dispatched)");
                return Task.CompletedTask;
            }

            NUnit.Framework.TestContext.Out.WriteLine($"native: {eventName}");
            return dispatch(input);
        }

        private Task PointerDownAsync(IRenderedComponent<MudSlider<int>> comp, PointerEventArgs press) =>
            NativeEventAsync(comp, "pointerdown", input => input.PointerDownAsync(press));

        private Task PointerUpAsync(IRenderedComponent<MudSlider<int>> comp, int button) =>
            NativeEventAsync(comp, "pointerup", input => input.PointerUpAsync(Release(button)));

        private Task PointerUpAsync(IRenderedComponent<MudSlider<int>> comp, PointerEventArgs release) =>
            NativeEventAsync(comp, "pointerup", input => input.PointerUpAsync(release));

        private Task PointerCancelAsync(IRenderedComponent<MudSlider<int>> comp, long pointerId) =>
            NativeEventAsync(comp, "pointercancel", input => input.PointerCancelAsync(new PointerEventArgs { PointerId = pointerId, PointerType = "touch", Button = -1, Buttons = 0 }));

        private Task InputAsync(IRenderedComponent<MudSlider<int>> comp, string value) =>
            NativeEventAsync(comp, "input", input => input.InputAsync(new ChangeEventArgs { Value = value }));

        private Task ChangeAsync(IRenderedComponent<MudSlider<int>> comp, string value) =>
            NativeEventAsync(comp, "change", input => input.ChangeAsync(new ChangeEventArgs { Value = value }));

        /// <summary>
        /// A deferred drag raises DragStart, then ValueChanged, then DragEnd, and does not end before the value is committed.
        /// </summary>
        [Test]
        public async Task DeferredDrag_RaisesDragEndAfterCommittedValue()
        {
            var comp = RenderSlider(immediate: false);

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await PointerUpAsync(comp, 0);
            _callbacks.Should().Equal(["DragStart(20)"], "the drag must not end before the change event commits the value");

            await ChangeAsync(comp, "75");

            _callbacks.Should().Equal("DragStart(20)", "ValueChanged(75)", "DragEnd(75)");
        }

        /// <summary>
        /// A deferred drag raises DragEnd only after an asynchronous ValueChanged handler completes.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task DeferredDrag_RaisesDragEndAfterAwaitedValueChanged()
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = RenderSlider(immediate: false, async v =>
            {
                Record($"ValueChanged.Begin({v})");
                await gate.Task;
                _value = v;
                Record($"ValueChanged.End({v})");
            });

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await PointerUpAsync(comp, 0);
            var change = comp.Find(SliderInput).ChangeAsync(new ChangeEventArgs { Value = "75" });

            change.IsCompleted.Should().BeFalse("ValueChanged is still awaiting the gate");
            _callbacks.Should().Equal(["DragStart(20)", "ValueChanged.Begin(75)"], "DragEnd must not be raised while ValueChanged is pending");

            gate.SetResult();
            await change.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            _callbacks.Should().Equal("DragStart(20)", "ValueChanged.Begin(75)", "ValueChanged.End(75)", "DragEnd(75)");
        }

        /// <summary>
        /// Pressing and releasing the thumb without moving it ends the drag.
        /// </summary>
        /// <remarks>
        /// The browser fires no change event when the value did not change, so the release alone must end the drag.
        /// </remarks>
        [TestCase(false)]
        [TestCase(true)]
        public async Task PressAndReleaseWithoutChange_RaisesDragEnd(bool immediate)
        {
            var comp = RenderSlider(immediate);

            await PointerDownAsync(comp, PrimaryPress);
            await PointerUpAsync(comp, 0);

            _callbacks.Should().Equal("DragStart(20)", "DragEnd(20)");
        }

        /// <summary>
        /// A deferred drag that returns to its original value before release ends the drag.
        /// </summary>
        /// <remarks>
        /// The browser fires no change event because the committed value equals the original value.
        /// </remarks>
        [Test]
        public async Task DeferredDragBackToOriginalValue_RaisesDragEnd()
        {
            var comp = RenderSlider(immediate: false);

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await InputAsync(comp, "20");
            await PointerUpAsync(comp, 0);

            _callbacks.Should().Equal("DragStart(20)", "DragEnd(20)");
        }

        /// <summary>
        /// After a deferred press and release without a change, the next drag raises its own DragStart and DragEnd.
        /// </summary>
        [Test]
        public async Task DeferredDragAfterUnchangedPress_RaisesOwnDragStart()
        {
            var comp = RenderSlider(immediate: false);

            await PointerDownAsync(comp, PrimaryPress);
            await PointerUpAsync(comp, 0);
            var firstGesture = _callbacks.ToList();

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await PointerUpAsync(comp, 0);
            await ChangeAsync(comp, "75");

            using (new AssertionScope())
            {
                firstGesture.Should().Equal(["DragStart(20)", "DragEnd(20)"], "the first gesture must be complete");
                _callbacks.Skip(firstGesture.Count).Should().Equal(["DragStart(20)", "ValueChanged(75)", "DragEnd(75)"], "the second gesture must be paired on its own");
            }
        }

        /// <summary>
        /// Disabling a slider during a deferred drag ends the drag once, after the pending value is committed.
        /// </summary>
        /// <remarks>
        /// The browser still fires the pending change event on the now disabled input, before the pointer is released.
        /// </remarks>
        [Test]
        public async Task DisableDuringDeferredDrag_RaisesSingleDragEndAfterCommittedValue()
        {
            var comp = RenderSlider(immediate: false);

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Disabled, true));
            await ChangeAsync(comp, "75");
            await PointerUpAsync(comp, 0);

            using (new AssertionScope())
            {
                _callbacks.Should().Equal("DragStart(20)", "ValueChanged(75)", "DragEnd(75)");
                _callbacks.Count(c => c.StartsWith("DragEnd", StringComparison.Ordinal)).Should().Be(1);
                _callbacks.Count(c => c.StartsWith("ValueChanged", StringComparison.Ordinal)).Should().Be(1);
            }
        }

        /// <summary>
        /// A secondary button press raises no drag callbacks, and the next primary drag is paired on its own.
        /// </summary>
        /// <remarks>
        /// The browser follows the secondary press with a contextmenu event, which the slider does not listen for.
        /// </remarks>
        [TestCase(false)]
        [TestCase(true)]
        public async Task SecondaryButtonPress_RaisesNoDragCallbacks(bool immediate)
        {
            var comp = RenderSlider(immediate);

            await PointerDownAsync(comp, SecondaryPress);
            await PointerUpAsync(comp, 2);
            var secondaryGesture = _callbacks.ToList();

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await PointerUpAsync(comp, 0);
            await ChangeAsync(comp, "75");

            using (new AssertionScope())
            {
                secondaryGesture.Should().BeEmpty("a secondary button press is not a drag");
                _callbacks.Skip(secondaryGesture.Count).Should().Equal(["DragStart(20)", "ValueChanged(75)", "DragEnd(75)"], "the primary drag must be paired on its own");
            }
        }

        /// <summary>
        /// Cancelling a deferred drag ends it and discards the pending value.
        /// </summary>
        [Test]
        public async Task DeferredDragCancel_KeepsCommittedValue()
        {
            var comp = RenderSlider(immediate: false);

            await PointerDownAsync(comp, Touch(1, 1));
            await InputAsync(comp, "75");
            await PointerCancelAsync(comp, 1);

            _callbacks.Should().Equal("DragStart(20)", "DragEnd(20)");
            comp.Find(SliderInput).GetAttribute("value").Should().Be("20");
        }

        /// <summary>
        /// Cancelling an immediate drag ends it and keeps the value already committed.
        /// </summary>
        [Test]
        public async Task ImmediateDragCancel_KeepsCommittedValue()
        {
            var comp = RenderSlider(immediate: true);

            await PointerDownAsync(comp, Touch(1, 1));
            await InputAsync(comp, "75");
            await PointerCancelAsync(comp, 1);

            _callbacks.Should().Equal("DragStart(20)", "ValueChanged(75)", "DragEnd(75)");
        }

        /// <summary>
        /// A second pointer can neither start, end nor cancel the drag of the first pointer.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public async Task SecondPointer_DoesNotTakeOverDrag(bool immediate)
        {
            var comp = RenderSlider(immediate);

            await PointerDownAsync(comp, Touch(1, 1));
            await PointerDownAsync(comp, Touch(2, 1));
            await PointerUpAsync(comp, Touch(2, 0));
            await PointerCancelAsync(comp, 2);
            _callbacks.Should().Equal(["DragStart(20)"], "only the first pointer owns the drag");

            await PointerUpAsync(comp, Touch(1, 0));

            _callbacks.Should().Equal("DragStart(20)", "DragEnd(20)");
        }

        /// <summary>
        /// Consecutive deferred drags each raise their own DragStart and DragEnd.
        /// </summary>
        [Test]
        public async Task RepeatedDeferredDrags_ArePairedEachTime()
        {
            var comp = RenderSlider(immediate: false);

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await PointerUpAsync(comp, 0);
            await ChangeAsync(comp, "75");
            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "40");
            await PointerUpAsync(comp, 0);
            await ChangeAsync(comp, "40");
            await PointerDownAsync(comp, PrimaryPress);
            await PointerUpAsync(comp, 0);

            _callbacks.Should().Equal(
                "DragStart(20)", "ValueChanged(75)", "DragEnd(75)",
                "DragStart(75)", "ValueChanged(40)", "DragEnd(40)",
                "DragStart(40)", "DragEnd(40)");
        }

        /// <summary>
        /// Changing the value with the keyboard raises ValueChanged once and no drag callbacks.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public async Task KeyboardChange_RaisesNoDragCallbacks(bool immediate)
        {
            var comp = RenderSlider(immediate);

            await InputAsync(comp, "21");
            await ChangeAsync(comp, "21");

            _callbacks.Should().Equal("ValueChanged(21)");
        }

        /// <summary>
        /// A release or cancel without a press raises no drag callbacks.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public async Task ReleaseWithoutPress_RaisesNoDragCallbacks(bool immediate)
        {
            var comp = RenderSlider(immediate);

            await PointerUpAsync(comp, 0);
            await PointerCancelAsync(comp, 1);

            _callbacks.Should().BeEmpty();
        }

        /// <summary>
        /// Renders a deferred slider whose ValueChanged handler waits for <paramref name="gate"/> before it updates the bound value.
        /// </summary>
        private IRenderedComponent<MudSlider<int>> RenderSlowSlider(TaskCompletionSource gate)
        {
            return RenderSlider(immediate: false, async v =>
            {
                Record($"ValueChanged.Begin({v})");
                await gate.Task;
                _value = v;
                Record($"ValueChanged.End({v})");
            });
        }

        /// <summary>
        /// A press during the previous drag's slow ValueChanged starts its drag only after that drag ends with the committed value, keeping its own input and release.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task NewPressDuringSlowValueChanged_StartsAfterPreviousDragEnds()
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = RenderSlowSlider(gate);

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await PointerUpAsync(comp, 0);
            var change = ChangeAsync(comp, "75");
            var press = PointerDownAsync(comp, PrimaryPress);
            var input = InputAsync(comp, "40");
            var release = PointerUpAsync(comp, 0);
            _callbacks.Should().Equal(["DragStart(20)", "ValueChanged.Begin(75)"], "the previous drag must not end before its ValueChanged completes");

            gate.SetResult();
            await Task.WhenAll(change, press, input, release).WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
            _callbacks.Should().Equal(["DragStart(20)", "ValueChanged.Begin(75)", "ValueChanged.End(75)", "DragEnd(75)", "DragStart(75)"], "the queued press starts after the previous drag ends and waits for its own change");

            await ChangeAsync(comp, "40");

            _callbacks.Should().Equal(
                "DragStart(20)", "ValueChanged.Begin(75)", "ValueChanged.End(75)", "DragEnd(75)",
                "DragStart(75)", "ValueChanged.Begin(40)", "ValueChanged.End(40)", "DragEnd(40)");
        }

        /// <summary>
        /// A press and release during the previous drag's slow ValueChanged raise their own DragStart and DragEnd after that drag ends.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task ReleaseWhilePressQueued_EndsQueuedDrag()
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = RenderSlowSlider(gate);

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await PointerUpAsync(comp, 0);
            var change = ChangeAsync(comp, "75");
            var press = PointerDownAsync(comp, PrimaryPress);
            var release = PointerUpAsync(comp, 0);

            gate.SetResult();
            await Task.WhenAll(change, press, release).WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            _callbacks.Should().Equal("DragStart(20)", "ValueChanged.Begin(75)", "ValueChanged.End(75)", "DragEnd(75)", "DragStart(75)", "DragEnd(75)");
        }

        /// <summary>
        /// Disabling a deferred drag and rendering again while its slow ValueChanged runs raises a single DragEnd after ValueChanged completes.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task DisableAndRenderDuringSlowValueChanged_RaisesSingleDragEndAfterCommit()
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = RenderSlowSlider(gate);

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            var disable = comp.SetParametersAndRenderAsync(p => p.Add(x => x.Disabled, true));
            var render = comp.SetParametersAndRenderAsync(p => p.Add(x => x.Color, Color.Secondary));
            _callbacks.Should().Equal(["DragStart(20)", "ValueChanged.Begin(75)"], "DragEnd must wait for the committed value");

            gate.SetResult();
            await Task.WhenAll(disable, render).WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            // The renderer can still be rendering after the disable, so find and dispatch on its dispatcher.
            await comp.InvokeAsync(() => ChangeAsync(comp, "75"));
            await comp.InvokeAsync(() => PointerUpAsync(comp, 0));

            _callbacks.Should().Equal("DragStart(20)", "ValueChanged.Begin(75)", "ValueChanged.End(75)", "DragEnd(75)");
        }

        /// <summary>
        /// A released deferred drag whose change never arrives is ended by the next press.
        /// </summary>
        [Test]
        public async Task ReleasedDragWithoutChange_EndsBeforeNextDrag()
        {
            var comp = RenderSlider(immediate: false);

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await PointerUpAsync(comp, 0);
            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "40");
            await PointerUpAsync(comp, 0);
            await ChangeAsync(comp, "40");

            _callbacks.Should().Equal("DragStart(20)", "DragEnd(20)", "DragStart(20)", "ValueChanged(40)", "DragEnd(40)");
        }

        /// <summary>
        /// Repeated renders of a disabled slider and the late change event raise DragEnd and ValueChanged only once.
        /// </summary>
        [Test]
        public async Task RepeatedDisabledRender_RaisesSingleDragEnd()
        {
            var comp = RenderSlider(immediate: false);

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Disabled, true));
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Color, Color.Secondary));
            await ChangeAsync(comp, "75");
            await PointerUpAsync(comp, 0);

            _callbacks.Should().Equal("DragStart(20)", "ValueChanged(75)", "DragEnd(75)");
        }

        /// <summary>
        /// Disabling a deferred drag without a pending value ends it without changing the value.
        /// </summary>
        [Test]
        public async Task DisableDuringDeferredDragWithoutInput_RaisesDragEnd()
        {
            var comp = RenderSlider(immediate: false);

            await PointerDownAsync(comp, PrimaryPress);
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Disabled, true));
            await PointerUpAsync(comp, 0);

            _callbacks.Should().Equal("DragStart(20)", "DragEnd(20)");
        }

        /// <summary>
        /// Switching to immediate updates while a released drag waits for its change still ends it after the commit.
        /// </summary>
        [Test]
        public async Task ImmediateEnabledWhileReleasedDragWaits_EndsAfterCommit()
        {
            var comp = RenderSlider(immediate: false);

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await PointerUpAsync(comp, 0);
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Immediate, true));
            await ChangeAsync(comp, "75");

            _callbacks.Should().Equal("DragStart(20)", "ValueChanged(75)", "DragEnd(75)");
        }

        /// <summary>
        /// A deferred value remains pending when immediate updates are enabled before the pointer is released.
        /// </summary>
        [Test]
        public async Task DeferredInputThenImmediateEnabled_EndsAfterChangeCommit()
        {
            var comp = RenderSlider(immediate: false);

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Immediate, true));
            await PointerUpAsync(comp, 0);
            await ChangeAsync(comp, "75");

            _callbacks.Should().Equal("DragStart(20)", "ValueChanged(75)", "DragEnd(75)");
        }

        /// <summary>
        /// Returning the thumb to the gesture's start value ends the drag even when the component value differs and no change event follows.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task DeferredReturnToOriginAfterExternalValue_EndsWithoutChange()
        {
            var comp = RenderSlider(immediate: false);

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            _value = 75;
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, 75));
            await InputAsync(comp, "20");
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Immediate, true));
            await PointerUpAsync(comp, 0);

            _callbacks.Should().Equal("DragStart(20)", "DragEnd(75)");
        }

        /// <summary>
        /// A drag that commits immediately, then returns to its start under deferred updates, ends on release without a change event.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task ImmediateThenDeferredReturnToOrigin_EndsWithoutChange()
        {
            var comp = RenderSlider(immediate: true);

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Immediate, false));
            await InputAsync(comp, "20");
            await PointerUpAsync(comp, 0);

            _callbacks.Should().Equal("DragStart(20)", "ValueChanged(75)", "DragEnd(75)");
        }

        /// <summary>
        /// A deferred drag that returns to the thumb the browser shows for an out-of-range value ends without a change event.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task DeferredReturnToClampedOrigin_EndsWithoutChange()
        {
            _value = 150;
            var comp = RenderSlider(immediate: false);

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "80");
            await InputAsync(comp, "100");
            await PointerUpAsync(comp, 0);

            _callbacks.Should().Equal("DragStart(150)", "DragEnd(150)");
        }

        /// <summary>
        /// A deferred drag that returns to the step-aligned thumb ends without a change event.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task DeferredReturnToSteppedOrigin_EndsWithoutChange()
        {
            _value = 23;
            var comp = RenderSlider(immediate: false);
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Step, 10));

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "30");
            await InputAsync(comp, "20");
            await PointerUpAsync(comp, 0);

            _callbacks.Should().Equal("DragStart(23)", "DragEnd(23)");
        }

        /// <summary>
        /// A non-positive step uses the range input's default step of 1, so returning to that thumb ends the drag.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task DeferredReturnToDefaultStepOrigin_EndsWithoutChange()
        {
            var value = 23.4;
            var log = new List<string>();
            var comp = Context.Render<MudSlider<double>>(p => p
                .Add(x => x.Min, 0d)
                .Add(x => x.Max, 100d)
                .Add(x => x.Step, 0d)
                .Add(x => x.Value, value)
                .Add(x => x.Immediate, false)
                .Add(x => x.OnDragStart, () => log.Add($"DragStart({value})"))
                .Add(x => x.OnDragEnd, () => log.Add($"DragEnd({value})")));

            await comp.Find(SliderInput).PointerDownAsync(PrimaryPress);
            await comp.Find(SliderInput).InputAsync(new ChangeEventArgs { Value = "30" });
            await comp.Find(SliderInput).InputAsync(new ChangeEventArgs { Value = "23" });
            await comp.Find(SliderInput).PointerUpAsync(Release(0));

            log.Should().Equal("DragStart(23.4)", "DragEnd(23.4)");
        }

        /// <summary>
        /// A positive step smaller than decimal precision keeps the double thumb, so returning to it ends the drag.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task DeferredReturnToTinyDoubleStepOrigin_EndsWithoutChange()
        {
            var value = 23.4;
            var log = new List<string>();
            var comp = Context.Render<MudSlider<double>>(p => p
                .Add(x => x.Min, 0d)
                .Add(x => x.Max, 100d)
                .Add(x => x.Step, 1e-30d)
                .Add(x => x.Value, value)
                .Add(x => x.Immediate, false)
                .Add(x => x.OnDragStart, () => log.Add($"DragStart({value})"))
                .Add(x => x.OnDragEnd, () => log.Add($"DragEnd({value})")));

            await comp.Find(SliderInput).PointerDownAsync(PrimaryPress);
            await comp.Find(SliderInput).InputAsync(new ChangeEventArgs { Value = "30" });
            await comp.Find(SliderInput).InputAsync(new ChangeEventArgs { Value = "23.4" });
            await comp.Find(SliderInput).PointerUpAsync(Release(0));

            log.Should().Equal("DragStart(23.4)", "DragEnd(23.4)");
        }

        /// <summary>
        /// A step or value outside decimal range still starts and ends a press that does not move.
        /// </summary>
        [TestCase(1e-28d, 50d)]
        [TestCase(1d, 1e30d)]
        [CancelAfter(10000)]
        public async Task PressWithUnrepresentableRange_RaisesDragStart(double step, double value)
        {
            var log = new List<string>();
            var comp = Context.Render<MudSlider<double>>(p => p
                .Add(x => x.Min, 0d)
                .Add(x => x.Max, value > 100d ? value : 100d)
                .Add(x => x.Step, step)
                .Add(x => x.Value, value)
                .Add(x => x.Immediate, true)
                .Add(x => x.OnDragStart, () => log.Add("DragStart"))
                .Add(x => x.OnDragEnd, () => log.Add("DragEnd")));

            await comp.Find(SliderInput).PointerDownAsync(PrimaryPress);
            await comp.Find(SliderInput).PointerUpAsync(Release(0));

            log.Should().Equal("DragStart", "DragEnd");
        }

        /// <summary>
        /// A decimal step too small for decimal division still starts and ends a press that does not move.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task PressWithTinyDecimalStep_RaisesDragStart()
        {
            var log = new List<string>();
            var comp = Context.Render<MudSlider<decimal>>(p => p
                .Add(x => x.Min, 0m)
                .Add(x => x.Max, 100m)
                .Add(x => x.Step, 0.0000000000000000000000000001m)
                .Add(x => x.Value, 100m)
                .Add(x => x.Immediate, true)
                .Add(x => x.OnDragStart, () => log.Add("DragStart"))
                .Add(x => x.OnDragEnd, () => log.Add("DragEnd")));

            await comp.Find(SliderInput).PointerDownAsync(PrimaryPress);
            await comp.Find(SliderInput).PointerUpAsync(Release(0));

            log.Should().Equal("DragStart", "DragEnd");
        }

        /// <summary>
        /// Switching to deferred updates during an immediate drag ends it on release with the value already committed.
        /// </summary>
        [Test]
        public async Task ImmediateDisabledDuringDrag_EndsOnRelease()
        {
            var comp = RenderSlider(immediate: true);

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Immediate, false));
            await PointerUpAsync(comp, 0);

            _callbacks.Should().Equal("DragStart(20)", "ValueChanged(75)", "DragEnd(75)");
        }

        /// <summary>
        /// A deferred long value keeps every digit when it is committed by the change event or by disabling the slider (#14134).
        /// </summary>
        [Test]
        public async Task DeferredDrag_CommitsExactLargeValues()
        {
            const long Min = 1000000000000000000L;
            const long Max = 1000000000000000100L;
            var values = new List<long>();
            var comp = Context.Render<MudSlider<long>>(p => p
                .Add(x => x.Min, Min)
                .Add(x => x.Max, Max)
                .Add(x => x.Step, 100L)
                .Add(x => x.Value, Min)
                .Add(x => x.Immediate, false)
                .Add(x => x.ValueChanged, v => values.Add(v)));

            await comp.Find(SliderInput).PointerDownAsync(PrimaryPress);
            await comp.Find(SliderInput).InputAsync(new ChangeEventArgs { Value = "1000000000000000100" });
            await comp.Find(SliderInput).PointerUpAsync(Release(0));
            await comp.Find(SliderInput).ChangeAsync(new ChangeEventArgs { Value = "1000000000000000100" });
            await comp.Find(SliderInput).PointerDownAsync(PrimaryPress);
            await comp.Find(SliderInput).InputAsync(new ChangeEventArgs { Value = "1000000000000000000" });
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Disabled, true));

            values.Should().Equal(Max, Min);
        }

        /// <summary>
        /// Renders an immediate slider whose OnDragStart and OnDragEnd run the supplied handlers instead of recording the callback directly.
        /// </summary>
        private IRenderedComponent<MudSlider<int>> RenderImmediateSlider(Func<Task> dragStart, Func<Task> dragEnd)
        {
            return Context.Render<MudSlider<int>>(p =>
            {
                p.Add(x => x.Value, _value);
                p.Add(x => x.Min, 0);
                p.Add(x => x.Max, 100);
                p.Add(x => x.Immediate, true);
                p.Add(x => x.ValueChanged, v =>
                {
                    _value = v;
                    Record($"ValueChanged({v})");
                });
                p.Add(x => x.OnDragStart, dragStart);
                p.Add(x => x.OnDragEnd, dragEnd);
            });
        }

        /// <summary>
        /// An immediate drag that starts during the previous drag's slow OnDragEnd raises its DragStart before its own ValueChanged.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task ImmediateDragDuringSlowDragEnd_StartsBeforeItsValueChanged()
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var ends = 0;
            var comp = RenderImmediateSlider(
                () =>
                {
                    Record($"DragStart({_value})");
                    return Task.CompletedTask;
                },
                async () =>
                {
                    Record($"DragEnd.Begin({_value})");
                    if (ends++ == 0)
                    {
                        await gate.Task;
                    }

                    Record($"DragEnd.End({_value})");
                });

            await PointerDownAsync(comp, PrimaryPress);
            await InputAsync(comp, "75");
            await ChangeAsync(comp, "75");
            var release = PointerUpAsync(comp, 0);
            var press = PointerDownAsync(comp, PrimaryPress);
            var input = InputAsync(comp, "40");
            var change = ChangeAsync(comp, "40");
            var secondRelease = PointerUpAsync(comp, 0);
            _callbacks.Should().Equal(["DragStart(20)", "ValueChanged(75)", "DragEnd.Begin(75)"], "the next drag's events must wait for the previous drag to end");

            gate.SetResult();
            await Task.WhenAll(release, press, input, change, secondRelease).WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            _callbacks.Should().Equal(
                "DragStart(20)", "ValueChanged(75)", "DragEnd.Begin(75)", "DragEnd.End(75)",
                "DragStart(75)", "ValueChanged(40)", "DragEnd.Begin(40)", "DragEnd.End(40)");
        }

        /// <summary>
        /// The change event of an immediate drag whose slow OnDragStart is still running doesn't revert the newer value of the next drag.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task ImmediateDragDuringSlowDragStart_KeepsNewerValue()
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var starts = 0;
            var comp = RenderImmediateSlider(
                async () =>
                {
                    Record($"DragStart.Begin({_value})");
                    if (starts++ == 0)
                    {
                        await gate.Task;
                    }

                    Record($"DragStart.End({_value})");
                },
                () =>
                {
                    Record($"DragEnd({_value})");
                    return Task.CompletedTask;
                });

            var press = PointerDownAsync(comp, PrimaryPress);
            var input = InputAsync(comp, "75");
            var change = ChangeAsync(comp, "75");
            var release = PointerUpAsync(comp, 0);
            var secondPress = PointerDownAsync(comp, PrimaryPress);
            var secondInput = InputAsync(comp, "40");
            _callbacks.Should().Equal(["DragStart.Begin(20)"], "the drag's value must not change before its DragStart completes");

            gate.SetResult();
            await Task.WhenAll(press, input, change, release, secondPress, secondInput).WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            using (new AssertionScope())
            {
                _callbacks.Should().Equal(
                    "DragStart.Begin(20)", "DragStart.End(20)", "ValueChanged(75)", "DragEnd(75)",
                    "DragStart.Begin(75)", "DragStart.End(75)", "ValueChanged(40)");
                _value.Should().Be(40, "the newer drag holds the thumb at 40");
            }
        }

        /// <summary>
        /// An immediate drag released while its slow ValueChanged runs raises DragEnd after ValueChanged completes.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task ImmediateReleaseDuringSlowValueChanged_RaisesDragEndAfterCommit()
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = RenderSlider(immediate: true, async v =>
            {
                Record($"ValueChanged.Begin({v})");
                await gate.Task;
                _value = v;
                Record($"ValueChanged.End({v})");
            });

            await PointerDownAsync(comp, PrimaryPress);
            var input = InputAsync(comp, "75");
            var release = PointerUpAsync(comp, 0);
            _callbacks.Should().Equal(["DragStart(20)", "ValueChanged.Begin(75)"], "the drag must not end while its value is still being committed");

            gate.SetResult();
            await Task.WhenAll(input, release).WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            _callbacks.Should().Equal("DragStart(20)", "ValueChanged.Begin(75)", "ValueChanged.End(75)", "DragEnd(75)");
        }

        /// <summary>
        /// An awaited OnDragEnd that writes a different value keeps that value when change repeats the thumb value.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task ImmediateDragEnd_AwaitedResetSurvivesChange()
        {
            var comp = Context.Render<AwaitedDragEndReset>();
            var input = comp.Find(SliderInput);

            await input.PointerDownAsync(PrimaryPress);
            await input.InputAsync(new ChangeEventArgs { Value = "75" });
            var release = input.PointerUpAsync(Release(0));
            comp.Instance.Log.Should().Equal("DragStart(20)", "ValueChanged(75)", "DragEnd(75)");

            comp.Instance.Gate.SetResult();
            await release.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
            input = comp.Find(SliderInput);
            await input.ChangeAsync(new ChangeEventArgs { Value = "75" });

            comp.Instance.Log.Should().Equal("DragStart(20)", "ValueChanged(75)", "DragEnd(75)", "Reset(20)");
            comp.Instance.Value.Should().Be(20);
            input.GetAttribute("value").Should().Be("20");
        }

        /// <summary>
        /// Parent that snaps the slider back to 20 after OnDragEnd has yielded.
        /// </summary>
        private sealed class AwaitedDragEndReset : ComponentBase
        {
            public int Value { get; private set; } = 20;

            public List<string> Log { get; } = [];

            public TaskCompletionSource Gate { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

            protected override void BuildRenderTree(RenderTreeBuilder builder)
            {
                builder.OpenComponent<MudSlider<int>>(0);
                builder.AddComponentParameter(1, nameof(MudSlider<int>.Value), Value);
                builder.AddComponentParameter(2, nameof(MudSlider<int>.Min), 0);
                builder.AddComponentParameter(3, nameof(MudSlider<int>.Max), 100);
                builder.AddComponentParameter(4, nameof(MudSlider<int>.Immediate), true);
                builder.AddComponentParameter(5, nameof(MudSlider<int>.ValueChanged), EventCallback.Factory.Create<int>(this, v =>
                {
                    Value = v;
                    Log.Add($"ValueChanged({v})");
                }));
                builder.AddComponentParameter(6, nameof(MudSlider<int>.OnDragStart), EventCallback.Factory.Create(this, () => Log.Add($"DragStart({Value})")));
                builder.AddComponentParameter(7, nameof(MudSlider<int>.OnDragEnd), EventCallback.Factory.Create(this, async () =>
                {
                    Log.Add($"DragEnd({Value})");
                    await Gate.Task;
                    Value = 20;
                    Log.Add("Reset(20)");
                }));
                builder.CloseComponent();
            }
        }
    }
}
