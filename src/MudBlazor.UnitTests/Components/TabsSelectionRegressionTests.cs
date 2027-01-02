using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using MudBlazor.UnitTests.TestComponents.Tabs;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class TabsSelectionRegressionTests : BunitTest
    {
        [SetUp]
        public override void Setup()
        {
            base.Setup();
            Context.Services.Add(new ServiceDescriptor(typeof(IResizeObserverFactory), new MockResizeObserverFactory()));
        }

        [Test]
        public async Task SortInsert_KeepsActivePanelAndProjectsIndex()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.SortInsert);

            await ClickScenarioAction(comp);

            AssertSelection(comp, "B", 1);
            comp.Instance.ReportedIndexes.Should().Equal(1);
        }

        /// <summary>After an inserted panel sorts before the selection, keyboard activation uses the settled order (#14721).</summary>
        [Test]
        public async Task KeyboardAfterSortInsert_ActivatesNextPanel()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.SortInsert);

            await ClickScenarioAction(comp);

            AssertSelection(comp, "B", 1);
            comp.Instance.ReportedIndexes.Should().Equal(1);

            var tab = comp.FindAll("div.mud-tab").Single(x => x.TextContent.Trim() == "B");
            await tab.KeyDownAsync(new KeyboardEventArgs { Key = "ArrowRight" });
            tab = comp.FindAll("div.mud-tab").Single(x => x.TextContent.Trim() == "C");
            await tab.KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

            AssertSelection(comp, "C", 2);
            comp.Instance.ReportedIndexes.Should().Equal(1, 2);
        }

        /// <summary>Dragging a panel keeps that instance selected and reports only its projected index (#14721).</summary>
        [Test]
        public async Task DragReorder_ActivatesDraggedPanelWithProjectedIndex()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.DragReorder);
            await ClickTab(comp, "C");
            var tabs = comp.Instance.Tabs!;
            var panel = tabs.Panels.Single(x => x.Text == "C");

            await comp.InvokeAsync(() => tabs.ItemUpdated(new MudItemDropInfo<MudTabPanel>(panel, "mud-drop-zone", 0)));

            AssertSelection(comp, "C", 0);
            comp.Instance.ReportedIndexes.Should().Equal(1, 0);
        }

        [Test]
        public async Task ParentAddSelect_UsesNewOrderWithoutCallbackEcho()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.ParentAddSelect);

            await ClickScenarioAction(comp);

            AssertSelection(comp, "Beta", 1);
            comp.Instance.ReportedIndexes.Should().BeEmpty();
            comp.Instance.Names.Should().HaveCount(3);
            comp.Find("button.scenario-action").HasAttribute("disabled").Should().BeTrue();

            await comp.InvokeAsync(() => comp.Instance.RunActionAsync());
            comp.Instance.Names.Should().HaveCount(3);
        }

        [Test]
        public async Task CallbackAdd_KeepsSelectedPanelAndReportsProjectedIndex()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.CallbackAdd);

            await ClickTab(comp, "C");

            AssertSelection(comp, "C", 2);
            comp.Instance.ReportedIndexes.Should().Equal(1, 2);
        }

        [Test]
        public async Task AddClear_SelectsInsertedPanelAndDoesNotReselectOnAppend()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.AddClear);

            await ClickScenarioAction(comp);
            AssertSelection(comp, "A", 0);
            comp.Instance.ReportedIndexes.Should().Equal(0);

            await ClickScenarioAction(comp);
            AssertSelection(comp, "A", 0);
            comp.Instance.ReportedIndexes.Should().Equal(0);
        }

        [Test]
        public async Task ChildInitAdd_KeepsParentSelectedPanel()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.ChildInitAdd);

            await ClickScenarioAction(comp);

            AssertSelection(comp, "C", 2);
            comp.Instance.ReportedIndexes.Should().Equal(2);
        }

        [Test]
        public async Task ReplaceSelect_UsesFinalSortedOrder()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.ReplaceSelect);

            await ClickScenarioAction(comp);

            AssertSelection(comp, "D", 2);
            comp.Instance.ReportedIndexes.Should().BeEmpty();
        }

        [Test]
        public async Task ReplaceSelectAsync_UsesFinalSortedOrderAfterYield()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.ReplaceSelectAsync);

            await ClickScenarioAction(comp);

            AssertSelection(comp, "D", 2);
            comp.Instance.ReportedIndexes.Should().BeEmpty();
        }

        [Test]
        public async Task OneWayAddSelect_UsesParentIntentWithoutCallback()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.OneWayAddSelect);

            await ClickTab(comp, "C");
            await ClickScenarioAction(comp);

            AssertSelection(comp, "Beta", 1);
            comp.Instance.ReportedIndexes.Should().BeEmpty();
        }

        [Test]
        public async Task DisabledLoad_SelectsFirstValidPanelOnce()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.DisabledLoad);

            await ClickScenarioAction(comp);

            AssertSelection(comp, "A", 0);
            comp.Instance.ReportedIndexes.Should().Equal(0);
        }

        [Test]
        public async Task ChildRemove_ProjectsRemainingSelectedPanel()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.ChildRemove);

            await ClickScenarioAction(comp);
            await comp.Find("button.child-action").ClickAsync();

            AssertSelection(comp, "C", 0);
            comp.Instance.ReportedIndexes.Should().Equal(0);
        }

        [Test]
        public async Task ChildAdd_KeepsRemainingSelectedPanel()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.ChildAdd);

            await ClickScenarioAction(comp);
            await comp.Find("button.child-action").ClickAsync();

            AssertSelection(comp, "C", 2);
            comp.Instance.ReportedIndexes.Should().Equal(2);
        }

        [Test]
        public void InitialSortDisabled_ResolvesConfiguredIndexAfterRegistration()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.InitialSortDisabled);

            AssertSelection(comp, "B", 1);
            comp.Instance.ReportedIndexes.Should().BeEmpty();
        }

        [Test]
        public async Task ReplaceInitialSortDisabled_ResolvesReplacementIndex()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.ReplaceInitialSortDisabled);

            await ClickScenarioAction(comp);

            AssertSelection(comp, "X", 1);
            comp.Instance.ReportedIndexes.Should().Equal(0);
        }

        [Test]
        public async Task WholeDisabledAdd_PreservesSelectionAndDoesNotClearIndex()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.WholeDisabledAdd);

            await ClickScenarioAction(comp);
            AssertSelection(comp, "B", 0);

            await comp.Find("button.toggle-disabled").ClickAsync();
            AssertSelection(comp, "B", 0);
            comp.Instance.ReportedIndexes.Should().BeEmpty();
        }

        [Test]
        public async Task IgnoreDisabledAdd_PreservesExplicitDisabledSelection()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.IgnoreDisabledAdd);

            await ClickScenarioAction(comp);
            AssertSelection(comp, "B", 0);

            await ClickScenarioAction(comp);
            AssertSelection(comp, "B", 0);
            comp.Instance.ReportedIndexes.Should().BeEmpty();
        }

        [Test]
        public async Task RemoveFirstSelectLast_ClampsOutOfRangeIndex()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.RemoveFirstSelectLast);

            await ClickScenarioAction(comp);

            AssertSelection(comp, "C", 1);
            comp.Instance.ReportedIndexes.Should().Equal(1);
        }

        [Test]
        public async Task RemoveClear_ResolvesAgainstRemainingPanels()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.RemoveClear);

            await ClickScenarioAction(comp);

            AssertSelection(comp, "C", 0);
            comp.Instance.ReportedIndexes.Should().Equal(0);
        }

        [Test]
        public async Task AppendClear_SelectsAppendedPanel()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.AppendClear);

            await ClickScenarioAction(comp);

            AssertSelection(comp, "Z", 2);
            comp.Instance.ReportedIndexes.Should().Equal(2);
        }

        [Test]
        public async Task LogCallbackAddSelect_DoesNotTreatLoggingAsTwoWayBinding()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.LogCallbackAddSelect);

            await ClickTab(comp, "C");
            await ClickScenarioAction(comp);

            AssertSelection(comp, "Beta", 1);
            comp.Instance.ReportedIndexes.Should().Equal(1);
        }

        [Test]
        public async Task EmptyLoadZero_SelectsSortedFirstPanelWithoutCallback()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.EmptyLoadZero);

            await ClickScenarioAction(comp);

            AssertSelection(comp, "A", 0);
            comp.Instance.ReportedIndexes.Should().BeEmpty();
        }

        [Test]
        public async Task SelectedRemovalFallback_KeepsIndexWhenReplacementHasSameIndex()
        {
            var comp = Render(TabsSelectionRegressionTest.ScenarioKind.SelectedRemovalFallback);

            await ClickScenarioAction(comp);
            await ClickScenarioAction(comp);

            AssertSelection(comp, "C", 1);
            comp.Instance.ReportedIndexes.Should().BeEmpty();
        }

        private IRenderedComponent<TabsSelectionRegressionTest> Render(TabsSelectionRegressionTest.ScenarioKind scenario) =>
            Context.Render<TabsSelectionRegressionTest>(parameters => parameters.Add(x => x.Scenario, scenario));

        private static async Task ClickScenarioAction(IRenderedComponent<TabsSelectionRegressionTest> comp) =>
            await comp.Find("button.scenario-action").ClickAsync();

        private static async Task ClickTab(IRenderedComponent<TabsSelectionRegressionTest> comp, string text)
        {
            var tab = comp.FindAll("div.mud-tab").Single(x => x.TextContent.Trim() == text);
            await tab.ClickAsync();
        }

        private static void AssertSelection(IRenderedComponent<TabsSelectionRegressionTest> comp, string text, int index)
        {
            var tabs = comp.Instance.Tabs!;
            tabs.ActivePanel.Should().NotBeNull();
            tabs.ActivePanel!.Text.Should().Be(text);
            tabs.ActivePanelIndex.Should().Be(index);

            var active = comp.FindAll("div.mud-tab.mud-tab-active");
            active.Should().HaveCount(1);
            active[0].TextContent.Trim().Should().Be(text);
            active[0].GetAttribute("aria-selected").Should().Be("true");
            active[0].GetAttribute("tabindex").Should().Be("0");
            comp.FindAll("div.mud-tab[tabindex='0']").Should().ContainSingle();
            comp.FindAll("div.mud-tab:not(.mud-tab-active)").Should().OnlyContain(x => x.GetAttribute("tabindex") == "-1");
            comp.Find(".selection-content").TextContent.Trim().Should().Be($"Content of {text}");
        }
    }
}
