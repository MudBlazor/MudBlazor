using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MudBlazor.Services;
using MudBlazor.UnitTests.TestComponents.Tabs;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    /// <summary>
    /// Verifies the identity-based selection design for <see cref="MudTabs"/>:
    /// the selected tab panel instance is the identity, the index is projected from it,
    /// and reconciliation happens once per settled render.
    /// </summary>
    [TestFixture]
    public class TabsIdentityDesignTests : BunitTest
    {
        [SetUp]
        public override void Setup()
        {
            base.Setup();
            Context.Services.Add(new ServiceDescriptor(typeof(IResizeObserverFactory), new MockResizeObserverFactory()));
        }

        /// <summary>
        /// Point 2 and point 5: the parent keeps its unchanged (now stale) index after a panel before the
        /// selection is removed. The value matches what the component itself last published, so it is an
        /// echo, not a request. The selected instance must survive and its index must be recomputed once.
        /// </summary>
        [Test]
        public async Task RemoveBeforeSelected_ParentIndexUnchanged_KeepsInstanceAndReprojectsIndex()
        {
            var comp = Render(TabsIdentityDesignTest.ScenarioKind.RemoveBeforeSelected);

            await ClickTab(comp, "C");
            AssertSelection(comp, "C", 2);
            comp.Instance.ReportedIndexes.Should().Equal(2);

            var selectedPanel = comp.Instance.Tabs!.ActivePanel;

            await comp.Find("button.identity-action").ClickAsync();

            AssertSelection(comp, "C", 1);
            comp.Instance.Tabs!.ActivePanel.Should().BeSameAs(selectedPanel);
            comp.Instance.ReportedIndexes.Should().Equal(2, 1);
            comp.Instance.ActiveIndex.Should().Be(1);
        }

        /// <summary>
        /// The maintainer's worked case: list [B, C, D] with B selected at 0, then A is inserted and sorts
        /// to the front while the parent asks for index 2 in the same batch. The parent's request is
        /// applied against the settled list, so C is selected at 2 and nothing is published back.
        /// </summary>
        [Test]
        public async Task InsertBeforeSelected_WithParentRequestInSameBatch_ParentRequestWins()
        {
            var comp = Render(TabsIdentityDesignTest.ScenarioKind.InsertBeforeSelectedWithParentRequest);

            AssertSelection(comp, "B", 0);
            comp.Instance.ReportedIndexes.Should().BeEmpty();

            await comp.Find("button.identity-action").ClickAsync();

            comp.Instance.Items.Should().Equal("B", "C", "D", "A");
            comp.Instance.Tabs!.Panels.Select(x => x.Text).Should().Equal("A", "B", "C", "D");
            AssertSelection(comp, "C", 2);
            comp.Instance.ReportedIndexes.Should().BeEmpty();
        }

        /// <summary>
        /// Point 4 and point 5: a panel is removed while a replacement registers in the same render.
        /// Reconciliation must wait for the settled render and must publish at most one index.
        /// </summary>
        [Test]
        public async Task RemoveWhileReplacementRegisters_ReconcilesOnceOnSettledRender()
        {
            var comp = Render(TabsIdentityDesignTest.ScenarioKind.RemoveWhileReplacementRegisters);

            await ClickTab(comp, "B");
            AssertSelection(comp, "B", 1);

            await comp.Find("button.identity-action").ClickAsync();

            comp.Instance.Items.Should().Equal("A", "C", "D");
            comp.Instance.Tabs!.ActivePanel.Should().NotBeNull();
            // The selected instance was disposed. The documented fallback keeps the vacated index when a
            // remaining panel occupies it (same rule as SelectedRemovalFallback_KeepsIndexWhenReplacementHasSameIndex).
            comp.Instance.Tabs!.ActivePanel!.Text.Should().Be("C");
            comp.Instance.Tabs!.ActivePanelIndex.Should().Be(1);
            comp.Instance.ReportedIndexes.Should().Equal(1);

            var active = comp.FindAll("div.mud-tab.mud-tab-active");
            active.Should().HaveCount(1);
            active[0].TextContent.Trim().Should().Be("C");
            comp.Find(".identity-content").TextContent.Trim().Should().Be("Content of C");
        }

        /// <summary>
        /// Point 3: the initial selection is part of the static markup, before any render happens in the
        /// browser. A static-HTML renderer never runs OnAfterRenderAsync, so this fails if selection is
        /// deferred to the first render's after-phase.
        /// </summary>
        [Test]
        public async Task StaticInitialSelection_IsPresentInStaticHtml()
        {
            var parameters = ParameterView.FromDictionary(new Dictionary<string, object>
            {
                [nameof(TabsIdentityDesignTest.Scenario)] = TabsIdentityDesignTest.ScenarioKind.StaticInitialSelection
            });

            var html = await RenderStaticHtmlAsync(parameters);

            html.Should().Contain("Content of B");
            html.Should().Contain("aria-selected=\"true\"");
            html.Should().Contain("tabindex=\"0\"");
            html.Should().Contain("mud-tab-active");
        }

        /// <summary>
        /// Point 6: with @key, a reordered loop keeps the selected item selected and reprojects its index.
        /// </summary>
        [Test]
        public async Task KeyedReorder_SelectionStaysOnTheSameItem()
        {
            var comp = Render(TabsIdentityDesignTest.ScenarioKind.KeyedReorder);

            await ClickTab(comp, "B");
            AssertSelection(comp, "B", 1);
            var selectedPanel = comp.Instance.Tabs!.ActivePanel;

            await comp.Find("button.identity-action").ClickAsync();

            comp.Instance.Items.Should().Equal("C", "A", "B");
            // The keyed instance survives the reorder and stays selected, and its projected index is
            // still the position it occupies in the component's own panel order.
            comp.Instance.Tabs!.ActivePanel.Should().BeSameAs(selectedPanel);
            comp.Instance.Tabs!.ActivePanel!.Text.Should().Be("B");
            comp.Instance.Tabs!.ActivePanelIndex.Should().Be(1);
            comp.Instance.ReportedIndexes.Should().Equal(1);
            comp.Instance.Tabs!.Panels.Select(x => x.Text).Should().Equal("A", "B", "C");
            comp.FindAll("div.mud-tab").Select(x => x.TextContent.Trim()).Should().Equal("A", "B", "C");
        }

        /// <summary>
        /// Point 6: without @key Blazor may reuse a panel instance for a different item. This documents the
        /// behaviour that makes @key mandatory for <see cref="MudTabPanel"/> in a loop.
        /// </summary>
        [Test]
        public async Task UnkeyedReorder_DocumentsInstanceReuse()
        {
            var comp = Render(TabsIdentityDesignTest.ScenarioKind.UnkeyedReorder);

            await ClickTab(comp, "B");
            var selectedPanel = comp.Instance.Tabs!.ActivePanel;

            await comp.Find("button.identity-action").ClickAsync();

            comp.Instance.Items.Should().Equal("C", "A", "B");

            // The instance stays registered and selected, but Blazor has retargeted it at a different
            // item: the tab the user picked now renders another item's content. This is why MudTabPanel
            // must carry @key in a loop.
            comp.Instance.Tabs!.ActivePanel.Should().NotBeNull();
            comp.Instance.Tabs!.ActivePanel.Should().BeSameAs(selectedPanel);
            comp.Instance.Tabs!.Panels.Should().Contain(comp.Instance.Tabs!.ActivePanel!);
            comp.Instance.Tabs!.Panels.Select(x => x.Text).Should().Equal("C", "A", "B");
            comp.Instance.Tabs!.ActivePanel!.Text.Should().Be("A");
            comp.Instance.Tabs!.ActivePanelIndex.Should().Be(1);
            comp.FindAll("div.mud-tab.mud-tab-active").Should().ContainSingle();
            comp.Find(".identity-content").TextContent.Trim().Should().Be("Content of A");
        }

        /// <summary>
        /// An empty collection renders with no selection at all, and the first panel added afterwards
        /// becomes the selection once.
        /// </summary>
        [Test]
        public async Task EmptyCollection_RendersWithoutSelection_ThenSelectsFirstAddedPanel()
        {
            var comp = Render(TabsIdentityDesignTest.ScenarioKind.EmptyStart);

            comp.Instance.Tabs!.ActivePanel.Should().BeNull();
            comp.Instance.Tabs!.ActivePanelIndex.Should().Be(-1);
            comp.FindAll("div.mud-tab").Should().BeEmpty();
            comp.Instance.ReportedIndexes.Should().BeEmpty();

            await comp.Find("button.identity-action").ClickAsync();

            AssertSelection(comp, "A", 0);
            comp.Instance.ReportedIndexes.Should().BeEmpty();
        }

        /// <summary>
        /// The interactive first render must not publish the index it was given. Point 3 selects during
        /// the normal render, so there is nothing to report back on the first render or on a later
        /// unrelated render.
        /// </summary>
        [Test]
        public async Task InteractiveFirstRender_HasNoDuplicateInitialCallback()
        {
            var comp = Render(TabsIdentityDesignTest.ScenarioKind.RemoveBeforeSelected);

            AssertSelection(comp, "A", 0);
            comp.Instance.ReportedIndexes.Should().BeEmpty();

            await comp.Find("button.identity-unrelated").ClickAsync();

            AssertSelection(comp, "A", 0);
            comp.Instance.ReportedIndexes.Should().BeEmpty();
        }

        /// <summary>
        /// The parent records the callback but never accepts it. The component must not re-emit on
        /// unrelated renders; it settles back on the parent's value with no extra callback.
        /// </summary>
        [Test]
        public async Task ParentIgnoresCallback_DoesNotRepeatEmissionOnUnrelatedRenders()
        {
            var comp = Render(TabsIdentityDesignTest.ScenarioKind.LogOnlyCallback);

            await ClickTab(comp, "B");
            comp.Instance.ReportedIndexes.Should().Equal(1);

            await comp.Find("button.identity-unrelated").ClickAsync();
            await comp.Find("button.identity-unrelated").ClickAsync();

            // The component does not fight the parent: it keeps the instance it published, stays quiet,
            // and the only visible divergence is that the parent's own bound value is still 0 while the
            // component's selection is B at position 1.
            comp.Instance.ReportedIndexes.Should().Equal(1);
            comp.Instance.Tabs!.ActivePanel!.Text.Should().Be("B");
            comp.Instance.Tabs!.Panels.Select((panel, position) => (panel, position)).Single(x => ReferenceEquals(x.panel, comp.Instance.Tabs!.ActivePanel)).position.Should().Be(1);
            comp.Instance.Tabs!.ActivePanelIndex.Should().Be(0);
            comp.FindAll("div.mud-tab.mud-tab-active").Should().ContainSingle();
        }

        /// <summary>
        /// The callback handler reorders the collection, so any snapshot taken before the callback is
        /// stale. The selection must stay on the instance that was picked.
        /// </summary>
        [Test]
        public async Task CallbackReordersPanels_DoesNotUseStaleSnapshot()
        {
            var comp = Render(TabsIdentityDesignTest.ScenarioKind.CallbackReorders);

            await ClickTab(comp, "C");

            comp.Instance.Items.Should().Equal("C", "A", "B");
            comp.Instance.Tabs!.ActivePanel!.Text.Should().Be("C");
            comp.Instance.Tabs!.ActivePanelIndex.Should().Be(2);
            comp.Instance.ReportedIndexes.Should().Equal(2);
            comp.FindAll("div.mud-tab.mud-tab-active").Should().ContainSingle();
        }

        /// <summary>
        /// The callback handler asks for a different panel in the same cycle. That request is applied on
        /// the next reconciliation, and applying it does not publish anything back.
        /// </summary>
        [Test]
        public async Task CallbackRequestsAnotherSelection_IsAppliedOnNextCycle()
        {
            var comp = Render(TabsIdentityDesignTest.ScenarioKind.CallbackRequestsAnother);

            await ClickTab(comp, "C");

            AssertSelection(comp, "B", 1);
            comp.Instance.ReportedIndexes.Should().Equal(2);
        }

        /// <summary>
        /// Two parent requests land before one reconciliation. Only the latest is applied.
        /// </summary>
        [Test]
        public async Task MultipleParentRequestsBeforeReconciliation_LatestWins()
        {
            var comp = Render(TabsIdentityDesignTest.ScenarioKind.MultipleRequestsBeforeReconciliation);

            AssertSelection(comp, "A", 0);
            comp.Instance.ReportedIndexes.Should().BeEmpty();

            await comp.Find("button.identity-action").ClickAsync();

            AssertSelection(comp, "D", 3);
            comp.Instance.ReportedIndexes.Should().BeEmpty();
        }

        /// <summary>
        /// Only the panel identifier changes. Selection is held by instance, so nothing moves and nothing
        /// is published.
        /// </summary>
        [Test]
        public async Task PanelIdChange_KeepsSelectionByInstance()
        {
            var comp = Render(TabsIdentityDesignTest.ScenarioKind.PanelIdChange);

            await ClickTab(comp, "B");
            var selectedPanel = comp.Instance.Tabs!.ActivePanel;
            comp.Instance.ReportedIndexes.Should().Equal(1);

            await comp.Find("button.identity-action").ClickAsync();

            comp.Instance.Tabs!.ActivePanel.Should().BeSameAs(selectedPanel);
            AssertSelection(comp, "B", 1);
            comp.Instance.ReportedIndexes.Should().Equal(1);
        }

        /// <summary>
        /// A drag that moves the selected panel to the last position reprojects its index once.
        /// (Moving it to the first position is covered by DragReorder_ActivatesDraggedPanelWithProjectedIndex.)
        /// </summary>
        [Test]
        public async Task DragSelectedPanelToLast_ReprojectsIndexOnce()
        {
            var comp = Render(TabsIdentityDesignTest.ScenarioKind.RemoveBeforeSelected);

            await ClickTab(comp, "B");
            comp.Instance.ReportedIndexes.Should().Equal(1);

            var tabs = comp.Instance.Tabs!;
            var panel = tabs.Panels.Single(x => x.Text == "B");

            await comp.InvokeAsync(() => tabs.ItemUpdated(new MudItemDropInfo<MudTabPanel>(panel, "mud-drop-zone", 2)));

            AssertSelection(comp, "B", 2);
            comp.Instance.ReportedIndexes.Should().Equal(1, 2);
        }

        /// <summary>
        /// After the parent clears the selection the component holds no selected instance, and a later
        /// unrelated render must not reselect anything. This also exercises the settled-render path with
        /// no selection at all, where the position check has nothing to compare.
        /// </summary>
        [Test]
        public async Task ClearedSelection_StaysClearedOnUnrelatedRender()
        {
            var comp = Render(TabsIdentityDesignTest.ScenarioKind.ClearSelection);

            AssertSelection(comp, "A", 0);

            await comp.Find("button.identity-action").ClickAsync();

            comp.Instance.Tabs!.ActivePanel.Should().BeNull();
            comp.Instance.Tabs!.ActivePanelIndex.Should().Be(-1);
            comp.FindAll("div.mud-tab.mud-tab-active").Should().BeEmpty();
            // The parent asked for -1 itself, so the component has nothing to publish back.
            comp.Instance.ReportedIndexes.Should().BeEmpty();

            await comp.Find("button.identity-unrelated").ClickAsync();

            comp.Instance.Tabs!.ActivePanel.Should().BeNull();
            comp.Instance.Tabs!.ActivePanelIndex.Should().Be(-1);
            comp.Instance.ReportedIndexes.Should().BeEmpty();
        }

        private async Task<string> RenderStaticHtmlAsync(ParameterView parameters)
        {
            await using var renderer = new HtmlRenderer(Context.Services, NullLoggerFactory.Instance);

            return await renderer.Dispatcher.InvokeAsync(async () =>
            {
                var output = await renderer.RenderComponentAsync<TabsIdentityDesignTest>(parameters);
                return output.ToHtmlString();
            });
        }

        private IRenderedComponent<TabsIdentityDesignTest> Render(TabsIdentityDesignTest.ScenarioKind scenario) =>
            Context.Render<TabsIdentityDesignTest>(parameters => parameters.Add(x => x.Scenario, scenario));

        private static async Task ClickTab(IRenderedComponent<TabsIdentityDesignTest> comp, string text)
        {
            var tab = comp.FindAll("div.mud-tab").Single(x => x.TextContent.Trim() == text);
            await tab.ClickAsync();
        }

        private static void AssertSelection(IRenderedComponent<TabsIdentityDesignTest> comp, string text, int index)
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
        }
    }
}
