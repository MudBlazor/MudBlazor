using System.Globalization;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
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
            Assert.True(dragging);
            await slider.PointerUpAsync();
            Assert.False(dragging);

            dragging = null;
            await slider.PointerDownAsync();
            await slider.PointerCancelAsync();
            Assert.False(dragging);

            dragging = null;
            comp.Render(p =>
            {
                p.Add(x => x.Immediate, false);
            });
            await slider.PointerDownAsync();
            Assert.True(dragging);
            await slider.PointerCancelAsync();
            Assert.False(dragging);

            dragging = null;
            await slider.PointerDownAsync();
            Assert.True(dragging);
            comp.Render(p =>
            {
                p.Add(x => x.Disabled, true);
            });
            Assert.False(dragging);

            var touched = false;
            comp = Context.Render<MudSlider<int>>(x =>
            {
                x.Add(p => p.OnDragStart, () => touched = true);
                x.Add(p => p.OnDragEnd, () => touched = true);
                x.Add(p => p.Disabled, true);
            });

            slider = comp.Find(".mud-slider-input");
            await slider.PointerDownAsync();
            Assert.False(touched);
            await slider.PointerUpAsync();
            Assert.False(touched);
            await slider.PointerCancelAsync();
            Assert.False(touched);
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

    }
}
