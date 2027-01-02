using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    /// <summary>
    /// Documents how <see cref="MudTabs.OnPreviewInteraction"/> behaves for a parent-bound index change (#14721).
    /// </summary>
    [TestFixture]
    public class TabsParentPreviewInteractionTests : BunitTest
    {
        private readonly List<string> _log = [];
        private readonly List<int> _callbacks = [];
        private bool _cancel;
        private int? _rewriteTo;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            Context.Services.Add(new ServiceDescriptor(typeof(IResizeObserverFactory), new MockResizeObserverFactory()));
            _log.Clear();
            _callbacks.Clear();
            _cancel = false;
            _rewriteTo = null;
        }

        private static RenderFragment Panels() => builder =>
        {
            var seq = 0;
            foreach (var name in new[] { "One", "Two", "Three" })
            {
                builder.OpenComponent<MudTabPanel>(seq++);
                builder.AddAttribute(seq++, nameof(MudTabPanel.Text), name);
                builder.AddAttribute(seq++, nameof(MudTabPanel.ChildContent), (RenderFragment)(b => b.AddContent(0, $"Content of {name}")));
                builder.CloseComponent();
            }
        };

        private IRenderedComponent<MudTabs> RenderTabs(int index) =>
            Context.Render<MudTabs>(parameters =>
            {
                parameters.Add(x => x.ActivePanelIndex, index);
                parameters.Add(x => x.ChildContent, Panels());
                parameters.Add(x => x.OnPreviewInteraction, args =>
                {
                    _log.Add($"{args.InteractionType}:{args.PanelIndex}");
                    args.Cancel = _cancel;
                    if (_rewriteTo.HasValue)
                    {
                        args.PanelIndex = _rewriteTo.Value;
                    }

                    return Task.CompletedTask;
                });
                parameters.Add(x => x.ActivePanelIndexChanged, EventCallback.Factory.Create<int>(this, value => _callbacks.Add(value)));
            });

        private static string Observed(IRenderedComponent<MudTabs> comp)
        {
            var selected = comp.FindAll("div.mud-tab[aria-selected=true]").Select(x => x.TextContent.Trim()).ToArray();
            var stops = comp.FindAll("div.mud-tab[tabindex='0']").Count;
            return $"selected=[{string.Join(",", selected)}] stops={stops} index={comp.Instance.ActivePanelIndex} panel={comp.Instance.ActivePanel?.Text}";
        }

        [Test]
        public void ParentIndexChange_InvokesPreviewOnceAndSelectsPanel()
        {
            var comp = RenderTabs(0);

            comp.Render(p => p.Add(x => x.ActivePanelIndex, 2));

            _log.Should().Equal("Activate:2");
            _callbacks.Should().BeEmpty();
            Observed(comp).Should().Be("selected=[Three] stops=1 index=2 panel=Three");
        }

        /// <summary>Cancelling the preview of a parent-bound change reports nothing and the parent's index stays selected, as before.</summary>
        [Test]
        public void ParentIndexChange_CancelledPreview_KeepsParentIndexWithoutCallback()
        {
            var comp = RenderTabs(0);
            _cancel = true;

            comp.Render(p => p.Add(x => x.ActivePanelIndex, 1));

            _log.Should().Equal("Activate:1");
            _callbacks.Should().BeEmpty();
            Observed(comp).Should().Be("selected=[Two] stops=1 index=1 panel=Two");
        }

        /// <summary>A preview that rewrites PanelIndex for a parent-bound change selects the rewritten panel and reports it.</summary>
        [Test]
        public void ParentIndexChange_RewrittenPreview_SelectsRewrittenPanelAndReportsIt()
        {
            var comp = RenderTabs(0);
            _rewriteTo = 0;

            comp.Render(p => p.Add(x => x.ActivePanelIndex, 2));

            _log.Should().Equal("Activate:2");
            _callbacks.Should().Equal(0);
            comp.FindAll("div.mud-tab[aria-selected=true]").Single().TextContent.Trim().Should().Be("One");
            comp.FindAll("div.mud-tab[tabindex='0']").Should().ContainSingle();
        }

        /// <summary>A user click previews once; the parent echoing the reported value is not previewed again.</summary>
        [Test]
        public async Task UserClick_PreviewsOnce_AndTwoWayEchoIsNotPreviewedAgain()
        {
            var comp = RenderTabs(0);

            await comp.FindAll("div.mud-tab").Single(x => x.TextContent.Trim() == "Three").ClickAsync();
            _log.Should().Equal("Activate:2");
            _callbacks.Should().Equal(2);

            comp.Render(p => p.Add(x => x.ActivePanelIndex, _callbacks[^1]));

            _log.Should().Equal("Activate:2");
            _callbacks.Should().Equal(2);
            Observed(comp).Should().Be("selected=[Three] stops=1 index=2 panel=Three");
        }

        /// <summary>Static SSR and prerender never reach OnAfterRender, so the initial render must already select the requested panel (#14721).</summary>
        [TestCase(1, "Two")]
        [TestCase(0, "One")]
        [TestCase(2, "Three")]
        public async Task StaticRender_InitialIndex_RendersOneSelectedTabStopAndContent(int index, string expected)
        {
            var html = await RenderStaticAsync(index);

            var doc = new AngleSharp.Html.Parser.HtmlParser().ParseDocument(html);
            var selected = doc.QuerySelectorAll("div.mud-tab[aria-selected=true]");
            selected.Should().ContainSingle().Which.TextContent.Trim().Should().Be(expected);
            doc.QuerySelectorAll("div.mud-tab[tabindex='0']").Should().ContainSingle();
            doc.QuerySelectorAll("div.mud-tab[tabindex='-1']").Should().HaveCount(2);
            doc.QuerySelectorAll("[role=tabpanel]").Should().ContainSingle()
                .Which.TextContent.Should().Contain($"Content of {expected}");
        }

        /// <summary>An initial -1 selects the first panel, as it did before panel identity.</summary>
        [Test]
        public async Task StaticRender_InitialNegativeIndex_SelectsFirstPanel()
        {
            var html = await RenderStaticAsync(-1);

            var doc = new AngleSharp.Html.Parser.HtmlParser().ParseDocument(html);
            doc.QuerySelectorAll("div.mud-tab[aria-selected=true]").Should().ContainSingle().Which.TextContent.Trim().Should().Be("One");
            doc.QuerySelectorAll("div.mud-tab[tabindex='0']").Should().ContainSingle();
        }

        /// <summary>Whatever the initial index resolves to, the static render and the settled interactive render agree, so hydration does not change the selection.</summary>
        [TestCase(-1)]
        [TestCase(1)]
        [TestCase(5)]
        public async Task StaticRender_MatchesSettledInteractiveSelection(int index)
        {
            var html = await RenderStaticAsync(index);
            var doc = new AngleSharp.Html.Parser.HtmlParser().ParseDocument(html);
            var staticSelected = doc.QuerySelectorAll("div.mud-tab[aria-selected=true]").Single().TextContent.Trim();

            var comp = RenderTabs(index);

            comp.FindAll("div.mud-tab[aria-selected=true]").Single().TextContent.Trim().Should().Be(staticSelected);
            comp.FindAll("div.mud-tab[tabindex='0']").Should().ContainSingle();
        }

        private async Task<string> RenderStaticAsync(int index)
        {
            await using var htmlRenderer = new Microsoft.AspNetCore.Components.Web.HtmlRenderer(Context.Services, Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance);
            return await htmlRenderer.Dispatcher.InvokeAsync(async () =>
            {
                var output = await htmlRenderer.RenderComponentAsync<MudTabs>(ParameterView.FromDictionary(new Dictionary<string, object>
                {
                    [nameof(MudTabs.ActivePanelIndex)] = index,
                    [nameof(MudTabs.ChildContent)] = Panels(),
                }));
                return output.ToHtmlString();
            });
        }
    }
}
