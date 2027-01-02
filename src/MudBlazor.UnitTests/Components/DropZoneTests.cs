using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Moq;
using MudBlazor.UnitTests.TestComponents.DropZone;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class DropZoneTests : BunitTest
    {
        [Test]
        public void DropContainer_Defaults()
        {
            var container = new MudDropContainer<object>();

            container.ApplyDropClassesOnDragStarted.Should().BeFalse();
            container.CanDrop.Should().BeNull();
            container.CanDropClass.Should().BeNullOrEmpty();
            container.DisabledClass.Should().Be("disabled");
            container.DraggingClass.Should().BeNullOrEmpty();
            container.ItemDraggingClass.Should().BeNullOrEmpty();
            container.ItemDisabled.Should().BeNull();
            container.Items.Should().BeEmpty();
            container.ItemsSelector.Should().BeNull();
            container.NoDropClass.Should().BeNullOrEmpty();
        }

        [Test]
        public void DropZone_Defaults()
        {
            var zone = new MudDropZone<object>();

            zone.ApplyDropClassesOnDragStarted.Should().BeNull();
            zone.CanDrop.Should().BeNull();
            zone.CanDropClass.Should().BeNullOrEmpty();
            zone.DisabledClass.Should().BeNullOrEmpty();
            zone.DraggingClass.Should().BeNullOrEmpty();
            zone.ItemDraggingClass.Should().BeNullOrEmpty();
            zone.ItemDisabled.Should().BeNull();
            zone.ItemsSelector.Should().BeNull();
            zone.NoDropClass.Should().BeNullOrEmpty();
            zone.OnlyZone.Should().BeFalse();
            zone.AllowReorder.Should().BeFalse();
        }

        [Test]
        public void DropItem_Defaults()
        {
            var item = new MudDynamicDropItem<object>();

            item.Disabled.Should().BeFalse();
            item.DisabledClass.Should().BeNullOrEmpty();
            item.DraggingClass.Should().BeNullOrEmpty();
            item.ZoneIdentifier.Should().BeNullOrEmpty();
            item.Item.Should().BeNull();
            item.HideContent.Should().BeFalse();
        }

        [Test]
        public void DropZone_DisposeWork()
        {
            var container = new MudDropZone<object>();
            container.Dispose();
        }

        [Test]
        public void DropZone_GeneralView()
        {
            var comp = Context.Render<DropZoneBasicTest>();

            var container = comp.Find(".mud-drop-container");

            container.ClassList.Should().BeEquivalentTo(new[] { "mud-drop-container", "d-flex" });

            container.Children.Should().HaveCount(2);

            var firstDropZone = container.Children[0];
            firstDropZone.ClassList.Should().Contain("first-drop-zone");
            firstDropZone.Children.Should().HaveCount(2);

            firstDropZone.Children[0].TextContent.Should().Be("Drop Zone 1");
            firstDropZone.Children[1].TextContent.Should().Be("First Item");

            var secondDropZone = container.Children[1];
            secondDropZone.ClassList.Should().Contain("second-drop-zone");
            secondDropZone.Children.Should().HaveCount(3);

            secondDropZone.Children[0].TextContent.Should().Be("Drop Zone 2");
            secondDropZone.Children[1].TextContent.Should().Be("Second Item");
            secondDropZone.Children[2].TextContent.Should().Be("Third Item");

            var items = comp.FindAll(".mud-drop-item");
            items.Count(x => x.GetAttribute("draggable") == "true").Should().Be(3);
        }

        [Test]
        public void DropZone_TestJsCalls()
        {
            var jsRuntimeMock = new Mock<IJSRuntime>(MockBehavior.Strict);

            Context.Services.AddSingleton(typeof(IJSRuntime), jsRuntimeMock.Object);

            jsRuntimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudDragAndDrop.initDropZone", It.Is<object[]>(y => y.Length == 1)))
                .ReturnsAsync(Mock.Of<IJSVoidResult>(), TimeSpan.FromMilliseconds(200)).Verifiable();

            var comp = Context.Render<DropZoneBasicTest>();

            jsRuntimeMock.Verify();
        }

        [Test]
        public void DropZone_UserProvidedId_OverridesZoneId_AndInitTargetsIt()
        {
            var comp = Context.Render<DropZoneOverriddenIdTest>();

            // The consumer id wins on the rendered zone div (attribute splat comes after the explicit id).
            comp.Find(".first-drop-zone").GetAttribute("id").Should().Be("custom-zone");

            // Regression for #13070: mudDragAndDrop.initDropZone runs document.getElementById on this value with no
            // null guard, so it must target the rendered id, not the internal generated one, or it throws when a
            // consumer sets a custom id and the drop zone never wires up its drag listeners.
            var initCalls = Context.JSInterop.VerifyInvoke("mudDragAndDrop.initDropZone", 2);
            initCalls.Select(i => i.Arguments[0]).Should().Contain("custom-zone");
        }

        [Test]
        public async Task DynamicDropItem_UserProvidedId_TouchInteropFollowsIt()
        {
            var comp = Context.Render<DropZoneDynamicItemTouchTest>();

            var item = comp.Find(".mud-drop-item");
            item.GetAttribute("id").Should().Be("custom-item");

            // Start a touch drag, then move it. mudDragAndDrop.moveItemByDifference does document.getElementById on the
            // id, so it must target the overridden rendered id, not the internal generated one (regression for #13070).
            await item.TouchStartAsync(new TouchEventArgs { ChangedTouches = [new TouchPoint { ClientX = 0, ClientY = 0 }] });
            await item.TouchMoveAsync(new TouchEventArgs { ChangedTouches = [new TouchPoint { ClientX = 5, ClientY = 5 }] });

            Context.JSInterop.VerifyInvoke("mudDragAndDrop.moveItemByDifference").Arguments[0].Should().Be("custom-item");
        }

        [TestCase(-1, false)]
        [TestCase(0, true)]
        public async Task TouchStart_IgnoresPlaceholderAndDisabledItem(int index, bool disabled)
        {
            var container = Context.Render<MudDropContainer<string>>(p => p
                .AddChildContent<MudDynamicDropItem<string>>(child => child
                    .Add(x => x.Item, "Item A")
                    .Add(x => x.Index, index)
                    .Add(x => x.Disabled, disabled)));
            var item = container.FindComponent<MudDynamicDropItem<string>>();
            var touch = new TouchEventArgs { ChangedTouches = [new TouchPoint { ClientX = 12, ClientY = 8 }] };

            await item.InvokeAsync(() => item.Instance.TouchStartedAsync(touch));

            container.Instance.TransactionInProgress().Should().BeFalse();
            Context.JSInterop.VerifyNotInvoke("mudDragAndDrop.makeDropZonesNotRelative");
        }

        [Test]
        public async Task TouchEnd_OverValidZone_CompletesDrop()
        {
            Context.JSInterop.Setup<string>("mudDragAndDrop.getDropZoneIdentifierOnPosition", _ => true).SetResult("Zone");
            var comp = Context.Render<DropZoneDynamicItemTouchTest>();
            var container = comp.FindComponent<MudDropContainer<string>>().Instance;
            var touch = new TouchEventArgs { ChangedTouches = [new TouchPoint { ClientX = 12, ClientY = 8 }] };

            await comp.Find(".mud-drop-item").TouchStartAsync(touch);
            container.TransactionInProgress().Should().BeTrue();
            await comp.Find(".mud-drop-item").TouchEndAsync(touch);

            container.TransactionInProgress().Should().BeFalse();
            Context.JSInterop.VerifyInvoke("mudDragAndDrop.resetItem");
        }

        /// <summary>
        /// A touch drag that loses its circuit midway completes without throwing and ends the drag.
        /// </summary>
        [Test]
        public async Task DynamicDropItem_TouchDrag_Disconnected_Swallowed()
        {
            var disconnected = new JSDisconnectedException("disconnected");
            Context.JSInterop.SetupVoid("mudDragAndDrop.makeDropZonesNotRelative", _ => true).SetException(disconnected);
            Context.JSInterop.SetupVoid("mudDragAndDrop.moveItemByDifference", _ => true).SetException(disconnected);
            Context.JSInterop.SetupVoid("mudDragAndDrop.resetItem", _ => true).SetException(disconnected);
            Context.JSInterop.Setup<string>("mudDragAndDrop.getDropIndexOnPosition", _ => true).SetException(disconnected);
            Context.JSInterop.Setup<string>("mudDragAndDrop.getDropZoneIdentifierOnPosition", _ => true).SetException(disconnected);
            var comp = Context.Render<DropZoneDynamicItemTouchTest>();
            var container = comp.FindComponent<MudDropContainer<string>>().Instance;

            await comp.Find(".mud-drop-item").TouchStartAsync(new TouchEventArgs { ChangedTouches = [new TouchPoint { ClientX = 0, ClientY = 0 }] });
            await comp.Find(".mud-drop-item").TouchMoveAsync(new TouchEventArgs { ChangedTouches = [new TouchPoint { ClientX = 5, ClientY = 5 }] });
            container.TransactionInProgress().Should().BeTrue();
            await comp.Find(".mud-drop-item").TouchEndAsync(new TouchEventArgs { ChangedTouches = [new TouchPoint { ClientX = 5, ClientY = 5 }] });

            // The failed zone lookup cancels the transaction, which resets the item.
            container.TransactionInProgress().Should().BeFalse();
            Context.JSInterop.VerifyInvoke("mudDragAndDrop.resetItem");
        }

        [Test]
        public void DropZone_DropZoneOverrideContainerRendered()
        {
            var comp = Context.Render<DropZoneCustomItemSelectorTest>();

            var container = comp.Find(".mud-drop-container");

            container.ClassList.Should().BeEquivalentTo(new[] { "mud-drop-container", "d-flex" });

            container.Children.Should().HaveCount(2);

            var firstDropZone = container.Children[0];

            firstDropZone.Children[0].TextContent.Should().Be("Drop Zone 1");
            firstDropZone.Children[1].TextContent.Should().Be("First Item by Drop Zone 1");

            var secondDropZone = container.Children[1];

            secondDropZone.Children[0].TextContent.Should().Be("Drop Zone 2");
            secondDropZone.Children[1].TextContent.Should().Be("Second Item");
            secondDropZone.Children[2].TextContent.Should().Be("Third Item");
        }

        [Test]
        public async Task DropZone_SimpleDragAndDrop()
        {
            var comp = Context.Render<DropZoneBasicTest>();

            var container = comp.Find(".mud-drop-container");
            container.Children.Should().HaveCount(2);

            var firstDropZone = container.Children[0];
            firstDropZone.Children.Should().HaveCount(2);

            var firstDropItem = firstDropZone.Children[1];

            firstDropItem.TextContent.Should().Be("First Item");
            await firstDropItem.DragStartAsync(new DragEventArgs());

            var secondDropZone = comp.Find(".second-drop-zone");

            await secondDropZone.DropAsync(new DragEventArgs());

            //updating the container reference to reflect changes
            container = comp.Find(".mud-drop-container");

            secondDropZone = container.Children[1];

            secondDropZone.Children.Should().HaveCount(4);

            secondDropZone.Children[0].TextContent.Should().Be("Drop Zone 2");
            secondDropZone.Children[1].TextContent.Should().Be("First Item");
            secondDropZone.Children[2].TextContent.Should().Be("Second Item");
            secondDropZone.Children[3].TextContent.Should().Be("Third Item");

            secondDropZone.Children[1].DragEnd();

            firstDropZone = comp.Find(".first-drop-zone");
            secondDropZone = comp.Find(".second-drop-zone");
            firstDropZone.ClassList.Should().NotContain("mud-drop-zone-drag-block");
            secondDropZone.ClassList.Should().NotContain("mud-drop-zone-drag-block");

            comp.Instance.IndexHistory.Distinct().Should().ContainSingle().And.Contain(-1);
        }

        [Test]
        public async Task DropZone_DragAndDropDraggingClass_DragCanceled()
        {
            var comp = Context.Render<DropZoneBasicTest>();

            var container = comp.Find(".mud-drop-container");
            container.Children.Should().HaveCount(2);

            var firstDropZone = container.Children[0];
            firstDropZone.Children.Should().HaveCount(2);
            var firstDropItem = firstDropZone.Children[1];

            firstDropZone.ClassList.Should().NotContain("my-special-dragging-class");
            firstDropItem.ClassList.Should().NotContain("my-special-item-dragging-class");
            await firstDropItem.DragStartAsync(new DragEventArgs());

            //reload DOM references
            container = comp.Find(".mud-drop-container");
            firstDropZone = container.Children[0];
            firstDropItem = firstDropZone.Children[1];

            firstDropZone.ClassList.Should().Contain("my-special-dragging-class");
            firstDropItem.ClassList.Should().Contain("my-special-item-dragging-class");

            //just cancel the transaction

            await firstDropItem.DragEndAsync(new DragEventArgs());

            //reload DOM references
            container = comp.Find(".mud-drop-container");
            firstDropZone = container.Children[0];
            firstDropItem = firstDropZone.Children[1];

            firstDropZone.ClassList.Should().NotContain("my-special-dragging-class");
            firstDropItem.ClassList.Should().NotContain("my-special-item-dragging-class");

            var secondDropZone = container.Children[1];
            var secondDropItem = secondDropZone.Children[1];

            secondDropZone = container.Children[1];

            secondDropZone.ClassList.Should().NotContain("my-special-drop-zone-dragging-class");
            secondDropItem.ClassList.Should().NotContain("my-special-item-drop-zone-dragging-class");

            await secondDropItem.DragStartAsync(new DragEventArgs());

            //reload DOM references
            container = comp.Find(".mud-drop-container");
            secondDropZone = container.Children[1];
            secondDropItem = secondDropZone.Children[1];

            secondDropZone.ClassList.Should().Contain("my-special-drop-zone-dragging-class");
            secondDropItem.ClassList.Should().Contain("my-special-item-drop-zone-dragging-class");

            await secondDropItem.DragEndAsync(new DragEventArgs());

            //reload DOM references
            container = comp.Find(".mud-drop-container");
            secondDropZone = container.Children[1];
            secondDropItem = secondDropZone.Children[1];

            secondDropZone.ClassList.Should().NotContain("my-special-drop-zone-dragging-class");
            secondDropItem.ClassList.Should().NotContain("my-special-item-drop-zone-dragging-class");
        }

        [Test]
        public async Task DropZone_DragAndDropDraggingClass_DragFinished()
        {
            var comp = Context.Render<DropZoneBasicTest>();

            var container = comp.Find(".mud-drop-container");
            container.Children.Should().HaveCount(2);

            var firstDropZone = container.Children[0];
            var secondDropZone = container.Children[1];

            firstDropZone.Children.Should().HaveCount(2);
            var firstDropItem = firstDropZone.Children[1];

            firstDropZone.ClassList.Should().NotContain("my-special-dragging-class");
            firstDropItem.ClassList.Should().NotContain("my-special-item-dragging-class");
            await firstDropItem.DragStartAsync(new DragEventArgs());

            //reload DOM references
            container = comp.Find(".mud-drop-container");
            firstDropZone = container.Children[0];
            firstDropItem = firstDropZone.Children[1];

            firstDropZone.ClassList.Should().Contain("my-special-dragging-class");
            firstDropItem.ClassList.Should().Contain("my-special-item-dragging-class");

            //drop item in second zone
            await secondDropZone.DropAsync(new DragEventArgs());

            //reload DOM references
            container = comp.Find(".mud-drop-container");
            firstDropZone = container.Children[0];
            firstDropItem = container.Children[1].Children[1];

            firstDropZone.ClassList.Should().NotContain("my-special-dragging-class");
            firstDropItem.ClassList.Should().NotContain("my-special-item-dragging-class");
        }

        [Test]
        public async Task DropZone_DragAndDropDraggingClass_DragFinished_DropNotAllowed()
        {
            var comp = Context.Render<DropZoneDraggingTestCantDropSecondZoneTest>();

            var container = comp.Find(".mud-drop-container");
            container.Children.Should().HaveCount(2);

            var firstDropZone = container.Children[0];
            var secondDropZone = container.Children[1];

            firstDropZone.Children.Should().HaveCount(2);
            var firstDropItem = firstDropZone.Children[1];

            firstDropZone.ClassList.Should().NotContain("my-special-dragging-class");
            firstDropItem.ClassList.Should().NotContain("my-special-item-dragging-class");
            await firstDropItem.DragStartAsync(new DragEventArgs());

            //reload DOM references
            container = comp.Find(".mud-drop-container");
            firstDropZone = container.Children[0];
            firstDropItem = firstDropZone.Children[1];

            firstDropZone.ClassList.Should().Contain("my-special-dragging-class");
            firstDropItem.ClassList.Should().Contain("my-special-item-dragging-class");

            //drop item in second zone
            await secondDropZone.DropAsync(new DragEventArgs());

            //reload DOM references
            container = comp.Find(".mud-drop-container");
            firstDropZone = container.Children[0];
            firstDropItem = container.Children[1].Children[1];

            firstDropZone.ClassList.Should().NotContain("my-special-dragging-class");
            firstDropItem.ClassList.Should().NotContain("my-special-item-dragging-class");
        }

        [Test]
        public async Task DropZone_DropItem_DragEnterNotTrackedItem()
        {
            var comp = Context.Render<DropZoneBasicTest>();

            var tempContainer = comp.Find(".mud-drop-container");
            tempContainer.Children.Should().HaveCount(2);

            var firstDropZone = tempContainer.Children[0];
            var firstDropItem = firstDropZone.Children[1];

            await firstDropItem.DragEnterAsync(new DragEventArgs());

            tempContainer.Children.Should().HaveCount(2);
            tempContainer.Children[0].Children.Should().HaveCount(2);
            tempContainer.Children[1].Children.Should().HaveCount(3);
        }

        [Test]
        public async Task DropZone_DropNotTrackedItem()
        {
            var comp = Context.Render<DropZoneBasicTest>();
            {
                var tempContainer = comp.Find(".mud-drop-container");
                tempContainer.Children.Should().HaveCount(2);

                var firstDropZone = tempContainer.Children[0];
                await firstDropZone.DropAsync(new DragEventArgs());
            }

            var container = comp.Find(".mud-drop-container");
            container.Children.Should().HaveCount(2);
            container.Children[0].Children.Should().HaveCount(2);
            container.Children[1].Children.Should().HaveCount(3);
        }

        [Test]
        public async Task DropZone_CheckDropClasses_NotApplyOnDragStarted()
        {
            var comp = Context.Render<DropZoneCanDropTest>();

            var firstDropZone = comp.Find(".first-drop-zone");
            var secondDropZone = comp.Find(".second-drop-zone");
            var thirdDropZone = comp.Find(".third-drop-zone");

            var dragItem = firstDropZone.Children[1];

            //start dragging
            await dragItem.DragStartAsync(new DragEventArgs());

            //enter sourced drop zone, no class applied
            await firstDropZone.DragEnterAsync(new DragEventArgs());
            firstDropZone.ClassList.Should().NotContain("can-drop-from-container");
            firstDropZone.ClassList.Should().NotContain("no-drop-class-from-container");

            await firstDropZone.DragLeaveAsync(new DragEventArgs());

            //enter second drop zone
            await secondDropZone.DragEnterAsync(new DragEventArgs());
            secondDropZone.ClassList.Should().Contain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //leave second drop zone
            await secondDropZone.DragLeaveAsync(new DragEventArgs());
            secondDropZone.ClassList.Should().NotContain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //enter third drop zone
            await thirdDropZone.DragEnterAsync(new DragEventArgs());
            thirdDropZone.ClassList.Should().NotContain("can-drop-from-container");
            thirdDropZone.ClassList.Should().Contain("no-drop-class-from-container");

            //leave third drop zone
            await thirdDropZone.DragLeaveAsync(new DragEventArgs());
            thirdDropZone.ClassList.Should().NotContain("can-drop-from-container");
            thirdDropZone.ClassList.Should().NotContain("no-drop-class-from-container");

            //reenter sourced drop zone, no class applied
            await firstDropZone.DragEnterAsync(new DragEventArgs());
            firstDropZone.ClassList.Should().NotContain("can-drop-from-container");
            firstDropZone.ClassList.Should().NotContain("no-drop-class-from-container");
        }

        [Test]
        public async Task DropZone_CheckDropClasses_TransactionNotStarted()
        {
            var comp = Context.Render<DropZoneCanDropTest>();

            var firstDropZone = comp.Find(".first-drop-zone");
            var secondDropZone = comp.Find(".second-drop-zone");
            var thirdDropZone = comp.Find(".third-drop-zone");

            //enter sourced drop zone, no class applied
            await firstDropZone.DragEnterAsync(new DragEventArgs());
            firstDropZone.ClassList.Should().NotContain("can-drop-from-container");
            firstDropZone.ClassList.Should().NotContain("no-drop-class-from-container");

            await firstDropZone.DragLeaveAsync(new DragEventArgs());

            //enter second drop zone
            await secondDropZone.DragEnterAsync(new DragEventArgs());
            secondDropZone.ClassList.Should().NotContain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //leave second drop zone
            await secondDropZone.DragLeaveAsync(new DragEventArgs());
            secondDropZone.ClassList.Should().NotContain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //enter third drop zone
            await thirdDropZone.DragEnterAsync(new DragEventArgs());
            thirdDropZone.ClassList.Should().NotContain("can-drop-from-container");
            thirdDropZone.ClassList.Should().NotContain("no-drop-class-from-container");

            //leave third drop zone
            await thirdDropZone.DragLeaveAsync(new DragEventArgs());
            thirdDropZone.ClassList.Should().NotContain("can-drop-from-container");
            thirdDropZone.ClassList.Should().NotContain("no-drop-class-from-container");
        }

        [Test]
        public async Task DropZone_CheckDropClasses_ApplyOnDrag_OnlySecondZone()
        {
            var comp = Context.Render<DropZoneCanDropTest>(
                p => p.Add(x => x.SecondColumnAppliesClassesOnDragStarted, true));

            var firstDropZone = comp.Find(".first-drop-zone");
            var secondDropZone = comp.Find(".second-drop-zone");
            var thirdDropZone = comp.Find(".third-drop-zone");

            var dragItem = firstDropZone.Children[1];

            //start dragging
            await dragItem.DragStartAsync(new DragEventArgs());

            //second drop zone should still have classes applied
            secondDropZone.ClassList.Should().Contain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //enter sourced drop zone, no class applied
            await firstDropZone.DragEnterAsync(new DragEventArgs());
            firstDropZone.ClassList.Should().NotContain("can-drop-from-container");
            firstDropZone.ClassList.Should().NotContain("no-drop-class-from-container");

            await firstDropZone.DragLeaveAsync(new DragEventArgs());

            //second drop zone should still have classes applied
            secondDropZone.ClassList.Should().Contain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //enter second drop zone, not changes expected
            await secondDropZone.DragEnterAsync(new DragEventArgs());
            secondDropZone.ClassList.Should().Contain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //leave second drop zone, should still have classes applied
            await secondDropZone.DragLeaveAsync(new DragEventArgs());
            secondDropZone.ClassList.Should().Contain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //enter third drop zone
            await thirdDropZone.DragEnterAsync(new DragEventArgs());
            thirdDropZone.ClassList.Should().NotContain("can-drop-from-container");
            thirdDropZone.ClassList.Should().Contain("no-drop-class-from-container");

            //second drop zone should still have classes applied
            secondDropZone.ClassList.Should().Contain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //leave third drop zone
            await thirdDropZone.DragLeaveAsync(new DragEventArgs());
            thirdDropZone.ClassList.Should().NotContain("can-drop-from-container");
            thirdDropZone.ClassList.Should().NotContain("no-drop-class-from-container");

            //second drop zone should still have classes applied
            secondDropZone.ClassList.Should().Contain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");
        }

        [Test]
        public async Task DropZone_CheckDropClasses_ApplyClassesOnDragStarted()
        {
            var comp = Context.Render<DropZoneCanDropTest>(p =>
            {
                p.Add(x => x.SecondColumnAppliesClassesOnDragStarted, false);
                p.Add(x => x.ApplyDropClassesOnDragStarted, true);
            });

            var firstDropZone = comp.Find(".first-drop-zone");
            var secondDropZone = comp.Find(".second-drop-zone");
            var thirdDropZone = comp.Find(".third-drop-zone");

            var dragItem = firstDropZone.Children[1];

            //start dragging
            await dragItem.DragStartAsync(new DragEventArgs());

            //first zone, as source, should not have styles applied
            firstDropZone.ClassList.Should().NotContain("can-drop-from-container");
            firstDropZone.ClassList.Should().NotContain("no-drop-class-from-container");

            //second zone, should not have styles because it is explicit set to false
            secondDropZone.ClassList.Should().NotContain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //third zone, should have classes applied
            thirdDropZone.ClassList.Should().NotContain("can-drop-from-container");
            thirdDropZone.ClassList.Should().Contain("no-drop-class-from-container");

            //start dragging around

            // first zone, no changes
            await firstDropZone.DragEnterAsync(new DragEventArgs());

            //first zone, as source, should not have styles applied
            firstDropZone.ClassList.Should().NotContain("can-drop-from-container");
            firstDropZone.ClassList.Should().NotContain("no-drop-class-from-container");

            //second zone, should not have styles because it is explicit set to false
            secondDropZone.ClassList.Should().NotContain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //third zone, should have classes applied
            thirdDropZone.ClassList.Should().NotContain("can-drop-from-container");
            thirdDropZone.ClassList.Should().Contain("no-drop-class-from-container");

            await firstDropZone.DragLeaveAsync(new DragEventArgs());

            //first zone, as source, should not have styles applied
            firstDropZone.ClassList.Should().NotContain("can-drop-from-container");
            firstDropZone.ClassList.Should().NotContain("no-drop-class-from-container");

            //second zone, should not have styles because it is explicit set to false
            secondDropZone.ClassList.Should().NotContain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //third zone, should have classes applied
            thirdDropZone.ClassList.Should().NotContain("can-drop-from-container");
            thirdDropZone.ClassList.Should().Contain("no-drop-class-from-container");

            //enter second drop zone
            await secondDropZone.DragEnterAsync(new DragEventArgs());

            //first zone, as source, should not have styles applied
            firstDropZone.ClassList.Should().NotContain("can-drop-from-container");
            firstDropZone.ClassList.Should().NotContain("no-drop-class-from-container");

            //second should now have styles applied
            secondDropZone.ClassList.Should().Contain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //third zone, should have classes applied
            thirdDropZone.ClassList.Should().NotContain("can-drop-from-container");
            thirdDropZone.ClassList.Should().Contain("no-drop-class-from-container");

            //leave second drop zone
            await secondDropZone.DragLeaveAsync(new DragEventArgs());

            //first zone, as source, should not have styles applied
            firstDropZone.ClassList.Should().NotContain("can-drop-from-container");
            firstDropZone.ClassList.Should().NotContain("no-drop-class-from-container");

            //second zone, should not have classes applied anymore
            secondDropZone.ClassList.Should().NotContain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //third zone, should have classes applied
            thirdDropZone.ClassList.Should().NotContain("can-drop-from-container");
            thirdDropZone.ClassList.Should().Contain("no-drop-class-from-container");

            //enter third drop zone, no changes expected
            await thirdDropZone.DragEnterAsync(new DragEventArgs());

            //first zone, as source, should not have styles applied
            firstDropZone.ClassList.Should().NotContain("can-drop-from-container");
            firstDropZone.ClassList.Should().NotContain("no-drop-class-from-container");

            //second zone, should not have classes applied anymore
            secondDropZone.ClassList.Should().NotContain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //third zone, should have classes applied
            thirdDropZone.ClassList.Should().NotContain("can-drop-from-container");
            thirdDropZone.ClassList.Should().Contain("no-drop-class-from-container");

            //leave third drop zone, no changes expected
            await thirdDropZone.DragLeaveAsync(new DragEventArgs());

            //first zone, as source, should not have styles applied
            firstDropZone.ClassList.Should().NotContain("can-drop-from-container");
            firstDropZone.ClassList.Should().NotContain("no-drop-class-from-container");

            //second zone, should not have classes applied anymore
            secondDropZone.ClassList.Should().NotContain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //third zone, should have classes applied
            thirdDropZone.ClassList.Should().NotContain("can-drop-from-container");
            thirdDropZone.ClassList.Should().Contain("no-drop-class-from-container");
        }

        [Test]
        public async Task DropZone_CheckDropClasses_ApplyClassesOnDragStarted_DragFinished()
        {
            var comp = Context.Render<DropZoneCanDropTest>(p =>
            {
                p.Add(x => x.SecondColumnAppliesClassesOnDragStarted, false);
                p.Add(x => x.ApplyDropClassesOnDragStarted, true);
            });

            var firstDropZone = comp.Find(".first-drop-zone");
            var secondDropZone = comp.Find(".second-drop-zone");
            var thirdDropZone = comp.Find(".third-drop-zone");

            var dragItem = firstDropZone.Children[1];

            //start dragging
            await dragItem.DragStartAsync(new DragEventArgs());

            //enter second drop zone
            await secondDropZone.DragEnterAsync(new DragEventArgs());

            //drop to second drop zone
            await secondDropZone.DropAsync(new DragEventArgs());

            //first zone, as source, should not have classes applied
            firstDropZone.ClassList.Should().NotContain("can-drop-from-container");
            firstDropZone.ClassList.Should().NotContain("no-drop-class-from-container");

            //second zone, should not have styles because it is explicit set to false
            secondDropZone.ClassList.Should().NotContain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //third zone, should not have classes applied after drop
            thirdDropZone.ClassList.Should().NotContain("can-drop-from-container");
            thirdDropZone.ClassList.Should().NotContain("no-drop-class-from-container");
        }

        [Test]
        public async Task DropZone_CheckDropClasses_ApplyClassesOnDragStarted_DragCanceled()
        {
            var comp = Context.Render<DropZoneCanDropTest>(p =>
            {
                p.Add(x => x.SecondColumnAppliesClassesOnDragStarted, false);
                p.Add(x => x.ApplyDropClassesOnDragStarted, true);
            });

            var firstDropZone = comp.Find(".first-drop-zone");
            var secondDropZone = comp.Find(".second-drop-zone");
            var thirdDropZone = comp.Find(".third-drop-zone");

            var dragItem = firstDropZone.Children[1];

            //start dragging
            await dragItem.DragStartAsync(new DragEventArgs());

            //cancel drag transaction
            await dragItem.DragEndAsync(new DragEventArgs());

            //first zone, as source, should not have classes applied
            firstDropZone.ClassList.Should().NotContain("can-drop-from-container");
            firstDropZone.ClassList.Should().NotContain("no-drop-class-from-container");

            //second zone, should not have styles because it is explicit set to false
            secondDropZone.ClassList.Should().NotContain("can-drop-from-zone");
            secondDropZone.ClassList.Should().NotContain("no-drop-class-from-zone");

            //third zone, should not have classes applied after cancellation
            thirdDropZone.ClassList.Should().NotContain("can-drop-from-container");
            thirdDropZone.ClassList.Should().NotContain("no-drop-class-from-container");
        }

        [Test]
        public void DropZone_CheckDropClasses_DisabledItems()
        {
            var comp = Context.Render<DropZoneDisableTest>();

            var firstDropZone = comp.Find(".first-drop-zone");
            var secondDropZone = comp.Find(".second-drop-zone");

            firstDropZone.Children.Should().HaveCount(3);
            secondDropZone.Children.Should().HaveCount(3);

            var firstDropItem = firstDropZone.Children[1];
            var fourthDropItem = firstDropZone.Children[2];

            var secondDropItem = secondDropZone.Children[1];
            var thirdDropItem = secondDropZone.Children[2];

            //first item should be enabled
            firstDropItem.ClassList.Should().NotContain("my-zone-based-custom-disabled");
            firstDropItem.ClassList.Should().NotContain("my-custom-disabled-class-from-container");
            firstDropItem.GetAttribute("draggable").Should().Be("true");

            //the fourth item should be disabled with zone class applied
            fourthDropItem.ClassList.Should().Contain("my-zone-based-custom-disabled");
            fourthDropItem.ClassList.Should().NotContain("my-custom-disabled-class-from-container");
            fourthDropItem.GetAttribute("draggable").Should().Be("false");

            //the second item should be enabled
            secondDropItem.ClassList.Should().NotContain("my-zone-based-custom-disabled");
            secondDropItem.ClassList.Should().NotContain("my-custom-disabled-class-from-container");
            secondDropItem.GetAttribute("draggable").Should().Be("true");

            //the third item should be disabled and the container class should be applied
            thirdDropItem.ClassList.Should().NotContain("my-zone-based-custom-disabled");
            thirdDropItem.ClassList.Should().Contain("my-custom-disabled-class-from-container");
            thirdDropItem.GetAttribute("draggable").Should().Be("false");

        }

        [Test]
        public async Task DropZone_DynamicItemsChanges()
        {
            var comp = Context.Render<DropZoneDynamicItemCollectionTest>();

            var firstDropZone = comp.Find(".first-drop-zone");
            var secondDropZone = comp.Find(".second-drop-zone");

            firstDropZone.Children.Should().HaveCount(2);
            secondDropZone.Children.Should().HaveCount(1);

            comp.Instance.AddItem();

            //no new items, since no update
            secondDropZone.Children.Should().HaveCount(1);

            //invoking update
            await comp.Instance.InvokeRefresh();

            //items should have been rendered
            secondDropZone.Children.Should().HaveCount(2);

            //removing item
            comp.Instance.RemoveLastItem();

            //not updated yet
            secondDropZone.Children.Should().HaveCount(2);

            //invoking update
            await comp.Instance.InvokeRefresh();

            //items should have been rendered
            secondDropZone.Children.Should().HaveCount(1);
        }

        /// <summary>
        /// Refreshing in the handler that replaces <c>Items</c>, before the container receives the new list, shows the new list in its own order (#7312).
        /// </summary>
        [Test]
        public async Task DropContainer_RefreshBeforeItemsReplaced_ShowsNewItems()
        {
            var comp = RenderReplaceableItems(["Beta", "Alpha"]);

            await comp.InvokeAsync(comp.Instance.Refresh);
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Items, ["Gamma", "Beta", "Alpha"]));

            comp.FindAll(".name").Select(x => x.TextContent).Should().Equal("Gamma", "Beta", "Alpha");
        }

        /// <summary>
        /// A refresh isn't repeated for a zone that already shows the items of the new <c>Items</c> instance (#7312).
        /// </summary>
        [Test]
        public async Task DropContainer_RefreshBeforeSameItemsInNewInstance_RendersZonesOnce()
        {
            var comp = RenderReplaceableItems(["Beta", "Alpha"]);
            var zone = comp.FindComponent<MudDropZone<string>>();

            await comp.InvokeAsync(comp.Instance.Refresh);
            var renders = zone.RenderCount;
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Items, ["Beta", "Alpha"]));

            zone.RenderCount.Should().Be(renders);
        }

        /// <summary>
        /// Replacing <c>Items</c> after a refresh doesn't ask <c>ItemsSelector</c> about an <c>OnlyZone</c> or a zone that the same render removes (#7312).
        /// </summary>
        [Test]
        public async Task DropContainer_ItemsAndZonesReplacedAfterRefresh_AsksOnlyForShownZones()
        {
            string[] zones = ["a", "b"];
            var comp = Context.Render<MudDropContainer<string>>(p => p
                .Add(x => x.Items, ["Alpha"])
                .Add(x => x.ItemsSelector, (_, zone) => zones.Single(x => x == zone) == "a")
                .Add(x => x.ItemRenderer, item => $"<span class=\"name\">{item}</span>")
                .Add(x => x.ChildContent, RenderZones));
            await comp.InvokeAsync(comp.Instance.Refresh);

            zones = ["a"];
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Items, ["Beta"]).Add(x => x.ChildContent, RenderZones));

            comp.FindAll(".mud-drop-zone").Should().HaveCount(2);
            comp.FindAll(".name").Select(x => x.TextContent).Should().Equal("Beta");

            void RenderZones(RenderTreeBuilder builder)
            {
                foreach (var zone in zones.Append("trash"))
                {
                    builder.OpenComponent<MudDropZone<string>>(0);
                    builder.SetKey(zone);
                    builder.AddComponentParameter(1, nameof(MudDropZone<string>.Identifier), zone);
                    builder.AddComponentParameter(2, nameof(MudDropZone<string>.OnlyZone), zone == "trash");
                    builder.CloseComponent();
                }
            }
        }

        /// <summary>
        /// A dropped order survives parent renders that pass a new <c>Items</c> instance, even when the container was refreshed before the drop (#7312).
        /// </summary>
        [Test]
        public async Task DropContainer_ItemsReplacedAfterDrop_KeepsDroppedOrder([Values] bool refreshFirst)
        {
            var comp = RenderReplaceableItems(["Alpha", "Beta", "Gamma"]);
            if (refreshFirst)
            {
                await comp.InvokeAsync(comp.Instance.Refresh);
            }

            await comp.FindAll(".mud-drop-item:not(.mud-drop-item-preview-start)")[0].DragStartAsync(new DragEventArgs());
            await comp.FindAll(".mud-drop-item:not(.mud-drop-item-preview-start)")[1].DragEnterAsync(new DragEventArgs());
            await comp.Find(".mud-drop-zone").DropAsync(new DragEventArgs());
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Items, ["Alpha", "Beta", "Gamma"]));

            comp.FindAll(".name").Select(x => x.TextContent).Should().Equal("Beta", "Alpha", "Gamma");
        }

        /// <summary>
        /// Renders a container with one reorderable zone that has only string and bool parameters, so Blazor skips the zone when the container's parameters change.
        /// </summary>
        private IRenderedComponent<MudDropContainer<string>> RenderReplaceableItems(string[] items)
            => Context.Render<MudDropContainer<string>>(p => p
                .Add(x => x.Items, items)
                .Add(x => x.ItemsSelector, (_, _) => true)
                .Add(x => x.ItemRenderer, item => $"<span class=\"name\">{item}</span>")
                .AddChildContent<MudDropZone<string>>(z => z.Add(x => x.Identifier, "zone").Add(x => x.AllowReorder, true)));

        /// <summary>
        /// Copying a dropped item preserves the original item's rank with or without a refresh (#7312).
        /// </summary>
        [Test]
        public async Task DropZone_CopyOnDrop_KeepsOriginalOrder([Values] bool allowReorder, [Values] bool refresh)
        {
            var items = CreateOrderItems();
            IRenderedComponent<MudDropContainer<OrderItem>> comp = null!;
            comp = RenderOrderZones(items, allowReorder, drop =>
            {
                items.Add(new OrderItem($"{drop.Item!.Name} copy", drop.DropzoneIdentifier));
                if (refresh)
                {
                    comp.Instance.Refresh();
                }
            });

            await DropWithDeferredReset(comp, "source", "Bravo", "target", "Echo");

            AssertZoneOrder(comp, "source", "Alpha", "Bravo", "Charlie", "Delta");
            AssertZoneOrder(comp, "target", "Echo", "Foxtrot", "Bravo copy");
        }

        /// <summary>
        /// Ignoring a cross-zone drop leaves the dragged item at its original rank (#7312).
        /// </summary>
        [Test]
        public async Task DropZone_IgnoredDrop_KeepsOriginalOrder([Values] bool allowReorder)
        {
            MudItemDropInfo<OrderItem> dropped = null;
            var comp = RenderOrderZones(CreateOrderItems(), allowReorder, drop => dropped = drop);

            await DropWithDeferredReset(comp, "source", "Bravo", "target", "Echo");

            dropped.Should().NotBeNull();
            dropped!.Item!.Name.Should().Be("Bravo");
            dropped!.DropzoneIdentifier.Should().Be("target");
            AssertZoneOrder(comp, "source", "Alpha", "Bravo", "Charlie", "Delta");
            AssertZoneOrder(comp, "target", "Echo", "Foxtrot");
        }

        /// <summary>
        /// An unawaited save retains the source rank until departure and allows later drops to use the current visible order (#7312).
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task DropZone_DelayedSave_KeepsOrderAndAcceptsReturningItem([Values] bool allowReorder)
        {
            var items = CreateOrderItems();
            var saveGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var cancellationToken = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
            Task saveTask = null;
            var comp = RenderOrderZones(items, allowReorder, drop =>
            {
                var item = drop.Item!;
                if (item.Name == "Bravo" && drop.DropzoneIdentifier == "target")
                {
                    saveTask = SaveAsync(drop);
                }
                else
                {
                    item.Zone = drop.DropzoneIdentifier;
                }
            });

            try
            {
                await DropWithDeferredReset(comp, "source", "Bravo", "target", "Echo");

                comp.Instance.TransactionInProgress().Should().BeFalse();
                saveTask.Should().NotBeNull();
                saveTask!.IsCompleted.Should().BeFalse();
                AssertZoneOrder(comp, "source", "Alpha", "Bravo", "Charlie", "Delta");
                AssertZoneOrder(comp, "target", "Echo", "Foxtrot");
            }
            finally
            {
                saveGate.SetResult();
                if (saveTask is not null)
                {
                    await saveTask;
                }
            }

            await RenderChangedOrderItems(comp);
            AssertZoneOrder(comp, "source", "Alpha", "Charlie", "Delta");
            AssertZoneOrder(comp, "target", allowReorder ? ["Echo", "Bravo", "Foxtrot"] : ["Echo", "Foxtrot", "Bravo"]);

            await DropWithDeferredReset(comp, "target", "Echo", "source", "Charlie");
            AssertZoneOrder(comp, "source", allowReorder ? ["Alpha", "Charlie", "Echo", "Delta"] : ["Alpha", "Charlie", "Delta", "Echo"]);

            await DropWithDeferredReset(comp, "target", "Bravo", "source", "Echo");
            AssertZoneOrder(comp, "source", allowReorder ? ["Alpha", "Charlie", "Echo", "Bravo", "Delta"] : ["Alpha", "Charlie", "Delta", "Echo", "Bravo"]);
            AssertZoneOrder(comp, "target", "Foxtrot");

            async Task SaveAsync(MudItemDropInfo<OrderItem> drop)
            {
                await saveGate.Task.WaitAsync(cancellationToken);
                drop.Item!.Zone = drop.DropzoneIdentifier;
            }
        }

        /// <summary>
        /// A pending departure that actually leaves loses its old rank even if it later returns programmatically (#7312).
        /// </summary>
        [Test]
        public async Task DropZone_PendingDeparture_PrunesDepartedRank()
        {
            var items = CreateOrderItems();
            var comp = RenderOrderZones(items, true, _ => { });
            var departedItem = items.Single(item => item.Name == "Bravo");

            await DropWithDeferredReset(comp, "source", "Bravo", "target", "Echo");
            AssertZoneOrder(comp, "source", "Alpha", "Bravo", "Charlie", "Delta");

            await comp.InvokeAsync(() => departedItem.Zone = "target");
            await RenderChangedOrderItems(comp);
            AssertZoneOrder(comp, "source", "Alpha", "Charlie", "Delta");

            await comp.InvokeAsync(() => departedItem.Zone = "source");
            await RenderChangedOrderItems(comp);
            AssertZoneOrder(comp, "source", "Alpha", "Charlie", "Delta", "Bravo");
        }

        /// <summary>
        /// Temporarily filtering an item that stayed in its zone after a copied or ignored drop still preserves its rank (#7312).
        /// </summary>
        [Test]
        public async Task DropZone_KeptItem_FilteredLater_KeepsOriginalOrder([Values] bool allowReorder, [Values] bool copyItem)
        {
            var items = CreateOrderItems();
            var comp = RenderOrderZones(items, allowReorder, drop =>
            {
                if (copyItem)
                {
                    items.Add(new OrderItem($"{drop.Item!.Name} copy", drop.DropzoneIdentifier));
                }
            });
            var keptItem = items.Single(item => item.Name == "Bravo");

            await DropWithDeferredReset(comp, "source", "Bravo", "target", "Echo");
            AssertZoneOrder(comp, "source", "Alpha", "Bravo", "Charlie", "Delta");

            await comp.InvokeAsync(() => keptItem.Hidden = true);
            await RenderChangedOrderItems(comp);
            AssertZoneOrder(comp, "source", "Alpha", "Charlie", "Delta");

            await comp.InvokeAsync(() => keptItem.Hidden = false);
            await RenderChangedOrderItems(comp);
            AssertZoneOrder(comp, "source", "Alpha", "Bravo", "Charlie", "Delta");
        }

        /// <summary>
        /// Inserting or reordering beside a filtered item uses visible neighbours and preserves the hidden item's relative rank (#7312).
        /// </summary>
        [Test]
        public async Task DropZone_FilteredItem_KeepsRememberedOrder([Values] bool moveWithinZone)
        {
            var items = CreateOrderItems();
            var comp = RenderOrderZones(items, true, drop => drop.Item!.Zone = drop.DropzoneIdentifier);
            var hiddenItem = items.Single(item => item.Name == "Bravo");

            await comp.InvokeAsync(() => hiddenItem.Hidden = true);
            await RenderChangedOrderItems(comp);
            AssertZoneOrder(comp, "source", "Alpha", "Charlie", "Delta");

            if (moveWithinZone)
            {
                await DropWithDeferredReset(comp, "source", "Alpha", "source", "Charlie");
                AssertZoneOrder(comp, "source", "Charlie", "Alpha", "Delta");
            }
            else
            {
                await DropWithDeferredReset(comp, "target", "Echo", "source", "Charlie");
                AssertZoneOrder(comp, "source", "Alpha", "Charlie", "Echo", "Delta");
            }

            await comp.InvokeAsync(() => hiddenItem.Hidden = false);
            await RenderChangedOrderItems(comp);
            AssertZoneOrder(comp, "source", moveWithinZone ? ["Bravo", "Charlie", "Alpha", "Delta"] : ["Alpha", "Bravo", "Charlie", "Echo", "Delta"]);
        }

        /// <summary>
        /// Moving an item out programmatically neither shifts the next incoming item's visible drop position nor forces the returning item into its old slot (#7312).
        /// </summary>
        [Test]
        public async Task DropZone_ProgrammaticallyMovedItem_ReturnsAtNewRank()
        {
            var items = CreateOrderItems();
            var comp = RenderOrderZones(items, true, drop => drop.Item!.Zone = drop.DropzoneIdentifier);
            var movedItem = items.Single(item => item.Name == "Bravo");

            await comp.InvokeAsync(() => movedItem.Zone = "target");
            await RenderChangedOrderItems(comp);
            AssertZoneOrder(comp, "source", "Alpha", "Charlie", "Delta");
            AssertZoneOrder(comp, "target", "Echo", "Foxtrot", "Bravo");

            await DropWithDeferredReset(comp, "target", "Echo", "source", "Charlie");
            AssertZoneOrder(comp, "source", "Alpha", "Charlie", "Echo", "Delta");

            await DropWithDeferredReset(comp, "target", "Bravo", "source", "Echo");
            AssertZoneOrder(comp, "source", "Alpha", "Charlie", "Echo", "Bravo", "Delta");
            AssertZoneOrder(comp, "target", "Foxtrot");
        }

        /// <summary>
        /// A reorderable receive-only zone accepts a drop without querying its item selector (#7312).
        /// </summary>
        [Test]
        public async Task DropZone_OnlyZone_AcceptsDropWithoutSelectingItems()
        {
            var comp = RenderOrderZones(CreateOrderItems(), true, drop => drop.Item!.Zone = drop.DropzoneIdentifier, targetOnlyZone: true);

            await DropWithDeferredReset(comp, "source", "Bravo", "target");

            AssertZoneOrder(comp, "source", "Alpha", "Charlie", "Delta");
            AssertZoneOrder(comp, "target");
        }

        /// <summary>
        /// Creates items with stable identities and an initial order for both zones.
        /// </summary>
        private static List<OrderItem> CreateOrderItems() =>
        [
            new("Alpha", "source"),
            new("Bravo", "source"),
            new("Charlie", "source"),
            new("Delta", "source"),
            new("Echo", "target"),
            new("Foxtrot", "target")
        ];

        /// <summary>
        /// Renders two zones, with the source using a zone-specific selector and the target using the container selector.
        /// </summary>
        private IRenderedComponent<MudDropContainer<OrderItem>> RenderOrderZones(List<OrderItem> items, bool allowReorder, Action<MudItemDropInfo<OrderItem>> itemDropped, bool targetOnlyZone = false)
            => Context.Render<MudDropContainer<OrderItem>>(p => p
                .Add(x => x.Items, items)
                .Add(x => x.ItemsSelector, (item, zone) => targetOnlyZone && zone == "target" ? throw new InvalidOperationException("The receive-only zone must not select items.") : item.Zone == zone)
                .Add(x => x.ItemRenderer, item => builder => builder.AddContent(0, item.Name))
                .Add(x => x.ItemDropped, itemDropped)
                .AddChildContent<MudDropZone<OrderItem>>(z => z
                    .Add(x => x.Identifier, "source")
                    .Add(x => x.AllowReorder, allowReorder)
                    .Add(x => x.ItemsSelector, item => item.Zone == "source" && !item.Hidden))
                .AddChildContent<MudDropZone<OrderItem>>(z => z
                    .Add(x => x.Identifier, "target")
                    .Add(x => x.AllowReorder, allowReorder)
                    .Add(x => x.OnlyZone, targetOnlyZone)));

        /// <summary>
        /// Simulates a parent render after changing items without clearing the zones' remembered order through Refresh.
        /// </summary>
        private static async Task RenderChangedOrderItems(IRenderedComponent<MudDropContainer<OrderItem>> comp)
        {
            foreach (var zone in comp.FindComponents<MudDropZone<OrderItem>>())
            {
                await zone.SetParametersAndRenderAsync(p => p.Add(x => x.AllowReorder, zone.Instance.AllowReorder));
            }
        }

        /// <summary>
        /// Completes a real drop after its first render while the browser's item reset is still pending.
        /// </summary>
        private async Task DropWithDeferredReset(IRenderedComponent<MudDropContainer<OrderItem>> comp, string source, string item, string destination, string afterItem = null)
        {
            var draggedItem = comp.FindAll($"[identifier='{source}'] .mud-drop-item-draggable").Single(x => x.TextContent == item);
            // Match the dragged element so a completed reset from an earlier drop cannot satisfy this one.
            var itemId = draggedItem.GetAttribute("id");
            var resetItem = Context.JSInterop.SetupVoid("mudDragAndDrop.resetItem", invocation => Equals(invocation.Arguments[0], itemId));

            await draggedItem.DragStartAsync(new DragEventArgs());
            await comp.Find($"[identifier='{destination}']").DragEnterAsync(new DragEventArgs());
            if (afterItem is not null)
            {
                await comp.FindAll($"[identifier='{destination}'] .mud-drop-item-draggable").Single(x => x.TextContent == afterItem).DragEnterAsync(new DragEventArgs());
            }

            var zone = comp.FindComponents<MudDropZone<OrderItem>>().Single(x => x.Instance.Identifier == destination);
            var renderCount = zone.RenderCount;
            var dropTask = comp.Find($"[identifier='{destination}']").DropAsync(new DragEventArgs());
            try
            {
                zone.WaitForAssertion(() => zone.RenderCount.Should().BeGreaterThan(renderCount));
                dropTask.IsCompleted.Should().BeFalse();
            }
            finally
            {
                await comp.InvokeAsync(resetItem.SetVoidResult);
                await dropTask;
            }
        }

        /// <summary>
        /// Checks the visible draggable items in DOM order, excluding the reorder placeholder.
        /// </summary>
        private static void AssertZoneOrder(IRenderedComponent<MudDropContainer<OrderItem>> comp, string zone, params string[] expected)
            => comp.FindAll($"[identifier='{zone}'] .mud-drop-item-draggable").Select(x => x.TextContent).Should().Equal(expected);

        private sealed class OrderItem(string name, string zone)
        {
            public string Name { get; } = name;
            public string Zone { get; set; } = zone;
            public bool Hidden { get; set; }
        }

        [Test]
        public async Task DropZone_OnlyZone()
        {
            var comp = Context.Render<DropZoneVisbilityTest>();

            var container = comp.Find(".mud-drop-container");
            container.Children.Should().HaveCount(2);

            var firstDropZone = container.Children[0];
            firstDropZone.Children.Should().ContainSingle();
            firstDropZone.Children[0].TextContent.Should().Be("Drop Zone 1");

            var secondDropZone = container.Children[1];
            secondDropZone.Children.Should().HaveCount(3);

            secondDropZone.Children[0].TextContent.Should().Be("Drop Zone 2");
            secondDropZone.Children[1].TextContent.Should().Be("Second Item");
            secondDropZone.Children[2].TextContent.Should().Be("Third Item");

            await comp.SetParametersAndRenderAsync(x => x.Add(p => p.HideItemsInFirstDropZone, false));

            container = comp.Find(".mud-drop-container");
            firstDropZone = container.Children[0];
            firstDropZone.Children.Should().HaveCount(2);
            firstDropZone.Children[0].TextContent.Should().Be("Drop Zone 1");
            firstDropZone.Children[1].TextContent.Should().Be("First Item");
        }

        [Test]
        public async Task DropZone_Reorder_PlaceIntoEmptyZone()
        {
            var comp = Context.Render<DropZoneReorderTest>();

            comp.Find(".mud-drop-container");
            var firstDropZone = comp.Find(".dropzone-1");
            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");
            firstDropZone.Children[3].TextContent.Trim().Should().Be("Item 2");
            firstDropZone.Children[4].TextContent.Trim().Should().Be("Item 3");
            firstDropZone.Children[5].TextContent.Trim().Should().Be("Item 4");

            var firstDropItem = firstDropZone.Children[2];

            await firstDropItem.DragStartAsync(new DragEventArgs());

            var thirdDropZone = comp.Find(".dropzone-3");
            thirdDropZone.Children.Should().ContainSingle();
            thirdDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });

            await thirdDropZone.DragEnterAsync(new DragEventArgs());

            thirdDropZone.Children.Should().ContainSingle();
            thirdDropZone.Children[0].ClassList.Should().Contain("mud-dropitem-placeholder").And.NotContain("d-none");

            await thirdDropZone.DropAsync(new DragEventArgs());

            thirdDropZone.Children.Should().HaveCount(3);
            thirdDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            thirdDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            thirdDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            thirdDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");

            comp.Instance.IndexHistory.Distinct().Should().ContainSingle().And.Contain(0);
        }

        [Test]
        public async Task DropZone_Reorder_MoveWithinContainer_Down()
        {
            var comp = Context.Render<DropZoneReorderTest>();

            comp.Find(".mud-drop-container");
            var firstDropZone = comp.Find(".dropzone-1");
            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");

            var secondDropItem = firstDropZone.Children[3];
            secondDropItem.TextContent.Trim().Should().Be("Item 2");
            await secondDropItem.DragStartAsync(new DragEventArgs());

            var thirdDropItem = firstDropZone.Children[3];
            thirdDropItem.TextContent.Trim().Should().Be("Item 3");
            await thirdDropItem.DragEnterAsync(new DragEventArgs());

            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[4].ClassList.Should().Contain("mud-dropitem-placeholder").And.NotContain("d-none");

            await firstDropZone.DropAsync(new DragEventArgs());
            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");
            firstDropZone.Children[3].TextContent.Trim().Should().Be("Item 3");
            firstDropZone.Children[4].TextContent.Trim().Should().Be("Item 2");
            firstDropZone.Children[5].TextContent.Trim().Should().Be("Item 4");

            comp.Instance.IndexHistory.Distinct().Should().ContainSingle().And.Contain(2);
        }

        [Test]
        public async Task DropZone_Reorder_MoveWithinContainer_Up()
        {
            var comp = Context.Render<DropZoneReorderTest>();

            comp.Find(".mud-drop-container");
            var firstDropZone = comp.Find(".dropzone-1");
            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");

            var thirdDropItem = firstDropZone.Children[4];
            thirdDropItem.TextContent.Trim().Should().Be("Item 3");
            await thirdDropItem.DragStartAsync(new DragEventArgs());

            var firstDropItem = firstDropZone.Children[1];
            firstDropItem.TextContent.Trim().Should().Be("Item 1");
            await firstDropItem.DragEnterAsync(new DragEventArgs());

            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[2].ClassList.Should().Contain("mud-dropitem-placeholder").And.NotContain("d-none");

            await firstDropZone.DropAsync(new DragEventArgs());
            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");
            firstDropZone.Children[3].TextContent.Trim().Should().Be("Item 3");
            firstDropZone.Children[4].TextContent.Trim().Should().Be("Item 2");
            firstDropZone.Children[5].TextContent.Trim().Should().Be("Item 4");

            comp.Instance.IndexHistory.Distinct().Should().ContainSingle().And.Contain(1);

        }

        [Test]
        public async Task DropZone_Reorder_MoveWithinContainer_ToBottom()
        {
            var comp = Context.Render<DropZoneReorderTest>();

            comp.Find(".mud-drop-container");
            var firstDropZone = comp.Find(".dropzone-1");
            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");

            var secondDropItem = firstDropZone.Children[3];
            secondDropItem.TextContent.Trim().Should().Be("Item 2");
            await secondDropItem.DragStartAsync(new DragEventArgs());

            var lastDropItem = firstDropZone.Children[4];
            lastDropItem.TextContent.Trim().Should().Be("Item 4");
            await lastDropItem.DragEnterAsync(new DragEventArgs());

            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[5].ClassList.Should().Contain("mud-dropitem-placeholder").And.NotContain("d-none");

            await firstDropZone.DropAsync(new DragEventArgs());
            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");
            firstDropZone.Children[3].TextContent.Trim().Should().Be("Item 3");
            firstDropZone.Children[4].TextContent.Trim().Should().Be("Item 4");
            firstDropZone.Children[5].TextContent.Trim().Should().Be("Item 2");

            comp.Instance.IndexHistory.Distinct().Should().ContainSingle().And.Contain(3);

        }

        [Test]
        public async Task DropZone_Reorder_MoveWithinContainer_Top()
        {
            var comp = Context.Render<DropZoneReorderTest>();

            comp.Find(".mud-drop-container");
            var firstDropZone = comp.Find(".dropzone-1");
            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");

            var thirdDropItem = firstDropZone.Children[4];
            thirdDropItem.TextContent.Trim().Should().Be("Item 3");
            await thirdDropItem.DragStartAsync(new DragEventArgs());

            var firstDropItem = firstDropZone.Children[0];
            firstDropItem.TextContent.Trim().Should().BeEmpty();
            await firstDropItem.DragEnterAsync(new DragEventArgs());

            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain("mud-dropitem-placeholder").And.NotContain("d-none");

            await firstDropZone.DropAsync(new DragEventArgs());
            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 3");
            firstDropZone.Children[3].TextContent.Trim().Should().Be("Item 1");
            firstDropZone.Children[4].TextContent.Trim().Should().Be("Item 2");
            firstDropZone.Children[5].TextContent.Trim().Should().Be("Item 4");

            comp.Instance.IndexHistory.Distinct().Should().ContainSingle().And.Contain(0);
        }

        [Test]
        public async Task DropZone_Reorder_MoveWithinContainer_NoChange()
        {
            var comp = Context.Render<DropZoneReorderTest>();

            comp.Find(".mud-drop-container");
            var firstDropZone = comp.Find(".dropzone-1");
            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");

            var secondDropItem = firstDropZone.Children[3];
            secondDropItem.TextContent.Trim().Should().Be("Item 2");
            await secondDropItem.DragStartAsync(new DragEventArgs());

            await firstDropZone.DropAsync(new DragEventArgs());
            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");
            firstDropZone.Children[3].TextContent.Trim().Should().Be("Item 2");
            firstDropZone.Children[4].TextContent.Trim().Should().Be("Item 3");
            firstDropZone.Children[5].TextContent.Trim().Should().Be("Item 4");

            comp.Instance.IndexHistory.Distinct().Should().ContainSingle().And.Contain(1);
        }

        [Test]
        public async Task DropZone_Reorder_MoveBetweenZones()
        {
            var comp = Context.Render<DropZoneReorderTest>();

            comp.Find(".mud-drop-container");
            var firstDropZone = comp.Find(".dropzone-1");
            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");

            var secondDropZone = comp.Find(".dropzone-2");

            var secondDropItemInFirstZone = firstDropZone.Children[3];
            secondDropItemInFirstZone.TextContent.Trim().Should().Be("Item 2");
            await secondDropItemInFirstZone.DragStartAsync(new DragEventArgs());

            await secondDropZone.DragEnterAsync(new DragEventArgs());

            var firstItemInSecondDropZone = secondDropZone.Children[3];
            firstItemInSecondDropZone.TextContent.Trim().Should().Be("Item 6");
            await firstItemInSecondDropZone.DragEnterAsync(new DragEventArgs());

            secondDropZone.Children.Should().HaveCount(4);
            secondDropZone.Children[3].ClassList.Should().Contain("mud-dropitem-placeholder").And.NotContain("d-none");

            await secondDropZone.DropAsync(new DragEventArgs());
            firstDropZone.Children.Should().HaveCount(5);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");
            firstDropZone.Children[3].TextContent.Trim().Should().Be("Item 3");
            firstDropZone.Children[4].TextContent.Trim().Should().Be("Item 4");

            secondDropZone.Children.Should().HaveCount(5);
            secondDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            secondDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            secondDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            secondDropZone.Children[2].TextContent.Trim().Should().Be("Item 5");
            secondDropZone.Children[3].TextContent.Trim().Should().Be("Item 6");
            secondDropZone.Children[4].TextContent.Trim().Should().Be("Item 2");

            await secondDropZone.Children[3].DragStartAsync(new DragEventArgs());
            await firstDropZone.DragEnterAsync(new DragEventArgs());
            await firstDropZone.Children[3].DragEnterAsync(new DragEventArgs());
            await firstDropZone.DropAsync(new DragEventArgs());

            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");
            firstDropZone.Children[3].TextContent.Trim().Should().Be("Item 3");
            firstDropZone.Children[4].TextContent.Trim().Should().Be("Item 6");
            firstDropZone.Children[5].TextContent.Trim().Should().Be("Item 4");

            secondDropZone.Children.Should().HaveCount(4);
            secondDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            secondDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            secondDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            secondDropZone.Children[2].TextContent.Trim().Should().Be("Item 5");
            secondDropZone.Children[3].TextContent.Trim().Should().Be("Item 2");

            await firstDropZone.Children[4].DragStartAsync(new DragEventArgs());
            await secondDropZone.DragEnterAsync(new DragEventArgs());
            await secondDropZone.Children[3].DragEnterAsync(new DragEventArgs());
            await secondDropZone.DropAsync(new DragEventArgs());

            firstDropZone.Children.Should().HaveCount(5);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");
            firstDropZone.Children[3].TextContent.Trim().Should().Be("Item 3");
            firstDropZone.Children[4].TextContent.Trim().Should().Be("Item 4");

            secondDropZone.Children.Should().HaveCount(5);
            secondDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            secondDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            secondDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            secondDropZone.Children[2].TextContent.Trim().Should().Be("Item 5");
            secondDropZone.Children[3].TextContent.Trim().Should().Be("Item 2");
            secondDropZone.Children[4].TextContent.Trim().Should().Be("Item 6");

            await secondDropZone.Children[3].DragStartAsync(new DragEventArgs());
            await firstDropZone.DragEnterAsync(new DragEventArgs());
            await firstDropZone.Children[2].DragEnterAsync(new DragEventArgs());
            await firstDropZone.DropAsync(new DragEventArgs());

            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");
            firstDropZone.Children[3].TextContent.Trim().Should().Be("Item 2");
            firstDropZone.Children[4].TextContent.Trim().Should().Be("Item 3");
            firstDropZone.Children[5].TextContent.Trim().Should().Be("Item 4");

            secondDropZone.Children.Should().HaveCount(4);
            secondDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            secondDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            secondDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            secondDropZone.Children[2].TextContent.Trim().Should().Be("Item 5");
            secondDropZone.Children[3].TextContent.Trim().Should().Be("Item 6");

            comp.Instance.IndexHistory.Should().ContainInOrder(
                new[] { 2, 2, 2, 1 });

        }

        [Test]
        public async Task DropZone_Item_ClassSelector()
        {
            var comp = Context.Render<DropZoneItemClassSelectorTest>();

            comp.Find(".mud-drop-container");
            var firstDropZone = comp.Find(".dropzone-1");
            var secondDropItemInFirstZone = firstDropZone.Children[3];
            secondDropItemInFirstZone.TextContent.Should().Be("Item 2");
            secondDropItemInFirstZone.ClassList.Should().Contain("mud-theme-primary");

            var secondDropZone = comp.Find(".dropzone-2");

            await secondDropItemInFirstZone.DragStartAsync(new DragEventArgs());

            await secondDropZone.DragEnterAsync(new DragEventArgs());

            var firstItemInSecondDropZone = secondDropZone.Children[3];
            await firstItemInSecondDropZone.DragEnterAsync(new DragEventArgs());

            await secondDropZone.DropAsync(new DragEventArgs());
            secondDropZone.Children.Should().HaveCount(5);
            secondDropZone.Children[4].TextContent.Should().Be("Item 2");
            secondDropZone.Children[4].ClassList.Should().Contain("mud-theme-secondary");
        }

        [Test]
        public async Task DropZone_Item_OnItemPicked()
        {
            var comp = Context.Render<DropZoneItemOnItemPickedTest>();

            comp.Find(".mud-drop-container");
            var firstDropZone = comp.Find(".dropzone-1");
            var secondDropItemInFirstZone = firstDropZone.Children[3];
            secondDropItemInFirstZone.TextContent.Should().Be("Item 2");
            await secondDropItemInFirstZone.DragStartAsync(new DragEventArgs());

            var secondDropZone = comp.Find(".dropzone-2");
            await secondDropZone.DragEnterAsync(new DragEventArgs());

            var firstItemInSecondDropZone = secondDropZone.Children[3];
            await firstItemInSecondDropZone.DragEnterAsync(new DragEventArgs());

            var message = comp
                .FindAll(".mud-typography")
                .Select(c => c.TextContent).FirstOrDefault(t => t.Contains("Draging Started"));
            message.Should().Be("Draging Started for [Item 2]");
        }

        [Test]
        public async Task DropZone_Reorder_NoPreviewOnSameItem()
        {
            var comp = Context.Render<DropZoneReorderTest>();

            comp.Find(".mud-drop-container");
            var firstDropZone = comp.Find(".dropzone-1");
            firstDropZone.Children.Should().HaveCount(6);
            firstDropZone.Children[0].ClassList.Should().Contain(new[] { "d-none", "mud-dropitem-placeholder" });
            firstDropZone.Children[1].ClassList.Should().Contain("mud-drop-item-preview-start");
            firstDropZone.Children[1].GetAttribute("draggable").Should().Be("false");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 1");

            var thirdDropItem = firstDropZone.Children[4];
            thirdDropItem.TextContent.Trim().Should().Be("Item 3");
            await thirdDropItem.DragStartAsync(new DragEventArgs());

            firstDropZone.Children.Should().HaveCount(5);
            firstDropZone.Children[0].TextContent.Trim().Should().BeNullOrEmpty();
            firstDropZone.Children[1].TextContent.Trim().Should().Be("Item 1");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 2");
            firstDropZone.Children[3].TextContent.Trim().Should().Be("Item 3");
            firstDropZone.Children[4].TextContent.Trim().Should().Be("Item 4");

            await firstDropZone.Children[3].DragEnterAsync(new DragEventArgs());

            firstDropZone.Children.Should().HaveCount(5);
            firstDropZone.Children[0].TextContent.Trim().Should().BeNullOrEmpty();
            firstDropZone.Children[1].TextContent.Trim().Should().Be("Item 1");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 2");
            firstDropZone.Children[3].TextContent.Trim().Should().Be("Item 3");
            firstDropZone.Children[4].TextContent.Trim().Should().Be("Item 4");

            await firstDropZone.Children[2].DragEnterAsync(new DragEventArgs());

            firstDropZone.Children.Should().HaveCount(5);
            firstDropZone.Children[0].TextContent.Trim().Should().BeNullOrEmpty();
            firstDropZone.Children[1].TextContent.Trim().Should().Be("Item 1");
            firstDropZone.Children[2].TextContent.Trim().Should().Be("Item 2");
            firstDropZone.Children[3].TextContent.Trim().Should().Be("Item 3");
            firstDropZone.Children[4].TextContent.Trim().Should().Be("Item 4");
        }

        [Test]
        public async Task DropZone_DragFinished_DropNotAllowed_KeepOrder()
        {
            var comp = Context.Render<DropZoneDraggingTestCantDropSecondZoneTest>();

            var container = comp.Find(".mud-drop-container");
            container.Children.Should().HaveCount(2);

            var firstDropZone = container.Children[0];
            var secondDropZone = container.Children[1];

            secondDropZone.Children.Should().HaveCount(3);
            var secondDropItem = secondDropZone.Children[1];
            var secondDropItemText = secondDropItem.Children[0].TextContent;

            secondDropItemText.Should().Be("Second Item");

            await secondDropItem.DragStartAsync(new DragEventArgs());

            //drop item in first zone
            await firstDropZone.DropAsync(new DragEventArgs());

            //reload DOM references
            container = comp.Find(".mud-drop-container");
            secondDropZone = container.Children[1];
            secondDropItem = secondDropZone.Children[1];
            secondDropItemText = secondDropItem.Children[0].TextContent;

            secondDropItemText.Should().Be("Second Item");
        }

        [Test]
        public async Task DropZone_IsOrigin()
        {
            var comp = Context.Render<DropZoneBasicTest>();

            var container = comp.Find(".mud-drop-container");
            container.Children.Should().HaveCount(2);

            var firstDropZone = container.Children[0];
            firstDropZone.Children.Should().HaveCount(2);

            var firstDropItem = firstDropZone.Children[1];

            firstDropItem.TextContent.Should().Be("First Item");
            await firstDropItem.DragStartAsync(new DragEventArgs());

            var containerComponent = comp.FindComponent<MudDropContainer<DropZoneBasicTest.SimpleDropItem>>();
            containerComponent.Instance.IsOrigin(0, "Column 1").Should().Be(true);
        }

        [Test]
        public async Task DropZone_GetTransactionOriginZoneIdentifier()
        {
            var comp = Context.Render<DropZoneBasicTest>();

            var container = comp.Find(".mud-drop-container");
            container.Children.Should().HaveCount(2);

            var firstDropZone = container.Children[0];
            firstDropZone.Children.Should().HaveCount(2);

            var firstDropItem = firstDropZone.Children[1];

            firstDropItem.TextContent.Should().Be("First Item");
            await firstDropItem.DragStartAsync(new DragEventArgs());

            var containerComponent = comp.FindComponent<MudDropContainer<DropZoneBasicTest.SimpleDropItem>>();
            containerComponent.Instance.GetTransactionOriginZoneIdentifier().Should().Be("Column 1");
        }

        [Test]
        public async Task DropZone_DragHandle()
        {
            var comp = Context.Render<DropZoneDragHandleTest>();

            var container = comp.Find(".mud-drop-container");
            var firstDropZone = container.Children[0];
            var dropItem = firstDropZone.Children[0];

            // Outer item should NOT be draggable when a handle is present
            dropItem.GetAttribute("draggable").Should().Be("false");

            var dragHandle = dropItem.QuerySelector(".mud-drag-handle");
            dragHandle.Should().NotBeNull();

            // Handle SHOULD be draggable
            dragHandle.GetAttribute("draggable").Should().Be("true");

            // Dragging the handle should start the transaction
            await dragHandle.DragStartAsync(new DragEventArgs());

            var containerComponent = comp.FindComponent<MudDropContainer<DropZoneDragHandleTest.SimpleDropItem>>();
            containerComponent.Instance.TransactionInProgress().Should().BeTrue();

            var secondDropZone = container.Children[1];
            await secondDropZone.DropAsync(new DragEventArgs());

            containerComponent.Instance.TransactionInProgress().Should().BeFalse();

            // Verify item moved
            firstDropZone = comp.Find(".first-drop-zone");
            secondDropZone = comp.Find(".second-drop-zone");

            firstDropZone.Children.Should().BeEmpty();
            secondDropZone.Children.Should().HaveCount(1);
        }

        [Test]
        public void DropZone_MultipleDragHandles()
        {
            var comp = Context.Render<DropZoneMultipleDragHandleTest>();

            var dropItem = comp.Find(".mud-drop-item");
            dropItem.GetAttribute("draggable").Should().Be("false");

            var handle1 = dropItem.QuerySelector(".handle-1");
            var handle2 = dropItem.QuerySelector(".handle-2");

            handle1.Should().NotBeNull();
            handle2.Should().NotBeNull();

            handle1!.GetAttribute("draggable").Should().Be("true");
            handle2!.GetAttribute("draggable").Should().Be("true");

            // Remove one handle
            comp.Instance.SetHandles(false, true);

            dropItem = comp.Find(".mud-drop-item");
            // Still has one handle, so item should not be draggable
            dropItem.GetAttribute("draggable").Should().Be("false");

            handle1 = dropItem.QuerySelector(".handle-1");
            handle2 = dropItem.QuerySelector(".handle-2");
            handle1.Should().BeNull();
            handle2.Should().NotBeNull();

            // Remove the second handle
            comp.Instance.SetHandles(false, false);

            dropItem = comp.Find(".mud-drop-item");
            // No handles left, item should be draggable again
            dropItem.GetAttribute("draggable").Should().Be("true");
        }

        [Test]
        public async Task DropZone_DragHandle_Touch()
        {
            var comp = Context.Render<DropZoneDragHandleTest>();

            var container = comp.Find(".mud-drop-container");
            var firstDropZone = container.Children[0];
            var dropItem = firstDropZone.Children[0];

            var dragHandle = dropItem.QuerySelector(".mud-drag-handle");
            dragHandle.Should().NotBeNull();

            var containerComponent = comp.FindComponent<MudDropContainer<DropZoneDragHandleTest.SimpleDropItem>>();

            // Touching the parent item should NOT start the transaction
            await dropItem.TouchStartAsync(new TouchEventArgs { ChangedTouches = [new TouchPoint { ClientX = 0, ClientY = 0 }] });
            containerComponent.Instance.TransactionInProgress().Should().BeFalse();

            // Touching the handle SHOULD start the transaction
            await dragHandle!.TouchStartAsync(new TouchEventArgs { ChangedTouches = [new TouchPoint { ClientX = 0, ClientY = 0 }] });
            containerComponent.Instance.TransactionInProgress().Should().BeTrue();
        }
    }
}
