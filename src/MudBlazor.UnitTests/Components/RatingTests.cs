using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Extensions;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
#nullable enable
    [TestFixture]
    public class RatingTests : BunitTest
    {
        /// <summary>
        /// Click should change selected value
        /// </summary>
        [Test]
        public async Task RatingTest1()
        {
            var comp = Context.Render<MudRating>();
            // select elements needed for the test
            IReadOnlyList<IElement> RatingItemsSpans() => comp.FindAll("span.mud-rating-item");
            IReadOnlyList<IElement> Inputs() => comp.FindAll("input[type=\"radio\"].mud-rating-input");
            // check initial state
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(0);
            RatingItemsSpans().Count.Should().Be(5);
            Inputs().Count.Should().Be(5);

            // click first rating item
            await RatingItemsSpans()[0].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(1);

            // click 2nd rating item
            await RatingItemsSpans()[1].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(2);

            // click 3rd rating item
            await RatingItemsSpans()[2].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(3);

            // click 4th rating item
            await RatingItemsSpans()[3].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(4);

            // click 5th rating item
            await RatingItemsSpans()[4].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(5);

            await RatingItemsSpans()[1].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(2);
        }

        /// <summary>
        /// Click already selected item should change selected value to 0
        /// </summary>
        [Test]
        public async Task RatingTest2()
        {
            var comp = Context.Render<MudRating>();
            // select elements needed for the test
            IReadOnlyList<IElement> RatingItemsSpans() => comp.FindAll("span.mud-rating-item");
            // check initial state
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(0);
            RatingItemsSpans().Count.Should().Be(5);

            // click 2nd rating item
            await RatingItemsSpans()[1].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(2);

            // click 2nd rating item
            await RatingItemsSpans()[1].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(0);

            // click 2nd rating item
            await RatingItemsSpans()[1].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(2);

            // click first rating item
            await RatingItemsSpans()[0].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(1);

            // click first rating item
            await RatingItemsSpans()[0].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(0);

            // click first rating item
            await RatingItemsSpans()[0].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(1);
        }

        /// <summary>
        /// Initialized selected value by parameter should equal component selected value
        /// </summary>
        [Test]
        public void RatingTest3()
        {
            var comp = Context.Render<MudRating>(parameters => parameters
                .Add(p => p.SelectedValue, 3));
            // print the generated html
            // check initial state
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(3);
        }

        /// <summary>
        /// Click disabled component don't change SelectedValue
        /// </summary>
        [Test]
        public async Task RatingTest4()
        {
            var comp = Context.Render<MudRating>(parameters => parameters
                .Add(p => p.Disabled, true)
                .Add(p => p.SelectedValue, 2));
            // print the generated html
            // select elements needed for the test
            IReadOnlyList<IElement> RatingItemsSpans() => comp.FindAll("span.mud-rating-item");
            // check initial state
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(2);
            RatingItemsSpans().Count.Should().Be(5);

            // click first rating item
            await RatingItemsSpans()[0].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(2);

            // click 2nd rating item
            await RatingItemsSpans()[1].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(2);

            // click 3rd rating item
            await RatingItemsSpans()[2].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(2);

            // click 4th rating item
            await RatingItemsSpans()[3].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(2);

            // click 5th rating item
            await RatingItemsSpans()[4].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(2);
        }

        /// <summary>
        /// Initialized MaxValue by parameter should equal rating items count.
        /// </summary>
        [Test]
        public async Task RatingTest5()
        {
            var comp = Context.Render<MudRating>(parameters => parameters
                .Add(p => p.MaxValue, 12));
            // print the generated html
            // select elements needed for the test
            IReadOnlyList<IElement> RatingItemsSpans() => comp.FindAll("span.mud-rating-item");
            // check initial state
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(0);
            RatingItemsSpans().Count.Should().Be(12);

            await comp.Instance.HandleItemHoveredAsync(6);
            comp.Instance.HoveredValue.Should().Be(6);
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(0);
            comp.Instance.IsRatingHover.Should().Be(true);
        }

        /// <summary>
        /// Initialized EmptyIconColor and FullIconColor by parameter should have the correct colors set.
        /// </summary>
        [Test]
        public async Task RatingTestIconColors()
        {
            var comp = Context.Render<MudRating>(parameters => parameters
                .Add(p => p.SelectedValue, 2)
                .Add(p => p.EmptyIconColor, Color.Tertiary)
                .Add(p => p.FullIconColor, Color.Primary));

            // Select elements needed for the test
            IReadOnlyList<IElement> SvgColors() => comp.FindAll("svg.mud-icon-root");
            IReadOnlyList<IElement> RatingItemsSpans() => comp.FindAll("span.mud-rating-item");

            // Check initial state
            SvgColors()[0].ClassName.Should().Contain("mud-primary-text");
            SvgColors()[1].ClassName.Should().Contain("mud-primary-text");
            SvgColors()[2].ClassName.Should().Contain("mud-tertiary-text");
            SvgColors()[3].ClassName.Should().Contain("mud-tertiary-text");
            SvgColors()[4].ClassName.Should().Contain("mud-tertiary-text");

            comp.Instance.GetState(x => x.SelectedValue).Should().Be(2);
            await RatingItemsSpans()[0].ClickAsync();
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(1);

            SvgColors()[0].ClassName.Should().Contain("mud-primary-text");
            SvgColors()[1].ClassName.Should().Contain("mud-tertiary-text");
            SvgColors()[2].ClassName.Should().Contain("mud-tertiary-text");
            SvgColors()[3].ClassName.Should().Contain("mud-tertiary-text");
            SvgColors()[4].ClassName.Should().Contain("mud-tertiary-text");

            RatingItemsSpans()[2].PointerOver();
            comp.Instance.HoveredValue.Should().Be(3);
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(1);
            comp.Instance.IsRatingHover.Should().Be(true);

            SvgColors()[0].ClassName.Should().Contain("mud-primary-text");
            SvgColors()[1].ClassName.Should().Contain("mud-primary-text");
            SvgColors()[2].ClassName.Should().Contain("mud-primary-text");
            SvgColors()[3].ClassName.Should().Contain("mud-tertiary-text");
            SvgColors()[4].ClassName.Should().Contain("mud-tertiary-text");
            RatingItemsSpans()[2].ClassName.Should().Contain("mud-rating-item-active");

            RatingItemsSpans()[2].PointerOut();

            await RatingItemsSpans()[4].ClickAsync();
            RatingItemsSpans()[1].PointerOver();
            comp.Instance.HoveredValue.Should().Be(2);
            comp.Instance.GetState(x => x.SelectedValue).Should().Be(5);
            comp.Instance.IsRatingHover.Should().Be(true);

            SvgColors()[0].ClassName.Should().Contain("mud-primary-text");
            SvgColors()[1].ClassName.Should().Contain("mud-primary-text");
            SvgColors()[2].ClassName.Should().Contain("mud-tertiary-text");
            SvgColors()[3].ClassName.Should().Contain("mud-tertiary-text");
            SvgColors()[4].ClassName.Should().Contain("mud-tertiary-text");
            RatingItemsSpans()[1].ClassName.Should().Contain("mud-rating-item-active");

            RatingItemsSpans()[1].PointerOut();
        }

        [Test]
        public async Task Rating_RippleOffByDefault()
        {
            var comp = Context.Render<MudRating>();
            IReadOnlyList<IElement> RatingItemsSpans() => comp.FindAll("span.mud-rating-item");

            RatingItemsSpans()[0].ClassName.Should().NotContain("mud-ripple");

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Ripple, true));
            RatingItemsSpans()[0].ClassName.Should().Contain("mud-ripple");
        }

        [Test]
        public async Task Rating_RippleClass_SuppressedWhenReadOnly()
        {
            var comp = Context.Render<MudRating>(parameters => parameters.Add(p => p.Ripple, true));
            IReadOnlyList<IElement> RatingItemsSpans() => comp.FindAll("span.mud-rating-item");

            RatingItemsSpans()[0].ClassName.Should().Contain("mud-ripple");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Ripple, true)
                .Add(p => p.ReadOnly, true));
            RatingItemsSpans()[0].ClassName.Should().NotContain("mud-ripple");
        }

        [Test]
        public async Task Rating_RootGetsReadOnlyClassWhenReadOnly()
        {
            var comp = Context.Render<MudRating>();
            comp.Find("span.mud-rating-root").ClassName.Should().NotContain("mud-readonly");

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ReadOnly, true));
            comp.Find("span.mud-rating-root").ClassName.Should().Contain("mud-readonly");
        }

        [Test]
        public void Rating_ReadOnly_DoesNotActivateItemOnHover()
        {
            var comp = Context.Render<MudRating>(parameters => parameters.Add(p => p.ReadOnly, true));
            IReadOnlyList<IElement> RatingItemsSpans() => comp.FindAll("span.mud-rating-item");

            RatingItemsSpans()[2].PointerOver();
            comp.Instance.HoveredValue.Should().BeNull();
            RatingItemsSpans()[2].ClassName.Should().NotContain("mud-rating-item-active");
        }

        /// <summary>
        /// A rating that stops accepting votes after a click shows its value instead of the hovered stars.
        /// </summary>
        [TestCase(true, false)]
        [TestCase(false, true)]
        public async Task Rating_ReadOnlyOrDisabledAfterClick_ClearsHover(bool readOnly, bool disabled)
        {
            var hoveredValues = new List<int?>();
            IRenderedComponent<MudRating> comp = null!;
            comp = Context.Render<MudRating>(parameters => parameters
                .Add(p => p.HoveredValueChanged, value => hoveredValues.Add(value))
                .Add(p => p.SelectedValueChanged, _ => comp.SetParametersAndRenderAsync(rated => rated
                    .Add(p => p.SelectedValue, 2)
                    .Add(p => p.ReadOnly, readOnly)
                    .Add(p => p.Disabled, disabled))));
            IElement FifthStar() => comp.FindAll("span.mud-rating-item")[4];
            int FullStars() => comp.FindComponents<MudRatingItem>().Count(item => item.Instance.ItemIcon == Icons.Material.Filled.Star);

            await FifthStar().PointerOverAsync(new PointerEventArgs());
            FullStars().Should().Be(5);

            await FifthStar().ClickAsync();
            FullStars().Should().Be(2);
            hoveredValues.Should().Equal(5, null);

            await FifthStar().PointerOutAsync(new PointerEventArgs());
            FullStars().Should().Be(2);
            hoveredValues.Should().Equal(5, null);
        }

        /// <summary>
        /// A hovered star shrinks back when the rating stops accepting votes without a click.
        /// </summary>
        [TestCase(true, false)]
        [TestCase(false, true)]
        public async Task Rating_ReadOnlyOrDisabledWhileHovered_DeactivatesItem(bool readOnly, bool disabled)
        {
            var comp = Context.Render<MudRating>();
            IElement FifthStar() => comp.FindAll("span.mud-rating-item")[4];

            await FifthStar().PointerOverAsync(new PointerEventArgs());
            FifthStar().ClassName.Should().Contain("mud-rating-item-active");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.ReadOnly, readOnly)
                .Add(p => p.Disabled, disabled));
            FifthStar().ClassName.Should().NotContain("mud-rating-item-active");
        }

        [Test]
        public async Task Rating_KeyboardNavigation()
        {
            var comp = Context.Render<MudRating>(parameters => parameters
                .Add(p => p.MaxValue, 12));
            var item = comp.FindComponent<MudRatingItem>();
            // print the generated html

            await comp.InvokeAsync(() => item.Instance.HandlePointerOutAsync(new PointerEventArgs()));
            await comp.InvokeAsync(() => item.Instance.HandlePointerOverAsync(new PointerEventArgs()));

            await comp.InvokeAsync(() => comp.Instance.SetHoveredValueAsync(15));
            await comp.InvokeAsync(() => item.Instance.SelectIcon());
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SelectedValue, 12));
            await comp.InvokeAsync(() => comp.Instance.SetHoveredValueAsync(0));
            await comp.InvokeAsync(() => item.Instance.SelectIcon());
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SelectedValue, 0));

            await comp.InvokeAsync(() => comp.Instance.HandleKeyDownAsync(new KeyboardEventArgs { Key = "ArrowRight", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.Instance.GetState(x => x.SelectedValue).Should().Be(1));

            await comp.InvokeAsync(() => comp.Instance.HandleKeyDownAsync(new KeyboardEventArgs { Key = "ArrowLeft", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.Instance.GetState(x => x.SelectedValue).Should().Be(0));
            //ArrowLeft should not decrease when the value is 0
            await comp.InvokeAsync(() => comp.Instance.HandleKeyDownAsync(new KeyboardEventArgs { Key = "ArrowLeft", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.Instance.GetState(x => x.SelectedValue).Should().Be(0));

            await comp.InvokeAsync(() => comp.Instance.HandleKeyDownAsync(new KeyboardEventArgs { Key = "ArrowRight", ShiftKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.Instance.GetState(x => x.SelectedValue).Should().Be(12));
            //Shift+ArrowKey should not go beyond the max value
            await comp.InvokeAsync(() => comp.Instance.HandleKeyDownAsync(new KeyboardEventArgs { Key = "ArrowRight", ShiftKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.Instance.GetState(x => x.SelectedValue).Should().Be(12));

            await comp.InvokeAsync(() => comp.Instance.HandleKeyDownAsync(new KeyboardEventArgs { Key = "ArrowLeft", ShiftKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.Instance.GetState(x => x.SelectedValue).Should().Be(0));

            await comp.InvokeAsync(() => comp.Instance.HandleKeyDownAsync(new KeyboardEventArgs { Key = "ArrowLeft", ShiftKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.Instance.GetState(x => x.SelectedValue).Should().Be(0));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Disabled, true));
            await comp.InvokeAsync(() => comp.Instance.HandleKeyDownAsync(new KeyboardEventArgs { Key = "ArrowRight", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.Instance.GetState(x => x.SelectedValue).Should().Be(0));

            await comp.InvokeAsync(() => item.Instance.HandlePointerOutAsync(new PointerEventArgs()));
            await comp.InvokeAsync(() => item.Instance.HandlePointerOverAsync(new PointerEventArgs()));
        }

        /// <summary>
        /// The arrow key pointing toward the higher stars raises the rating, which in RTL is ArrowLeft.
        /// </summary>
        [TestCase(false, "ArrowRight", false, 3)]
        [TestCase(false, "ArrowLeft", false, 1)]
        [TestCase(false, "ArrowRight", true, 5)]
        [TestCase(false, "ArrowLeft", true, 0)]
        [TestCase(true, "ArrowRight", false, 1)]
        [TestCase(true, "ArrowLeft", false, 3)]
        [TestCase(true, "ArrowRight", true, 0)]
        [TestCase(true, "ArrowLeft", true, 5)]
        public async Task Rating_ArrowKeys_FollowLayoutDirection(bool rightToLeft, string key, bool shift, int expectedValue)
        {
            var comp = Context.Render<MudRating>(parameters => parameters
                .AddCascadingValue("RightToLeft", rightToLeft)
                .Add(x => x.SelectedValue, 2));

            await comp.Find("span[role=radiogroup]").KeyDownAsync(new KeyboardEventArgs { Key = key, ShiftKey = shift });

            comp.Instance.GetState(x => x.SelectedValue).Should().Be(expectedValue);
        }

        /// <summary>
        /// The rating group is named and its radios drop the unsupported aria-readonly.
        /// </summary>
        [Test]
        public void Rating_ShouldExposeAccessibleNameAndValidRadioAttributes()
        {
            var comp = Context.Render<MudRating>();

            comp.Find("span.mud-rating-root").GetAttribute("aria-label").Should().Be("Rating");
            // aria-readonly is not supported on the radio role; it lives on the radiogroup instead.
            comp.FindAll("input.mud-rating-input").Should().OnlyContain(input => !input.HasAttribute("aria-readonly"));
            comp.Find("span.mud-rating-root").GetAttribute("aria-readonly").Should().Be("false");
        }

        /// <summary>
        /// A user-supplied aria-label replaces the default rating name.
        /// </summary>
        [Test]
        public void Rating_ShouldAllowUserAriaLabelOverride()
        {
            var comp = Context.Render<MudRating>(parameters => parameters.AddUnmatched("aria-label", "Quality"));

            comp.Find("span.mud-rating-root").GetAttribute("aria-label").Should().Be("Quality");
        }
    }
}
