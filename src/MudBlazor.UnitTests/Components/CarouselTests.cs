using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Time.Testing;
using MudBlazor.UnitTests.TestComponents.Carousel;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class CarouselTests : BunitTest
    {
        /// <summary>
        /// Opposite horizontal swipes move forward and back, with mirrored slide animations in RTL.
        /// </summary>
        [TestCase(false, 100, "")]
        [TestCase(true, 300, "-rtl")]
        public async Task Swipe_MirrorsSlideDirection(bool rtl, int end, string suffix)
        {
            var comp = Context.Render<CarouselTest>(p => p.AddCascadingValue("RightToLeft", rtl));
            await comp.Find(".mud-carousel-swipe").PointerDownAsync(new PointerEventArgs { ClientX = 200 });
            await comp.Find(".mud-carousel-swipe").PointerUpAsync(new PointerEventArgs { ClientX = end });

            comp.Instance.SelectedIndex.Should().Be(1);
            comp.Find($".fake-class-item1.mud-carousel-transition-slide-next{suffix}-exit");
            comp.Find($".fake-class-item2.mud-carousel-transition-slide-next{suffix}-enter");

            await comp.Find(".mud-carousel-swipe").PointerDownAsync(new PointerEventArgs { ClientX = end });
            await comp.Find(".mud-carousel-swipe").PointerUpAsync(new PointerEventArgs { ClientX = 200 });

            comp.Instance.SelectedIndex.Should().Be(0);
            comp.Find($".fake-class-item2.mud-carousel-transition-slide-prev{suffix}-exit");
            comp.Find($".fake-class-item1.mud-carousel-transition-slide-prev{suffix}-enter");
        }

        /// <summary>
        /// Pausing a carousel cancels its scheduled advance and resuming starts a fresh interval.
        /// </summary>
        [Test]
        public async Task AutoCycle_PauseAndResume()
        {
            var clock = Context.AddFakeTimeProvider();
            var interval = TimeSpan.FromSeconds(5);
            var comp = Context.Render<MudCarousel<string>>(p => p
                .Add(x => x.ItemsSource, new[] { "First", "Second" })
                .Add(x => x.AutoCycleTime, interval)
                .Add(x => x.AutoCycle, true));

            await comp.InvokeAsync(() => clock.Advance(TimeSpan.FromSeconds(2)));
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.AutoCycle, false));
            await comp.InvokeAsync(() => clock.Advance(interval));
            comp.Instance.SelectedIndex.Should().Be(0);

            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.AutoCycle, true));
            var lastMillisecond = TimeSpan.FromMilliseconds(1);
            await comp.InvokeAsync(() => clock.Advance(interval - lastMillisecond));
            comp.Instance.SelectedIndex.Should().Be(0);

            await comp.InvokeAsync(() => clock.Advance(lastMillisecond));
            await comp.WaitForAssertionAsync(() => comp.Instance.SelectedIndex.Should().Be(1));
        }

        /// <summary>
        /// Default Carousel, with three pages.
        /// Testing if selection is sync with move commands.
        /// </summary>
        [Test]
        public async Task CarouselTest1()
        {
            var comp = Context.Render<CarouselTest>();
            // print the generated html
            // select elements needed for the test
            var carouselComponent = comp.FindComponent<MudCarousel<object>>();
            var carousel = carouselComponent.Instance;
            // validating some renders
            carousel.Should().NotBeNull();
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-carousel-item").Count.Should().Be(1));
            comp.FindAll("div.fake-class-item1").Count.Should().Be(1);
            comp.FindAll("div.fake-class-item2").Count.Should().Be(0);
            comp.FindAll("div.fake-class-item3").Count.Should().Be(0);
            comp.FindAll("button.mud-icon-button").Count.Should().Be(5); //left + right + 3 pages
            carousel.LastContainer.Should().BeNull();
            // changing current index from 0 to 1
            carousel.SelectedIndex.Should().Be(0);
            carousel.SelectedContainer.Should().Be(carousel.Items[0]);
            var last = carousel.SelectedContainer;
            await comp.InvokeAsync(() => carousel.Next());
            carousel.SelectedIndex.Should().Be(1);
            carousel.SelectedContainer.Should().Be(carousel.Items[1]);
            carousel.SelectedItem.Should().Be(carousel.Items[1]);
            carousel.LastContainer.Should().Be(last);
            comp.FindAll("div.fake-class-item1").Count.Should().Be(1); //last item continues on DOM because it need's to act with transition effect
            comp.FindAll("div.fake-class-item2").Count.Should().Be(1);
            comp.FindAll("div.fake-class-item3").Count.Should().Be(0);
            // changing current index from 1 to 0
            last = carousel.SelectedContainer;
            await comp.InvokeAsync(() => carousel.Previous());
            carousel.SelectedIndex.Should().Be(0);
            carousel.SelectedContainer.Should().Be(carousel.Items[0]);
            carousel.SelectedItem.Should().Be(carousel.Items[0]);
            carousel.LastContainer.Should().Be(last);
            comp.FindAll("div.fake-class-item1").Count.Should().Be(1);
            comp.FindAll("div.fake-class-item2").Count.Should().Be(1);
            comp.FindAll("div.fake-class-item3").Count.Should().Be(0);
            // changing current index from 0 to 2 with MoveTo()
            last = carousel.SelectedContainer;
            await comp.InvokeAsync(() => carousel.MoveTo(2));
            carousel.SelectedIndex.Should().Be(2);
            carousel.SelectedContainer.Should().Be(carousel.Items[2]);
            carousel.SelectedItem.Should().Be(carousel.Items[2]);
            carousel.LastContainer.Should().Be(last);
            comp.FindAll("div.fake-class-item1").Count.Should().Be(1);
            comp.FindAll("div.fake-class-item2").Count.Should().Be(0);
            comp.FindAll("div.fake-class-item3").Count.Should().Be(1);
            // changing current index from 2 to 0 with Next()
            last = carousel.SelectedContainer;
            await comp.InvokeAsync(() => carousel.Next());
            carousel.SelectedIndex.Should().Be(0);
            carousel.SelectedContainer.Should().Be(carousel.Items[0]);
            carousel.SelectedItem.Should().Be(carousel.Items[0]);
            carousel.LastContainer.Should().Be(last);
            comp.FindAll("div.fake-class-item1").Count.Should().Be(1);
            comp.FindAll("div.fake-class-item2").Count.Should().Be(0);
            comp.FindAll("div.fake-class-item3").Count.Should().Be(1);
            // changing current index from 0 to 2 with Previous()
            last = carousel.SelectedContainer;
            await comp.InvokeAsync(() => carousel.Previous());
            carousel.SelectedIndex.Should().Be(2);
            carousel.SelectedContainer.Should().Be(carousel.Items[2]);
            carousel.SelectedItem.Should().Be(carousel.Items[2]);
            carousel.LastContainer.Should().Be(last);
            comp.FindAll("div.fake-class-item1").Count.Should().Be(1);
            comp.FindAll("div.fake-class-item2").Count.Should().Be(0);
            comp.FindAll("div.fake-class-item3").Count.Should().Be(1);
            // changing current index from 1 to 2 with Next() - rendering test
            await comp.InvokeAsync(() => carousel.MoveTo(1)); //positioning only
            carousel.SelectedIndex.Should().Be(1);
            carousel.SelectedContainer.Should().Be(carousel.Items[1]);
            carousel.SelectedItem.Should().Be(carousel.Items[1]);
            await comp.InvokeAsync(() => carousel.Next()); //positioning only
            carousel.SelectedIndex.Should().Be(2);
            carousel.SelectedContainer.Should().Be(carousel.Items[2]);
            carousel.SelectedItem.Should().Be(carousel.Items[2]);
            comp.FindAll("div.fake-class-item1").Count.Should().Be(0);
            comp.FindAll("div.fake-class-item2").Count.Should().Be(1);
            comp.FindAll("div.fake-class-item3").Count.Should().Be(1);
            // Forcing SelectedIndex value by setter (for binding purposes)
            last = carousel.SelectedContainer;
            await carouselComponent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SelectedIndex, 0));
            carousel.SelectedIndex.Should().Be(0);
            carousel.SelectedContainer.Should().Be(carousel.Items[0]);
            carousel.SelectedItem.Should().Be(carousel.Items[0]);
            carousel.LastContainer.Should().Be(last);
            comp.FindAll("div.fake-class-item1").Count.Should().Be(1);
            comp.FindAll("div.fake-class-item2").Count.Should().Be(0);
            comp.FindAll("div.fake-class-item3").Count.Should().Be(1);
            // Swipe from right to left
            last = carousel.SelectedContainer;
            var swipe = comp.Find("div.mud-carousel-swipe");
            await swipe.PointerDownAsync(new PointerEventArgs { ClientY = 0, ClientX = 150 });
            await swipe.PointerUpAsync(new PointerEventArgs { ClientY = 0, ClientX = 20 });
            carousel.SelectedIndex.Should().Be(1);
            carousel.SelectedContainer.Should().Be(carousel.Items[1]);
            carousel.SelectedItem.Should().Be(carousel.Items[1]);
            carousel.LastContainer.Should().Be(last);
            comp.FindAll("div.fake-class-item1").Count.Should().Be(1);
            comp.FindAll("div.fake-class-item2").Count.Should().Be(1);
            comp.FindAll("div.fake-class-item3").Count.Should().Be(0);
            // Swipe from left to right
            last = carousel.SelectedContainer;
            await swipe.PointerDownAsync(new PointerEventArgs { ClientY = 0, ClientX = 20 });
            await swipe.PointerUpAsync(new PointerEventArgs { ClientY = 0, ClientX = 150 });
            carousel.SelectedIndex.Should().Be(0);
            carousel.SelectedContainer.Should().Be(carousel.Items[0]);
            carousel.SelectedItem.Should().Be(carousel.Items[0]);
            carousel.LastContainer.Should().Be(last);
            comp.FindAll("div.fake-class-item1").Count.Should().Be(1);
            comp.FindAll("div.fake-class-item2").Count.Should().Be(1);
            comp.FindAll("div.fake-class-item3").Count.Should().Be(0);
        }

        /// <summary>
        /// Default navigation controls follow the natural document tab order (#13975).
        /// </summary>
        [Test]
        public async Task Carousel_DefaultControls_UseNaturalTabOrder()
        {
            var comp = Context.Render<MudCarousel<object>>(parameters => parameters
                .Add(p => p.AutoCycle, false));

            await comp.InvokeAsync(() => comp.Instance.AddItem(Context.Render<MudCarouselItem>().Instance));
            await comp.InvokeAsync(() => comp.Instance.AddItem(Context.Render<MudCarouselItem>().Instance));

            foreach (var button in comp.FindAll("button.mud-icon-button"))
            {
                button.HasAttribute("tabindex").Should().BeFalse();
            }
        }

        /// <summary>
        /// Custom navigation controls use native button semantics (#13975).
        /// </summary>
        [Test]
        public async Task Carousel_CustomControls_ExposeButtonSemantics()
        {
            RenderFragment previousTemplate = builder => builder.AddContent(0, "Previous");
            RenderFragment nextTemplate = builder => builder.AddContent(0, "Next");
            RenderFragment<bool> bulletTemplate = isSelected => builder => builder.AddContent(0, isSelected ? "Selected" : "Not selected");
            var comp = Context.Render<MudCarousel<object>>(parameters => parameters
                .Add(p => p.AutoCycle, false)
                .Add(p => p.NavigationButtonsClass, "custom-navigation")
                .Add(p => p.BulletsClass, "custom-bullet")
                .Add(p => p.PreviousButtonTemplate, previousTemplate)
                .Add(p => p.NextButtonTemplate, nextTemplate)
                .Add(p => p.BulletTemplate, bulletTemplate));

            await comp.InvokeAsync(() => comp.Instance.AddItem(Context.Render<MudCarouselItem>().Instance));
            await comp.InvokeAsync(() => comp.Instance.AddItem(Context.Render<MudCarouselItem>().Instance));

            var controls = comp.FindAll(".custom-navigation, .custom-bullet");
            controls.Should().HaveCount(4);
            foreach (var control in controls)
            {
                control.TagName.Should().Be("BUTTON");
                control.GetAttribute("type").Should().Be("button");
                control.HasAttribute("tabindex").Should().BeFalse();
                control.GetAttribute("aria-label").Should().NotBeNullOrEmpty();
                control.ClassList.Should().Contain("mud-carousel-custom-button");
                control.ClassList.Should().Contain("mud-carousel-controls");
                control.GetAttribute("style").Should().BeNull();
            }
        }

        /// <summary>
        /// Carousel controls are styled with CSS classes instead of inline styles, so a strict Content Security Policy can be used (#4529).
        /// </summary>
        [Test]
        public void CarouselControlsUseCssClassesInsteadOfInlineStyles()
        {
            var comp = Context.Render<CarouselTest>();

            var buttons = comp.FindAll("button.mud-icon-button");
            buttons.Count.Should().Be(5); // left + right + 3 bullets
            foreach (var button in buttons)
            {
                button.ClassList.Should().Contain("mud-carousel-control");
                button.GetAttribute("style").Should().BeNull();
            }

            var controls = comp.Find("div.mud-carousel-controls");
            controls.GetAttribute("style").Should().BeNull();
        }

        /// <summary>
        /// Testing some parameters
        /// </summary>
        [Test]
        public async Task Carousel_RenderingOptions()
        {
            var comp = Context.Render<MudCarousel<object>>();
            // print the generated html
            comp.FindAll("button.mud-icon-button").Count.Should().Be(2); //left + right
            // adding some pages
            comp.Instance.Items.Add(Context.Render<MudCarouselItem>().Instance);
            comp.Instance.Items.Add(Context.Render<MudCarouselItem>().Instance);
            comp.Instance.Items.Add(Context.Render<MudCarouselItem>().Instance);
            comp.Render();
            // playing with params
            comp.FindAll("button.mud-icon-button").Count.Should().Be(5); //left + right + 3 items
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ShowArrows, false));
            comp.FindAll("button.mud-icon-button").Count.Should().Be(3);
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ShowBullets, false));
            comp.FindAll("button.mud-icon-button").Count.Should().Be(0);
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ShowArrows, true));
            comp.FindAll("button.mud-icon-button").Count.Should().Be(2);
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ShowBullets, true));
            comp.FindAll("button.mud-icon-button").Count.Should().Be(5);
            // Custom classes for navigation elements
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.BulletsClass, "fake-delimiter-class")
                .Add(p => p.NavigationButtonsClass, "fake-navigation-class"));
            comp.FindAll("button.fake-delimiter-class").Count.Should().Be(3);
            comp.FindAll("button.fake-navigation-class").Count.Should().Be(2);
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.BulletsClass, null)
                .Add(p => p.NavigationButtonsClass, null));
            comp.FindAll("button.fake-delimiter-class").Count.Should().Be(0);
            comp.FindAll("button.fake-navigation-class").Count.Should().Be(0);
        }

        /// <summary>
        /// Items do not rotate unless AutoCycle is set, since moving content needs a pause control (WCAG 2.2.2).
        /// </summary>
        [Test]
        public async Task Carousel_DoesNotAutoCycleByDefault()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var comp = Context.Render<MudCarousel<object>>();
            comp.Instance.Items.Add(Context.Render<MudCarouselItem>().Instance);
            comp.Instance.Items.Add(Context.Render<MudCarouselItem>().Instance);
            await comp.InvokeAsync(() => comp.Instance.MoveTo(0));

            timeProvider.Advance(TimeSpan.FromSeconds(30));

            await comp.InvokeAsync(() => comp.Instance.SelectedIndex.Should().Be(0));
        }

        /// <summary>
        /// Testing autoCycle
        /// </summary>
        [Test]
        public async Task Carousel_AutoCycle()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var comp = Context.Render<MudCarousel<object>>();
            // print the generated html
            // adding some pages
            comp.Instance.Items.Add(Context.Render<MudCarouselItem>().Instance);
            comp.Instance.Items.Add(Context.Render<MudCarouselItem>().Instance);
            comp.Instance.Items.Add(Context.Render<MudCarouselItem>().Instance);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.AutoCycle, true));
            await comp.InvokeAsync(() => comp.Instance.MoveTo(0));
            comp.Render();
            //// playing with autoCycle
            for (var interval = 150; interval <= 300; interval += 150)
            {
                await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.AutoCycleTime, TimeSpan.FromMilliseconds(interval)));
                timeProvider.Advance(TimeSpan.FromMilliseconds(interval));
                await comp.WaitForAssertionAsync(() =>
                {
                    comp.Instance.SelectedIndex.Should().Be(1);
                    comp.Instance.SelectedContainer.Should().Be(comp.Instance.Items[1]);
                });
                timeProvider.Advance(TimeSpan.FromMilliseconds(interval));
                await comp.WaitForAssertionAsync(() =>
                {
                    comp.Instance.SelectedIndex.Should().Be(2);
                    comp.Instance.SelectedContainer.Should().Be(comp.Instance.Items[2]);
                });
                timeProvider.Advance(TimeSpan.FromMilliseconds(interval));
                await comp.WaitForAssertionAsync(() =>
                {
                    comp.Instance.SelectedIndex.Should().Be(0);
                    comp.Instance.SelectedContainer.Should().Be(comp.Instance.Items[0]);
                });
            }
        }

        /// <summary>
        /// Testing Transition With SelectedIndex
        /// </summary>
        [Test]
        public void Carousel_SelectedIndexTransition()
        {
            var comp = Context.Render<CarouselTest>();

            // No change
            comp.Instance.SelectedIndex = 0;
            comp.Render();
            comp.Find(".mud-carousel-transition-slide-next-enter.fake-class-item1");
            comp.FindAll(".mud-carousel-item").Should().HaveCount(1);

            // Slide next
            comp.Instance.SelectedIndex = 2;
            comp.Render();
            comp.Find(".mud-carousel-transition-slide-next-exit.fake-class-item1");
            comp.Find(".mud-carousel-transition-slide-next-enter.fake-class-item3");

            // Slide prev
            comp.Instance.SelectedIndex = 0;
            comp.Render();
            comp.Find(".mud-carousel-transition-slide-prev-exit.fake-class-item3");
            comp.Find(".mud-carousel-transition-slide-prev-enter.fake-class-item1");

        }

        /// <summary>
        /// Testing when DisableSwipeGesture
        /// </summary>
        [Test]
        public async Task Carousel_DisableSwipeGesture()
        {
            var comp = Context.Render<MudCarousel<object>>();

            //Add some pages
            comp.Instance.Items.Add(Context.Render<MudCarouselItem>().Instance);
            comp.Instance.Items.Add(Context.Render<MudCarouselItem>().Instance);
            comp.Instance.Items.Add(Context.Render<MudCarouselItem>().Instance);

            //Move the SelectedIndex from -1 to 0
            await comp.InvokeAsync(() => comp.Instance.MoveTo(0));

            var mudSwipeArea = comp.FindComponent<MudSwipeArea>().Instance;
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.EnableSwipeGesture, false));
            await comp.InvokeAsync(() => mudSwipeArea.OnPointerDown(new PointerEventArgs { ClientX = 200, ClientY = 0 }));
            await comp.InvokeAsync(async () => await mudSwipeArea.OnPointerUpAsync(new PointerEventArgs { ClientX = 100, ClientY = 0 }));
            comp.Instance.SelectedIndex.Should().Be(0);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.EnableSwipeGesture, true));
            await comp.InvokeAsync(() => mudSwipeArea.OnPointerDown(new PointerEventArgs { ClientX = 200, ClientY = 0 }));
            await comp.InvokeAsync(async () => await mudSwipeArea.OnPointerUpAsync(new PointerEventArgs { ClientX = 100, ClientY = 0 }));
            comp.Instance.SelectedIndex.Should().Be(1);
        }

        /// <summary>
        /// Testing DataBinding with Add and Remove from data source (MVVM, MVC and another patterns)
        /// </summary>
        /// <returns></returns>
        [Test]
        public void Carousel_DataBinding()
        {
            var comp = Context.Render<CarouselBindingTest>();
            // print the generated html
            //// select elements needed for the test
            var carousel = comp.FindComponent<MudCarousel<string>>().Instance;
            //// validating some renders
            carousel.Should().NotBeNull();
            carousel.MoveTo(0);
            //// working with ItemsSource
            var source = carousel.ItemsSource;
            source.Count().Should().Be(5);
            carousel.Items.Count.Should().Be(5);
            carousel.SelectedIndex.Should().Be(0);
            //// adding item
            ((IList<string>)source).Add("Item added by hand");
            source.Count().Should().Be(6);
            carousel.Items.Count.Should().Be(5); // should call StateHasChanged() or Task.Delay(1)
            comp.Render();
            carousel.Items.Count.Should().Be(6);
            //// removing item
            ((IList<string>)source).RemoveAt(source.Count() - 1);
            source.Count().Should().Be(5);
            carousel.Items.Count.Should().Be(6); // should call StateHasChanged() or Task.Delay(1)
            comp.Render();
            carousel.Items.Count.Should().Be(5);
        }

        /// <summary>
        /// Testing Bullet count after adding items
        /// </summary>
        [Test]
        public async Task Carousel_AddBullets()
        {
            var comp = Context.Render<MudCarousel<object>>();

            // check for the default buttons
            comp.FindAll("button.mud-icon-button").Count.Should().Be(2); //left + right

            // adding one page
            await comp.InvokeAsync(() => comp.Instance.AddItem(Context.Render<MudCarouselItem>().Instance));

            // check the new button amount
            comp.FindAll("button.mud-icon-button").Count.Should().Be(3); //left + right + 1 item

            // adding 3 more pages
            await comp.InvokeAsync(() => comp.Instance.AddItem(Context.Render<MudCarouselItem>().Instance));
            await comp.InvokeAsync(() => comp.Instance.AddItem(Context.Render<MudCarouselItem>().Instance));
            await comp.InvokeAsync(() => comp.Instance.AddItem(Context.Render<MudCarouselItem>().Instance));

            // check the final button amount
            comp.FindAll("button.mud-icon-button").Count.Should().Be(6); //left + right + 4 items
        }

        /// <summary>
        /// Testing ArrowsColor parameter
        /// </summary>
        [Test]
        public async Task Carousel_ArrowsColor()
        {
            var comp = Context.Render<MudCarousel<object>>();

            // By default, arrows use Color.Inherit
            comp.FindAll("button.mud-inherit-text").Count.Should().Be(2);
            comp.FindAll("button.mud-primary-text").Count.Should().Be(0);

            // Setting ArrowsColor to Primary
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ArrowsColor, Color.Primary));
            comp.FindAll("button.mud-inherit-text").Count.Should().Be(0);
            comp.FindAll("button.mud-primary-text").Count.Should().Be(2);

            // Resetting ArrowsColor to null restores Color.Inherit
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ArrowsColor, null));
            comp.FindAll("button.mud-inherit-text").Count.Should().Be(2);
            comp.FindAll("button.mud-primary-text").Count.Should().Be(0);
        }

        [Test]
        public void Carousel_SelectsFirstItemAddedAfterFirstRender()
        {
            var source = new List<string>();
            var selectedIndexes = new List<int>();
            var comp = Context.Render<MudCarousel<string>>(parameters => parameters
                .Add(p => p.ItemsSource, source)
                .Add(p => p.AutoCycle, false)
                .Add(p => p.SelectedIndexChanged, index => selectedIndexes.Add(index)));

            comp.Instance.SelectedIndex.Should().Be(-1);
            comp.FindAll("div.mud-carousel-item").Count.Should().Be(0);

            // The first item to arrive after an empty first render must become the selected one.
            source.Add("Item 1");
            comp.Render();

            comp.Instance.Items.Count.Should().Be(1);
            comp.Instance.SelectedIndex.Should().Be(0);
            comp.Instance.SelectedContainer.Should().Be(comp.Instance.Items[0]);
            comp.FindAll("div.mud-carousel-item").Count.Should().Be(1);
            selectedIndexes.Should().Equal(0);

            // Later items must not steal the selection.
            source.Add("Item 2");
            comp.Render();

            comp.Instance.Items.Count.Should().Be(2);
            comp.Instance.SelectedIndex.Should().Be(0);
            selectedIndexes.Should().Equal(0);
        }
    }
}
