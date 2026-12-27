using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Moq;
using MudBlazor.UnitTests.TestComponents.Table;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class TableTests : BunitTest
    {
        /// <summary>
        /// A row's index is its position in the filtered items, and duplicates resolve to the first match.
        /// </summary>
        [Test]
        public void TableRowIndex_IsPositionInFilteredItems()
        {
            var comp = Context.Render<TableRowIndexTest>();

            // "a" appears twice, so the third row resolves to the first match, matching List.IndexOf.
            comp.Instance.SeenIndexes.Should().Equal(0, 1, 0, 3);

            var rowIds = comp.FindAll("tbody tr").Select(row => row.Id).ToList();
            rowIds.Should().HaveCount(4);
            rowIds[0].Should().EndWith("_row_0");
            rowIds[1].Should().EndWith("_row_1");
            rowIds[2].Should().EndWith("_row_0");
            rowIds[3].Should().EndWith("_row_3");
        }

        [Test]
        public async Task CustomTableClass()
        {
            var comp = Context.Render<TableRowClickTest>();
            var table = comp.FindComponent<MudTable<int>>();
            await table.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.TableClass, "table-custom-class"));
            table.Markup.Should().Contain("class=\"mud-table-root table-custom-class\"");
        }

        /// <summary>
        /// OnRowClick event callback should be fired regardless of the selection state
        /// </summary>
        [Test]
        public async Task TableRowClick()
        {
            var comp = Context.Render<TableRowClickTest>();
            comp.Find("p").TextContent.Trim().Should().BeEmpty();
            var trs = comp.FindAll("tr");
            await trs[1].ClickAsync();
            comp.Find("p").TextContent.Trim().Should().Be("0");
            await trs[1].ClickAsync();
            comp.Find("p").TextContent.Trim().Should().Be("0,0");
            await trs[2].ClickAsync();
            comp.Find("p").TextContent.Trim().Should().Be("0,0,1");
            await trs[0].ClickAsync(); // clicking the header should add -1
            comp.Find("p").TextContent.Trim().Should().Be("0,0,1,-1");
            await trs[4].ClickAsync(); // clicking the header should add 100
            comp.Find("p").TextContent.Trim().Should().Be("0,0,1,-1,100");
        }

        /// <summary>
        /// <c>RowHref</c> renders a real link in the first cell of each row, so the browser handles navigation, new tabs and middle clicks.
        /// </summary>
        [Test]
        public void TableRowHref_RendersLinkInFirstCellOnly()
        {
            var comp = Context.Render<TableRowHrefTest>();
            var rows = comp.FindAll("tbody tr");

            rows[0].ClassList.Should().Contain("mud-table-row-link");
            var links = rows[0].QuerySelectorAll("a.mud-table-row-link-anchor");
            links.Should().ContainSingle();
            links[0].GetAttribute("href").Should().Be("/people/1");
            links[0].ParentElement!.GetAttribute("data-label").Should().Be("Name");
            links[0].HasAttribute("target").Should().BeFalse();

            rows[1].QuerySelector("a.mud-table-row-link-anchor")!.GetAttribute("href").Should().Be("/people/2");
        }

        /// <summary>
        /// The row link is empty and named by its cell, so the cell's content (including controls) is never nested in the link.
        /// </summary>
        [Test]
        public void TableRowHref_LinkIsEmptyAndLabelledByCell()
        {
            var comp = Context.Render<TableRowHrefTest>(parameters => parameters.Add(p => p.ButtonInFirstCell, true));
            var cell = comp.FindAll("tbody tr")[0].QuerySelector("td[data-label='Name']")!;
            var link = cell.QuerySelector("a.mud-table-row-link-anchor")!;

            link.ChildNodes.Should().BeEmpty();
            link.GetAttribute("aria-labelledby").Should().Be(cell.Id).And.NotBeNullOrEmpty();
            cell.TextContent.Should().Contain("Ada");
            cell.QuerySelector("button.first-cell-action")!.Closest("a").Should().BeNull();
        }

        /// <summary>
        /// A consumer-supplied <c>id</c> on the cell is kept and used to name the row link.
        /// </summary>
        [Test]
        public void TableRowHref_UsesCellIdForLinkName()
        {
            var comp = Context.Render<TableRowHrefTest>(parameters => parameters.Add(p => p.FirstCellId, "person-name"));
            var cell = comp.FindAll("tbody tr")[0].QuerySelector("td[data-label='Name']")!;

            cell.Id.Should().Be("person-name");
            cell.QuerySelector("a.mud-table-row-link-anchor")!.GetAttribute("aria-labelledby").Should().Be("person-name");
        }

        /// <summary>
        /// Cells without a row link don't get a generated <c>id</c>.
        /// </summary>
        [Test]
        public void TableRowHref_UnlinkedCellsHaveNoGeneratedId()
        {
            var comp = Context.Render<TableRowHrefTest>();

            comp.FindAll("tbody tr")[0].QuerySelector("td[data-label='Role']")!.HasAttribute("id").Should().BeFalse();
            comp.FindAll("tbody tr")[2].QuerySelector("td[data-label='Name']")!.HasAttribute("id").Should().BeFalse();
        }

        /// <summary>
        /// When the first column is removed, the next cell takes over the row link.
        /// </summary>
        [Test]
        public void TableRowHref_HiddenFirstColumn_MovesLinkToNextCell()
        {
            var comp = Context.Render<TableRowHrefTest>();

            comp.Render(parameters => parameters.Add(p => p.ShowName, false));

            var links = comp.FindAll("tbody tr")[0].QuerySelectorAll("a.mud-table-row-link-anchor");
            links.Should().ContainSingle();
            links[0].ParentElement!.GetAttribute("data-label").Should().Be("Role");
        }

        /// <summary>
        /// When the first column is shown again, the link moves back to it and is named after it again.
        /// </summary>
        [Test]
        public void TableRowHref_ReshownFirstColumn_MovesLinkBack()
        {
            var comp = Context.Render<TableRowHrefTest>();

            comp.Render(parameters => parameters.Add(p => p.ShowName, false));
            comp.Render(parameters => parameters.Add(p => p.ShowName, true));

            var row = comp.FindAll("tbody tr")[0];
            var links = row.QuerySelectorAll("a.mud-table-row-link-anchor");
            links.Should().ContainSingle();
            var cell = links[0].ParentElement!;
            cell.GetAttribute("data-label").Should().Be("Name");
            links[0].GetAttribute("aria-labelledby").Should().Be(cell.Id);
            row.QuerySelector("td[data-label='Role']")!.HasAttribute("id").Should().BeFalse();
        }

        /// <summary>
        /// Cells of a table nested inside a linked row don't render the outer row's link.
        /// </summary>
        [Test]
        public void TableRowHref_NestedTableCellsDontLink()
        {
            var comp = Context.Render<TableRowHrefTest>(parameters => parameters.Add(p => p.Nested, true));

            comp.FindAll(".inner-table a.mud-table-row-link-anchor").Should().BeEmpty();
            comp.Find(".inner-footer").QuerySelector("a").Should().BeNull();
            comp.FindAll("a.mud-table-row-link-anchor").Should().HaveCount(2);
        }

        /// <summary>
        /// Footer cells aren't part of a data row, so they never render a row link.
        /// </summary>
        [Test]
        public void TableRowHref_FooterCellsDontLink()
        {
            var comp = Context.Render<TableRowHrefTest>();

            comp.Find(".outer-footer").QuerySelector("a").Should().BeNull();
            comp.Find(".outer-footer").HasAttribute("id").Should().BeFalse();
        }

        /// <summary>
        /// Disabled rows don't render a link.
        /// </summary>
        [Test]
        public void TableRowHref_DisabledRow_RendersNoLink()
        {
            var comp = Context.Render<TableRowHrefTest>(parameters => parameters
                .Add(p => p.RowDisabledFunc, (Func<TableRowHrefTest.Person, bool>)(person => person.Id == 1)));
            var rows = comp.FindAll("tbody tr");

            rows[0].QuerySelector("a.mud-table-row-link-anchor").Should().BeNull();
            rows[1].QuerySelector("a.mud-table-row-link-anchor").Should().NotBeNull();
        }

        /// <summary>
        /// When a row click starts editing, rows don't link, so a click never both edits and navigates.
        /// </summary>
        [Test]
        public void TableRowHref_EditableWithRowClickTrigger_RendersNoLinks()
        {
            var comp = Context.Render<TableRowHrefTest>(parameters => parameters.Add(p => p.Editable, true));

            comp.FindAll("a.mud-table-row-link-anchor").Should().BeEmpty();
        }

        /// <summary>
        /// With the edit button trigger a row click doesn't edit, so rows link again.
        /// </summary>
        [Test]
        public void TableRowHref_EditableWithEditButtonTrigger_RendersLinks()
        {
            var comp = Context.Render<TableRowHrefTest>(parameters => parameters
                .Add(p => p.Editable, true)
                .Add(p => p.EditTrigger, TableEditTrigger.EditButton));

            comp.FindAll("a.mud-table-row-link-anchor").Should().HaveCount(2);
        }

        /// <summary>
        /// When a row click toggles selection, rows don't link, so a click never both selects and navigates.
        /// </summary>
        [Test]
        public void TableRowHref_SelectOnRowClick_RendersNoLinks()
        {
            var comp = Context.Render<TableRowHrefTest>(parameters => parameters.Add(p => p.MultiSelection, true));

            comp.FindAll("a.mud-table-row-link-anchor").Should().BeEmpty();
        }

        /// <summary>
        /// Multi-selection without <c>SelectOnRowClick</c> keeps row links, since only the checkbox selects.
        /// </summary>
        [Test]
        public void TableRowHref_MultiSelectionWithoutSelectOnRowClick_RendersLinks()
        {
            var comp = Context.Render<TableRowHrefTest>(parameters => parameters
                .Add(p => p.MultiSelection, true)
                .Add(p => p.SelectOnRowClick, false));

            comp.FindAll("a.mud-table-row-link-anchor").Should().HaveCount(2);
        }

        /// <summary>
        /// A row whose <c>RowHref</c> result is <c>null</c> renders without a link.
        /// </summary>
        [Test]
        public void TableRowHref_NullHrefRendersPlainRow()
        {
            var comp = Context.Render<TableRowHrefTest>();
            var row = comp.FindAll("tbody tr")[2];

            row.ClassList.Should().NotContain("mud-table-row-link");
            row.QuerySelector("a.mud-table-row-link-anchor").Should().BeNull();
        }

        /// <summary>
        /// Without <c>RowHref</c> the table renders exactly as before.
        /// </summary>
        [Test]
        public void TableRowHref_NotSet_RendersNoLinks()
        {
            var comp = Context.Render<TableRowHrefTest>(parameters => parameters.Add(p => p.RowHref, null));

            comp.FindAll("a.mud-table-row-link-anchor").Should().BeEmpty();
            comp.FindAll("tr.mud-table-row-link").Should().BeEmpty();
            comp.FindComponents<CascadingValue<MudTr>>().Should().BeEmpty();
        }

        /// <summary>
        /// <c>RowTarget</c> is applied to the link, and <c>_blank</c> gets <c>rel="noopener"</c>.
        /// </summary>
        [Test]
        public void TableRowHref_RowTargetBlank_AddsNoopener()
        {
            var comp = Context.Render<TableRowHrefTest>(parameters => parameters.Add(p => p.RowTarget, "_blank"));
            var link = comp.Find("a.mud-table-row-link-anchor");

            link.GetAttribute("target").Should().Be("_blank");
            link.GetAttribute("rel").Should().Be("noopener");
        }

        /// <summary>
        /// Linked rows still raise <c>OnRowClick</c> when clicked.
        /// </summary>
        [Test]
        public async Task TableRowHref_RowClickStillFires()
        {
            var comp = Context.Render<TableRowHrefTest>();

            await comp.FindAll("tbody tr")[1].ClickAsync();

            comp.Find("p.clicked").TextContent.Trim().Should().Be("Grace");
        }

        /// <summary>
        /// Check if the OnRowMouseEnter and OnRowMouseLeave event callbacks are fired as intended
        /// </summary>
        [Test]
        public async Task TableRowHover()
        {
            var comp = Context.Render<TableRowHoverTest>();
            comp.Find("p").TextContent.Trim().Should().Be("Current: '', last: ''");

            var trs = comp.FindAll("tr");

            await trs[0].PointerEnterAsync(new PointerEventArgs());
            comp.Find("p").TextContent.Trim().Should().Be("Current: 'A', last: ''");

            await trs[0].PointerLeaveAsync(new PointerEventArgs());
            comp.Find("p").TextContent.Trim().Should().Be("Current: '', last: 'A'");

            await trs[1].PointerEnterAsync(new PointerEventArgs());
            comp.Find("p").TextContent.Trim().Should().Be("Current: 'B', last: 'A'");

            await trs[1].PointerLeaveAsync(new PointerEventArgs());
            comp.Find("p").TextContent.Trim().Should().Be("Current: '', last: 'B'");

            await trs[0].PointerEnterAsync(new PointerEventArgs());
            comp.Find("p").TextContent.Trim().Should().Be("Current: 'A', last: 'B'");

            await trs[0].PointerLeaveAsync(new PointerEventArgs());
            comp.Find("p").TextContent.Trim().Should().Be("Current: '', last: 'A'");
        }

        /// <summary>
        /// Show that sorting is disabled
        /// </summary>
        [Test]
        public async Task TableDisabledSort()
        {
            // Get access to the table
            var comp = Context.Render<TableDisabledSortTest>();

            // Count the number of rows including header
            comp.FindAll("tr").Count.Should().Be(4); // Three rows + header row

            // Check the values of rows
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("B");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("A");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("C");

            // Access to the table
            var table = comp.FindComponent<MudTable<string>>();

            // Get the mudtablesortlabels associated to the table
            var mudTableSortLabels = table.Instance.Context.SortLabels;

            // Sort the first column
            await table.InvokeAsync(() => mudTableSortLabels[0].ToggleSortDirection());

            // Check the values of rows
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("A");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("B");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("C");

            // Sort the first column
            await table.InvokeAsync(() => mudTableSortLabels[0].ToggleSortDirection());

            // Check the values of rows
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("C");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("B");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("A");

            // Disabled the sorting of the column
#pragma warning disable BL0005
            mudTableSortLabels[0].Enabled = false;
#pragma warning restore BL0005

            // Sort the first column
            await table.InvokeAsync(() => mudTableSortLabels[0].ToggleSortDirection());

            // The values remain the same
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("C");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("B");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("A");
        }

        [Test]
        public async Task TableSortLabelInitialSortDirection()
        {
            var comp = Context.Render<TableInitialSortDirectionTest>();
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("B");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("A");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("C");

            await comp.Find(".mud-clickable.mud-table-sort-label").ClickAsync();
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("C");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("B");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("A");
            // descending -> unsorted
            await comp.Find(".mud-clickable.mud-table-sort-label").ClickAsync();
            // unsorted -> ascending
            await comp.Find(".mud-clickable.mud-table-sort-label").ClickAsync();
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("A");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("B");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("C");

            comp = Context.Render<TableInitialSortDirectionTest>(parameters => parameters
                .Add(p => p.InitialSortDirection, SortDirection.Ascending));
            await comp.Find(".mud-clickable.mud-table-sort-label").ClickAsync();
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("A");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("B");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("C");

            comp = Context.Render<TableInitialSortDirectionTest>(parameters => parameters
                .Add(p => p.InitialSortDirection, SortDirection.None));
            await comp.Find(".mud-clickable.mud-table-sort-label").ClickAsync();
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("A");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("B");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("C");
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task InlineEdit_QueuedActionsDoNotReachPreviousTable(bool removeContext)
        {
            const string item = "Alpha";
            var changes = new List<object>();
            var table = Context.Render<MudTable<string>>(p => p
                .Add(x => x.CanCancelEdit, true)
                .Add(x => x.RowEditingTemplate, value => value)
                .Add(x => x.RowEditCancel, changes.Add)
                .Add(x => x.RowEditCommit, changes.Add));
            var context = table.Instance.TableContext;
            await table.InvokeAsync(() => table.Instance.SetEditingItem(item));
            var host = Context.Render<CascadingValue<TableContext>>(p => p
                .Add(x => x.Value, context)
                .AddChildContent<MudTr>(row => row.Add(x => x.Item, item)));
            var actions = host.FindComponents<MudIconButton>().Select(button => button.Instance.OnClick).ToArray();
            actions.Should().HaveCount(2);

            // An event queued before the row changed parents must not edit the original table.
            await host.SetParametersAndRenderAsync(p => p.Add(x => x.Value, removeContext ? null : new TableContext<string>()));
            foreach (var action in actions)
                await host.InvokeAsync(() => action.InvokeAsync(new MouseEventArgs()));

            changes.Should().BeEmpty();
        }

        [Test]
        public async Task InlineEdit_CancelWithoutCallback_ClosesEditor()
        {
            var table = Context.Render<MudTable<string>>(p => p
                .Add(x => x.Items, new[] { "Alpha" })
                .Add(x => x.CanCancelEdit, true)
                .Add(x => x.RowTemplate, value => $"<td>{value}</td>")
                .Add(x => x.RowEditingTemplate, value => $"<td>Editing {value}</td>"));

            await table.Find("tbody tr").ClickAsync();
            await table.FindAll("tbody button").Last().ClickAsync();

            table.Find("tbody").TextContent.Should().Contain("Alpha").And.NotContain("Editing");
        }

        private sealed record SortPerson(string Name, int Age, string City);

        private static readonly SortPerson[] _sortPeople =
        [
            new("Bob", 40, "Oslo"),
            new("Cid", 20, "Lima"),
            new("Ada", 30, "Rome"),
        ];

        /// <summary>
        /// A header with one sort label per column, in which columns keep their identity when others are added or removed.
        /// </summary>
        private static RenderFragment SortHeader(params (string Name, SortDirection InitialDirection)[] columns) => SortHeader(true, columns);

        private static RenderFragment SortHeader(bool keyed, (string Name, SortDirection InitialDirection)[] columns) => builder =>
        {
            foreach (var (name, initialDirection) in columns)
            {
                builder.OpenComponent<MudTh>(0);
                builder.SetKey(keyed ? name : null);
                builder.AddComponentParameter(1, nameof(MudTh.ChildContent), (RenderFragment)(th =>
                {
                    th.OpenComponent<MudTableSortLabel<SortPerson>>(0);
                    AddSortLabelParameters(th, name, initialDirection);
                    th.CloseComponent();
                }));
                builder.CloseComponent();
            }
        };

        private static void AddSortLabelParameters(RenderTreeBuilder builder, string name, SortDirection initialDirection)
        {
            builder.AddComponentParameter(1, nameof(MudTableSortLabel<SortPerson>.InitialDirection), initialDirection);
            builder.AddComponentParameter(2, nameof(MudTableSortLabel<SortPerson>.SortBy), (Func<SortPerson, object>)(x => SortValue(x, name)));
            builder.AddComponentParameter(3, nameof(MudTableSortLabel<SortPerson>.SortLabel), name);
            builder.AddComponentParameter(4, nameof(MudTableSortLabel<SortPerson>.ChildContent), (RenderFragment)(c => c.AddContent(0, name)));
        }

        private static object SortValue(SortPerson person, string column) => column switch
        {
            "Name" => person.Name,
            "Age" => person.Age,
            _ => person.City,
        };

        private static IElement FindSortLabel(IRenderedComponent<MudTable<SortPerson>> comp, string column)
            => comp.FindAll(".mud-table-sort-label").Single(x => x.TextContent.Trim() == column);

        private static IEnumerable<string> SortedColumns(IRenderedComponent<MudTable<SortPerson>> comp)
            => comp.FindAll(".mud-table-sort-label")
                .Where(x => x.QuerySelector(".mud-direction-asc, .mud-direction-desc") is not null)
                .Select(x => x.TextContent.Trim());

        private static IEnumerable<string> RowNames(IRenderedComponent<MudTable<SortPerson>> comp)
            => comp.FindAll("tbody tr td").Select(x => x.TextContent);

        /// <summary>
        /// Showing another column keeps the sort the user chose, including no sort at all.
        /// </summary>
        [TestCase(1, new[] { "Age" }, new[] { "Cid", "Ada", "Bob" })]
        [TestCase(2, new[] { "Age" }, new[] { "Bob", "Ada", "Cid" })]
        [TestCase(3, new string[0], new[] { "Bob", "Cid", "Ada" })]
        public async Task TableSort_ColumnShownAfterUserSort_KeepsSort(int clicks, string[] sortedColumns, string[] names)
        {
            var comp = Context.Render<MudTable<SortPerson>>(p => p
                .Add(x => x.Items, _sortPeople)
                .Add(x => x.AllowUnsorted, true)
                .Add(x => x.HeaderContent, SortHeader(("Name", SortDirection.Ascending), ("Age", SortDirection.None)))
                .Add(x => x.RowTemplate, item => $"<td>{item.Name}</td>"));
            SortedColumns(comp).Should().Equal("Name");
            RowNames(comp).Should().Equal("Ada", "Bob", "Cid");

            for (var i = 0; i < clicks; i++)
            {
                await FindSortLabel(comp, "Age").ClickAsync();
            }

            await comp.SetParametersAndRenderAsync(p => p
                .Add(x => x.HeaderContent, SortHeader(("Name", SortDirection.Ascending), ("Age", SortDirection.None), ("City", SortDirection.Ascending))));

            comp.FindAll(".mud-table-sort-label").Count.Should().Be(3);
            SortedColumns(comp).Should().Equal(sortedColumns);
            RowNames(comp).Should().Equal(names);
        }

        /// <summary>
        /// With ServerData, showing another column keeps the arrow on the column the loaded rows are sorted by.
        /// </summary>
        [Test]
        public async Task TableSort_ColumnShownAfterUserSortWithServerData_KeepsSort()
        {
            var requests = new List<string>();
            var comp = Context.Render<MudTable<SortPerson>>(p => p
                .Add(x => x.ServerData, (state, _) =>
                {
                    requests.Add(state.SortLabel);
                    return Task.FromResult(new TableData<SortPerson> { Items = _sortPeople.OrderBy(x => SortValue(x, state.SortLabel)), TotalItems = _sortPeople.Length });
                })
                .Add(x => x.HeaderContent, SortHeader(("Name", SortDirection.Ascending), ("Age", SortDirection.None)))
                .Add(x => x.RowTemplate, item => $"<td>{item.Name}</td>"));

            await FindSortLabel(comp, "Age").ClickAsync();
            await comp.SetParametersAndRenderAsync(p => p
                .Add(x => x.HeaderContent, SortHeader(("Name", SortDirection.Ascending), ("Age", SortDirection.None), ("City", SortDirection.None))));

            requests.Should().Equal("Name", "Age");
            SortedColumns(comp).Should().Equal("Age");
            RowNames(comp).Should().Equal("Cid", "Ada", "Bob");

            await comp.InvokeAsync(comp.Instance.ReloadServerData);
            requests.Should().Equal("Name", "Age", "Age");

            await comp.SetParametersAndRenderAsync(p => p
                .Add(x => x.HeaderContent, SortHeader(("Name", SortDirection.Ascending), ("Age", SortDirection.None))));

            requests.Should().Equal("Name", "Age", "Age");
            SortedColumns(comp).Should().Equal("Age");
            RowNames(comp).Should().Equal("Cid", "Ada", "Bob");
        }

        [TestCase("unchanged")]
        [TestCase("reused")]
        [TestCase("new sort")]
        [TestCase("initial sort")]
        [TestCase("removed")]
        [TestCase("detached")]
        public async Task TableSort_RemovalBeforeRender_RespectsCurrentLabels(string change)
        {
            Func<SortPerson, object> byName = person => person.Name;
            Func<SortPerson, object> byAge = person => person.Age;
            Func<SortPerson, object> byCity = person => person.City;
            var name = Context.Render<MudTableSortLabel<SortPerson>>(p => p
                .Add(x => x.InitialDirection, SortDirection.Ascending)
                .Add(x => x.SortBy, byName));
            var age = Context.Render<MudTableSortLabel<SortPerson>>(p => p.Add(x => x.SortBy, byAge));
            var city = Context.Render<MudTableSortLabel<SortPerson>>(p => p.Add(x => x.SortBy, byCity));
            var context = new TableContext<SortPerson> { Table = new MudTable<SortPerson>() };

            // Exercise the interval between disposing the extra header and the table's next render.
            await name.InvokeAsync(async () =>
            {
                context.AddSortLabel(name.Instance);
                context.AddSortLabel(age.Instance);
                await context.SetSortFunc(age.Instance, true);
                context.AddSortLabel(city.Instance);
                context.RemoveSortLabel(city.Instance);
            });

            if (change != "unchanged")
                await age.SetParametersAndRenderAsync(p => p.Add(x => x.SortBy, byCity));

            await name.InvokeAsync(async () =>
            {
                switch (change)
                {
                    case "new sort":
                        await context.SetSortFunc(name.Instance, true);
                        break;
                    case "initial sort":
                        context.InitializeSorting();
                        break;
                    case "removed":
                        context.RemoveSortLabel(name.Instance);
                        context.RemoveSortLabel(age.Instance);
                        break;
                    case "detached":
                        context.Table = null;
                        break;
                }

                context.RefreshSortAfterRemoval();
            });

            var expected = change switch
            {
                "new sort" or "initial sort" => byName,
                "reused" => byCity,
                _ => byAge
            };
            context.SortBy.Should().BeSameAs(expected);
        }

        /// <summary>
        /// Removing an inserted column restores the sort function of the reused label.
        /// </summary>
        [Test]
        public async Task TableSort_ColumnRemovedFromUnkeyedLoop_RowsFollowSortArrow()
        {
            var comp = Context.Render<MudTable<SortPerson>>(p => p
                .Add(x => x.Items, _sortPeople)
                .Add(x => x.HeaderContent, SortHeader(false, [("Name", SortDirection.Ascending), ("Age", SortDirection.None)]))
                .Add(x => x.RowTemplate, item => $"<td>{item.Name}</td>"));

            await FindSortLabel(comp, "Age").ClickAsync();
            await comp.SetParametersAndRenderAsync(p => p
                .Add(x => x.HeaderContent, SortHeader(false, [("Name", SortDirection.Ascending), ("City", SortDirection.None), ("Age", SortDirection.None)])));

            await comp.SetParametersAndRenderAsync(p => p
                .Add(x => x.HeaderContent, SortHeader(false, [("Name", SortDirection.Ascending), ("Age", SortDirection.None)])));
            SortedColumns(comp).Should().Equal("Age");
            RowNames(comp).Should().Equal("Cid", "Ada", "Bob");
        }

        /// <summary>
        /// In a header loop without keys, a column inserted before the sorted one takes over its label, and the rows follow the arrow.
        /// </summary>
        [Test]
        public async Task TableSort_ColumnInsertedInUnkeyedLoopAfterUserSort_SortsByColumnWithArrow()
        {
            var comp = Context.Render<MudTable<SortPerson>>(p => p
                .Add(x => x.Items, _sortPeople)
                .Add(x => x.HeaderContent, SortHeader(false, [("Name", SortDirection.Ascending), ("Age", SortDirection.None)]))
                .Add(x => x.RowTemplate, item => $"<td>{item.Name}</td>"));

            await FindSortLabel(comp, "Age").ClickAsync();
            await comp.SetParametersAndRenderAsync(p => p
                .Add(x => x.HeaderContent, SortHeader(false, [("Name", SortDirection.Ascending), ("City", SortDirection.None), ("Age", SortDirection.None)])));

            SortedColumns(comp).Should().Equal("City");
            RowNames(comp).Should().Equal("Cid", "Bob", "Ada");
        }

        /// <summary>
        /// Replacing the sorted label with another one in the same render applies the initial sort, although the new label is added before the old one is removed.
        /// </summary>
        [Test]
        public async Task TableSort_SortedLabelReplacedInOneRender_AppliesInitialDirection()
        {
            static RenderFragment Labels(params (string Name, SortDirection InitialDirection)[] labels) => builder =>
            {
                foreach (var (name, initialDirection) in labels)
                {
                    builder.OpenComponent<MudTableSortLabel<SortPerson>>(0);
                    builder.SetKey(name);
                    AddSortLabelParameters(builder, name, initialDirection);
                    builder.CloseComponent();
                }
            };

            var comp = Context.Render<MudTable<SortPerson>>(p => p
                .Add(x => x.Items, _sortPeople)
                .Add(x => x.HeaderContent, Labels(("Name", SortDirection.None), ("Age", SortDirection.None)))
                .Add(x => x.RowTemplate, item => $"<td>{item.Name}</td>"));

            await FindSortLabel(comp, "Age").ClickAsync();
            await comp.SetParametersAndRenderAsync(p => p
                .Add(x => x.HeaderContent, Labels(("Name", SortDirection.None), ("City", SortDirection.Ascending))));

            SortedColumns(comp).Should().Equal("City");
            RowNames(comp).Should().Equal("Cid", "Bob", "Ada");
        }

        /// <summary>
        /// Until the user sorts, a column that is shown later still applies the current InitialDirection values.
        /// </summary>
        [Test]
        public async Task TableSort_ColumnShownBeforeUserSort_AppliesInitialDirection()
        {
            var comp = Context.Render<MudTable<SortPerson>>(p => p
                .Add(x => x.Items, _sortPeople)
                .Add(x => x.HeaderContent, SortHeader(("Name", SortDirection.Ascending), ("Age", SortDirection.None)))
                .Add(x => x.RowTemplate, item => $"<td>{item.Name}</td>"));

            await comp.SetParametersAndRenderAsync(p => p
                .Add(x => x.HeaderContent, SortHeader(("Name", SortDirection.None), ("Age", SortDirection.None), ("City", SortDirection.Ascending))));

            SortedColumns(comp).Should().Equal("City");
            RowNames(comp).Should().Equal("Cid", "Bob", "Ada");
        }

        /// <summary>
        /// Hiding the sorted column and showing it again returns to the initial sort and its arrow.
        /// </summary>
        [Test]
        public async Task TableSort_SortedColumnHiddenAndShown_AppliesInitialDirection()
        {
            var bothColumns = SortHeader(("Name", SortDirection.Ascending), ("Age", SortDirection.None));
            var comp = Context.Render<MudTable<SortPerson>>(p => p
                .Add(x => x.Items, _sortPeople)
                .Add(x => x.HeaderContent, bothColumns)
                .Add(x => x.RowTemplate, item => $"<td>{item.Name}</td>"));

            await FindSortLabel(comp, "Age").ClickAsync();
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.HeaderContent, SortHeader(("Name", SortDirection.Ascending))));
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.HeaderContent, bothColumns));

            SortedColumns(comp).Should().Equal("Name");
            RowNames(comp).Should().Equal("Ada", "Bob", "Cid");
        }

        /// <summary>
        /// Calling InitializeSorting after the user sorted returns to the initial sort, which a column shown later keeps.
        /// </summary>
        [Test]
        public async Task TableSort_InitializeSortingAfterUserSort_AppliesInitialDirection()
        {
            var comp = Context.Render<MudTable<SortPerson>>(p => p
                .Add(x => x.Items, _sortPeople)
                .Add(x => x.HeaderContent, SortHeader(("Name", SortDirection.Ascending), ("Age", SortDirection.None)))
                .Add(x => x.RowTemplate, item => $"<td>{item.Name}</td>"));

            await FindSortLabel(comp, "Age").ClickAsync();
            await comp.InvokeAsync(comp.Instance.Context.InitializeSorting);
            await comp.SetParametersAndRenderAsync(p => p
                .Add(x => x.HeaderContent, SortHeader(("Name", SortDirection.Ascending), ("Age", SortDirection.None), ("City", SortDirection.None))));

            SortedColumns(comp).Should().Equal("Name");
            RowNames(comp).Should().Equal("Ada", "Bob", "Cid");
        }

        /// <summary>
        /// Check if the loading parameter is adding a supplementary row.
        /// </summary>
        [Test]
        public async Task TableLoading()
        {
            var comp = Context.Render<TableLoadingTest>();

            // Count the number of rows
            var trs = comp.FindAll("tr");

            // It should be equal to 3 = two rows + header row
            trs.Count.Should().Be(3);

            // Find the loading switch
            var switchElement = comp.Find("#switch");

            // Click the loading switch
            await switchElement.ChangeAsync(true);

            // Count the number of rows
            trs = comp.FindAll("tr");

            // It should be equal to 4 = two rows + header row + loading row
            trs.Count.Should().Be(4);
        }

        /// <summary>
        /// Ensure the loading progress indicator has an accessible name.
        /// </summary>
        [Test]
        public async Task TableLoadingProgressHasAriaLabel()
        {
            var comp = Context.Render<TableLoadingTest>();
            var loadingSwitch = comp.Find("#switch");
            await loadingSwitch.ChangeAsync(true);

            var progress = comp.Find(".mud-table-loading-progress");
            progress.GetAttribute("aria-label").Should().NotBeNullOrWhiteSpace();
        }

        /// <summary>
        /// Ensure that when the loading switch is enabled,
        /// a new row appears in the table header without affecting the table body.
        /// </summary>
        [Test]
        public async Task LoadingSwitchAddsRowToHeaderWithoutAffectingBody()
        {
            // Render the component
            var comp = Context.Render<TableLoadingTest>();

            // Initial count of header and body rows
            var initialHeaderRows = comp.FindAll("thead tr");
            var initialBodyRows = comp.FindAll("tbody tr");

            // Verify initial state: 1 row in the header and 2 rows in the body
            initialHeaderRows.Count.Should().Be(1);
            initialBodyRows.Count.Should().Be(2);

            // Toggle the loading switch to the 'loading' state
            var loadingSwitch = comp.Find("#switch");
            await loadingSwitch.ChangeAsync(true);

            // Count rows after toggling the switch
            var updatedHeaderRows = comp.FindAll("thead tr");
            var updatedBodyRows = comp.FindAll("tbody tr");

            // Verify updated state:
            // 2 rows in the header (original + loading row) and 2 rows in the body (unchanged)
            updatedHeaderRows.Count.Should().Be(2);
            updatedBodyRows.Count.Should().Be(2);
        }

        /// <summary>
        /// Ensure that when the table loader is visible,
        /// adding new columns dynamically such as multi-selection
        /// will not affect the number of columns in the row with the loader.
        /// </summary>
        [Test]
        public async Task DynamicColumnsDoNotAffectLoadingRow()
        {
            // Render the component
            var comp = Context.Render<TableLoadingTest>();

            // Ensure table initially has 6 columns
            var headersRow = comp.FindAll("thead tr")[0];
            headersRow.ChildElementCount.Should().Be(6);

            // Toggle the loading switch to the 'loading' state
            var loadingSwitch = comp.Find("#switch");
            await loadingSwitch.ChangeAsync(true);

            // Get the loader row which is second row in the thead
            var loaderRow = comp.FindAll("thead tr")[1];

            // Verify that loader row has one child which is a loader cell
            var loaderCell = loaderRow.QuerySelector(".mud-table-loading");
            loaderCell.IsOnlyChild();

            // Toggle the multi-selection switch to the 'on' state
            var multiSelectionSwitch = comp.Find("#multi-selection");
            await multiSelectionSwitch.ChangeAsync(true);

            // Ensure table has 7 columns
            headersRow = comp.FindAll("thead tr")[0];
            headersRow.ChildElementCount.Should().Be(7);

            // Verify that loader row still has one child
            // which is a loader cell
            loaderCell = loaderRow.QuerySelector(".mud-table-loading");
            loaderCell.IsOnlyChild();
        }

        /// <summary>
        /// Check if the loading and no records functionality is working in grouped table.
        /// </summary>
        [Test]
        public async Task TableGroupLoadingAndNoRecords()
        {
            var comp = Context.Render<TableGroupLoadingAndNoRecordsTest>();
            var searchString = comp.Find("#searchString");
            var switchElement = comp.Find("#switch");

            // It should be equal to 5 = header row + group header row + 2 rows + footer row
            comp.FindAll("tr").Count.Should().Be(5);

            // Add filter
            await searchString.ChangeAsync("ZZZ");

            // It should be equal to 2 = header row + no records row
            comp.FindAll("tr").Count.Should().Be(2);
            comp.FindAll("tr")[1].TextContent.Should().Be("No records");

            // LoadingContent replaces the progress bar when there are no records (#11514):
            // 2 rows = header row + loading text
            await switchElement.ChangeAsync(true);
            comp.FindAll("tr").Count.Should().Be(2);
            comp.FindAll("tr")[1].TextContent.Should().Be("Loading...");

            // Remove filter
            await searchString.ChangeAsync("");

            // It should be equal to 6 = header row + loading progress row + group header row + 2 rows + footer row
            comp.FindAll("tr").Count.Should().Be(6);
        }

        /// <summary>
        /// Check if empty row text is correct when using LoadingContent
        /// </summary>
        [Test]
        public async Task TableHeadContent()
        {
            var comp = Context.Render<TableLoadingTest>();
            var searchString = comp.Find("#searchString");
            var switchElement = comp.Find("#switch");

            // It should be equal to 3 = two rows + header row
            comp.FindAll("tr").Count.Should().Be(3);

            // Filter out all table rows
            await searchString.ChangeAsync("ZZZ");

            // It should be equal to 2 = two rows + header row
            comp.FindAll("tr").Count.Should().Be(2);
            comp.FindAll("tr")[1].TextContent.Should().Be("No matching records found");

            // LoadingContent replaces the progress bar when there are no records (#11514):
            // 2 rows = header row + loading content row
            await switchElement.ChangeAsync(true);
            comp.FindAll("tr").Count.Should().Be(2);
            comp.FindAll("tr")[1].TextContent.Should().Be("Loading...");
            comp.FindAll(".mud-table-loading-progress").Count.Should().Be(0);
        }

        /// <summary>
        /// Check if empty row text is correct when using LoadingContentBody
        /// </summary>
        [Test]
        public async Task TableHeadContentBody()
        {
            var comp = Context.Render<TableLoadingBodyTest>();
            var searchString = comp.Find("#searchString");
            var switchElement = comp.Find("#switch");

            await searchString.InputAsync(null);
            await switchElement.ChangeAsync(false);

            // It should be equal to 3 = two rows + header row
            comp.FindAll("tr").Count.Should().Be(3);

            // There should be no skeletons.
            comp.FindAll(".mud-skeleton").Count.Should().Be(0);

            // Filter out all table rows
            await searchString.InputAsync("ZZZ");

            // It should be equal to 2 = two rows + header row
            comp.FindAll("tr").Count.Should().Be(2);
            comp.FindAll("tr")[1].TextContent.Should().Be("No matching records found");

            // LoadingContentBody replaces the progress bar when there are no records (#11514):
            // 5 rows = 4 loading rows + header row
            await switchElement.ChangeAsync(true);
            comp.FindAll("tr").Count.Should().Be(5);
            comp.FindAll(".mud-table-loading-progress").Count.Should().Be(0);

            // It should be equal to 20 = 4 rows * 5 columns
            comp.FindAll(".mud-skeleton").Count.Should().Be(20);
        }

        /// <summary>
        /// Regression test for #11514: when Loading is true and LoadingContent is set, the custom content replaces the built-in progress bar rather than showing both.
        /// The progress bar is still used when the current page has items (e.g. a background refresh), where the custom content is not rendered.
        /// </summary>
        [Test]
        public async Task LoadingContentReplacesProgressBar()
        {
            var comp = Context.Render<TableLoadingTest>();
            var searchString = comp.Find("#searchString");
            var switchElement = comp.Find("#switch");

            // Items present + loading => progress bar is shown, custom content is not.
            await switchElement.ChangeAsync(true);
            comp.FindAll(".mud-table-loading-progress").Count.Should().Be(1);
            comp.Markup.Should().NotContain("Loading...");

            // No items + loading => custom content is shown, progress bar is not (the actual bug).
            await searchString.ChangeAsync("ZZZ");
            comp.FindAll(".mud-table-loading-progress").Count.Should().Be(0);
            comp.FindAll("tr").Select(tr => tr.TextContent).Should().Contain("Loading...");
        }

        /// <summary>
        /// should only be able to select one item and selecteditems.count should never exceed 1
        /// </summary>
        [Test]
        [TestCase(TableEditTrigger.RowClick)]
        [TestCase(TableEditTrigger.EditButton)]
        public async Task TableSingleSelection(TableEditTrigger trigger)
        {
            var comp = Context.Render<TableSingleSelectionTest1>(parameters => parameters
                .Add(p => p.EditTrigger, trigger));
            // print the generated html
            // select elements needed for the test
            var table = comp.FindComponent<MudTable<int?>>().Instance;
            table.SelectedItem.Should().BeNull();
            table.SelectedItems.Count.Should().Be(0);
            var trs = comp.FindAll("tr");
            // Click on row 1 (index 0)
            await trs[0].ClickAsync();
            // Check SelectedItem and SelectedItems count
            table.SelectedItem.Should().Be(0);
            table.SelectedItems.Count.Should().Be(1);
            table.SelectedItems.First().Should().Be(0);
            // Repeat
            await trs[2].ClickAsync();
            table.SelectedItem.Should().Be(2);
            table.SelectedItems.Count.Should().Be(1);
            table.SelectedItems.First().Should().Be(2);
        }

        /// <summary>
        /// test filtereditems and rendering without pager
        /// </summary>
        [Test]
        public async Task TableFilter()
        {
            var comp = Context.Render<TableFilterTest1>();
            // print the generated html
            var table = comp.FindComponent<MudTable<string>>().Instance;
            var searchString = comp.Find("#searchString");
            // should return 3 items
            await searchString.ChangeAsync("Ala");
            table.GetFilteredItemsCount().Should().Be(3);
            string.Join(",", table.FilteredItems).Should().Be("Alabama,Alaska,Palau");
            comp.FindAll("tr").Count.Should().Be(3);
            // no matches
            await searchString.ChangeAsync("ZZZ");
            table.GetFilteredItemsCount().Should().Be(0);
            table.FilteredItems.Count().Should().Be(0);
            comp.FindAll("tr").Count.Should().Be(0);
            // should return 1 item
            await searchString.ChangeAsync("Alaska");
            table.GetFilteredItemsCount().Should().Be(1);
            table.FilteredItems.First().Should().Be("Alaska");
            comp.FindAll("tr").Count.Should().Be(1);
            // clear search
            await searchString.ChangeAsync(string.Empty);
            table.GetFilteredItemsCount().Should().Be(59);
            comp.FindAll("tr").Count.Should().Be(59);
        }

        [Test]
        public async Task TableFilterCaching()
        {
            var comp = Context.Render<TableFilterTest1>();
            // print the generated html
            var table = comp.FindComponent<MudTable<string>>().Instance;
            var searchString = comp.Find("#searchString");
            table.FilteringRunCount.Should().Be(1);
            // should return 3 items
            await searchString.ChangeAsync("Ala");
            table.FilteringRunCount.Should().Be(2);
            // no matches
            await searchString.ChangeAsync("ZZZ");
            table.FilteringRunCount.Should().Be(3);
            // should return 1 item
            await searchString.ChangeAsync("Alaska");
            table.FilteringRunCount.Should().Be(4);
            // clear search
            await searchString.ChangeAsync(string.Empty);
            table.FilteringRunCount.Should().Be(5);
        }

        /// <summary>
        /// simple navigation using the paging buttons
        /// </summary>
        [Test]
        public async Task TablePagingNavigationButtons()
        {
            var comp = Context.Render<TablePagingTest1>();
            // print the generated html
            // after initial load
            comp.FindAll("tr.mud-table-row").Count.Should().Be(10);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-10 of 59");
            comp.Find(".mud-table-pagination-first-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-before-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-next-button").IsDisabled().Should().Be(false);
            comp.Find(".mud-table-pagination-last-button").IsDisabled().Should().Be(false);
            IReadOnlyList<IElement> PagingButtons() => comp.FindAll(".mud-table-pagination-actions button");
            // click next page
            await PagingButtons()[2].ClickAsync();
            comp.FindAll("tr.mud-table-row").Count.Should().Be(10);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("11-20 of 59");
            comp.Find(".mud-table-pagination-first-button").IsDisabled().Should().Be(false);
            comp.Find(".mud-table-pagination-before-button").IsDisabled().Should().Be(false);
            comp.Find(".mud-table-pagination-next-button").IsDisabled().Should().Be(false);
            comp.Find(".mud-table-pagination-last-button").IsDisabled().Should().Be(false);
            // last page
            await PagingButtons()[3].ClickAsync();
            comp.FindAll("tr.mud-table-row").Count.Should().Be(9);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("51-59 of 59");
            comp.Find(".mud-table-pagination-first-button").IsDisabled().Should().Be(false);
            comp.Find(".mud-table-pagination-before-button").IsDisabled().Should().Be(false);
            comp.Find(".mud-table-pagination-next-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-last-button").IsDisabled().Should().Be(true);
            // previous page
            await PagingButtons()[1].ClickAsync();
            comp.FindAll("tr.mud-table-row").Count.Should().Be(10);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("41-50 of 59");
            comp.Find(".mud-table-pagination-first-button").IsDisabled().Should().Be(false);
            comp.Find(".mud-table-pagination-before-button").IsDisabled().Should().Be(false);
            comp.Find(".mud-table-pagination-next-button").IsDisabled().Should().Be(false);
            comp.Find(".mud-table-pagination-last-button").IsDisabled().Should().Be(false);
            // first page
            await PagingButtons()[0].ClickAsync();
            comp.FindAll("tr.mud-table-row").Count.Should().Be(10);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-10 of 59");
            comp.Find(".mud-table-pagination-first-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-before-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-next-button").IsDisabled().Should().Be(false);
            comp.Find(".mud-table-pagination-last-button").IsDisabled().Should().Be(false);
        }

        /// <summary>
        /// navigate to page test
        /// </summary>
        [TestCase(0, "Alabama")]
        [TestCase(-1, "Alabama")]
        [TestCase(2, "Kentucky")]
        [TestCase(5, "Texas")]
        [TestCase(6, "Texas")]
        [Test]
        public async Task TableNavigateToPage(int pageIndex, string expectedFirstItem)
        {
            var comp = Context.Render<TablePagingTest1>();
            // print the generated html
            // select elements needed for the test
            var table = comp.FindComponent<MudTable<string>>();
            //navigate to specified page
            await table.InvokeAsync(() => table.Instance.NavigateTo(pageIndex));
            comp.FindAll("tr.mud-table-row")[0].TextContent.Should().Be(expectedFirstItem);
        }

        /// <summary>
        /// Issue #13619: Navigating an empty table keeps the current page at zero.
        /// </summary>
        [Test]
        public async Task TableNavigateToEmptyTableKeepsCurrentPageAtZero()
        {
            var table = Context.Render<MudTable<string>>();

            await table.InvokeAsync(() => table.Instance.NavigateTo(0));

            table.Instance.CurrentPage.Should().Be(0);
        }

        /// <summary>
        /// page size option initial value test. Initial value should not be 10 since PageSizeOption is set to be new int[]{8, 16, 32}
        /// </summary>
        [Test]
        public void TablePageSizeOptions()
        {
            var comp = Context.Render<TablePageSizeOptionsTest>();
            // print the generated html
            // select elements needed for the test
            var pager = comp.FindComponent<MudSelect<int>>().Instance;
            pager.Value.Should().Be(8);
        }

        /// <summary>
        /// page size select tests
        /// </summary>
        [Test]
        public async Task TablePagingChangePageSize()
        {
            var comp = Context.Render<TablePagingTest1>();
            // print the generated html
            // select elements needed for the test
            var table = comp.FindComponent<MudTable<string>>();
            var pager = comp.FindComponent<MudSelect<int>>().Instance;
            // change page size
            await table.InvokeAsync(() => table.Instance.SetRowsPerPage(20));
            pager.Value.Should().Be(20);
            comp.FindAll("tr.mud-table-row").Count.Should().Be(20);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-20 of 59");
            comp.Find(".mud-table-pagination-first-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-before-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-next-button").IsDisabled().Should().Be(false);
            comp.Find(".mud-table-pagination-last-button").IsDisabled().Should().Be(false);
            // change page size
            await table.InvokeAsync(() => table.Instance.SetRowsPerPage(60));
            pager.Value.Should().Be(60);
            comp.FindAll("tr.mud-table-row").Count.Should().Be(59);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-59 of 59");
            comp.Find(".mud-table-pagination-first-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-before-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-next-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-last-button").IsDisabled().Should().Be(true);
            // change page size
            await table.InvokeAsync(() => table.Instance.SetRowsPerPage(10));
            pager.Value.Should().Be(10);
            comp.FindAll("tr.mud-table-row").Count.Should().Be(10);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-10 of 59");
            comp.Find(".mud-table-pagination-first-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-before-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-next-button").IsDisabled().Should().Be(false);
            comp.Find(".mud-table-pagination-last-button").IsDisabled().Should().Be(false);
        }

        /// <summary>
        /// Tests that the "All" table pager option shows all items
        /// </summary>
        [Test]
        public async Task TablePagingAll()
        {
            var comp = Context.Render<TablePagingTest1>();

            var table = comp.FindComponent<MudTable<string>>();
            var pager = comp.FindComponent<MudSelect<int>>().Instance;

            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-10 of 59"); //check initial value
            // change page size
            await table.InvokeAsync(() => table.Instance.SetRowsPerPage(int.MaxValue));
            pager.Value.Should().Be(int.MaxValue);
            comp.FindAll("tr.mud-table-row").Count.Should().Be(59);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-59 of 59");
            comp.Find(".mud-table-pagination-first-button").IsDisabled().Should().Be(true); //buttons are disabled
            comp.Find(".mud-table-pagination-before-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-next-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-last-button").IsDisabled().Should().Be(true);
            pager.Value.Should().Be(int.MaxValue);
        }

        /// <summary>
        /// page size select after paging tests
        /// </summary>
        [Test]
        public async Task TablePagingChangePageSizeAfterPaging()
        {
            var comp = Context.Render<TableServerSideDataTest2>();
            // print the generated html
            // select elements needed for the test
            var table = comp.FindComponent<MudTable<int>>();
            var pager = comp.FindComponent<MudSelect<int>>().Instance;
            // after initial load
            comp.FindAll("tr").Count.Should().Be(4); // three rows + header row
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("1");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("2");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("3");
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-10 of 99");
            comp.Find(".mud-table-pagination-first-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-before-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-next-button").IsDisabled().Should().Be(false);
            comp.Find(".mud-table-pagination-last-button").IsDisabled().Should().Be(false);
            // last page
            await comp.FindAll("div.mud-table-pagination-actions button")[3].ClickAsync(); // last >
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("28");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("29");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("30");
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("91-99 of 99");
            comp.Find(".mud-table-pagination-first-button").IsDisabled().Should().Be(false);
            comp.Find(".mud-table-pagination-before-button").IsDisabled().Should().Be(false);
            comp.Find(".mud-table-pagination-next-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-last-button").IsDisabled().Should().Be(true);
            // change page size
            await table.InvokeAsync(() => table.Instance.SetRowsPerPage(100));
            pager.Value.Should().Be(100);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-99 of 99");
            comp.Find(".mud-table-pagination-first-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-before-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-next-button").IsDisabled().Should().Be(true);
            comp.Find(".mud-table-pagination-last-button").IsDisabled().Should().Be(true);
        }

        /// <summary>
        /// simple filter with pager
        /// </summary>
        [Test]
        public async Task TablePagingFilter()
        {
            var comp = Context.Render<TablePagingTest1>();
            var searchString = comp.Find("#searchString");
            // search returns 3 items
            await searchString.ChangeAsync("Ala");
            comp.FindAll("tr").Count.Should().Be(3);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-3 of 3");
            // clear search
            await searchString.ChangeAsync(string.Empty);
            comp.FindAll("tr").Count.Should().Be(10);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-10 of 59");
        }

        /// <summary>
        /// adjust current page when filtereditems.count is less than the current page start item index
        /// </summary>
        [Test]
        public async Task TablePagingFilterAdjustCurrentPage()
        {
            var comp = Context.Render<TablePagingTest1>();
            // print the generated html
            // after initial load
            comp.FindAll("tr.mud-table-row").Count.Should().Be(10);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-10 of 59");
            IReadOnlyList<IElement> PagingButtons() => comp.FindAll(".mud-table-pagination-actions button");
            // goto page 3
            await PagingButtons()[2].ClickAsync();
            await PagingButtons()[2].ClickAsync();
            comp.FindAll("tr.mud-table-row").Count.Should().Be(10);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("21-30 of 59");
            // should return 3 items and
            var table = comp.FindComponent<MudTable<string>>().Instance;
            var searchString = comp.Find("#searchString");
            await searchString.ChangeAsync("Ala");
            table.GetFilteredItemsCount().Should().Be(3);
            comp.FindAll("tr.mud-table-row").Count.Should().Be(3);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-3 of 3");
            await searchString.ChangeAsync(string.Empty);
            table.GetFilteredItemsCount().Should().Be(59);
            comp.FindAll("tr.mud-table-row").Count.Should().Be(10);
            comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-10 of 59");
        }

        /// <summary>
        /// setting the selecteditems to null should create a new selecteditems collection
        /// </summary>
        [Test]
        public async Task TableMultiSelectionSelectedItemsEqualsNull()
        {
            var comp = Context.Render<TableMultiSelectionTest1>();
            // print the generated html
            // select elements needed for the test
            var tableComponent = comp.FindComponent<MudTable<int>>();
            //var table = comp.FindComponent<MudTable<int>>().Instance;
            tableComponent.Instance.SelectedItems?.Count.Should().Be(0); // selected items should be empty
            // click checkboxes and verify selection text
            var inputs = comp.FindAll("input").ToArray();
            await inputs[0].ChangeAsync(true);
            tableComponent.Instance.SelectedItems?.Count.Should().Be(1);
            await tableComponent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SelectedItems, null));
            tableComponent.Instance.SelectedItems?.Count.Should().Be(0);
        }

        [Test]
        public async Task TableMultiSelection_CheckboxAndRowClick()
        {
            var comp = Context.Render<TableMultiSelection_CheckboxAndRowClickTest>();
            var checkboxes = comp.FindComponent<MudTable<int>>().FindAll("input").ToArray();
            var table = comp.FindComponent<MudTable<int>>().Instance;

            foreach (var cbx in checkboxes)
            {
                await cbx.ChangeAsync(true);
            }

            table.SelectedItems.Count.Should().Be(3);

            foreach (var cbx in checkboxes)
            {
                await cbx.ChangeAsync(false);
            }
            table.SelectedItems.Count.Should().Be(0);
        }

        [Test]
        public async Task TableMultiSelection_IgnoreCheckbox_RowClick()
        {
            var comp = Context.Render<TableMultiSelectIgnoreRowTest>();
            var rows = comp.FindComponent<MudTable<int>>().FindAll("tr").ToArray();
            var table = comp.FindComponent<MudTable<int>>().Instance;

            foreach (var row in rows)
            {
                await row.ClickAsync();
            }
            table.SelectedItems.Count.Should().Be(0);
        }

        [Test]
        public void TableMultiSelection_MultiGrouping_DefaultCheckboxStates()
        {
            var comp = Context.Render<TableMultiGroupCheckboxTest>();
            var mudTable = comp.Instance.MudTable;

            // All row checkbox states must be false.
            mudTable.Context.Rows.Count(r => r.Value.Checked).Should().Be(0);

            // All grouprow checkbox states must be false.
            mudTable.Context.GroupRows.Count(r => r.Checked.HasValue && !r.Checked.Value).Should().Be(14);

            // The headerrow checkbox state must be false.
            mudTable.Context.HeaderRows.Count(r => r.Checked.HasValue && !r.Checked.Value).Should().Be(1);

            // The footerrow checkbox state must be false.
            mudTable.Context.FooterRows.Count(r => r.Checked.HasValue && !r.Checked.Value).Should().Be(0);
        }

        /// <summary>
        /// checking the header checkbox should select all items (all checkboxes on, all items in SelectedItems)
        /// </summary>
        [Test]
        public async Task TableMultiSelectionTest2()
        {
            var comp = Context.Render<TableMultiSelectionTest2>();
            // print the generated html
            // select elements needed for the test
            var table = comp.FindComponent<MudTable<int>>().Instance;
            var text = comp.FindComponent<MudText>();
            var checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();
            var tr = comp.FindAll("tr").ToArray();
            tr.Length.Should().Be(4); // <-- one header, three rows
            var th = comp.FindAll("th").ToArray();
            th.Length.Should().Be(2); //  one for the checkbox, one for the header
            var td = comp.FindAll("td").ToArray();
            td.Length.Should().Be(6); // two td per row for multi selection
            var inputs = comp.FindAll("input").ToArray();
            inputs.Length.Should().Be(4); // one checkbox per row + one for the header
            table.SelectedItems.Count.Should().Be(0); // selected items should be empty
            // click header checkbox and verify selection text
            await inputs[0].ChangeAsync(true);
            table.SelectedItems.Count.Should().Be(3);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 0, 1, 2 }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(3);
            inputs = comp.FindAll("input").ToArray();
            await inputs[0].ChangeAsync(false);
            table.SelectedItems.Count.Should().Be(0);
            comp.Find("p").TextContent.Should().Be("SelectedItems {  }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(0);
        }

        /// <summary>
        /// checking the header checkbox should select all items (all checkboxes on, all items in SelectedItems) with multiheader
        /// </summary>
        [Test]
        public async Task TableMultiSelectionTest2B()
        {
            var comp = Context.Render<TableMultiSelectionTest2B>();
            // print the generated html
            // select elements needed for the test
            var table = comp.FindComponent<MudTable<int>>().Instance;
            var text = comp.FindComponent<MudText>();
            var checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();
            var tr = comp.FindAll("tr").ToArray();
            tr.Length.Should().Be(4); // <-- one header, three rows
            var th = comp.FindAll("th").ToArray();
            th.Length.Should().Be(2); //  one for the checkbox, one for the header
            var td = comp.FindAll("td").ToArray();
            td.Length.Should().Be(6); // two td per row for multi selection
            var inputs = comp.FindAll("input").ToArray();
            inputs.Length.Should().Be(4); // one checkbox per row + one for the header
            table.SelectedItems.Count.Should().Be(0); // selected items should be empty
            // click header checkbox and verify selection text
            await inputs[0].ChangeAsync(true);
            table.SelectedItems.Count.Should().Be(3);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 0, 1, 2 }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(3);
            inputs = comp.FindAll("input").ToArray();
            await inputs[0].ChangeAsync(false);
            table.SelectedItems.Count.Should().Be(0);
            comp.Find("p").TextContent.Should().Be("SelectedItems {  }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(0);
        }

        /// <summary>
        /// Initially the values bound to SelectedItems should be selected
        /// </summary>
        [Test]
        public async Task TableMultiSelectionTest3()
        {
            var comp = Context.Render<TableMultiSelectionTest3>();
            // print the generated html
            // select elements needed for the test
            var table = comp.FindComponent<MudTable<int>>().Instance;
            var text = comp.FindComponent<MudText>();
            var checkboxRendered = comp.FindComponents<MudCheckBox<bool>>().ToArray();
            var checkboxes = checkboxRendered.Select(x => x.Instance).ToArray();
            table.SelectedItems.Count.Should().Be(1); // selected items should be empty
            comp.Find("p").TextContent.Should().Be("SelectedItems { 1 }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(1);
            checkboxes[0].ReadValue.Should().Be(false);
            checkboxes[1].ReadValue.Should().Be(true);
            // uncheck it
            await checkboxRendered[1].Find("input").ChangeAsync(false);
            // check result
            table.SelectedItems.Count.Should().Be(0);
            comp.Find("p").TextContent.Should().Be("SelectedItems {  }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(0);
        }

        /// <summary>
        /// The checkboxes should all be checked on load, even the header checkbox.
        /// </summary>
        [Test]
        public async Task TableMultiSelectionTest4()
        {
            var comp = Context.Render<TableMultiSelectionTest4>();
            // print the generated html
            // select elements needed for the test
            var table = comp.FindComponent<MudTable<int>>().Instance;
            var text = comp.FindComponent<MudText>();
            var checkboxRendered = comp.FindComponents<MudCheckBox<bool>>().ToArray();
            var checkboxes = checkboxRendered.Select(x => x.Instance).ToArray();
            table.SelectedItems.Count.Should().Be(3);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 0, 1, 2 }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(3);
            // uncheck only row 1 => header checkbox should be off then
            await checkboxRendered[2].Find("input").ChangeAsync(false);
            checkboxes[0].ReadValue.Should().Be(true); // header checkbox should be on
            table.SelectedItems.Count.Should().Be(2);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 0, 1 }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(2);
        }

        /// <summary>
        /// Paging should not influence multi-selection
        /// </summary>
        [Test]
        public async Task TableMultiSelectionTest5()
        {
            var comp = Context.Render<TableMultiSelectionTest5>();
            // print the generated html
            // select elements needed for the test
            var tableComponent = comp.FindComponent<MudTable<int>>();
            var text = comp.FindComponent<MudText>();
            var checkboxRendered = comp.FindComponents<MudCheckBox<bool>>().ToArray();
            var checkboxes = checkboxRendered.Select(x => x.Instance).ToArray();
            tableComponent.Instance.SelectedItems?.Count.Should().Be(4);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 0, 1, 2, 3 }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(2);
            // uncheck a row then switch to page 2 and both checkboxes on page 2 should be checked
            await checkboxRendered[1].Find("input").ChangeAsync(false);
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(1);
            // switch page
            await tableComponent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.CurrentPage, 1));
            // now two checkboxes should be checked on page 2
            checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(2);
        }

        /// <summary>
        /// The multi-selection checkbox cells in the header, body and footer rows shrink to fit so the column doesn't take leftover width (issue #6785).
        /// </summary>
        [Test]
        public void TableMultiSelection_CheckboxCellsFitContent()
        {
            var comp = Context.Render<TableMultiSelectionTest6>();

            comp.FindAll("thead tr th:first-child.mud-table-cell-fit").Should().ContainSingle();
            comp.FindAll("tbody tr td:first-child.mud-table-cell-fit").Should().HaveCount(3);
            comp.FindAll("tfoot tr td:first-child.mud-table-cell-fit").Should().ContainSingle();
            comp.FindAll(".mud-table-cell-fit").Should().HaveCount(5, "only the checkbox cells should fit their content");
        }

        /// <summary>
        /// checking the footer checkbox should select all items (all checkboxes on, all items in SelectedItems) with multiheader
        /// </summary>
        [Test]
        public async Task TableMultiSelectionTest6()
        {
            var comp = Context.Render<TableMultiSelectionTest6>();
            // print the generated html
            // select elements needed for the test
            var table = comp.FindComponent<MudTable<int>>().Instance;
            var text = comp.FindComponent<MudText>();
            var checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();
            var tr = comp.FindAll("tr").ToArray();
            tr.Length.Should().Be(5); // <-- one header, three rows, one footer
            var th = comp.FindAll("th").ToArray();
            th.Length.Should().Be(2); //  one for the checkbox, one for the header
            var td = comp.FindAll("td").ToArray();
            td.Length.Should().Be(8); // two td per row for multi selection + two for footer
            var inputs = comp.FindAll("input").ToArray();
            inputs.Length.Should().Be(5); // one checkbox per row + one for the header + 1 for the footer
            table.SelectedItems.Count.Should().Be(0); // selected items should be empty
            // click footer checkbox and verify selection text
            await inputs[4].ChangeAsync(true);
            table.SelectedItems.Count.Should().Be(3);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 0, 1, 2 }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(3);
            inputs = comp.FindAll("input").ToArray();
            await inputs[4].ChangeAsync(false);
            table.SelectedItems.Count.Should().Be(0);
            comp.Find("p").TextContent.Should().Be("SelectedItems {  }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(0);
        }

        /// <summary>
        /// checking the footer checkbox should select all items (all checkboxes on, all items in SelectedItems) with multiheader
        /// </summary>
        [Test]
        public async Task TableMultiSelectionTest6B()
        {
            var comp = Context.Render<TableMultiSelectionTest6B>();
            // print the generated html
            // select elements needed for the test
            var table = comp.FindComponent<MudTable<int>>().Instance;
            var text = comp.FindComponent<MudText>();
            var checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();
            var tr = comp.FindAll("tr").ToArray();
            tr.Length.Should().Be(5); // <-- one header, three rows
            var th = comp.FindAll("th").ToArray();
            th.Length.Should().Be(2); //  one for the checkbox, one for the header
            var td = comp.FindAll("td").ToArray();
            td.Length.Should().Be(8); // two td per row for multi selection + 2 footer
            var inputs = comp.FindAll("input").ToArray();
            inputs.Length.Should().Be(5); // one checkbox per row + one for the header + 1 for the footer
            table.SelectedItems.Count.Should().Be(0); // selected items should be empty
            // click footer checkbox and verify selection text
            await inputs[4].ChangeAsync(true);
            table.SelectedItems.Count.Should().Be(3);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 0, 1, 2 }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(3);
            inputs = comp.FindAll("input").ToArray();
            await inputs[4].ChangeAsync(false);
            table.SelectedItems.Count.Should().Be(0);
            comp.Find("p").TextContent.Should().Be("SelectedItems {  }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(0);
        }

        /// <summary>
        /// Filtering and cancelling the filter should not change checking the header checkbox, which should select all items (all checkboxes on, all items in SelectedItems)
        /// </summary>
        [Test]
        public async Task TableMultiSelectionTest7()
        {
            var comp = Context.Render<TableMultiSelectionTest7>();
            // select elements needed for the test
            var table = comp.FindComponent<MudTable<int>>().Instance;
            var tr = comp.FindAll("tr");
            tr.Count.Should().Be(4); // <-- one header, three rows
            var th = comp.FindAll("th");
            th.Count.Should().Be(2); //  one for the checkbox, one for the header
            var td = comp.FindAll("td");
            td.Count.Should().Be(6); // two td per row for multi selection
            var inputs = () => comp.FindAll("input");
            var searchInput = () => comp.Find("#searchInput");
            inputs().Count.Should().Be(5); // one checkbox per row + one for the header
            table.SelectedItems.Count.Should().Be(0); // selected items should be empty

            await searchInput().ChangeAsync("1"); // search for 1
            var checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance);

            // click header checkbox and verify selection text
            await inputs()[0].ChangeAsync(true);
            table.SelectedItems.Count.Should().Be(1);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 1 }"); // only "1" should be present
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(1);
            await inputs()[0].ChangeAsync(false);
            table.SelectedItems.Count.Should().Be(0);
            comp.Find("p").TextContent.Should().Be("SelectedItems {  }");
            await searchInput().ChangeAsync(""); // reset to default
            checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance);

            // click header checkbox and verify selection text
            await inputs()[0].ChangeAsync(true);
            table.SelectedItems.Count.Should().Be(3);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 0, 1, 2 }"); // we reset search, so all three numbers should be searched
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(3);
            await inputs()[0].ChangeAsync(false);
            table.SelectedItems.Count.Should().Be(0);
            comp.Find("p").TextContent.Should().Be("SelectedItems {  }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(0);
        }

        /// <summary>
        /// Removing rows should not uncheck the header checkbox, which should select all items (all checkboxes on, all items in SelectedItems)
        /// </summary>
        [Test]
        public async Task TableMultiSelectionTest8()
        {
            var comp = Context.Render<TableMultiSelectionTest8>();
            // select elements needed for the test
            var table = comp.FindComponent<MudTable<int>>().Instance;
            var checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();

            // click header checkbox and verify selection text
            var inputs = comp.Find("input");
            await inputs.ChangeAsync(true);
            table.SelectedItems.Count.Should().Be(5);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 0, 1, 2, 3, 4 }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(5);

            // click delete button
            var buttons = comp.FindAll("button");
            await buttons[2].ClickAsync(); //delete one of the elements

            checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();

            //verify table markup
            var tr = comp.FindAll("tr").ToArray();
            tr.Length.Should().Be(5); // <-- one header, four rows
            var td = comp.FindAll("td").ToArray();
            td.Length.Should().Be(12); // three td per row for multi selection
            var inputs2 = comp.FindAll("input").ToArray();
            inputs2.Length.Should().Be(5); // one checkbox per row + one for the header

            //verify selection
            table.SelectedItems.Count.Should().Be(4);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 0, 1, 3, 4 }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(4);

            checkboxes[0].ReadValue.Should().BeTrue(); //manually verify header is checked after deleting item
        }

        /// <summary>
        /// The checkboxes should all be disabled on load, even the header and footer checkboxes.
        /// </summary>
        [Test]
        public async Task TableMultiSelectionTest9()
        {
            var comp = Context.Render<TableMultiSelectionTest9>();
            // select elements needed for the test
            var tableComponent = comp.FindComponent<MudTable<TableGroupingTest.RacingCar>>();
            var table = tableComponent.Instance;
            var rows = tableComponent.FindAll("tr").ToArray();
            var headerAndFooterCheckboxes = comp.FindComponents<MudCheckBox<bool?>>().Select(x => x.Instance).ToArray();
            var dataCheckboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();
            foreach (var row in rows.Where(el => el.ClassName.Contains("row-click-test"))) // simulate selection on row click, excluding headers and footer
            {
                await row.ClickAsync();
            }
            // check result
            headerAndFooterCheckboxes.Sum(x => x.Disabled ? 0 : 1).Should().Be(0); // No checkbox should be enabled on header, group headers and footer
            dataCheckboxes.Sum(x => x.Disabled ? 1 : 0).Should().Be(comp.Instance.Items.Count()); // No checkbox should be enabled on rows
            table.SelectedItems.Count.Should().Be(0); // No item should be selected
        }

        /// <summary>
        /// Changing page should retain the selected items using ServerData
        /// </summary>
        [Test]
        public async Task TableMultiSelectionServerData()
        {
            var comp = Context.Render<TableMultiSelectionServerDataTest>();
            // select elements needed for the test
            var table = comp.FindComponent<MudTable<TableMultiSelectionServerDataTest.ComplexObject>>().Instance;
            var checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();

            // click header checkbox and verify selection text
            var inputs = comp.Find("input");
            await inputs.ChangeAsync(true);
            table.SelectedItems.Count.Should().Be(10);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(10);

            // click next page button
            var buttons = comp.FindAll("button[aria-label=\"Next page\"]");
            await buttons[0].ClickAsync();

            checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();

            // verify table markup
            var tr = comp.FindAll("tr").ToArray();
            tr.Length.Should().Be(11); // <-- one header, ten rows
            var td = comp.FindAll("td").ToArray();
            td.Length.Should().Be(10 * 6); // six td per row for multi selection
            var inputs2 = comp.FindAll("input").ToArray();
            inputs2.Length.Should().Be(11); // one checkbox per row + one for the header

            // verify selection - All items should remain selected
            table.SelectedItems.Count.Should().Be(10);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }");
            // No item from current page should be checked
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(0);

            // Click the checkbox of the row with id 12
            await inputs2[2].ChangeAsync(true);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12 }");
            // One checkbox of the current page should be checked
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(1);
        }

        /// <summary>
        /// Changing page should retain the selected items using Items (not ServerData)
        /// </summary>
        [Test]
        public async Task TableMultiSelectionItemsTest1_PageChange()
        {
            var comp = Context.Render<TableMultiSelectionItemsTest1>();
            // select elements needed for the test
            var table = comp.FindComponent<MudTable<TableMultiSelectionItemsTest1.ComplexObject>>().Instance;
            var checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();

            // Skip first two inputs (date filters)
            var inputs = comp.FindAll("input").Skip(3);
            foreach (var input in inputs)
            {
                await input.ChangeAsync(true);
            }
            table.SelectedItems.Count.Should().Be(10);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(10);

            // click next page button
            var buttons = comp.FindAll("button[aria-label=\"Next page\"]");
            await buttons[0].ClickAsync();

            checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();

            // verify table markup
            var tr = comp.FindAll("tr").ToArray();
            tr.Length.Should().Be(11); // <-- one header, ten rows
            var td = comp.FindAll("td").ToArray();
            td.Length.Should().Be(10 * 6); // six td per row for multi selection
            // Find checkboxes, and skip date filter and table header checkbox
            var inputs2 = comp.FindAll("input").Skip(3);
            inputs2.Count().Should().Be(10); // one checkbox per row + one for the header + two date filters

            // verify selection - All items should remain selected
            table.SelectedItems.Count.Should().Be(10);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }");
            // No item from current page should be checked
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(0);

            // Click the checkbox of the row with id 12
            await inputs2.ElementAt(1).ChangeAsync(true);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12 }");
            // One checkbox of the current page should be checked
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(1);
        }

        /// <summary>
        /// Changing filters should retain the selected items using Items (not ServerData)
        /// </summary>
        [Test]
        public async Task TableMultiSelectionItemsTest1_FilterChange()
        {
            var comp = Context.Render<TableMultiSelectionItemsTest1>();
            // select elements needed for the test
            var table = comp.FindComponent<MudTable<TableMultiSelectionItemsTest1.ComplexObject>>().Instance;
            var checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();

            // Skip first two inputs (date filters)
            var inputs = comp.FindAll("input").Skip(3);
            foreach (var input in inputs)
            {
                await input.ChangeAsync(true);
            }
            table.SelectedItems.Count.Should().Be(10);
            comp.Find("p").TextContent.Should().Be("SelectedItems { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }");
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(10);

            // Change filter
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.DateRange, new DateRange(DateTime.Parse("2024-04-07 00:00:00"), DateTime.Parse("2024-04-13 00:00:00"))));

            checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();

            // Find checkboxes, and skip date filter and table header checkbox
            inputs = comp.FindAll("input").Skip(3);
            inputs.Count().Should().Be(5); // one checkbox per row + one for the header + two date filters
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(2);
            // Selection should remain intact
            comp.Find("p").TextContent.Should().Be("SelectedItems { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }");

            // Clear filters
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.DateRange, new DateRange(null, null)));

            checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();

            // Find checkboxes, and skip date filter and table header checkbox
            inputs = comp.FindAll("input").Skip(3);
            inputs.Count().Should().Be(10); // one checkbox per row + one for the header + two date filters
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(10);
            // Selection should remain intact
            comp.Find("p").TextContent.Should().Be("SelectedItems { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }");
        }

        /// <summary>
        /// Checkbox click must not bubble up.
        /// </summary>
        [Test]
        public async Task TableMultiSelection_Checkbox_Executes_Callback()
        {
            var comp = Context.Render<TableMultiSelectionCheckboxExecutesCallback>();

            var table = comp.FindComponent<MudTable<int>>().Instance;
            var inputs = comp.FindAll("input");
            table.SelectedItems.Count.Should().Be(0); // selected items should be empty
            Func<Task> onclick = () => inputs[1].ClickAsync(); // OnRowClick is not called anymore, neither .GotClicked<>(), so selectedItems didn't add any element.
            await onclick.Should().ThrowAsync<MissingEventHandlerException>().WithMessage("The element does not have an event handler for the event 'onclick'. It does however have an event handler for the 'onchange' event.");
            table.SelectedItems.Count.Should().Be(0);
        }

        /// <summary>
        /// Setting items delayed should work well and update pager also
        /// </summary>
        [Test]
        public async Task TablePaginationTest1()
        {
            var comp = Context.Render<TablePaginationTest1>();
            // The items load after a delay, so wait for the render that shows them instead of sleeping.
            await comp.WaitForAssertionAsync(() =>
            {
                comp.FindAll("tr.mud-table-row").Count.Should().Be(11); // ten rows + header row
                comp.FindAll("div.mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-10 of 20");
            });
        }

        /// <summary>
        /// Even without a MudTablePager the table should call ServerReload to get the items on start.
        /// </summary>
        [Test]
        public void TableServerSideDataTest1()
        {
            var comp = Context.Render<TableServerSideDataTest1>();
            comp.FindAll("tr").Count.Should().Be(4); // three rows + header row
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("1");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("2");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("3");
        }

        /// <summary>
        /// The table should call ServerReload to get the items for the current page according to MudTablePager
        /// </summary>
        [Test]
        public async Task TableServerSideDataTest2()
        {
            var comp = Context.Render<TableServerSideDataTest2>();
            comp.FindAll("tr").Count.Should().Be(4); // three rows + header row
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("1");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("2");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("3");
            await comp.FindAll("div.mud-table-pagination-actions button")[2].ClickAsync(); // next >
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("4");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("5");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("6");
            await comp.FindAll("div.mud-table-pagination-actions button")[2].ClickAsync(); // next >
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("7");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("8");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("9");
            await comp.FindAll("div.mud-table-pagination-actions button")[0].ClickAsync(); // |<
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("1");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("2");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("3");
        }

        /// <summary>
        /// The server-side loaded table should reflect initial sort direction in its initial table state.
        /// In this case, the items should be sorted with descending order.
        /// </summary>
        [Test]
        public async Task TableServerSideDataTest3()
        {
            var comp = Context.Render<TableServerSideDataTest3>();
            comp.FindAll("tr").Count.Should().Be(4); // three rows + header row
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("3");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("2");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("1");
            await comp.FindAll("div.mud-table-pagination-actions button")[2].ClickAsync(); // next >
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("6");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("5");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("4");
            await comp.FindAll("div.mud-table-pagination-actions button")[0].ClickAsync(); // |<
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("3");
            comp.FindAll("td")[1].TextContent.Trim().Should().Be("2");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("1");
        }

        /// <summary>
        /// The server-side loaded table should reload when mobile sort if performed
        /// (IEnumerable variation).
        /// </summary>
        [Test]
        public async Task TableServerSideDataTest4()
        {
            var comp = Context.Render<TableServerSideDataTest4>();
            await comp.WaitForAssertionAsync(() => comp.FindAll("tr").Count.Should().Be(4)); // three rows + header row
            await comp.WaitForAssertionAsync(() => comp.FindAll("td")[0].TextContent.Trim().Should().Be("1"));
            await comp.WaitForAssertionAsync(() => comp.FindAll("td")[2].TextContent.Trim().Should().Be("2"));
            await comp.WaitForAssertionAsync(() => comp.FindAll("td")[4].TextContent.Trim().Should().Be("3"));
            await comp.FindAll("div.mud-select-input")[0].MouseDownAsync(new MouseEventArgs()); // mobile sort drop down
            await comp.FindAll("div.mud-list-item-clickable")[1].ClickAsync(); // sort b column
            await comp.WaitForAssertionAsync(() => comp.FindAll("td")[0].TextContent.Trim().Should().Be("3"));
            await comp.WaitForAssertionAsync(() => comp.FindAll("td")[2].TextContent.Trim().Should().Be("2"));
            await comp.WaitForAssertionAsync(() => comp.FindAll("td")[4].TextContent.Trim().Should().Be("1"));
        }

        /// <summary>
        /// The server-side loaded table should reload when mobile sort if performed
        /// (IQueryable variation).
        /// </summary>
        [Test]
        public async Task TableServerSideDataTest4b()
        {
            var comp = Context.Render<TableServerSideDataTest4b>();
            comp.FindAll("tr").Count.Should().Be(4); // three rows + header row
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("1");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("2");
            comp.FindAll("td")[4].TextContent.Trim().Should().Be("3");
            await comp.FindAll("div.mud-select-input")[0].MouseDownAsync(new MouseEventArgs()); // mobile sort drop down
            await comp.FindAll("div.mud-list-item-clickable")[1].ClickAsync(); // sort b column
            await comp.WaitForAssertionAsync(() => comp.FindAll("td")[0].TextContent.Trim().Should().Be("3"));
            await comp.WaitForAssertionAsync(() => comp.FindAll("td")[2].TextContent.Trim().Should().Be("2"));
            await comp.WaitForAssertionAsync(() => comp.FindAll("td")[4].TextContent.Trim().Should().Be("1"));
        }

        /// <summary>
        /// The server-side load callback should be called only once per page change
        /// </summary>
        [Test]
        public async Task TableServerSideDataTest5()
        {
            var comp = Context.Render<TableServerSideDataTest5>();
            comp.Find("#counter").TextContent.Should().Be("1"); //initial counter

            await comp.FindAll("div.mud-table-pagination-actions button")[2].ClickAsync(); // next >
            comp.Find("#counter").TextContent.Should().Be("2");

            await comp.FindAll("div.mud-table-pagination-actions button")[2].ClickAsync(); // next >
            comp.Find("#counter").TextContent.Should().Be("3");

            await comp.FindAll("div.mud-table-pagination-actions button")[2].ClickAsync(); // next >
            comp.Find("#counter").TextContent.Should().Be("4");

            await comp.FindAll("div.mud-table-pagination-actions button")[1].ClickAsync(); // < previous
            comp.Find("#counter").TextContent.Should().Be("5");

            await comp.FindAll("div.mud-table-pagination-actions button")[1].ClickAsync(); // < previous
            comp.Find("#counter").TextContent.Should().Be("6");

            await comp.FindAll("div.mud-table-pagination-actions button")[1].ClickAsync(); // < previous
            comp.Find("#counter").TextContent.Should().Be("7");

            await comp.Find("#reseter").ClickAsync(); //reset counter and test again
            comp.Find("#counter").TextContent.Should().Be("0");

            await comp.FindAll("div.mud-table-pagination-actions button")[2].ClickAsync(); // next >
            comp.Find("#counter").TextContent.Should().Be("1");

            await comp.FindAll("div.mud-table-pagination-actions button")[2].ClickAsync(); // next >
            comp.Find("#counter").TextContent.Should().Be("2");

            await comp.FindAll("div.mud-table-pagination-actions button")[2].ClickAsync(); // next >
            comp.Find("#counter").TextContent.Should().Be("3");

            await comp.FindAll("div.mud-table-pagination-actions button")[1].ClickAsync(); // < previous
            comp.Find("#counter").TextContent.Should().Be("4");

            await comp.FindAll("div.mud-table-pagination-actions button")[1].ClickAsync(); // < previous
            comp.Find("#counter").TextContent.Should().Be("5");

            await comp.FindAll("div.mud-table-pagination-actions button")[1].ClickAsync(); // < previous
            comp.Find("#counter").TextContent.Should().Be("6");
        }

        /// <summary>
        /// The server-side load callback should be called only once per sort change
        /// </summary>
        [Test]
        public async Task TableServerSideDataTest6()
        {
            var comp = Context.Render<TableServerSideDataTest5>();
            comp.Find("#counter").TextContent.Should().Be("1"); //initial counter

            await comp.Find(".mud-clickable.mud-table-sort-label").ClickAsync(); // sort
            comp.Find("#counter").TextContent.Should().Be("2");

            await comp.Find(".mud-clickable.mud-table-sort-label").ClickAsync(); // sort
            comp.Find("#counter").TextContent.Should().Be("3");

            await comp.Find(".mud-clickable.mud-table-sort-label").ClickAsync(); // sort
            comp.Find("#counter").TextContent.Should().Be("4");

            await comp.Find("#reseter").ClickAsync(); //reset counter and test again
            comp.Find("#counter").TextContent.Should().Be("0");

            await comp.Find(".mud-clickable.mud-table-sort-label").ClickAsync(); // sort
            comp.Find("#counter").TextContent.Should().Be("1");

            await comp.Find(".mud-clickable.mud-table-sort-label").ClickAsync(); // sort
            comp.Find("#counter").TextContent.Should().Be("2");

            await comp.Find(".mud-clickable.mud-table-sort-label").ClickAsync(); // sort
            comp.Find("#counter").TextContent.Should().Be("3");
        }

        /// <summary>
        /// https://github.com/MudBlazor/MudBlazor/issues/8298
        /// </summary>
        [Test]
        public async Task SetRowsPerPageAsync_CallOneTimeServerData()
        {
            // Arrange

            var comp = Context.Render<TableServerSideDataTest2>();
            var table = comp.FindComponent<MudTable<int>>();
            await table.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.CurrentPage, 2));
            var serverDataCallCount = 0;
            var originalServerDataFunc = table.Instance.ServerData;
            await table.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.ServerData, (state, cancellationToken) =>
            {
                serverDataCallCount++;
                return originalServerDataFunc?.Invoke(state, cancellationToken);
            }));

            // Act

            await table.InvokeAsync(() => table.Instance.SetRowsPerPage(25));

            // Assert

            serverDataCallCount.Should().Be(1);
        }

        /// <summary>
        /// The table should not crash if its ServerData Items are null
        /// </summary>
        [Test]
        public void TableServerSideDataNull()
        {
            // Arrange & Act
            var renderComponent = () => Context.Render<TableServerSideDataTest6>();

            // Assert
            renderComponent.Should().NotThrow();
        }

        /// <summary>
        /// The table should stop loading data when it is disposed
        /// </summary>
        [Test]
        public async Task StopLoadingDataWhenDisposed()
        {
            var comp = Context.Render<TableServerSideDataTest7>();
            var table = comp.FindComponent<MudTable<int>>();
            await comp.InvokeAsync(table.Instance.Dispose);

            // The cancelled load may resume after the dispose rather than inside it, so this runs once it has finished.
            // Its result is discarded, so the table keeps its loading row instead of rendering it.
            await comp.InvokeAsync(() => { });
            comp.Instance.LoadCancelled.Should().BeTrue();
            comp.FindAll("tbody tr.mud-table-row").Should().BeEmpty();
        }

        /// <summary>
        /// The table should not render its NoContent fragment prior to loading server data
        /// </summary>
        [Test]
        public void TableServerDataLoading()
        {
            var comp = Context.Render<TableServerDataLoadingTest>();
            comp.Instance.NoRecordsHasRendered.Should().BeFalse();
        }

        [Test]
        public void TableVirtualizeServerData_FetchesWindowFromServer()
        {
            var comp = Context.Render<TableVirtualizeServerDataTest>();
            comp.Instance.Requests.Should().NotBeEmpty();
            comp.Instance.Requests[0].StartIndex.Should().Be(0);
            comp.FindAll("tbody tr.mud-table-row").Should().NotBeEmpty();
            comp.Find("tbody").TextContent.Should().Contain("0");
        }

        [Test]
        public void TableVirtualizeServerData_WithItems_Throws()
        {
            var virtualizeServerDataFunc =
                new Func<TableStateVirtualize, CancellationToken, Task<TableData<int>>>((x, c) => Task.FromResult(new TableData<int>()));
            var exception = Assert.Throws<InvalidOperationException>(() => Context.Render<MudTable<int>>(parameters => parameters
                .Add(p => p.Items, new[] { 1, 2, 3 })
                .Add(p => p.VirtualizeServerData, virtualizeServerDataFunc)));
            exception!.Message.Should().Contain("Do not supply both 'Items' and 'VirtualizeServerData'.");
        }

        /// <summary>
        /// Supplying both ServerData and VirtualizeServerData is rejected.
        /// </summary>
        [Test]
        public void TableVirtualizeServerData_WithServerData_Throws()
        {
            var virtualizeServerDataFunc =
                new Func<TableStateVirtualize, CancellationToken, Task<TableData<int>>>((x, c) => Task.FromResult(new TableData<int>()));
            var serverDataFunc =
                new Func<TableState, CancellationToken, Task<TableData<int>>>((x, c) => Task.FromResult(new TableData<int>()));
            var exception = Assert.Throws<InvalidOperationException>(() => Context.Render<MudTable<int>>(parameters => parameters
                .Add(p => p.ServerData, serverDataFunc)
                .Add(p => p.VirtualizeServerData, virtualizeServerDataFunc)));
            exception!.Message.Should().Contain("Do not supply both 'VirtualizeServerData' and 'ServerData'.");
        }

        /// <summary>
        /// Adding Items after the first render is rejected when VirtualizeServerData is already set.
        /// </summary>
        [Test]
        public async Task TableVirtualizeServerData_AddingItemsLater_Throws()
        {
            var virtualizeServerDataFunc =
                new Func<TableStateVirtualize, CancellationToken, Task<TableData<int>>>((x, c) => Task.FromResult(new TableData<int>()));
            var comp = Context.Render<MudTable<int>>(parameters => parameters
                .Add(p => p.VirtualizeServerData, virtualizeServerDataFunc));
            var exception = Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await comp.SetParametersAndRenderAsync(parameters => parameters
                    .Add(p => p.Items, new[] { 1, 2, 3 })
                    .Add(p => p.VirtualizeServerData, virtualizeServerDataFunc)));
            exception!.Message.Should().Contain("Do not supply both 'Items' and 'VirtualizeServerData'.");
        }

        /// <summary>
        /// Reloading and sorting a virtualized server table fetches fresh windows with the sort applied.
        /// </summary>
        [Test]
        public async Task TableVirtualizeServerData_ReloadAndSort_FetchesSortedWindow()
        {
            var comp = Context.Render<TableVirtualizeServerDataTest>();
            var table = comp.FindComponent<MudTable<int>>();
            var requestsBeforeReload = comp.Instance.Requests.Count;

            await comp.InvokeAsync(table.Instance.ReloadServerData);
            comp.Instance.Requests.Count.Should().BeGreaterThan(requestsBeforeReload);

            // First click sorts ascending, second descending, so the window should start at the largest item.
            await comp.Find(".mud-clickable.mud-table-sort-label").ClickAsync();
            await comp.Find(".mud-clickable.mud-table-sort-label").ClickAsync();
            comp.WaitForAssertion(() =>
            {
                comp.Instance.Requests[^1].SortDirection.Should().Be(SortDirection.Descending);
                comp.Instance.Requests[^1].SortLabel.Should().Be("No.");
                comp.Find("tbody").TextContent.Should().Contain("999");
            });
        }

        /// <summary>
        /// The items provider returns the requested window with its indexes and the total count.
        /// </summary>
        [Test]
        public async Task TableVirtualizeServerData_ProviderReturnsRequestedWindow()
        {
            var comp = Context.Render<TableVirtualizeServerDataTest>();
            var table = comp.FindComponent<MudTable<int>>();

            var result = await table.Instance.VirtualItemsProvider!(
                new ItemsProviderRequest(500, 3, CancellationToken.None));

            result.TotalItemCount.Should().Be(1000);
            result.Items.Select(bag => bag.Item).Should().Equal(500, 501, 502);
            result.Items.Select(bag => bag.Index).Should().Equal(500, 501, 502);
        }

        /// <summary>
        /// Adding ServerData after the first render is rejected when VirtualizeServerData is already set.
        /// </summary>
        [Test]
        public async Task TableVirtualizeServerData_AddingServerDataLater_Throws()
        {
            var virtualizeServerDataFunc =
                new Func<TableStateVirtualize, CancellationToken, Task<TableData<int>>>((x, c) => Task.FromResult(new TableData<int>()));
            var serverDataFunc =
                new Func<TableState, CancellationToken, Task<TableData<int>>>((x, c) => Task.FromResult(new TableData<int>()));
            var comp = Context.Render<MudTable<int>>(parameters => parameters
                .Add(p => p.VirtualizeServerData, virtualizeServerDataFunc));
            var exception = Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await comp.SetParametersAndRenderAsync(parameters => parameters
                    .Add(p => p.ServerData, serverDataFunc)
                    .Add(p => p.VirtualizeServerData, virtualizeServerDataFunc)));
            exception!.Message.Should().Contain("Do not supply both 'VirtualizeServerData' and 'ServerData'.");
        }

        /// <summary>
        /// Reloading before the virtualized container exists still loads the total from the server.
        /// </summary>
        [Test]
        public async Task TableVirtualizeServerData_ReloadWithoutContainer_LoadsTotal()
        {
            var comp = Context.Render<TableVirtualizeServerDataTest>();
            var table = comp.FindComponent<MudTable<int>>();
            var requestsBeforeReload = comp.Instance.Requests.Count;

            // Simulate a reload that arrives before the first render created the container.
            table.Instance._mudVirtualize = null;
            await comp.InvokeAsync(table.Instance.ReloadServerData);

            comp.Instance.Requests.Count.Should().BeGreaterThan(requestsBeforeReload);
            comp.Instance.Requests[^1].StartIndex.Should().Be(0);
            comp.Instance.Requests[^1].Count.Should().Be(1);
            table.Instance.Loading.Should().BeFalse();
        }

        /// <summary>
        /// A provider request with an already cancelled token still returns its window.
        /// </summary>
        [Test]
        public async Task TableVirtualizeServerData_ProviderWithCancelledToken_ReturnsWindow()
        {
            var comp = Context.Render<TableVirtualizeServerDataTest>();
            var table = comp.FindComponent<MudTable<int>>();
            var provider = table.Instance.VirtualItemsProvider!;

            var newer = await provider(new ItemsProviderRequest(10, 2, CancellationToken.None));
            newer.Items.Select(bag => bag.Item).Should().Equal(10, 11);

            using var cancelled = new CancellationTokenSource();
            await cancelled.CancelAsync();
            var older = await provider(new ItemsProviderRequest(0, 2, cancelled.Token));
            older.Items.Select(bag => bag.Item).Should().Equal(0, 1);
            older.TotalItemCount.Should().Be(1000);
        }

        /// <summary>
        /// Loading clears after a virtualized server fetch and after a reload.
        /// </summary>
        [Test]
        public async Task TableVirtualizeServerData_LoadingClearsAfterFetchAndReload()
        {
            var comp = Context.Render<TableVirtualizeServerDataTest>();
            var table = comp.FindComponent<MudTable<int>>();

            comp.WaitForAssertion(() => table.Instance.Loading.Should().BeFalse());

            await comp.InvokeAsync(table.Instance.ReloadServerData);
            comp.WaitForAssertion(() => table.Instance.Loading.Should().BeFalse());
        }

        /// <summary>
        /// A cancelled provider request that ignores its token does not replace the current rows or clear loading,
        /// and the successful replacement that follows clears loading.
        /// </summary>
        [Test]
        public async Task TableVirtualizeServerData_CancelledProviderRequest_DoesNotUpdateRows()
        {
            var initialLoad = new TaskCompletionSource<TableData<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var gateInitialLoad = true;
            var serverData = new Func<TableStateVirtualize, CancellationToken, Task<TableData<int>>>((state, _) =>
            {
                // The initial fetches stay pending so the table is still loading when the cancelled request returns.
                return gateInitialLoad
                    ? initialLoad.Task
                    : Task.FromResult(new TableData<int>
                    {
                        TotalItems = 1000,
                        Items = Enumerable.Range(state.StartIndex, state.Count).ToList()
                    });
            });
            var comp = Context.Render<MudTable<int>>(parameters => parameters
                .Add(p => p.Virtualize, true)
                .Add(p => p.Height, "400px")
                .Add(p => p.VirtualizeServerData, serverData)
                .Add(p => p.RowTemplate, item => $"<td>{item}</td>"));
            var provider = comp.Instance.VirtualItemsProvider!;
            comp.Instance.Loading.Should().BeTrue();
            gateInitialLoad = false;

            using var cancelled = new CancellationTokenSource();
            await cancelled.CancelAsync();
            var older = await provider(new ItemsProviderRequest(0, 2, cancelled.Token));
            older.Items.Select(bag => bag.Item).Should().Equal(0, 1);
            comp.Instance.FilteredItems.Should().BeEmpty();
            comp.Instance.Loading.Should().BeTrue();

            await provider(new ItemsProviderRequest(20, 2, CancellationToken.None));
            comp.Instance.FilteredItems.Should().Equal(20, 21);
            comp.Instance.Loading.Should().BeFalse();

            initialLoad.SetResult(new TableData<int> { TotalItems = 1000, Items = [0, 1] });
            comp.WaitForAssertion(() => comp.Instance.FilteredItems.Should().Equal(20, 21));
        }

        /// <summary>
        /// An empty virtualized server result shows the NoRecordsContent.
        /// </summary>
        [Test]
        public void TableVirtualizeServerData_EmptyResult_ShowsNoRecordsContent()
        {
            var comp = Context.Render<MudTable<int>>(parameters => parameters
                .Add(p => p.Virtualize, true)
                .Add(p => p.Height, "400px")
                .Add(p => p.VirtualizeServerData, new Func<TableStateVirtualize, CancellationToken, Task<TableData<int>>>(
                    (_, _) => Task.FromResult(new TableData<int> { TotalItems = 0, Items = [] })))
                .Add(p => p.RowTemplate, item => $"<td>{item}</td>")
                .Add(p => p.NoRecordsContent, builder => builder.AddContent(0, "No records found")));

            comp.WaitForAssertion(() =>
            {
                comp.Instance.Loading.Should().BeFalse();
                comp.Find("tbody").TextContent.Should().Contain("No records found");
            });
        }

        /// <summary>
        /// Switching from VirtualizeServerData to Items detaches the provider and shows the items instead of stale server rows.
        /// </summary>
        [Test]
        public async Task TableVirtualizeServerData_SwitchingToItems_ShowsItems()
        {
            var serverData = new Func<TableStateVirtualize, CancellationToken, Task<TableData<int>>>(
                (state, _) => Task.FromResult(new TableData<int>
                {
                    TotalItems = 3,
                    Items = Enumerable.Range(100 + state.StartIndex, Math.Min(state.Count, 3 - state.StartIndex)).ToList()
                }));
            var comp = Context.Render<MudTable<int>>(parameters => parameters
                .Add(p => p.Virtualize, true)
                .Add(p => p.Height, "400px")
                .Add(p => p.VirtualizeServerData, serverData)
                .Add(p => p.RowTemplate, item => $"<td>{item}</td>"));

            comp.WaitForAssertion(() => comp.Find("tbody").TextContent.Should().Contain("100"));

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Virtualize, true)
                .Add(p => p.Height, "400px")
                .Add(p => p.Items, new[] { 7, 8 })
                .Add(p => p.VirtualizeServerData, (Func<TableStateVirtualize, CancellationToken, Task<TableData<int>>>)null)
                .Add(p => p.RowTemplate, item => $"<td>{item}</td>"));

            comp.WaitForAssertion(() =>
            {
                comp.Instance.VirtualItemsProvider.Should().BeNull();
                comp.Instance.Loading.Should().BeFalse();
                comp.Find("tbody").TextContent.Should().Contain("7");
                comp.Find("tbody").TextContent.Should().Contain("8");
                comp.Find("tbody").TextContent.Should().NotContain("100");
            });
        }

        /// <summary>
        /// Switching from VirtualizeServerData to Items and back fetches from the server again instead of showing NoRecordsContent.
        /// </summary>
        [Test]
        public async Task TableVirtualizeServerData_SwitchingToItemsAndBack_FetchesAgain()
        {
            var requests = 0;
            var serverData = new Func<TableStateVirtualize, CancellationToken, Task<TableData<int>>>(
                (state, _) =>
                {
                    requests++;
                    return Task.FromResult(new TableData<int>
                    {
                        TotalItems = 3,
                        Items = Enumerable.Range(100 + state.StartIndex, Math.Min(state.Count, 3 - state.StartIndex)).ToList()
                    });
                });
            var comp = Context.Render<MudTable<int>>(parameters => parameters
                .Add(p => p.Virtualize, true)
                .Add(p => p.Height, "400px")
                .Add(p => p.VirtualizeServerData, serverData)
                .Add(p => p.RowTemplate, item => $"<td>{item}</td>")
                .Add(p => p.NoRecordsContent, builder => builder.AddContent(0, "No records found")));

            comp.WaitForAssertion(() => comp.Find("tbody").TextContent.Should().Contain("100"));

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Virtualize, true)
                .Add(p => p.Height, "400px")
                .Add(p => p.Items, new[] { 7, 8 })
                .Add(p => p.VirtualizeServerData, (Func<TableStateVirtualize, CancellationToken, Task<TableData<int>>>)null)
                .Add(p => p.RowTemplate, item => $"<td>{item}</td>")
                .Add(p => p.NoRecordsContent, builder => builder.AddContent(0, "No records found")));

            comp.WaitForAssertion(() => comp.Find("tbody").TextContent.Should().Contain("7"));
            var requestsBeforeSwitchBack = requests;

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Virtualize, true)
                .Add(p => p.Height, "400px")
                .Add(p => p.Items, (IEnumerable<int>)null)
                .Add(p => p.VirtualizeServerData, serverData)
                .Add(p => p.RowTemplate, item => $"<td>{item}</td>")
                .Add(p => p.NoRecordsContent, builder => builder.AddContent(0, "No records found")));

            comp.WaitForAssertion(() =>
            {
                requests.Should().BeGreaterThan(requestsBeforeSwitchBack);
                comp.Instance.Loading.Should().BeFalse();
                comp.Find("tbody").TextContent.Should().Contain("100");
                comp.Find("tbody").TextContent.Should().NotContain("No records found");
            });

            var requestsBeforeReload = requests;
            await comp.InvokeAsync(comp.Instance.ReloadServerData);
            comp.WaitForAssertion(() => requests.Should().BeGreaterThan(requestsBeforeReload));
        }

        /// <summary>
        /// Reloading without a parent render shows the new rows instead of leaving the previous ones visible.
        /// </summary>
        [Test]
        public async Task TableVirtualizeServerData_ReloadWithoutParentRender_UpdatesRows()
        {
            var offset = 100;
            var serverData = new Func<TableStateVirtualize, CancellationToken, Task<TableData<int>>>(
                (state, _) => Task.FromResult(new TableData<int>
                {
                    TotalItems = 3,
                    Items = Enumerable.Range(offset + state.StartIndex, Math.Min(state.Count, 3 - state.StartIndex)).ToList()
                }));
            var comp = Context.Render<MudTable<int>>(parameters => parameters
                .Add(p => p.Virtualize, true)
                .Add(p => p.Height, "400px")
                .Add(p => p.VirtualizeServerData, serverData)
                .Add(p => p.RowTemplate, item => $"<td>{item}</td>"));

            comp.WaitForAssertion(() => comp.Find("tbody").TextContent.Should().Contain("100"));

            offset = 200;
            await comp.InvokeAsync(comp.Instance.ReloadServerData);

            comp.WaitForAssertion(() =>
            {
                comp.Instance.FilteredItems.Should().Contain(200);
                comp.Find("tbody").TextContent.Should().Contain("200");
                comp.Find("tbody").TextContent.Should().NotContain("100");
            });
        }

        /// <summary>
        /// Ensures that multiple calls to reload the table properly flag the CancellationToken.
        /// </summary>
        /// <returns>A <see cref="Task"/> object.</returns>
        [Test]
        public async Task TableServerDataLoadingTestWithCancel()
        {
            // Render the server-side data (with cancellation) test
            var comp = Context.Render<TableServerDataLoadingTestWithCancel>();
            // Get the MudTable<int> component
            var table = comp.FindComponent<MudTable<int>>();

            // Make a cancellation token we can monitor
            CancellationToken? cancelToken = null;
            // Make a task completion source
            var first = new TaskCompletionSource<TableData<int>>();
            // Set the ServerData function
            await table.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ServerData, new Func<TableState, CancellationToken, Task<TableData<int>>>((s, cancellationToken) =>
            {
                // Remember the cancellation token
                cancelToken = cancellationToken;
                // Return a task that never completes
                return first.Task;
            })));

            await Task.Delay(20);

            // Test

            // Make sure this first request was not canceled
            await comp.WaitForAssertionAsync(() => cancelToken?.IsCancellationRequested.Should().BeFalse());

            // Arrange a table refresh
            var second = new TaskCompletionSource<TableData<int>>();
            // Set the ServerData function to a new method...
            await table.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ServerData, new Func<TableState, CancellationToken, Task<TableData<int>>>((s, cancellationToken) =>
            {
                // ... which returns the second task.
                return second.Task;
            })));

            await Task.Delay(20);

            // Test

            // Make sure this second request DID cancel the first request's token
            await comp.WaitForAssertionAsync(() => cancelToken?.IsCancellationRequested.Should().BeTrue());
        }

        /// <summary>
        /// A ServerData load that ignores its token and finishes after a newer load does not replace the newer load's rows or pager total (#13943).
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task TableServerData_OlderLoadFinishingLast_DoesNotReplaceNewerData()
        {
            var loads = new List<TaskCompletionSource<TableData<string>>>();
            var comp = RenderServerDataTable((_, _) =>
            {
                var load = new TaskCompletionSource<TableData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
                loads.Add(load);
                return load.Task;
            });
            await comp.WaitForAssertionAsync(() => loads.Should().HaveCount(1));

            var reload = comp.InvokeAsync(() => comp.Instance.ReloadServerData());
            await comp.WaitForAssertionAsync(() => loads.Should().HaveCount(2));

            loads[1].SetResult(new TableData<string> { Items = ["Apple Pie"], TotalItems = 1 });
            await reload.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
            RowTexts(comp).Should().Equal("Apple Pie");

            // The first render's load answers last, as a broad search on a backend that ignores the token would.
            loads[0].SetResult(new TableData<string> { Items = ["Apple", "Apple Cider", "Apple Pie"], TotalItems = 3 });
            await comp.InvokeAsync(() => loads[0].Task);

            RowTexts(comp).Should().Equal("Apple Pie");
            comp.Find(".mud-table-page-number-information").TextContent.Trim().Should().Be("1-1 of 1");
            comp.Instance.GetFilteredItemsCount().Should().Be(1);
            comp.Instance.Loading.Should().BeFalse();
            loads.Should().HaveCount(2);
        }

        /// <summary>
        /// A ServerData load that ignores its token and finishes after a newer load does not move the table off the newer load's page (#13943).
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task TableServerData_OlderLoadFinishingLast_DoesNotResetPage()
        {
            var requestedPages = new List<int>();
            var slowLoad = new TaskCompletionSource<TableData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = RenderServerDataTable((state, _) =>
            {
                requestedPages.Add(state.Page);
                if (requestedPages.Count == 2)
                    return slowLoad.Task;

                return Task.FromResult(RecipePage(state));
            });
            await comp.WaitForAssertionAsync(() => RowTexts(comp).Should().HaveCount(10));

            await comp.InvokeAsync(() => comp.Instance.NavigateTo(1));
            await comp.InvokeAsync(() => comp.Instance.NavigateTo(2));
            RowTexts(comp).First().Should().Be("Recipe 21");

            // The superseded load reports fewer items than the newer page starts at, which resets the page when a current load does.
            slowLoad.SetResult(new TableData<string> { Items = ["Recipe 11", "Recipe 12", "Recipe 13", "Recipe 14", "Recipe 15"], TotalItems = 15 });
            await comp.InvokeAsync(() => slowLoad.Task);

            comp.Instance.CurrentPage.Should().Be(2);
            RowTexts(comp).First().Should().Be("Recipe 21");
            comp.Find(".mud-table-page-number-information").TextContent.Trim().Should().Be("21-30 of 30");
            comp.Instance.Loading.Should().BeFalse();
            requestedPages.Should().Equal(0, 1, 2);
        }

        /// <summary>
        /// A ServerData load that a newer load cancels ends quietly instead of throwing, including when its API wraps the cancellation in another exception (#13943).
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        [CancelAfter(5000)]
        public async Task TableServerData_CancelledLoad_DoesNotThrow(bool wrapsCancellation)
        {
            var loads = 0;
            var comp = RenderServerDataTable((_, token) =>
            {
                if (++loads != 2)
                    return Task.FromResult(new TableData<string> { Items = [loads == 1 ? "Apple" : "Apple Pie"], TotalItems = 1 });

                return WaitForCancellation(token, wrapsCancellation);
            });
            await comp.WaitForAssertionAsync(() => loads.Should().Be(1));

            var cancelled = comp.InvokeAsync(() => comp.Instance.ReloadServerData());
            await comp.WaitForAssertionAsync(() => loads.Should().Be(2));
            await comp.InvokeAsync(() => comp.Instance.ReloadServerData());

            Func<Task> awaitCancelled = () => cancelled.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
            await awaitCancelled.Should().NotThrowAsync();
            RowTexts(comp).Should().Equal("Apple Pie");
            comp.Find(".mud-table-page-number-information").TextContent.Trim().Should().Be("1-1 of 1");
            comp.Instance.Loading.Should().BeFalse();
        }

        /// <summary>
        /// The first render's ServerData load that a newer load cancels never reaches the renderer as an unhandled exception, and later page changes still load (#13943).
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        [CancelAfter(5000)]
        public async Task TableServerData_CancelledFirstLoad_DoesNotFaultFirstRender(bool wrapsCancellation)
        {
            var requestedPages = new List<int>();
            var comp = RenderServerDataTable((state, token) =>
            {
                requestedPages.Add(state.Page);
                if (requestedPages.Count == 1)
                    return WaitForCancellation(token, wrapsCancellation);

                return Task.FromResult(RecipePage(state));
            });
            await comp.WaitForAssertionAsync(() => requestedPages.Should().HaveCount(1));

            await comp.InvokeAsync(() => comp.Instance.ReloadServerData());

            // The cancelled first load resumes after the reload, so this runs once it has finished.
            await comp.InvokeAsync(() => { });
            Context.Renderer.UnhandledException.IsCompleted.Should().BeFalse();
            RowTexts(comp).First().Should().Be("Recipe 1");
            comp.Instance.Loading.Should().BeFalse();

            // Page changes load only once the table counts as rendered, which a superseded first load must not prevent.
            await comp.InvokeAsync(() => comp.Instance.NavigateTo(1));
            requestedPages.Should().Equal(0, 0, 1);
            RowTexts(comp).First().Should().Be("Recipe 11");
        }

        /// <summary>
        /// A superseded ServerData load that ends while the newer load is still running leaves the rows and the loading state to the newer load (#13943).
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        [CancelAfter(5000)]
        public async Task TableServerData_SupersededLoad_LeavesLoadingToNewerLoad(bool observesToken)
        {
            var stale = new TaskCompletionSource<TableData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var newer = new TaskCompletionSource<TableData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var loads = 0;
            var comp = RenderServerDataTable((_, token) =>
            {
                if (++loads == 2)
                    return newer.Task;

                return observesToken ? WaitForCancellation(token, wrapsCancellation: false) : stale.Task;
            });
            await comp.WaitForAssertionAsync(() => loads.Should().Be(1));

            var reload = comp.InvokeAsync(() => comp.Instance.ReloadServerData());
            await comp.WaitForAssertionAsync(() => loads.Should().Be(2));

            // The first render's load ends while the newer load is still running.
            stale.SetResult(new TableData<string> { Items = ["Apple", "Apple Cider", "Apple Pie"], TotalItems = 3 });
            await comp.InvokeAsync(() => { });
            RowTexts(comp).Should().BeEmpty();
            comp.Instance.Loading.Should().BeTrue();

            newer.SetResult(new TableData<string> { Items = ["Apple Pie"], TotalItems = 1 });
            await reload.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
            RowTexts(comp).Should().Equal("Apple Pie");
            comp.Instance.Loading.Should().BeFalse();
        }

        /// <summary>
        /// A ServerData load that fails while it is still the newest load reports the error to its caller, as before (#13943).
        /// </summary>
        [Test]
        public async Task TableServerData_FailedCurrentLoad_StillThrows()
        {
            var loads = 0;
            var comp = RenderServerDataTable((_, _) => ++loads == 1
                ? Task.FromResult(new TableData<string> { Items = ["Apple"], TotalItems = 1 })
                : Task.FromException<TableData<string>>(new InvalidOperationException("The backend failed.")));
            await comp.WaitForAssertionAsync(() => loads.Should().Be(1));

            Func<Task> reload = () => comp.InvokeAsync(() => comp.Instance.ReloadServerData());

            await reload.Should().ThrowAsync<InvalidOperationException>().WithMessage("The backend failed.");
        }

        /// <summary>
        /// A load whose cancellation resumes a superseded load, which starts another load, still loses to that newer load when it finishes last (#13943).
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task TableServerData_LoadStartedDuringCancellation_DoesNotReplaceNewerData()
        {
            var requestedPages = new List<int>();
            var gates = new List<TaskCompletionSource<TableData<string>>>();
            var comp = RenderServerDataTable((state, token) =>
            {
                requestedPages.Add(state.Page);
                if (requestedPages.Count == 1)
                    return Task.FromResult(RecipePage(state));

                if (requestedPages.Count == 2)
                {
                    // Without RunContinuationsAsynchronously, cancelling resumes this load inside the newer load's cancel, as Task.Delay(delay, token) does.
                    var cancelledInline = new TaskCompletionSource<TableData<string>>();
                    token.Register(() => cancelledInline.TrySetCanceled(token));
                    return cancelledInline.Task;
                }

                var gate = new TaskCompletionSource<TableData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
                gates.Add(gate);
                return gate.Task;
            });
            await comp.WaitForAssertionAsync(() => RowTexts(comp).Should().HaveCount(10));

            // The superseded reload's caller goes to the next page as soon as its reload ends.
            var navigating = comp.InvokeAsync(async () =>
            {
                await comp.Instance.ReloadServerData();
                comp.Instance.NavigateTo(1);
            });
            var reload = comp.InvokeAsync(() => comp.Instance.ReloadServerData());
            await navigating.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            // The page 1 load starts inside the page 0 reload's cancel, so it asks for data first.
            requestedPages.Should().Equal(0, 0, 1, 0);

            gates[0].SetResult(RecipePage(new TableState { Page = 1, PageSize = 10 }));
            await comp.InvokeAsync(() => gates[0].Task);
            RowTexts(comp).First().Should().Be("Recipe 11");

            gates[1].SetResult(RecipePage(new TableState { Page = 0, PageSize = 10 }));
            await reload.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            comp.Instance.CurrentPage.Should().Be(1);
            RowTexts(comp).First().Should().Be("Recipe 11");
            comp.Find(".mud-table-page-number-information").TextContent.Trim().Should().Be("11-20 of 30");
            comp.Instance.Loading.Should().BeFalse();
        }

        /// <summary>
        /// A ServerData load that finds its page out of range keeps the table loading, without the empty message, until the first page it resets to has loaded.
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task TableServerData_PageReset_StaysLoadingUntilFirstPageLoads()
        {
            var requestedPages = new List<int>();
            var firstPage = new TaskCompletionSource<TableData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = RenderServerDataTable((state, _) =>
            {
                requestedPages.Add(state.Page);
                return requestedPages.Count switch
                {
                    // The data shrinks to 15 recipes, so page 2 no longer exists.
                    3 => Task.FromResult(new TableData<string> { Items = [], TotalItems = 15 }),
                    4 => firstPage.Task,
                    _ => Task.FromResult(RecipePage(state)),
                };
            });
            await comp.WaitForAssertionAsync(() => RowTexts(comp).Should().HaveCount(10));
            await comp.InvokeAsync(() => comp.Instance.NavigateTo(2));
            RowTexts(comp).First().Should().Be("Recipe 21");

            await comp.InvokeAsync(() => comp.Instance.ReloadServerData());

            requestedPages.Should().Equal(0, 2, 2, 0);
            comp.Instance.CurrentPage.Should().Be(0);
            comp.Instance.Loading.Should().BeTrue();
            comp.FindAll(".mud-table-loading-progress").Should().ContainSingle();
            RowTexts(comp).Should().BeEmpty();
            comp.Markup.Should().NotContain("No recipes found");

            firstPage.SetResult(new TableData<string> { Items = RecipePage(new TableState { Page = 0, PageSize = 10 }).Items, TotalItems = 15 });
            await comp.WaitForAssertionAsync(() => RowTexts(comp).Should().HaveCount(10));

            RowTexts(comp).First().Should().Be("Recipe 1");
            comp.Find(".mud-table-page-number-information").TextContent.Trim().Should().Be("1-10 of 15");
            comp.Instance.Loading.Should().BeFalse();
            comp.FindAll(".mud-table-loading-progress").Should().BeEmpty();
            requestedPages.Should().Equal(0, 2, 2, 0);
        }

        /// <summary>
        /// Renders a string table with a pager and an empty message whose rows come from <paramref name="serverData"/>.
        /// </summary>
        private IRenderedComponent<MudTable<string>> RenderServerDataTable(Func<TableState, CancellationToken, Task<TableData<string>>> serverData)
        {
            return Context.Render<MudTable<string>>(parameters => parameters
                .Add(p => p.ServerData, serverData)
                .Add(p => p.RowTemplate, item => builder =>
                {
                    builder.OpenComponent<MudTd>(0);
                    builder.AddAttribute(1, nameof(MudTd.ChildContent), (RenderFragment)(b => b.AddContent(2, item)));
                    builder.CloseComponent();
                })
                .Add(p => p.NoRecordsContent, builder => builder.AddContent(0, "No recipes found"))
                .Add(p => p.PagerContent, builder =>
                {
                    builder.OpenComponent<MudTablePager>(0);
                    builder.CloseComponent();
                }));
        }

        /// <summary>
        /// Returns the text of each rendered data row.
        /// </summary>
        private static List<string> RowTexts(IRenderedComponent<MudTable<string>> comp)
            => comp.FindAll("tbody tr.mud-table-row").Select(row => row.TextContent.Trim()).ToList();

        /// <summary>
        /// Returns the requested page of 30 numbered recipes.
        /// </summary>
        private static TableData<string> RecipePage(TableState state)
        {
            var items = Enumerable.Range((state.Page * state.PageSize) + 1, state.PageSize).Select(n => $"Recipe {n}").ToArray();
            return new TableData<string> { Items = items, TotalItems = 30 };
        }

        /// <summary>
        /// Returns a load that waits until <paramref name="token"/> is cancelled, as an observing HttpClient call would.
        /// </summary>
        /// <param name="token">The token the table passed to ServerData.</param>
        /// <param name="wrapsCancellation">Reports the cancellation as another exception type, as some API wrappers do.</param>
        private static Task<TableData<string>> WaitForCancellation(CancellationToken token, bool wrapsCancellation)
        {
            var pending = new TaskCompletionSource<TableData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            token.Register(() =>
            {
                if (wrapsCancellation)
                    pending.TrySetException(new InvalidOperationException("The request was cancelled."));
                else
                    pending.TrySetCanceled(token);
            });
            return pending.Task;
        }

        /// <summary>
        /// The table should render the classes and style to the tr using the RowStyleFunc and RowClassFunc parameters
        /// </summary>
        [Test]
        public void TableRowClassStyle()
        {
            var comp = Context.Render<TableRowClassStyleTest>();
            var trs = comp.FindAll("tr");
            trs.Count.Should().Be(5); // four rows + header row

            var tds = comp.FindAll("td");
            tds[0].TextContent.Trim().Should().Be("0");
            tds[1].TextContent.Trim().Should().Be("1");
            tds[2].TextContent.Trim().Should().Be("2");
            tds[3].TextContent.Trim().Should().Be("3");

            trs[1].GetAttribute("style").Should().Contain("color: red");
            trs[2].GetAttribute("style").Should().Contain("color: red");
            trs[3].GetAttribute("style").Should().Contain("color: blue");
            trs[4].GetAttribute("style").Should().Contain("color: blue");

            trs[1].GetAttribute("class").Should().Contain("even");
            trs[2].GetAttribute("class").Should().Contain("odd");
            trs[3].GetAttribute("class").Should().Contain("even");
            trs[4].GetAttribute("class").Should().Contain("odd");
        }

        public class TableRowValidatorTest : TableRowValidator
        {
            public int ControlCount => _formControls.Count;
        }

        [Test]
        public async Task TableInlineEdit_SetValidatorModel()
        {
            var comp = Context.Render<TableInlineEditTest>();
            var validator = comp.Instance.Table.Validator;

            var trs = comp.FindAll("tr");
            trs.Count.Should().Be(4); // three rows + header row

            await trs[1].ClickAsync();
            validator.Model.Should().Be("A");
            await trs[2].ClickAsync();
            validator.Model.Should().Be("B");
            await trs[3].ClickAsync();
            validator.Model.Should().Be("C");
        }

        [Test]
        public async Task TableInlineEdit_TableRowValidator()
        {
            var comp = Context.Render<TableInlineEditTest>();
            var validator = new TableRowValidatorTest();
            comp.Instance.Table.Validator = validator;

            var trs = comp.FindAll("tr");
            trs.Count.Should().Be(4); // three rows + header row

            await trs[1].ClickAsync();
            validator.ControlCount.Should().Be(1);
            for (var i = 0; i < 10; ++i)
            {
                await trs[(i % 3) + 1].ClickAsync();
            }
            validator.ControlCount.Should().Be(1);
        }

        /// <summary>
        /// A row whose editor uses an asynchronous validation function must not commit while invalid, and must commit once valid.
        /// The commit path awaits <see cref="TableRowValidator.ValidateAsync"/> instead of reading the synchronous <c>IsValid</c>, which reported async validators as valid.
        /// </summary>
        [Test]
        public async Task TableInlineEdit_AsyncValidation_GatesCommit()
        {
            var comp = Context.Render<TableInlineEditAsyncValidationTest>();

            await comp.Find("button[aria-label=\"Edit row\"]").ClickAsync();

            // The initial value fails the async rule, so committing is rejected and the row stays in edit mode.
            await comp.Find("button[aria-label=\"Commit edit\"]").ClickAsync();
            comp.Instance.CommitCount.Should().Be(0);
            comp.FindAll("input").Should().NotBeEmpty();

            // A value that passes the async rule commits and leaves edit mode.
            // The value is set through the field rather than the DOM because the async rule re-renders the row, which re-registers the input's onchange handler while bUnit keeps serving the element it parsed before that render.
            // The clicks either side still go through the DOM.
            await comp.InvokeAsync(() => comp.FindComponent<MudTextField<string>>().Instance.ValueChanged.InvokeAsync("B"));
            await comp.Find("button[aria-label=\"Commit edit\"]").ClickAsync();
            comp.Instance.CommitCount.Should().Be(1);
            comp.FindAll("input").Should().BeEmpty();
        }

        [Theory]
        [TestCase(TableApplyButtonPosition.StartAndEnd)]
        [TestCase(TableApplyButtonPosition.Start)]
        [TestCase(TableApplyButtonPosition.End)]
        public async Task TableInlineEdit_ApplyButtonPosition(TableApplyButtonPosition position)
        {
            var comp = Context.Render<TableInlineEditTestApplyButtons>(
                p => p.Add(x => x.ApplyButtonPosition, position));

            var trs = comp.FindAll("tr");

            //header + 3 items + footer
            trs.Should().HaveCount(5);

            var header = trs[0];
            var footer = trs[trs.Count - 1];
            var expectedAmount = position switch
            {
                TableApplyButtonPosition.Start or TableApplyButtonPosition.End => 2,
                TableApplyButtonPosition.StartAndEnd => 3,
                _ => throw new NotImplementedException()
            };

            header.ChildElementCount.Should().Be(expectedAmount);
            footer.ChildElementCount.Should().Be(expectedAmount);

            await trs[2].ClickAsync();

            var trs2 = comp.FindAll("tr");
            var relevantRow = trs2[2];
            relevantRow.ChildElementCount.Should().Be(expectedAmount);

            if (position == TableApplyButtonPosition.Start)
            {
                relevantRow.Children[0].FindDescendant<AngleSharp.Html.Dom.IHtmlButtonElement>().Should().NotBeNull();
                relevantRow.Children[1].FindDescendant<AngleSharp.Html.Dom.IHtmlInputElement>().Should().NotBeNull();
            }
            else if (position == TableApplyButtonPosition.End)
            {
                relevantRow.Children[0].FindDescendant<AngleSharp.Html.Dom.IHtmlInputElement>().Should().NotBeNull();
                relevantRow.Children[1].FindDescendant<AngleSharp.Html.Dom.IHtmlButtonElement>().Should().NotBeNull();
            }
            else if (position == TableApplyButtonPosition.StartAndEnd)
            {
                relevantRow.Children[0].FindDescendant<AngleSharp.Html.Dom.IHtmlButtonElement>().Should().NotBeNull();
                relevantRow.Children[1].FindDescendant<AngleSharp.Html.Dom.IHtmlInputElement>().Should().NotBeNull();
                relevantRow.Children[2].FindDescendant<AngleSharp.Html.Dom.IHtmlButtonElement>().Should().NotBeNull();
            }
        }

        [Test]
        public async Task TableInlineEdit_RowSwitching()
        {
            var comp = Context.Render<TableInlineEditTest>();

            var trs = comp.FindAll("tr");

            trs[1].InnerHtml.Contains("input").Should().BeFalse();

            await trs[1].ClickAsync();

            var trs2 = comp.FindAll("tr");
            trs2[1].InnerHtml.Contains("input").Should().BeTrue();

            await trs[2].ClickAsync();

            var trs3 = comp.FindAll("tr");
            trs3[1].InnerHtml.Contains("input").Should().BeFalse();
            trs3[2].InnerHtml.Contains("input").Should().BeTrue();
        }

        [Test]
        public async Task TableInlineEdit_RowSwitchingBlocked()
        {
            var comp = Context.Render<TableInlineEditRowBlockingTest>();

            var trs = comp.FindAll("tr");

            trs[1].InnerHtml.Contains("input").Should().BeFalse();

            await trs[1].ClickAsync();

            var trs2 = comp.FindAll("tr");
            trs2[1].InnerHtml.Contains("input").Should().BeTrue();

            await trs[2].ClickAsync();

            var trs3 = comp.FindAll("tr");
            trs3[1].InnerHtml.Contains("input").Should().BeTrue();
            trs3[2].InnerHtml.Contains("input").Should().BeFalse();
        }

        /// <summary>
        /// This test validates the edit row maintains position on changing sort key for an inline editing table.
        /// </summary>
        [Test]
        public async Task TableInlineEditSort()
        {
            var comp = Context.Render<TableInlineEditSortTest>();

            // Count the number of rows including header
            comp.FindAll("tr").Count.Should().Be(4); // Three rows + header row

            // Check the values of rows
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("B");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("A");
            comp.FindAll("td")[4].TextContent.Trim().Should().Be("C");

            // Access to the table
            var table = comp.FindComponent<MudTable<TableInlineEditSortTest.Element>>();

            // Get the mudtablesortlabels associated to the table
            var mudTableSortLabels = table.Instance.Context.SortLabels;

            // Sort the first column
            await table.InvokeAsync(() => mudTableSortLabels[0].ToggleSortDirection());

            // Check the values of rows
            comp.FindAll("td")[0].TextContent.Trim().Should().Be("A");
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("B");
            comp.FindAll("td")[4].TextContent.Trim().Should().Be("C");

            // Click on the second row
            var trs = comp.FindAll("tr");
            await trs[2].ClickAsync();

            // Change row two data
            var input = comp.Find("#Id1");
            await input.ChangeAsync("D");

            // Check row two is still in position 2 of the data rows
            var trs2 = comp.FindAll("tr");
            trs2[1].InnerHtml.Contains("input").Should().BeFalse();
            trs2[2].InnerHtml.Contains("input").Should().BeTrue();
            trs2[3].InnerHtml.Contains("input").Should().BeFalse();
        }

        /// <summary>
        /// This test validates the processing of the Commit and Cancel buttons for an inline editing table.
        /// </summary>
        [Test]
        public async Task TableInlineEditCancel()
        {
            var comp = Context.Render<TableInlineEditCancelTest>();

            // Check that the value in the second row is equal to 'B'
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("B");

            // Click on the second row
            var trs = comp.FindAll("tr");
            await trs[2].ClickAsync();

            // Find the textfield and change the value to 'C'
            await comp.Find("#Id2").ChangeAsync("C");

            // Click the commit button
            var commitButton = comp.Find("button");
            await commitButton.ClickAsync();

            // Value in the second row should be now equal to 'C'
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("C");

            // Click on the second row
            await trs[2].ClickAsync();

            // Find the textfield and change the value to 'D'
            await comp.Find("#Id2").ChangeAsync("D");

            // Click the cancel button
            var cancelButton = comp.FindAll("button")[1];
            await cancelButton.ClickAsync();

            // Value in the second row should still be equal to 'C'
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("C");
        }

        /// <summary>
        /// This test validates the processing of the Commit and Cancel buttons for an inline editing table.
        /// </summary>
        [Test]
        public async Task TableInlineEditCancel2()
        {
            var comp = Context.Render<TableInlineEditCancelTest>();

            // Check that the value in the second row is equal to 'B'
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("B");

            // Click on the second row
            var trs = comp.FindAll("tr");
            await trs[2].ClickAsync();

            // Find the textfield and change the value to 'Z'
            await comp.Find("#Id2").ChangeAsync("Z");

            // Click on the first row
            await trs[1].ClickAsync();

            // Click on the second row
            await trs[2].ClickAsync();

            // Click the cancel button
            var cancelButton = comp.FindAll("button")[1];
            await cancelButton.ClickAsync();

            // Value in the second row should still be equal to 'B'
            comp.FindAll("td")[2].TextContent.Trim().Should().Be("B");
        }

        /// <summary>
        /// This test validates the behavior of RowEditPreview. It should run after SelectedItem has been updated.
        /// </summary>
        [Test]
        public async Task TableInlineEditCancel3()
        {
            var comp = Context.Render<TableInlineEditCancelTest>();
            var tableComponent = comp.FindComponent<MudTable<TableInlineEditCancelTest.Element>>();
            var taskCompletionSource = new TaskCompletionSource<bool>();

            // Get the table and define the RowEditPreview method
            await tableComponent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.RowEditPreview, RowEditPreview));

            // Click on the second row to trigger the RowEditPreview method
            var trs = comp.FindAll("tr");
            await trs[2].ClickAsync();

            void RowEditPreview(object item)
            {
                // Get the value of the SelectedItem
                var selectedItemValue = tableComponent.Instance.SelectedItem.Value;

                // Get the value of the object from the RowEditPreview method
                var rowEditPreviewValue = item.GetType().GetProperty("Value").GetValue(item, null).ToString();

                // Compare these values are equal and are correct
                if (selectedItemValue == "B" && rowEditPreviewValue == selectedItemValue)
                {
                    // Return  a success
                    taskCompletionSource.SetResult(true);
                }
                else
                {
                    // Return a failure
                    taskCompletionSource.SetResult(false);
                }
            }

            // Wait for the result during one second maximum
            // It should be true meaning that SelectedItem had  the correct value before RowEditPreview has finished to complete
            // Also the object in RowEditPreview and the SelectedItem should be equal
            var result = taskCompletionSource.Task.Wait(1000);

            // Check that the result should be true
            result.Should().Be(true);
        }

        /// <summary>
        /// This test validates that when the CanCancel option is set to true and no SelectedItem has been defined,
        /// by clicking on another row, the previous row is no longer editable. Meaning there are always only 2 buttons
        /// </summary>
        [Test]
        public async Task TableInlineEditCancel4()
        {
            // Get access to the test table
            var comp = Context.Render<TableInlineEditCancelNoSelectedItemTest>();

            // List all the rows
            var trs = comp.FindAll("tr");

            // Click on the third row
            await trs[3].ClickAsync();

            // How many buttons? It should be equal to 2. One for commit and one for cancel
            comp.FindAll("button").Count.Should().Be(2);

            // Click on the second row
            await trs[2].ClickAsync();

            // How many buttons? It should always be equal to 2
            comp.FindAll("button").Count.Should().Be(2);

            // Click on the first row
            await trs[1].ClickAsync();

            // How many buttons? It should always be equal to 2
            comp.FindAll("button").Count.Should().Be(2);
        }

        /// <summary>
        /// Ensures the table buttons render correctly
        /// </summary>
        [Test]
        [TestCase(true, TableApplyButtonPosition.Start, TableEditButtonPosition.Start)]
        [TestCase(true, TableApplyButtonPosition.StartAndEnd, TableEditButtonPosition.StartAndEnd)]
        [TestCase(true, TableApplyButtonPosition.End, TableEditButtonPosition.End)]
        [TestCase(false, TableApplyButtonPosition.Start, TableEditButtonPosition.Start)]
        [TestCase(false, TableApplyButtonPosition.StartAndEnd, TableEditButtonPosition.StartAndEnd)]
        [TestCase(false, TableApplyButtonPosition.End, TableEditButtonPosition.End)]
        public void TableEditButtonRender(bool customButton, TableApplyButtonPosition buttonApplyPosition, TableEditButtonPosition buttonEditPosition)
        {
            IRenderedComponent<ComponentBase> comp;
            if (customButton)
            {
                comp = Context.Render<TableCustomEditButtonRenderTest>(parameters => parameters
                    .Add(p => p.ApplyButtonPosition, buttonApplyPosition)
                    .Add(p => p.EditButtonPosition, buttonEditPosition));
            }
            else
            {
                comp = Context.Render<TableEditButtonRenderTest>(parameters => parameters
                    .Add(p => p.ApplyButtonPosition, buttonApplyPosition)
                    .Add(p => p.EditButtonPosition, buttonEditPosition));
            }

            var trs = comp.FindAll("tr");

            //header + 3 items
            trs.Should().HaveCount(4);

            var header = trs[0];
            var expectedAmount = buttonEditPosition switch
            {
                TableEditButtonPosition.Start or TableEditButtonPosition.End => 2,
                TableEditButtonPosition.StartAndEnd => 3,
                _ => throw new NotImplementedException()
            };

            header.ChildElementCount.Should().Be(expectedAmount);

            var trs2 = comp.FindAll("tr");
            var relevantRow = trs2[2];
            relevantRow.ChildElementCount.Should().Be(expectedAmount);

            if (buttonEditPosition == TableEditButtonPosition.Start)
            {
                relevantRow.Children[0].FindDescendant<AngleSharp.Html.Dom.IHtmlButtonElement>().Should().NotBeNull();
                relevantRow.Children[1].FindDescendant<AngleSharp.Html.Dom.IHtmlDivElement>().Should().NotBeNull();
            }
            else if (buttonEditPosition == TableEditButtonPosition.End)
            {
                relevantRow.Children[0].FindDescendant<AngleSharp.Html.Dom.IHtmlDivElement>().Should().NotBeNull();
                relevantRow.Children[1].FindDescendant<AngleSharp.Html.Dom.IHtmlButtonElement>().Should().NotBeNull();
            }
            else if (buttonEditPosition == TableEditButtonPosition.StartAndEnd)
            {
                relevantRow.Children[0].FindDescendant<AngleSharp.Html.Dom.IHtmlButtonElement>().Should().NotBeNull();
                relevantRow.Children[1].FindDescendant<AngleSharp.Html.Dom.IHtmlDivElement>().Should().NotBeNull();
                relevantRow.Children[2].FindDescendant<AngleSharp.Html.Dom.IHtmlButtonElement>().Should().NotBeNull();
            }
        }

        /// <summary>
        /// Tests the trigger of the edit button
        /// </summary>
        [Test]
        public async Task TableEditButtonTrigger()
        {
            var comp = Context.Render<TableEditButtonRenderTest>();
            var trs = comp.FindAll("tr");
            trs[1].InnerHtml.Contains("input").Should().BeFalse();

            var buttons = comp.FindAll("button");

            await buttons[0].ClickAsync();
            var trs2 = comp.FindAll("tr");
            trs2[1].InnerHtml.Contains("input").Should().BeTrue();

            await buttons[1].ClickAsync();
            var trs3 = comp.FindAll("tr");
            trs3[1].InnerHtml.Contains("input").Should().BeFalse();
            trs3[2].InnerHtml.Contains("input").Should().BeTrue();
        }

        /// <summary>
        /// Tests the trigger of the custom edit button
        /// </summary>
        [Test]
        public async Task TableCustomEditButtonTrigger()
        {
            var comp = Context.Render<TableCustomEditButtonRenderTest>();
            var trs = comp.FindAll("tr");
            trs[1].InnerHtml.Contains("input").Should().BeFalse();

            var buttons = comp.FindAll("button");

            await buttons[0].ClickAsync();
            var trs2 = comp.FindAll("tr");
            trs2[1].InnerHtml.Contains("input").Should().BeTrue();

            await buttons[1].ClickAsync();
            var trs3 = comp.FindAll("tr");
            trs3[1].InnerHtml.Contains("input").Should().BeFalse();
            trs3[2].InnerHtml.Contains("input").Should().BeTrue();
        }

        /// <summary>
        /// Row item data should be passed to EditButtonContext
        /// </summary>
        [Test]
        public async Task TableCustomEditButtonItemContext()
        {
            var comp = Context.Render<TableCustomEditButtonItemContextRenderTest>();

            IReadOnlyList<IElement> Buttons() => comp.FindAll("button");
            await Buttons()[0].ClickAsync();
            comp.Instance.LatestButtonClickItem.Should().Be("A");

            await Buttons()[1].ClickAsync();
            comp.Instance.LatestButtonClickItem.Should().Be("B");

            await Buttons()[2].ClickAsync();
            comp.Instance.LatestButtonClickItem.Should().Be("C");
        }

        /// <summary>
        /// Ensures clicking a different button does not switch the row
        /// </summary>
        [Test]
        public async Task TableEditButtonRowSwitchBlock()
        {
            var comp = Context.Render<TableEditButtonRenderTest>(parameters => parameters
                    .Add(p => p.BlockRowSwitching, true));
            var trs = comp.FindAll("tr");
            trs[1].InnerHtml.Contains("input").Should().BeFalse();

            var buttons = comp.FindAll("button");

            await buttons[0].ClickAsync();
            var trs2 = comp.FindAll("tr");
            trs2[1].InnerHtml.Contains("input").Should().BeTrue();

            await buttons[1].ClickAsync();
            var trs3 = comp.FindAll("tr");
            trs3[1].InnerHtml.Contains("input").Should().BeTrue();
            trs3[2].InnerHtml.Contains("input").Should().BeFalse(); //the row has not switched
        }

        /// <summary>
        /// Clicking the edit button should not trigger the row click event
        /// </summary>
        [Test]
        public async Task TableEditButtonNoRowTrigger()
        {
            var timesClicked = 0;
            void OnRowClick()
            {
                timesClicked++;
            }
            var comp = Context.Render<TableEditButtonRenderTest>(parameters => parameters
                    .Add(p => p.RowClicked, OnRowClick));

            var trs = comp.FindAll("tr");
            await trs[1].ClickAsync();
            timesClicked.Should().Be(1);

            await trs[2].ClickAsync();
            timesClicked.Should().Be(2);

            var buttons = comp.FindAll("button");
            await buttons[0].ClickAsync();
            timesClicked.Should().Be(2); //clicking the button should not trigger the row click event
        }

        [Test]
        public async Task Table_EditButton_ShowAriaLabel()
        {
            var comp = Context.Render<TableEditButtonRenderTest>();
            var button = comp.Find("button.mud-icon-button");

            button.GetAttribute("aria-label").Should().Be("Edit row");

            await button.ClickAsync();

            button.GetAttribute("aria-label").Should().Be("Commit edit");
        }

        [Test]
        public async Task Table_InlineEditButton_ShowAriaLabel()
        {
            var comp = Context.Render<TableInlineEditCancelTest>();
            var rows = comp.FindAll("tbody tr");
            var row = rows.First(r => r.TextContent.Contains('B'));
            await row.ClickAsync();

            var buttons = comp.FindAll("button.mud-icon-button");

            var buttonCommit = buttons[0];
            var buttonCancel = buttons[1];

            buttonCommit.GetAttribute("aria-label").Should().Be("Commit edit");
            buttonCancel.GetAttribute("aria-label").Should().Be("Cancel edit");
        }

        /// <summary>
        /// Tests the grouping behavior and ensure that it won't break anything else.
        /// </summary>
        /// <returns></returns>
        [Test]
        public async Task TableGrouping()
        {
            // without grouping, to ensure that anything was broken:
            var comp = Context.Render<TableGroupingTest>();
            var tableComponent = comp.FindComponent<MudTable<TableGroupingTest.RacingCar>>();
            //var table = comp.Instance.TableInstance;
            tableComponent.Instance.Context.HeaderRows.Count.Should().Be(1);
            tableComponent.Instance.Context.GroupRows.Count.Should().Be(0);
            tableComponent.Instance.Context.Rows.Count.Should().Be(9);

            IReadOnlyList<IElement> Inputs() => comp.FindAll("input");
            IReadOnlyList<IElement> Buttons() => comp.FindAll("button");

            // now, with multi selection:
            await tableComponent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.MultiSelection, true));

            Inputs().Count.Should().Be(10);
            await Inputs()[0].ChangeAsync(true);
            tableComponent.Instance.SelectedItems.Count.Should().Be(9);
            await Inputs()[0].ChangeAsync(false);
            tableComponent.Instance.SelectedItems.Count.Should().Be(0);

            //group by Racing Category:
            comp = Context.Render<TableGroupingTest>();
            tableComponent = comp.FindComponent<MudTable<TableGroupingTest.RacingCar>>();
            await tableComponent.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.GroupBy,
                    new TableGroupDefinition<TableGroupingTest.RacingCar>(rc => rc.Category)
                    {
                        GroupName = "Category"
                    }));

            tableComponent.Instance.Context.GroupRows.Count.Should().Be(4);
            var tr = comp.FindAll("tr").ToArray();
            tr.Length.Should().Be(18); // 1 table header + 4 group headers + 9 item rows + 4 group footers

            // multi selection:
            await tableComponent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.MultiSelection, true));

            await Inputs()[1].ChangeAsync(true); // selecting only LMP1 category
            tableComponent.Instance.SelectedItems.Count.Should().Be(2); // only one porsche and one audi
            await Inputs()[1].ChangeAsync(false);
            tableComponent.Instance.SelectedItems.Count.Should().Be(0);

            await Inputs()[4].ChangeAsync(true); // selecting only GTE category
            tableComponent.Instance.SelectedItems.Count.Should().Be(3);
            await Inputs()[4].ChangeAsync(false);
            tableComponent.Instance.SelectedItems.Count.Should().Be(0);

            await Inputs()[0].ChangeAsync(true); // all
            tableComponent.Instance.SelectedItems.Count.Should().Be(9);
            await Inputs()[0].ChangeAsync(false);
            tableComponent.Instance.SelectedItems.Count.Should().Be(0);

            //group by Racing Category and Brand:
            comp = Context.Render<TableGroupingTest>();
            tableComponent = comp.FindComponent<MudTable<TableGroupingTest.RacingCar>>();
            await tableComponent.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.GroupBy,
                    new TableGroupDefinition<TableGroupingTest.RacingCar>()
                    {
                        GroupName = "Category",
                        Selector = rc => rc.Category,
                        InnerGroup = new TableGroupDefinition<TableGroupingTest.RacingCar>()
                        {
                            GroupName = "Brand",
                            Selector = rc => rc.Brand
                        }
                    }));

            comp.Render();
            tableComponent.Instance.Context.GroupRows.Count.Should().Be(13); // 4 categories and 9 cars (can repeat on different categories)
            tr = comp.FindAll("tr").ToArray();
            tr.Length.Should().Be(36); // 1 table header + 13 group headers + 9 item rows + 13 group footers

            // multi selection:
            await tableComponent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.MultiSelection, true));
            await Inputs()[0].ChangeAsync(true); // all
            tableComponent.Instance.SelectedItems.Count.Should().Be(9);
            await Inputs()[0].ChangeAsync(false);
            tableComponent.Instance.SelectedItems.Count.Should().Be(0);

            await Inputs()[1].ChangeAsync(true); // selecting only LMP1 category
            tableComponent.Instance.SelectedItems.Count.Should().Be(2);

            // indentation:
            tableComponent.Instance.GroupBy.Indentation = true;
            comp.Render();
            tr = comp.FindAll("tr.mud-table-row-group-indented-1").ToArray();
            tr.Length.Should().Be(27); // (4 LMP1 group (h / f) + 6 GTE + 4 GTE + 4 Formula 1) brands groups per category + 9 data rows
            tr = comp.FindAll("tr.mud-table-row-group-indented-2").ToArray();
            tr.Length.Should().Be(0); // indentation works with Level - 1 class. (level 1 doesn't need to be indented)

            // expand and collapse groups:
            tableComponent.Instance.GroupBy.Indentation = false;
            tableComponent.Instance.GroupBy.Expandable = true;
            tableComponent.Instance.GroupBy.InnerGroup.Expandable = true;
            comp.Render();

            Buttons().Count.Should().Be(13);// 4 categories and 9 cars (can repeat on different categories)
            tr = comp.FindAll("tr").ToArray();
            tr.Length.Should().Be(36); // 1 table header + 8 category group rows (h + f)  + 18 brands group rows (see line 915) + 9 car rows

            // collapsing category LMP1:
            await Buttons()[0].ClickAsync();
            tr = comp.FindAll("tr").ToArray();
            tr.Length.Should().Be(29); // 1 table header + 8 category group rows (h + f) - LMP1 footer + 18 brands group rows (see line 915) - 2 brands LMP2 Header - 2 brands LMP1 footer + 9 car rows - 2 LMP1 car rows
            await Buttons()[0].ClickAsync();
            tr = comp.FindAll("tr").ToArray();
            tr.Length.Should().Be(36);

            //verify the collapse and expand selection on UI and items

            await Inputs()[1].ChangeAsync(false); // LMP1

            tableComponent.Instance.GroupBy.Indentation = true;
            tableComponent.Instance.GroupBy.Expandable = true;
            tableComponent.Instance.GroupBy.IsInitiallyExpanded = true;
            tableComponent.Instance.GroupBy.InnerGroup.Indentation = true;
            tableComponent.Instance.GroupBy.InnerGroup.Expandable = true;
            tableComponent.Instance.GroupBy.InnerGroup.IsInitiallyExpanded = true;

            comp.Render();

            tableComponent.Instance.SelectedItems.Count.Should().Be(0);
            Inputs().Count(x => x.IsChecked()).Should().Be(0);

            await Inputs()[1].ChangeAsync(true); // LMP1
            tableComponent.Instance.SelectedItems.Count.Should().Be(2);

            Inputs().Count(x => x.IsChecked()).Should().Be(5);

            await Buttons()[0].ClickAsync(); //collapse
            await Buttons()[0].ClickAsync(); //expand
            //selected item should persist
            tableComponent.Instance.SelectedItems.Count.Should().Be(2);

            Inputs().Count(x => x.IsChecked()).Should().Be(5);

            await Inputs()[1].ChangeAsync(false);
            tableComponent.Instance.SelectedItems.Count.Should().Be(0);

            Inputs().Count(x => x.IsChecked()).Should().Be(0);

        }

        /// <summary>
        /// Dynamically adding and removing nested group levels updates rendered rows without showing the missing-definition fallback (#10094).
        /// </summary>
        [Test]
        public async Task TableGrouping_DynamicNestedGroupChanges_RefreshesRowsCleanly()
        {
            var rows = new (string Col1, string Col2, int Col3)[]
            {
                ("Apple", "Red", 10),
                ("Banana", "Yellow", 5),
                ("Apple", "Green", 8),
                ("Orange", "Orange", 9),
                ("Apple", "Red", 15),
            };

            static TableGroupDefinition<(string Col1, string Col2, int Col3)> BuildGroupDefinition(params string[] columns)
            {
                TableGroupDefinition<(string Col1, string Col2, int Col3)> head = null;
                for (var i = columns.Length - 1; i >= 0; i--)
                {
                    var name = columns[i];
                    Func<(string Col1, string Col2, int Col3), object> selector = name switch
                    {
                        "Col1" => r => r.Col1,
                        "Col2" => r => r.Col2,
                        _ => r => r.Col3,
                    };
                    head = new TableGroupDefinition<(string Col1, string Col2, int Col3)>
                    {
                        GroupName = name,
                        Indentation = true,
                        Expandable = true,
                        IsInitiallyExpanded = false,
                        Selector = selector,
                        InnerGroup = head,
                    };
                }

                return head;
            }

            var comp = Context.Render<MudTable<(string Col1, string Col2, int Col3)>>(parameters => parameters
                .Add(p => p.Items, rows)
                .Add(p => p.GroupBy, BuildGroupDefinition("Col1", "Col2"))
                .Add(p => p.HeaderContent, builder =>
                {
                    builder.OpenComponent<MudTh>(0);
                    builder.AddAttribute(1, nameof(MudTh.ChildContent), (RenderFragment)(b => b.AddContent(0, "Value")));
                    builder.CloseComponent();
                })
                .Add(p => p.GroupHeaderTemplate, context => builder =>
                {
                    builder.OpenComponent<MudTh>(0);
                    builder.AddAttribute(1, nameof(MudTh.ChildContent), (RenderFragment)(b => b.AddContent(0, $"{context.GroupName}: {context.Key}")));
                    builder.CloseComponent();
                })
                .Add(p => p.RowTemplate, row => builder =>
                {
                    builder.OpenComponent<MudTd>(0);
                    builder.AddAttribute(1, nameof(MudTd.ChildContent), (RenderFragment)(b => b.AddContent(0, $"{row.Col1}-{row.Col2}-{row.Col3}")));
                    builder.CloseComponent();
                }));

            // Expand "Col1: Apple" while grouped by Col1 -> Col2
            await comp.FindAll("button.mud-table-row-expander")[0].ClickAsync();
            comp.Markup.Should().Contain("Col2: Red");
            comp.Markup.Should().Contain("Col2: Green");
            comp.Markup.Should().NotContain("There aren't any group definition");

            // Remove inner group (Col2) so only Col1 remains: Apple stays expanded and renders leaf rows, not missing-definition errors
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.GroupBy, BuildGroupDefinition("Col1")));
            comp.Markup.Should().NotContain("There aren't any group definition");
            comp.Markup.Should().NotContain("Col2: Red");
            comp.Markup.Should().Contain("Apple-Red-10");
            comp.Markup.Should().Contain("Apple-Green-8");
            comp.Markup.Should().Contain("Apple-Red-15");

            // Re-add Col2 and Col3 while Apple is already expanded: nested Col2 groups must appear immediately
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.GroupBy, BuildGroupDefinition("Col1", "Col2", "Col3")));
            comp.Markup.Should().NotContain("There aren't any group definition");
            comp.Markup.Should().Contain("Col2: Red");
            comp.Markup.Should().Contain("Col2: Green");

            // Expand Col2: Red and verify level-3 Col3 groups render cleanly
            await comp.FindAll("button.mud-table-row-expander")[1].ClickAsync();
            comp.Markup.Should().NotContain("There aren't any group definition");
            comp.Markup.Should().Contain("Col3: 10");
            comp.Markup.Should().Contain("Col3: 15");

            // Expand "Col1: Orange" before switching root group to Col2 only (Orange key collides across Col1 and Col2)
            await comp.FindAll("button.mud-table-row-expander").Last().ClickAsync();
            comp.Markup.Should().Contain("Col2: Orange");

            // Switch root group to Col2 only while Orange is expanded: reused Orange row renders leaf rows, not missing-definition errors
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.GroupBy, BuildGroupDefinition("Col2")));
            comp.Markup.Should().NotContain("There aren't any group definition");
            comp.Markup.Should().Contain("Col2: Red");
            comp.Markup.Should().Contain("Col2: Orange");
            comp.Markup.Should().Contain("Orange-Orange-9");
        }

        /// <summary>
        /// Rendering <see cref="MudTableGroupRow{T}"/> without a group definition or without a parent table handles null context cleanly (#10094).
        /// </summary>
        [Test]
        public void TableGroupRow_NullGroupDefinitionOrTable_HandlesMissingContextGracefully()
        {
            var missingDef = Context.Render<MudTableGroupRow<string>>();
            missingDef.Markup.Should().Contain("There aren't any group definition");

            var innerGroup = new TableGroupDefinition<string>(s => s) { GroupName = "Inner" };
            var rootGroup = new TableGroupDefinition<string>(s => s) { GroupName = "Root", InnerGroup = innerGroup };
            var withoutTable = Context.Render<MudTableGroupRow<string>>(parameters => parameters
                .Add(p => p.GroupDefinition, rootGroup)
                .Add(p => p.HeaderTemplate, _ => _ => { }));

            withoutTable.Markup.Should().NotContain("There aren't any group definition");
        }

        /// <summary>
        /// Mutating <see cref="TableGroupDefinition{T}.InnerGroup"/> in place and re-rendering refreshes nested groups (#10094).
        /// </summary>
        [Test]
        public async Task TableGrouping_InPlaceInnerGroupMutation_UpdatesNestedGroups()
        {
            var comp = Context.Render<TableGroupingTest>();
            var tableComponent = comp.FindComponent<MudTable<TableGroupingTest.RacingCar>>();
            var rootGroup = new TableGroupDefinition<TableGroupingTest.RacingCar>(rc => rc.Category)
            {
                GroupName = "Category"
            };

            await tableComponent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.GroupBy, rootGroup));
            tableComponent.Instance.Context.GroupRows.Count.Should().Be(4);
            comp.Markup.Should().NotContain("Brand:");

            rootGroup.InnerGroup = new TableGroupDefinition<TableGroupingTest.RacingCar>(rc => rc.Brand)
            {
                GroupName = "Brand"
            };
            await comp.InvokeAsync(() => tableComponent.Render());

            tableComponent.Instance.Context.GroupRows.Count.Should().Be(13);
            comp.Markup.Should().Contain("Brand: Porsche");
            comp.Markup.Should().NotContain("There aren't any group definition");

            rootGroup.InnerGroup = null;
            await comp.InvokeAsync(() => tableComponent.Render());

            tableComponent.Instance.Context.GroupRows.Count.Should().Be(4);
            comp.Markup.Should().NotContain("Brand: Porsche");
            comp.Markup.Should().NotContain("There aren't any group definition");

            // Updating GroupDefinition directly on a MudTableGroupRow without changing Items still refreshes nested groups via OnParametersSet
            var firstGroupRow = comp.FindComponents<MudTableGroupRow<TableGroupingTest.RacingCar>>()[0];
            var withInnerGroup = new TableGroupDefinition<TableGroupingTest.RacingCar>(rc => rc.Category)
            {
                GroupName = "Category",
                InnerGroup = new TableGroupDefinition<TableGroupingTest.RacingCar>(rc => rc.Brand) { GroupName = "Brand" }
            };
            await firstGroupRow.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.GroupDefinition, withInnerGroup));
            firstGroupRow.Markup.Should().Contain("Brand:");
            firstGroupRow.Markup.Should().NotContain("There aren't any group definition");

            await firstGroupRow.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.GroupDefinition, rootGroup));
            firstGroupRow.Markup.Should().NotContain("Brand:");
            firstGroupRow.Markup.Should().NotContain("There aren't any group definition");
        }

        /// <summary>
        /// A table with 3 unexpanded groups. The first group is expanded, next removed.
        /// The other groups remain unexpanded.
        /// </summary>
        /// <remarks>
        /// https://github.com/MudBlazor/MudBlazor/issues/10250
        /// </remarks>
        [Test]
        public async Task TableGrouping_ExpandFirstGroupAndRemoveIt_OtherGroupsRemainUnexpanded()
        {
            // Arrange

            var comp = Context.Render<TableGroupingTest3>();
            var table = comp.Instance.TableInstance;
            comp.Render();

            // Assert : Three groups are unexpanded

            table.Context.GroupRows.Count.Should().Be(3);
            table.Context.GroupRows.ElementAt(0).Expanded.Should().BeFalse();
            table.Context.GroupRows.ElementAt(1).Expanded.Should().BeFalse();
            table.Context.GroupRows.ElementAt(2).Expanded.Should().BeFalse();

            // Act : Expend the first group

            await comp.FindAll("button")[0].ClickAsync();

            // Assert : Only the first group is expanded

            table.Context.GroupRows.Count.Should().Be(3);
            table.Context.GroupRows.ElementAt(0).Expanded.Should().BeTrue();
            table.Context.GroupRows.ElementAt(1).Expanded.Should().BeFalse();
            table.Context.GroupRows.ElementAt(2).Expanded.Should().BeFalse();

            // Act : Remove the first group

            comp.Instance.Items.RemoveAll(i => i.Group == "One");
            comp.Render();

            // Assert : Two groups are unexpanded

            table.Context.GroupRows.Count.Should().Be(2);
            table.Context.GroupRows.ElementAt(0).Expanded.Should().BeFalse();
            table.Context.GroupRows.ElementAt(1).Expanded.Should().BeFalse();
        }

        [Test]
        public async Task TableGrouping_GroupRow_ShowAriaLabel()
        {
            var comp = Context.Render<TableGroupingTest3>();
            var button = comp.Find("button.mud-icon-button");

            button.GetAttribute("aria-label").Should().Be("Expand group");

            await button.ClickAsync();

            button.GetAttribute("aria-label").Should().Be("Collapse group");
        }

        /// <summary>
        /// A table with unexpanded groups and unexpanded nested groups.
        /// The first group and its first nested group are expanded. Then remove the first nested group.
        /// The other nested group remains unexpanded.
        /// </summary>
        /// <remarks>
        /// https://github.com/MudBlazor/MudBlazor/issues/10250
        /// </remarks>
        [Test]
        public async Task TableGrouping_ExpandFirstNestedGroupAndRemoveIt_OtherNestedGroupsRemainUnexpanded()
        {
            // Arrange

            var comp = Context.Render<TableGroupingNestedTest>();
            var table = comp.Instance.TableInstance;
            comp.Render();

            // Assert : All groups are unexpanded

            {
                var groups = table.Context.GroupRows;
                groups.Count.Should().Be(3);
                groups.Single(g => g.Items.Key.ToString() == "G1").Expanded.Should().BeFalse();
                groups.Single(g => g.Items.Key.ToString() == "G2").Expanded.Should().BeFalse();
                groups.Single(g => g.Items.Key.ToString() == "G3").Expanded.Should().BeFalse();
            }

            // Act : Expend the first group

            await comp.FindAll("button")[0].ClickAsync();

            // Assert : Only the first group is expanded

            {
                var groups = table.Context.GroupRows;
                groups.Count.Should().Be(5);
                groups.Single(g => g.Items.Key.ToString() == "G1").Expanded.Should().BeTrue();
                groups.Single(g => g.Items.Key.ToString() == "G1 > N1").Expanded.Should().BeFalse();
                groups.Single(g => g.Items.Key.ToString() == "G1 > N2").Expanded.Should().BeFalse();
                groups.Single(g => g.Items.Key.ToString() == "G2").Expanded.Should().BeFalse();
                groups.Single(g => g.Items.Key.ToString() == "G3").Expanded.Should().BeFalse();
            }

            // Act : Expand the first nested group in the first group

            await comp.FindAll("button")[1].ClickAsync();

            // Assert : Only the first group and its first nested group are expanded

            {
                var groups = table.Context.GroupRows;
                groups.Count.Should().Be(5);
                groups.Single(g => g.Items.Key.ToString() == "G1").Expanded.Should().BeTrue();
                groups.Single(g => g.Items.Key.ToString() == "G1 > N1").Expanded.Should().BeTrue();
                groups.Single(g => g.Items.Key.ToString() == "G1 > N2").Expanded.Should().BeFalse();
                groups.Single(g => g.Items.Key.ToString() == "G2").Expanded.Should().BeFalse();
                groups.Single(g => g.Items.Key.ToString() == "G3").Expanded.Should().BeFalse();
            }

            // Act : Remove the first nested group in first group

            comp.Instance.Items.RemoveAll(i => i.Group == "G1" && i.Nested == "N1");
            comp.Render();

            // Assert : Only the first group is expanded and its remaining nested group is unexpanded

            {
                var groups = table.Context.GroupRows;
                groups.Count.Should().Be(4);
                groups.Single(g => g.Items.Key.ToString() == "G1").Expanded.Should().BeTrue();
                groups.Single(g => g.Items.Key.ToString() == "G1 > N2").Expanded.Should().BeFalse();
                groups.Single(g => g.Items.Key.ToString() == "G2").Expanded.Should().BeFalse();
                groups.Single(g => g.Items.Key.ToString() == "G3").Expanded.Should().BeFalse();
            }
        }

        [Test]
        public async Task TableGrouping_NestedGroupCheckboxesUpdateWhenParentExpandsAfterSelection()
        {
            // Regression for https://github.com/MudBlazor/MudBlazor/issues/9474
            var comp = Context.Render<TableGroupingNestedTest>();
            var tableComponent = comp.FindComponent<MudTable<TableGroupingNestedTest.Item>>();
            await tableComponent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.MultiSelection, true));
            var table = tableComponent.Instance;

            IRenderedComponent<MudTableGroupRow<TableGroupingNestedTest.Item>> FindGroup(string key)
            {
                return comp.FindComponents<MudTableGroupRow<TableGroupingNestedTest.Item>>()
                    .Single(group => group.Instance.Items?.Key.ToString() == key);
            }

            // Control: expanding an unselected parent creates unchecked child groups.
            var unselectedParent = FindGroup("G2");
            await unselectedParent.FindComponent<MudIconButton>().Find("button").ClickAsync();
            table.Context.GroupRows.Single(group => group.Items?.Key.ToString() == "G2 > N1").Checked.Should().BeFalse();
            table.Context.GroupRows.Single(group => group.Items?.Key.ToString() == "G2 > N2").Checked.Should().BeFalse();

            // Select a different parent while its child groups have not been rendered.
            table.Context.GroupRows.Should().NotContain(group => group.Items != null && group.Items.Key.ToString().StartsWith("G1 >"));
            var selectedParent = FindGroup("G1");
            await selectedParent.FindComponent<MudCheckBox<bool?>>().Find("input").ChangeAsync(true);
            table.SelectedItems.Should().HaveCount(3);
            table.SelectedItems.Should().OnlyContain(item => item.Group == "G1");

            // Expanding the selected parent must immediately initialize its child checkboxes.
            await selectedParent.FindComponent<MudIconButton>().Find("button").ClickAsync();
            table.Context.GroupRows.Single(group => group.Items?.Key.ToString() == "G1 > N1").Checked.Should().BeTrue();
            table.Context.GroupRows.Single(group => group.Items?.Key.ToString() == "G1 > N2").Checked.Should().BeTrue();
        }

        /// <summary>
        /// Each grouping level's <see cref="TableGroupDefinition{T}.GroupHeaderClass"/> is applied only to that level's group header rows.
        /// </summary>
        /// <remarks>
        /// https://github.com/MudBlazor/MudBlazor/issues/10959
        /// </remarks>
        [Test]
        public void TableGrouping_GroupHeaderClass_AppliedPerLevel()
        {
            var comp = Context.Render<TableGroupHeaderClassTest>(parameters => parameters
                .Add(x => x.OuterHeaderClass, "outer-group-header")
                .Add(x => x.InnerHeaderClass, "inner-group-header"));

            var groupRows = comp.FindComponents<MudTableGroupRow<TableGroupHeaderClassTest.Item>>();
            var outerRows = groupRows.Where(row => row.Instance.GroupDefinition?.InnerGroup is not null).ToList();
            var innerRows = groupRows.Where(row => row.Instance.GroupDefinition?.InnerGroup is null).ToList();
            outerRows.Should().HaveCount(2);
            innerRows.Should().HaveCount(4);

            foreach (var outerRow in outerRows)
            {
                var header = outerRow.Find("tr");
                header.ClassList.Should().Contain("outer-group-header");
                header.ClassList.Should().NotContain("inner-group-header");
            }

            foreach (var innerRow in innerRows)
            {
                var header = innerRow.Find("tr");
                header.ClassList.Should().Contain("inner-group-header");
                header.ClassList.Should().NotContain("outer-group-header");
            }

            comp.FindAll("tr.outer-group-header").Should().HaveCount(2);
            comp.FindAll("tr.inner-group-header").Should().HaveCount(4);
        }

        /// <summary>
        /// A null <see cref="TableGroupDefinition{T}.GroupHeaderClass"/> adds no class to the group header rows.
        /// </summary>
        [Test]
        public void TableGrouping_GroupHeaderClass_NullAddsNoClass()
        {
            var comp = Context.Render<TableGroupHeaderClassTest>();

            var groupRows = comp.FindComponents<MudTableGroupRow<TableGroupHeaderClassTest.Item>>();
            groupRows.Should().HaveCount(6);

            foreach (var groupRow in groupRows)
            {
                groupRow.Find("tr").ClassList.Should().BeEquivalentTo("mud-table-row");
            }
        }

        /// <summary>
        /// Tests the grouping behavior and ensure that it won't break anything else.
        /// </summary>
        /// <returns></returns>
        [Test]
        public void TableGroupingAndPagination()
        {
            // without grouping, to ensure that anything was broken:
            var comp = Context.Render<TableGroupingTest2>();
            var table = comp.Instance.TableInstance;
            table.Context.HeaderRows.Count.Should().Be(1);

            // Page 01:
            // [00] Porsche
            //      [01] LMP1
            //      [02] GTE
            //      [03] GT3
            // [04] Audi
            //      [05] LMP1
            //      [06] GT3
            // [07] Ferrari
            //      [08] Formula 1
            // [09] McLaren
            //      [10] Formula 1
            //      [11] GT3
            // [12] Aston Martin
            //      [13] GTE
            table.Context.GroupRows.Count.Should().Be(14);
            table.Context.Rows.Count.Should().Be(10);
            var tr = comp.FindAll("tr").ToArray();
            tr.Length.Should().Be(39); // 01 Table header + 14 Group Headers + 14 Group Footers + 10 Entries

            // Navigating to page 2
            table.NavigateTo(1);

            // Page 02:
            // [00] Aston Martin
            //      [01] GTE
            table.Context.GroupRows.Count.Should().Be(2);
            table.Context.Rows.Count.Should().Be(1);
            tr = comp.FindAll("tr").ToArray();
            tr.Length.Should().Be(6); // 01 Table header + 02 Group Headers + 02 Group Footers + 01 Entries
        }

        /// <summary>
        /// Tests the IsInitiallyExpanded grouping behavior.
        /// </summary>
        /// <returns></returns>
        [Test]
        public async Task TableGroupIsInitiallyExpanded()
        {
            // group by Racing Category and collapse groups as default:
            var comp = Context.Render<TableGroupingTest>();
            var tableComponent = comp.FindComponent<MudTable<TableGroupingTest.RacingCar>>();
            await tableComponent.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.GroupBy,
                    new TableGroupDefinition<TableGroupingTest.RacingCar>(rc => rc.Category, null)
                    {
                        GroupName = "Category",
                        Expandable = true,
                        IsInitiallyExpanded = false
                    }));

            tableComponent.Instance.Context.GroupRows.Count.Should().Be(4); // 4 categories
            var tr = comp.FindAll("tr").ToArray();
            tr.Length.Should().Be(5); // 1 table header + 4 group headers
        }

        [Test]
        public async Task ExpandAndCollapseAllGroups()
        {
            var comp = Context.Render<TableGroupingTest>();
            var tableComponent = comp.FindComponent<MudTable<TableGroupingTest.RacingCar>>();

            await tableComponent.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.GroupBy,
                    new TableGroupDefinition<TableGroupingTest.RacingCar>(rc => rc.Category)
                    {
                        GroupName = "Category",
                        IsInitiallyExpanded = false,
                        Expandable = true
                    }));

            // Header only since we have IsInitiallyExpanded = false
            tableComponent.Instance.Context.GroupRows.Count.Should().Be(4);
            comp.FindAll("tr").ToArray().Length.Should().Be(5); // 1 table header + 4 group headers

            // Expand all groups
            tableComponent.Instance.ExpandAllGroups();
            comp.Render();
            comp.FindAll("tr").ToArray().Length.Should().Be(18); // 1 table header + 4 group headers + 9 item rows + 4 group footers

            // Collapse all groups
            tableComponent.Instance.CollapseAllGroups();
            comp.Render();
            comp.FindAll("tr").ToArray().Length.Should().Be(5); // 1 table header + 4 group headers
        }

        /// <summary>
        /// Tests the correct output when filter does not return any matching elements
        /// </summary>
        [Test]
        public async Task TablePagerInfoTextTest1()
        {
            // create the component
            var tableComponent = Context.Render<TablePagerInfoTextTest1>();

            // print the generated html

            // assert correct info-text
            tableComponent.Find("div.mud-table-page-number-information").Text().Should().Be("1-10 of 59", "No filter applied yet.");

            // get the instance
            var tableInstance = tableComponent.FindComponent<MudTable<string>>().Instance;

            // get the search-string
            var searchString = tableComponent.Find("#searchString");

            // should return 3 items
            await searchString.ChangeAsync("Ala");
            tableInstance.GetFilteredItemsCount().Should().Be(3);
            string.Join(",", tableInstance.FilteredItems).Should().Be("Alabama,Alaska,Palau");
            tableComponent.FindAll("tr").Count.Should().Be(3);
            tableComponent.Find("div.mud-table-page-number-information").Text().Should().Be("1-3 of 3", "'Ala' filter applied.");

            // no matches
            await searchString.ChangeAsync("ZZZ");
            tableInstance.GetFilteredItemsCount().Should().Be(0);
            tableInstance.FilteredItems.Count().Should().Be(0);
            tableComponent.FindAll("tr").Count.Should().Be(0);
            tableComponent.Find("div.mud-table-page-number-information").Text().Should().Be("0-0 of 0", "'ZZZ' filter applied.");
        }

        /// <summary>
        /// Tests the correct output when custom info format provided
        /// </summary>
        [Test]
        [TestCase("", "1-3 of 3")]
        [TestCase("Test", "Test")]
        [TestCase("{first_item}-{last_item}/{all_items}", "1-3/3")]
        public void TablePagerInfoTextTest2(string infoFormat, string expectedInfoText)
        {
            // create the component
            var tableComponent = Context.Render<TablePagerInfoTextTest2>(parameters => parameters
                .Add(p => p.InfoFormat, infoFormat));

            // assert correct info-text
            tableComponent.Find("div.mud-table-page-number-information").Text().Should().Be(expectedInfoText);
        }

        [Test]
        public void TablePagerInfoTextIsExcludedFromBrowserTranslation()
        {
            var tableComponent = Context.Render<TablePagerInfoTextTest1>();

            tableComponent.Find("div.mud-table-page-number-information")
                .GetAttribute("translate")
                .Should()
                .Be("no");
        }

        /// <summary>
        /// Tests the aria-labels for the pager control buttons
        /// </summary>
        /// <param name="controlButton">The type of the control button. Page.First for the navigate-to-first-page button.</param>
        /// <param name="expectedButtonAriaLabel">The expected value in the aria-label.</param>
        [TestCase(Page.First, "First page")]
        [TestCase(Page.Previous, "Previous page")]
        [TestCase(Page.Next, "Next page")]
        [TestCase(Page.Last, "Last page")]
        [Test]
        public void TablePagerControlButtonAriaLabel(Page controlButton, string expectedButtonAriaLabel)
        {
            var tableComponent = Context.Render<TablePagerInfoTextTest1>();

            //get control button
            var buttons = tableComponent.FindAll("div.mud-table-pagination-actions button");
            var button = controlButton switch
            {
                Page.First => buttons[0],
                Page.Previous => buttons[1],
                Page.Next => buttons[^2],
                Page.Last => buttons[^1],
                _ => throw new ArgumentOutOfRangeException(nameof(controlButton), controlButton,
                    "This control button type is not supported!")
            };

            //Expected values
            button.GetAttribute("aria-label")?.Should().Be(expectedButtonAriaLabel);
        }

        /// <summary>
        /// Tests checks that RowsPerPage Parameter is two-way bindable
        /// </summary>
        [Test]
        public async Task RowsPerPageParameterTwoWayBinding()
        {
            var rowsPerPage = 5;
            var newRowsPerPage = 25;
            var comp = Context.Render<TableRowsPerPageTwoWayBindingTest>(parameters => parameters
                .Add(p => p.RowsPerPage, rowsPerPage)
                .Add(p => p.RowsPerPageChanged, (s) =>
                {
                    rowsPerPage = int.Parse(s.ToString());
                })
            );
            //Check the component rendered correctly with the initial RowsPerPage
            var t = comp.Find("input.mud-select-input").GetAttribute("Value");
            int.Parse(t).Should().Be(rowsPerPage, "The component rendered correctly");
            //open the menu
            var menuItem = comp.Find("div.mud-input-control");
            await menuItem.MouseDownAsync(new MouseEventArgs());

            //Now select the 25 and check it
            var items = comp.FindAll("div.mud-list-item").ToArray();
            await items[1].ClickAsync();
            await comp.WaitForAssertionAsync(() => rowsPerPage.Should().Be(newRowsPerPage, "ValueChanged EventCallback fired correctly"));
        }

        /// <summary>
        /// Tests that clicking a row in a non-editable table does not set IsEditing to true and stop the table from updating.
        /// </summary>
        [Test]
        public async Task TableRowClickNotEditable()
        {
            var comp = Context.Render<TableRowClickNotEditableTest>();

            // Get table instance
            var tableInstance = comp.FindComponent<MudTable<string>>().Instance;

            // Check number of filtered items
            tableInstance.GetFilteredItemsCount().Should().Be(3);

            // Click row
            var trs = comp.FindAll("tr");
            await trs[1].ClickAsync();

            // Filter items
            var searchString = comp.Find("#searchString");
            await searchString.ChangeAsync("b");

            // Make sure number of items has updated
            tableInstance.GetFilteredItemsCount().Should().Be(1);
        }

        /// <summary>
        /// Tests that AllowEditItem is respected when clicking a row
        /// </summary>
        [Test]
        [TestCase(TableEditTrigger.RowClick)]
        [TestCase(TableEditTrigger.EditButton)]
        public async Task AllowEditRowPreventsEdit(TableEditTrigger trigger)
        {
            var comp = Context.Render<TableNotEditableRowTest>(parameters => parameters.Add(x => x.EditTrigger, trigger));

            // Get table instance
            var tableInstance = comp.FindComponent<MudTable<int>>().Instance;

            // Check number of filtered items
            tableInstance.GetFilteredItemsCount().Should().Be(3);

            var trs = comp.FindAll("tr");

            if (trigger == TableEditTrigger.RowClick)
            {
                trs[0].InnerHtml.Contains("input").Should().BeFalse();
                trs[1].InnerHtml.Contains("input").Should().BeFalse();

                await trs[0].ClickAsync();
                tableInstance.SelectedItem.Should().Be(5);
                tableInstance.Editing.Should().BeFalse();

                await trs[1].ClickAsync();
                tableInstance.Editing.Should().BeTrue();
                tableInstance.SelectedItem.Should().Be(10);

                var trs2 = comp.FindAll("tr");
                trs2[0].InnerHtml.Contains("input").Should().BeFalse();
                trs2[1].InnerHtml.Contains("input").Should().BeTrue();
            }
            else
            {
                trs[0].InnerHtml.Contains("button").Should().BeFalse();
                trs[1].InnerHtml.Contains("button").Should().BeTrue();
                trs[2].InnerHtml.Contains("button").Should().BeTrue();
                trs[1].InnerHtml.Contains("input").Should().BeFalse();

                var buttons = comp.FindAll("button");
                await buttons[0].ClickAsync();

                var trs2 = comp.FindAll("tr");
                trs2[0].InnerHtml.Contains("input").Should().BeFalse();
                trs2[1].InnerHtml.Contains("input").Should().BeTrue();
                trs2[2].InnerHtml.Contains("input").Should().BeFalse();
            }
        }

        /// <summary>
        /// Issue #3033
        /// Tests changing RowsPerPage Parameter from code - Table should re-render new RowsPerPage parameter and parameter value should be set
        /// </summary>
        [Test]
        public async Task RowsPerPageChangeValueFromCode()
        {
            var testComponent = Context.Render<TablePagerChangeRowsPerPageTest>();
            var table = testComponent.FindComponent<MudTable<string>>().Instance;
            var buttonComponent = testComponent.FindComponent<MudButton>();
            await testComponent.WaitForAssertionAsync(() => table.RowsPerPage.Should().Be(35));
            //Toggle the rows per page value from 35 to 10
            await buttonComponent.Find("button").ClickAsync();
            await testComponent.WaitForAssertionAsync(() => table.RowsPerPage.Should().Be(10));
            //Toggle the rows per page value from 10 back to  to 35
            await buttonComponent.Find("button").ClickAsync();
            await testComponent.WaitForAssertionAsync(() => table.RowsPerPage.Should().Be(35));
        }

        // Issue #13462
        // A one-way RowsPerPage parameter is re-applied on every parent re-render. Re-applying the
        // same value must not clobber a page size the user picked via the pager.
        [Test]
        public async Task RowsPerPageParameterReapplyDoesNotResetPager()
        {
            var testComponent = Context.Render<TableRowsPerPageParameterReapplyTest>();
            var table = testComponent.FindComponent<MudTable<int>>().Instance;
            var buttonComponent = testComponent.FindComponent<MudButton>();
            table.RowsPerPage.Should().Be(100);

            // Simulate the user changing the page size through the pager.
            await testComponent.InvokeAsync(() => table.SetRowsPerPage(25));
            table.RowsPerPage.Should().Be(25);

            // A parent re-render re-applies the unchanged RowsPerPage="100" parameter; the pager choice must survive.
            await buttonComponent.Find("button").ClickAsync();
            table.RowsPerPage.Should().Be(25);
        }

        /// <summary>
        /// Tests whether record type table items are kept track of when edited
        /// </summary>
        [Test]
        public async Task TableRecordEditingMultiSelect()
        {
            var comp = Context.Render<TableRecordComparerTest>();
            var table = comp.FindComponent<MudTable<TableRecordComparerTest.Element>>().Instance;

            var checkboxes = comp.FindComponents<MudCheckBox<bool>>().Select(x => x.Instance).ToArray();

            var inputs = comp.FindAll("input").ToArray();
            inputs.Length.Should().Be(4); // one checkbox per row + one for the header
            table.SelectedItems.Count.Should().Be(0); // selected items should be empty
            // click header checkbox
            await inputs[0].ChangeAsync(true);
            table.SelectedItems.Count.Should().Be(3);

            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(3); //there should be 3 items
            comp.Find("p").TextContent.Should().Be("Elements { A, B, C }");

            // Click on the second row
            var trs = comp.FindAll("tr");
            await trs[2].ClickAsync();

            // Change row two data
            var input = comp.Find("#Id2");
            await input.ChangeAsync("Change");

            table.SelectedItems.Count.Should().Be(3);

            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(3); //there should be 3 items
            comp.Find("p").TextContent.Should().Be("Elements { A, Change, C }");

            // Uncheck and verify that all items are removed
            await inputs[0].ChangeAsync(false);
            table.SelectedItems.Count.Should().Be(0);
            checkboxes.Sum(x => x.ReadValue ? 1 : 0).Should().Be(0); //there should be 4 items
            comp.Find("p").TextContent.Should().Be("Elements {  }");
        }

        /// <summary>
        /// Setting a comparer should be reflected in all layers of the table
        /// </summary>
        [Test]
        public async Task TableComparerContext()
        {
            var comp = Context.Render<TableComparerContextTest>();
            var table = comp.FindComponent<MudTable<TableComparerContextTest.Element>>().Instance;

            // Comparer is null by default
            var context = table.Context;
            table.Comparer.Should().Be(null);
            context.Comparer.Should().Be(null);

            await comp.InvokeAsync(() => comp.Instance.SetComparer());

            // All comparer values should match
            table.Comparer.Should().Be(comp.Instance.Comparer);
            context.Comparer.Should().Be(comp.Instance.Comparer);
            context.Selection.Comparer.Should().Be(comp.Instance.Comparer); //check comparer is set in HashSet and Dictionary
            context.Rows.Comparer.Should().Be(comp.Instance.Comparer);
        }

        /// <summary>
        /// Uses the selection hash set when its comparer matches the table comparer.
        /// </summary>
        [Test]
        public async Task IsCheckedRow_UsesHashSetWithMatchingComparer()
        {
            var comparer = new CountingIntComparer();
            var comp = Context.Render<TestableMudTable<int>>();
            var table = comp.Instance;
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Comparer, comparer));
            table.Context.Selection.UnionWith(Enumerable.Range(0, 100));
            comparer.Reset();

            table.IsRowChecked(50).Should().BeTrue();
            comparer.EqualsCalls.Should().Be(1);
            comparer.GetHashCodeCalls.Should().Be(1);
        }

        /// <summary>
        /// Uses the table comparer when externally supplied selection has a different comparer.
        /// </summary>
        [Test]
        public async Task IsCheckedRow_UsesTableComparerWithMismatchedSelectionComparer()
        {
            var comparer = StringComparer.OrdinalIgnoreCase;
            var comp = Context.Render<TestableMudTable<string>>();
            var table = comp.Instance;
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Comparer, comparer)
                .Add(x => x.SelectedItems, new HashSet<string>(["selected"], StringComparer.Ordinal)));

            table.IsRowChecked("SELECTED").Should().BeTrue();
        }

        /// <summary>
        /// A virtualized table keeps rendering repeated items when the rows move.
        /// </summary>
        [Test]
        public async Task TableVirtualize_RendersRepeatedItems()
        {
            RenderFragment<string> rowTemplate = item => builder =>
            {
                builder.OpenComponent<MudTd>(0);
                builder.AddComponentParameter(1, nameof(MudTd.ChildContent), (RenderFragment)(cell => cell.AddContent(0, item)));
                builder.CloseComponent();
            };
            var comp = Context.Render<MudTable<string>>(p => p
                .Add(x => x.Items, new List<string> { "Lisbon", "Oslo", "Lisbon" })
                .Add(x => x.Virtualize, true)
                .Add(x => x.RowTemplate, rowTemplate));

            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Items, new List<string> { "Pune", "Lisbon", "Oslo", "Lisbon" }));

            comp.FindAll("tbody tr.mud-table-row").Select(row => row.TextContent.Trim()).Should().Equal("Pune", "Lisbon", "Oslo", "Lisbon");
        }

        /// <summary>
        /// A virtualized grouped table keeps rendering repeated items within the same group
        /// when the rows move, without duplicating items across groups.
        /// </summary>
        [Test]
        public async Task TableVirtualize_GroupedTableRendersRepeatedItems()
        {
            RenderFragment<string> rowTemplate = item => builder =>
            {
                builder.OpenComponent<MudTd>(0);
                builder.AddComponentParameter(
                    1,
                    nameof(MudTd.ChildContent),
                    (RenderFragment)(cell => cell.AddContent(0, item)));
                builder.CloseComponent();
            };

            var groupBy = new TableGroupDefinition<string>
            {
                GroupName = "First letter",
                Selector = item => item[0],
                Expandable = true,
                IsInitiallyExpanded = true
            };

            var comp = Context.Render<MudTable<string>>(p => p
                .Add(x => x.Items, new List<string> { "Lisbon", "Oslo", "Lisbon" })
                .Add(x => x.Virtualize, true)
                .Add(x => x.GroupBy, groupBy)
                .Add(x => x.RowTemplate, rowTemplate));

            comp.FindAll("tbody tr.mud-table-row")
                .Select(row => row.TextContent.Trim())
                .Should()
                .BeEquivalentTo(["Lisbon", "Lisbon", "Oslo"]);

            await comp.SetParametersAndRenderAsync(p => p.Add(
                x => x.Items,
                new List<string> { "Lyon", "Lisbon", "Oslo", "Lisbon" }));

            comp.FindAll("tbody tr.mud-table-row")
                .Select(row => row.TextContent.Trim())
                .Should()
                .BeEquivalentTo(["Lyon", "Lisbon", "Lisbon", "Oslo"]);
        }

        /// <summary>
        /// Using a virtualized table with multiselection must preserve checked items
        /// </summary>
        [Test]
        public async Task TestVirtualizedTableWithMultiSelection()
        {
            var comp = Context.Render<TableMultiSelectionVirtualizedTest>();
            var table = comp.FindComponent<MudTable<TableMultiSelectionVirtualizedTest.TestItem>>();
            var virtualized = comp.FindComponent<Microsoft.AspNetCore.Components.Web.Virtualization.Virtualize<IndexBag<TableMultiSelectionVirtualizedTest.TestItem>>>();
            // find first checkbox item and check it
            comp.FindAll(".mud-table-body .mud-table-row .mud-table-cell .mud-checkbox-input")[0].IsChecked().Should().Be(false);
            comp.FindAll(".mud-table-body .mud-table-row .mud-table-cell")[1].TextContent.Should().Be("Value_0");
            await comp.FindAll(".mud-table-body .mud-table-row .mud-table-cell .mud-checkbox-input")[0].ChangeAsync(true);
            comp.FindAll(".mud-table-body .mud-table-row .mud-table-cell .mud-checkbox-input")[0].IsChecked().Should().Be(true);

            // scroll down
            await virtualized.SetParametersAndRenderAsync(parameters => parameters.Add(
                v => v.Items,
                table.Instance.Items.ToList().GetRange(1000, 100).Select((item, index) => new IndexBag<TableMultiSelectionVirtualizedTest.TestItem>(1000 + index, item)).ToList()));
            comp.FindAll(".mud-table-body .mud-table-row .mud-table-cell")[1].TextContent.Should().Be("Value_1000");
            comp.FindAll(".mud-table-body .mud-table-row .mud-table-cell .mud-checkbox-input")[0].IsChecked().Should().Be(false);

            // scroll up
            await virtualized.SetParametersAndRenderAsync(parameters => parameters.Add(
                v => v.Items,
                table.Instance.Items.ToList().GetRange(0, 100).Select((item, index) => new IndexBag<TableMultiSelectionVirtualizedTest.TestItem>(index, item)).ToList()));
            comp.FindAll(".mud-table-body .mud-table-row .mud-table-cell")[1].TextContent.Should().Be("Value_0");
            comp.FindAll(".mud-table-body .mud-table-row .mud-table-cell .mud-checkbox-input")[0].IsChecked().Should().Be(true);
        }

        /// <summary>
        /// Selecting the 'Select All' checkbox should trigger the 'SelectedItemsChanged' event only once
        /// </summary>
        [Test]
        public async Task TestSelectedItemsChangedWithMultiSelection()
        {
            var comp = Context.Render<TableMultiSelectionSelectedItemsChangedTest>();
            var selectAllCheckbox = comp.Find("input");
            await selectAllCheckbox.ChangeAsync(true);
            comp.Find("#counter").TextContent.Should().Be("1");
        }

        /// <summary>
        /// Issue #3563, Issue #6260
        /// Tests two-way binding on the CurrentPage parameter.
        /// The table should re-render with the newly provided value as the CurrentPage.
        /// </summary>
        [Test]
        public async Task TestCurrentPageParameterTwoWayBinding()
        {
            var comp = Context.Render<TableCurrentPageParameterTwoWayBindingTest>();
            var tableComponent = comp.FindComponent<MudTable<int>>();

            // Assert starting page index is 0 (default).
            await comp.WaitForAssertionAsync(() => tableComponent.Instance.CurrentPage.Should().Be(0));
            await comp.WaitForAssertionAsync(() => comp.Find(".mud-table-body .mud-table-row .mud-table-cell").TextContent.Should().Be("1"));

            // Assert modification via code correctly renders the corresponding page.
            await tableComponent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.CurrentPage, 1));

            await comp.WaitForAssertionAsync(() => tableComponent.Instance.CurrentPage.Should().Be(1));
            await comp.WaitForAssertionAsync(() => comp.Find(".mud-table-body .mud-table-row .mud-table-cell").TextContent.Should().Be("2"));

            // Assert user input correctly updates the CurrentPage parameter value by clicking the "Next Page" button in the pager.
            await comp.FindAll(".mud-table-pagination-actions .mud-button-root")[2].ClickAsync();
            await comp.WaitForAssertionAsync(() => tableComponent.Instance.CurrentPage.Should().Be(2));
            await comp.WaitForAssertionAsync(() => comp.Find(".mud-table-body .mud-table-row .mud-table-cell").TextContent.Should().Be("3"));
        }

        // A one-way CurrentPage parameter is re-applied on every parent re-render. Re-applying the
        // same value must not clobber a page the user navigated to via the pager (same class as #13462).
        // A genuine parameter change from code must still navigate.
        [Test]
        public async Task CurrentPageParameterReapplyDoesNotResetPager()
        {
            var testComponent = Context.Render<TableCurrentPageParameterReapplyTest>();
            var table = testComponent.FindComponent<MudTable<int>>().Instance;
            var buttons = testComponent.FindComponents<MudButton>();
            table.CurrentPage.Should().Be(0);

            // Simulate the user navigating with the pager (the one-way parameter is not written back).
            await testComponent.InvokeAsync(() => table.NavigateTo(3));
            table.CurrentPage.Should().Be(3);

            // A parent re-render re-applies the unchanged CurrentPage parameter; the pager choice must survive.
            await buttons[0].Find("button").ClickAsync();
            table.CurrentPage.Should().Be(3);

            // A genuine parameter change from code must still navigate.
            await buttons[1].Find("button").ClickAsync();
            table.CurrentPage.Should().Be(5);
        }

        // With ServerData, re-applying an unchanged one-way CurrentPage on a parent re-render must not
        // trigger a redundant server load (#13462); a genuine code-driven change still loads the new page.
        [Test]
        public async Task CurrentPageParameterReapplyDoesNotTriggerRedundantServerLoad()
        {
            var testComponent = Context.Render<TableCurrentPageServerDataReapplyTest>();
            var component = testComponent.Instance;
            var table = testComponent.FindComponent<MudTable<int>>().Instance;

            // Wait for the initial server load to render the first page.
            await testComponent.WaitForAssertionAsync(() => testComponent.FindAll("tbody tr.mud-table-row").Count.Should().BeGreaterThan(0));
            table.CurrentPage.Should().Be(0);
            var loadsAfterInit = component.LoadCount;

            // Internal navigation triggers exactly one load for the requested page.
            await testComponent.InvokeAsync(() => table.NavigateTo(3));
            await testComponent.WaitForAssertionAsync(() =>
            {
                table.CurrentPage.Should().Be(3);
                component.LastRequestedPage.Should().Be(3);
                component.LoadCount.Should().Be(loadsAfterInit + 1);
            });

            // A parent re-render re-applies the unchanged CurrentPage: the page must stay selected.
            await testComponent.Find("#rerender").ClickAsync();
            table.CurrentPage.Should().Be(3);

            // A genuine code-driven change navigates with exactly one more load; the re-render added none
            // (otherwise this total would be loadsAfterInit + 3).
            await testComponent.Find("#setcode").ClickAsync();
            await testComponent.WaitForAssertionAsync(() =>
            {
                table.CurrentPage.Should().Be(5);
                component.LastRequestedPage.Should().Be(5);
                component.LoadCount.Should().Be(loadsAfterInit + 2);
            });
        }

        // The ServerData reset path: when a load reveals the current page no longer exists, the table
        // resets to page 0 through SetCurrentPage (MudTable.InvokeServerLoadFunc).
        [Test]
        public async Task ServerDataResetsToFirstPageWhenCurrentPageOverflows()
        {
            var testComponent = Context.Render<TableCurrentPageServerDataReapplyTest>();
            var component = testComponent.Instance;
            var table = testComponent.FindComponent<MudTable<int>>().Instance;

            await testComponent.WaitForAssertionAsync(() => testComponent.FindAll("tbody tr.mud-table-row").Count.Should().BeGreaterThan(0));

            await testComponent.InvokeAsync(() => table.NavigateTo(5));
            await testComponent.WaitForAssertionAsync(() => table.CurrentPage.Should().Be(5));

            // Data shrinks so page 5 no longer exists; the next load must snap back to page 0.
            await testComponent.InvokeAsync(() =>
            {
                component.ShrinkTo(20);
                return table.ReloadServerData();
            });
            await testComponent.WaitForAssertionAsync(() =>
            {
                table.CurrentPage.Should().Be(0);
                component.LastRequestedPage.Should().Be(0);
            });
        }

        // Boundary of the reset path: TotalItems equal to the offset of the current page also means the page is empty,
        // so the table must reset to page 0 instead of showing an empty page (#13948).
        [Test]
        public async Task ServerDataResetsToFirstPageWhenTotalItemsEqualsPageOffset()
        {
            var testComponent = Context.Render<TableCurrentPageServerDataReapplyTest>();
            var component = testComponent.Instance;
            var table = testComponent.FindComponent<MudTable<int>>().Instance;

            await testComponent.WaitForAssertionAsync(() => testComponent.FindAll("tbody tr.mud-table-row").Count.Should().BeGreaterThan(0));

            await testComponent.InvokeAsync(() => table.NavigateTo(2));
            await testComponent.WaitForAssertionAsync(() => table.CurrentPage.Should().Be(2));

            // 20 items with 10 rows per page: page 2 starts exactly at the end of the data and is empty.
            await testComponent.InvokeAsync(() =>
            {
                component.ShrinkTo(20);
                return table.ReloadServerData();
            });
            await testComponent.WaitForAssertionAsync(() =>
            {
                table.CurrentPage.Should().Be(0);
                component.LastRequestedPage.Should().Be(0);
                testComponent.FindAll("tbody tr.mud-table-row").Count.Should().Be(10);
            });
        }

        /// <summary>
        /// Table initialized to display the third page
        /// </summary>
        /// <remarks>
        /// Table.CurrentPage start at 0, so 2 is the second page
        /// https://github.com/MudBlazor/MudBlazor/issues/11727
        /// </remarks>
        [Test]
        public void Table_WithCurrentPage_ShouldFirstRenderThisPage()
        {
            // Arrange

            var comp = Context.Render<TableCurrentPageParameterIntialized>();
            var table = comp.FindComponent<MudTable<int>>().Instance;

            // Assert : DataGrid is initialized with CurrentPage at 2

            table.CurrentPage.Should().Be(2);

            // Assert : The first item in the third page is 20

            comp.Find(".mud-table-body .mud-table-row .mud-table-cell").TextContent.Should().Be("20");
        }

        [Test]
        [TestCase(SortDirection.None)]
        [TestCase(SortDirection.Ascending)]
        [TestCase(SortDirection.Descending)]
        public void TableSortLabelDirectionClasses(SortDirection direction)
        {
            var comp = Context.Render<MudTableSortLabel<string>>(parameters => parameters
                .Add(p => p.SortDirection, direction)
            );

            var icon = comp.Find(".mud-table-sort-label-icon");

            icon.ClassList.Should().Contain("mud-table-sort-label-icon");
            icon.ClassList.Contains("mud-direction-asc").Should().Be(direction == SortDirection.Ascending);
            icon.ClassList.Contains("mud-direction-desc").Should().Be(direction == SortDirection.Descending);
        }

        /// <summary>
        /// Sort labels use native keyboard activation without submitting an enclosing form (#13408).
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public void TableSortLabelRendersButton(bool enabled)
        {
            var comp = Context.Render<MudTableSortLabel<string>>(parameters => parameters
                .Add(p => p.Enabled, enabled)
                .AddChildContent("Name"));

            var button = comp.Find("button.mud-table-sort-label");
            button.GetAttribute("type").Should().Be("button");
            button.HasAttribute("disabled").Should().Be(!enabled);
            button.TextContent.Trim().Should().Be("Name");
        }

        [Test]
        public void TableSortLabelFullWidthAddsFullWidthClass()
        {
            var comp = Context.Render<MudTableSortLabel<string>>(parameters => parameters
                .Add(p => p.FullWidth, true)
            );

            comp.Find(".mud-table-sort-label").ClassList.Should().Contain("mud-table-sort-label-full-width");
        }

        [Test]
        public void TableSortLabelFullWidthFalseDoesNotAddFullWidthClass()
        {
            var comp = Context.Render<MudTableSortLabel<string>>();

            comp.Find(".mud-table-sort-label").ClassList.Should().NotContain("mud-table-sort-label-full-width");
        }

        private Mock<IScrollManager> _mockScrollManager = null!;

        public class TestItem { public int Id { get; set; } public string Name { get; set; } }

        private List<TestItem> GetTestItems(int count)
        {
            var items = new List<TestItem>();
            for (int i = 1; i <= count; i++)
            {
                items.Add(new TestItem { Id = i, Name = $"Item {i}" });
            }
            return items;
        }

        [SetUp]
        public void SetupScrollManagerMock()
        {
            _mockScrollManager = new Mock<IScrollManager>();
            Context.Services.AddSingleton(_mockScrollManager.Object);
        }

        [Test]
        public async Task ScrollToItemAsync_NonVirtualized_ItemExists_CallsScrollIntoView()
        {
            // Arrange
            var items = GetTestItems(10);
            var itemToScrollTo = items[5]; // 6th item, index 5

            var comp = Context.Render<MudTable<TestItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.Virtualize, false) // Ensure non-virtualized
                .Add(p => p.RowTemplate, (context) => builder =>
                {
                    builder.OpenComponent<MudTd>(0);
                    builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, context.Name)));
                    builder.CloseComponent();
                }));

            var tableInstance = comp.Instance;

            // Act
            await comp.InvokeAsync(() => tableInstance.ScrollToItemAsync(itemToScrollTo));

            // Assert
            _mockScrollManager.Verify(sm => sm.ScrollIntoViewAsync(It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Once);
            _mockScrollManager.Verify(sm => sm.ScrollToVirtualizedItemAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<double>(), It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Never);
        }

        [Test]
        public async Task ScrollToItemAsync_Virtualized_ItemExists_CallsScrollToVirtualizedItem()
        {
            // Arrange
            var items = GetTestItems(50); // Larger list for virtualization
            var itemToScrollTo = items[25];

            var comp = Context.Render<MudTable<TestItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.Virtualize, true)
                .Add(p => p.FixedHeader, true)
                .Add(p => p.Height, "300px")
                .Add(p => p.HeaderContent, builder =>
                {
                    builder.OpenComponent<MudTh>(0); builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, "Name"))); builder.CloseComponent();
                })
                .Add(p => p.RowTemplate, (context) => builder =>
                {
                    builder.OpenComponent<MudTd>(0);
                    builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, context.Name)));
                    builder.CloseComponent();
                }));

            var tableInstance = comp.Instance;

            // Act
            await comp.InvokeAsync(() => tableInstance.ScrollToItemAsync(itemToScrollTo));

            // Assert
            _mockScrollManager.Verify(sm => sm.ScrollIntoViewAsync(It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Never);
            _mockScrollManager.Verify(sm => sm.ScrollToVirtualizedItemAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<double>(), It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Once);
        }

        [Test]
        public async Task ScrollToItemAsync_ItemNotFound_NonVirtualized_DoesNotCallScrollManager()
        {
            // Arrange
            var items = GetTestItems(5);
            var itemToScrollTo = new TestItem { Id = 99, Name = "NonExistent" };

            var comp = Context.Render<MudTable<TestItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.Virtualize, false)
                .Add(p => p.HeaderContent, builder =>
                 {
                     builder.OpenComponent<MudTh>(0); builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, "Name"))); builder.CloseComponent();
                 })
                .Add(p => p.RowTemplate, (context) => builder =>
                {
                    builder.OpenComponent<MudTd>(0); builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, context.Name))); builder.CloseComponent();
                }));
            var tableInstance = comp.Instance;

            // Act
            await comp.InvokeAsync(() => tableInstance.ScrollToItemAsync(itemToScrollTo));

            // Assert
            _mockScrollManager.Verify(sm => sm.ScrollIntoViewAsync(It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Never);
            _mockScrollManager.Verify(sm => sm.ScrollToVirtualizedItemAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<double>(), It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Never);
        }

        [Test]
        public async Task ScrollToItemAsync_ItemNotFound_Virtualized_DoesNotCallScrollManager()
        {
            // Arrange
            var items = GetTestItems(5);
            var itemToScrollTo = new TestItem { Id = 99, Name = "NonExistent" };

            var comp = Context.Render<MudTable<TestItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.Virtualize, true)
                .Add(p => p.Height, "300px")
                .Add(p => p.FixedHeader, true)
                .Add(p => p.HeaderContent, builder =>
                 {
                     builder.OpenComponent<MudTh>(0); builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, "Name"))); builder.CloseComponent();
                 })
                .Add(p => p.RowTemplate, (context) => builder =>
                {
                    builder.OpenComponent<MudTd>(0); builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, context.Name))); builder.CloseComponent();
                }));
            var tableInstance = comp.Instance;

            // Act
            await comp.InvokeAsync(() => tableInstance.ScrollToItemAsync(itemToScrollTo));

            // Assert
            _mockScrollManager.Verify(sm => sm.ScrollIntoViewAsync(It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Never);
            _mockScrollManager.Verify(sm => sm.ScrollToVirtualizedItemAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<double>(), It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Never);
        }

        [Test]
        public async Task FocusCellAsync_NonVirtualized_ItemAndCellExist_CallsScrollIntoViewAndJSRuntime()
        {
            // Arrange
            var items = GetTestItems(10);
            var itemToFocus = items[3];
            var cellIndexToFocus = 0;
            var jsRuntimeMock = new Mock<IJSRuntime>();

            jsRuntimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudTableCell.focusCell", It.IsAny<object[]>()));

            Context.Services.AddSingleton(jsRuntimeMock.Object);

            var comp = Context.Render<MudTable<TestItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.Virtualize, false)
                .Add(p => p.HeaderContent, builder =>
                {
                    builder.OpenComponent<MudTh>(0); builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, "Name"))); builder.CloseComponent();
                })
                .Add(p => p.RowTemplate, (context) => builder =>
                {
                    builder.OpenComponent<MudTd>(0);
                    builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, context.Name)));
                    builder.CloseComponent();
                }));

            var tableInstance = comp.Instance;

            // Act
            await comp.InvokeAsync(() => tableInstance.FocusCellAsync(itemToFocus, cellIndexToFocus));

            // Assert
            _mockScrollManager.Verify(sm => sm.ScrollIntoViewAsync(It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Once);
            _mockScrollManager.Verify(sm => sm.ScrollToVirtualizedItemAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<double>(), It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Never);

            jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudTableCell.focusCell", It.IsAny<object[]>()), Times.Once);
        }

        /// <summary>
        /// Focusing a cell after the circuit is gone completes without throwing.
        /// </summary>
        [Test]
        public async Task FocusCellAsync_Disconnected_Swallowed()
        {
            var items = GetTestItems(10);
            var jsRuntimeMock = new Mock<IJSRuntime>();
            jsRuntimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudTableCell.focusCell", It.IsAny<object[]>()))
                .Throws(new JSDisconnectedException("disconnected"));
            jsRuntimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudTableCell.selectCell", It.IsAny<object[]>()))
                .Throws(new JSDisconnectedException("disconnected"));
            Context.Services.AddSingleton(jsRuntimeMock.Object);

            var comp = Context.Render<MudTable<TestItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.RowTemplate, context => builder =>
                {
                    builder.OpenComponent<MudTd>(0);
                    builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, context.Name)));
                    builder.CloseComponent();
                }));

            var act = () => comp.InvokeAsync(() => comp.Instance.FocusCellAsync(items[3], 0));

            await act.Should().NotThrowAsync();
            jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudTableCell.selectCell", It.IsAny<object[]>()), Times.Once);
        }

        /// <summary>
        /// Focusing a cell still surfaces JavaScript errors to the caller.
        /// </summary>
        [Test]
        public async Task FocusCellAsync_JSException_Rethrown()
        {
            var items = GetTestItems(10);
            var jsRuntimeMock = new Mock<IJSRuntime>();
            jsRuntimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudTableCell.focusCell", It.IsAny<object[]>()))
                .Throws(new JSException("failed"));
            Context.Services.AddSingleton(jsRuntimeMock.Object);

            var comp = Context.Render<MudTable<TestItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.RowTemplate, context => builder =>
                {
                    builder.OpenComponent<MudTd>(0);
                    builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, context.Name)));
                    builder.CloseComponent();
                }));

            var act = () => comp.InvokeAsync(() => comp.Instance.FocusCellAsync(items[3], 0));

            await act.Should().ThrowAsync<JSException>();
        }

        [Test]
        public async Task FocusCellAsync_Virtualized_ItemAndCellExist_CallsScrollToVirtualizedItemAndJSRuntime()
        {
            // Arrange
            var items = GetTestItems(50);
            var itemToFocus = items[25];
            var cellIndexToFocus = 0;
            var jsRuntimeMock = new Mock<IJSRuntime>();

            jsRuntimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudTableCell.focusCell", It.IsAny<object[]>()));

            Context.Services.AddSingleton(jsRuntimeMock.Object);

            var comp = Context.Render<MudTable<TestItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.Virtualize, true)
                .Add(p => p.FixedHeader, true)
                .Add(p => p.Height, "300px")
                .Add(p => p.HeaderContent, builder =>
                {
                    builder.OpenComponent<MudTh>(0); builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, "Name"))); builder.CloseComponent();
                })
                .Add(p => p.RowTemplate, (context) => builder =>
                {
                    builder.OpenComponent<MudTd>(0);
                    builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, context.Name)));
                    builder.CloseComponent();
                }));

            var tableInstance = comp.Instance;

            // Act
            await comp.InvokeAsync(() => tableInstance.FocusCellAsync(itemToFocus, cellIndexToFocus));

            // Assert
            _mockScrollManager.Verify(sm => sm.ScrollIntoViewAsync(It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Never);
            _mockScrollManager.Verify(sm => sm.ScrollToVirtualizedItemAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<double>(), It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Once);

            jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudTableCell.focusCell", It.IsAny<object[]>()));
        }

        [Test]
        public async Task FocusCellAsync_ItemNotFound_NonVirtualized_DoesNotCallScrollManagerOrJSRuntime()
        {
            // Arrange
            var items = GetTestItems(5);
            var itemToFocus = new TestItem { Id = 99, Name = "NonExistent" };
            var cellIndexToFocus = 0;
            var jsRuntimeMock = new Mock<IJSRuntime>();

            jsRuntimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudTableCell.focusCell", It.IsAny<object[]>()));

            Context.Services.AddSingleton(jsRuntimeMock.Object);

            var comp = Context.Render<MudTable<TestItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.Virtualize, false)
                .Add(p => p.HeaderContent, builder =>
                {
                    builder.OpenComponent<MudTh>(0); builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, "Name"))); builder.CloseComponent();
                })
                .Add(p => p.RowTemplate, (context) => builder =>
                {
                    builder.OpenComponent<MudTd>(0); builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, context.Name))); builder.CloseComponent();
                }));
            var tableInstance = comp.Instance;

            // Act
            await comp.InvokeAsync(() => tableInstance.FocusCellAsync(itemToFocus, cellIndexToFocus));

            // Assert
            _mockScrollManager.Verify(sm => sm.ScrollIntoViewAsync(It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Never);
            _mockScrollManager.Verify(sm => sm.ScrollToVirtualizedItemAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<double>(), It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Never);
            jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudTableCell.focusCell", It.IsAny<object[]>()), Times.Never);
        }

        [Test]
        public async Task FocusCellAsync_ItemNotFound_Virtualized_DoesNotCallScrollManagerOrJSRuntime()
        {
            // Arrange
            var items = GetTestItems(5);
            var itemToFocus = new TestItem { Id = 99, Name = "NonExistent" };
            var cellIndexToFocus = 0;
            var jsRuntimeMock = new Mock<IJSRuntime>();

            jsRuntimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudTableCell.focusCell", It.IsAny<object[]>()));

            Context.Services.AddSingleton(jsRuntimeMock.Object);

            var comp = Context.Render<MudTable<TestItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.Virtualize, true)
                .Add(p => p.Height, "300px")
                .Add(p => p.FixedHeader, true)
                .Add(p => p.HeaderContent, builder =>
                {
                    builder.OpenComponent<MudTh>(0); builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, "Name"))); builder.CloseComponent();
                })
                .Add(p => p.RowTemplate, (context) => builder =>
                {
                    builder.OpenComponent<MudTd>(0); builder.AddAttribute(1, "ChildContent", (RenderFragment)(b => b.AddContent(2, context.Name))); builder.CloseComponent();
                }));
            var tableInstance = comp.Instance;

            // Act
            await comp.InvokeAsync(() => tableInstance.FocusCellAsync(itemToFocus, cellIndexToFocus));

            // Assert
            _mockScrollManager.Verify(sm => sm.ScrollIntoViewAsync(It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Never);
            _mockScrollManager.Verify(sm => sm.ScrollToVirtualizedItemAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<double>(), It.IsAny<string>(), It.IsAny<ScrollBehavior>()), Times.Never);
            jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudTableCell.focusCell", It.IsAny<object[]>()), Times.Never);
        }

        [Test]
        [Obsolete("Remove when MudTableBase.AriaLabel is removed")]
        public async Task TableAriaLabel_RendersOnTable()
        {
            var comp = Context.Render<TableRowClickTest>();
            var tableEl = comp.Find("table");
            tableEl.HasAttribute("aria-label").Should().BeFalse();

            var table = comp.FindComponent<MudTable<int>>();
            await table.SetParametersAndRenderAsync(p => p.Add(x => x.AriaLabel, "My Accessible Table"));

            tableEl = comp.Find("table");
            tableEl.GetAttribute("aria-label").Should().Be("My Accessible Table");
        }

        [Test]
        public async Task TableAttributes_RendersAriaLabel()
        {
            var comp = Context.Render<TableRowClickTest>();
            var tableEl = comp.Find("table");
            tableEl.HasAttribute("aria-label").Should().BeFalse();

            var table = comp.FindComponent<MudTable<int>>();
            await table.SetParametersAndRenderAsync(p => p.Add(x => x.TableAttributes, new Dictionary<string, object> { { "aria-label", "My Accessible Table" } }));

            tableEl = comp.Find("table");
            tableEl.GetAttribute("aria-label").Should().Be("My Accessible Table");
        }

        [Test]
        public void RowGetsClickableClass_WhenOnRowClickProvided()
        {
            var comp = Context.Render<MudTable<int>>(parameters => parameters
                .Add(p => p.Items, new[] { 1 })
                .Add(p => p.RowTemplate, item => builder =>
                {
                    builder.OpenComponent<MudTd>(0);
                    builder.AddAttribute(1, "ChildContent",
                        (RenderFragment)(b => b.AddContent(2, item)));
                    builder.CloseComponent();
                })
                .Add(p => p.OnRowClick, _ => { })
            );

            var row = comp.Find("tr.mud-table-row");

            row.ClassList.Should().Contain("mud-table-row-clickable");
        }
        [Test]
        public void RowDoesNotGetClickableClass_WhenOnRowClickNotProvided()
        {
            var comp = Context.Render<MudTable<int>>(parameters => parameters
                .Add(p => p.Items, new[] { 1 })
                .Add(p => p.RowTemplate, item => builder =>
                {
                    builder.OpenComponent<MudTd>(0);
                    builder.AddAttribute(1, "ChildContent",
                        (RenderFragment)(b => b.AddContent(2, item)));
                    builder.CloseComponent();
                })
            );

            var row = comp.Find("tr.mud-table-row");

            row.ClassList.Should().NotContain("mud-table-row-clickable");
        }

        [Test]
        public void RowDoesNotGetClickableClass_WhenDisabled()
        {
            var comp = Context.Render<MudTable<int>>(parameters => parameters
                .Add(p => p.Items, new[] { 1 })
                .Add(p => p.RowTemplate, item => builder =>
                {
                    builder.OpenComponent<MudTd>(0);
                    builder.AddAttribute(1, "ChildContent",
                        (RenderFragment)(b => b.AddContent(2, item)));
                    builder.CloseComponent();
                })
                .Add(p => p.OnRowClick, _ => { })
                .Add(p => p.RowDisabledFunc, _ => true)
            );

            var row = comp.Find("tr.mud-table-row");

            row.ClassList.Should().NotContain("mud-table-row-clickable");
            row.ClassList.Should().Contain("mud-table-row-disabled");
        }

        [Test]
        public void Pager_RendersAboveTable_WhenPagerPositionIsTop()
        {
            var comp = Context.Render<TablePagerPositionTest>(parameters =>
                parameters.Add(p => p.Position, PagerPosition.Top)
            );

            var html = comp.Markup;
            var toolbarIndex = html.IndexOf("test-toolbar");
            var pagerIndex = html.IndexOf("mud-table-pagination");
            var tableIndex = html.IndexOf("mud-table-container");

            toolbarIndex.Should().NotBe(-1);
            pagerIndex.Should().NotBe(-1);
            tableIndex.Should().NotBe(-1);
            toolbarIndex.Should().BeLessThan(pagerIndex);
            pagerIndex.Should().BeLessThan(tableIndex);

            comp.Find(".mud-table-pagination").ClassList.Should().Contain("mud-table-pagination-top");
        }

        [Test]
        public void Pager_RendersBelowTable_WhenPagerPositionIsBottom()
        {
            var comp = Context.Render<TablePagerPositionTest>(parameters =>
                parameters.Add(p => p.Position, PagerPosition.Bottom)
            );

            var html = comp.Markup;
            var pagerIndex = html.IndexOf("mud-table-pagination");
            var tableIndex = html.IndexOf("mud-table-container");

            pagerIndex.Should().NotBe(-1);
            tableIndex.Should().NotBe(-1);
            pagerIndex.Should().BeGreaterThan(tableIndex);

            comp.Find(".mud-table-pagination").ClassList.Should().NotContain("mud-table-pagination-top");
        }

        [Test]
        public void TablePagerPosition_TopAndBottom_RendersTwoPagers()
        {
            var comp = Context.Render<TablePagerPositionTest>(parameters =>
                parameters.Add(p => p.Position, PagerPosition.TopAndBottom)
            );

            var pagers = comp.FindAll(".mud-table-pagination");

            pagers.Count.Should().Be(2);

            pagers[0].ClassList.Should().Contain("mud-table-pagination-top");
            pagers[1].ClassList.Should().NotContain("mud-table-pagination-top");
        }

        /// <summary>
        /// Rows spell out aria-disabled as an explicit true or false token.
        /// </summary>
        [Test]
        public void RowAriaDisabled_ReflectsDisabledState()
        {
            var comp = Context.Render<MudTable<int>>(parameters => parameters
                .Add(p => p.Items, new[] { 1, 2 })
                .Add(p => p.RowTemplate, item => builder =>
                {
                    builder.OpenComponent<MudTd>(0);
                    builder.AddAttribute(1, "ChildContent",
                        (RenderFragment)(b => b.AddContent(2, item)));
                    builder.CloseComponent();
                })
                .Add(p => p.RowDisabledFunc, item => item == 2)
            );

            var rows = comp.FindAll("tbody tr.mud-table-row");

            rows.Count.Should().Be(2);

            // A bare attribute renders with an empty value, which assistive technology resolves to the
            // aria-disabled default of false, so the token has to be spelled out.
            rows[1].ClassList.Should().Contain("mud-table-row-disabled");
            rows[1].GetAttribute("aria-disabled").Should().Be("true");

            rows[0].ClassList.Should().NotContain("mud-table-row-disabled");
            rows[0].GetAttribute("aria-disabled").Should().Be("false");
        }

        private sealed class TestableMudTable<T> : MudTable<T>
        {
            public bool IsRowChecked(T item) => IsCheckedRow(item);
        }

        private sealed class CountingIntComparer : IEqualityComparer<int>
        {
            public int EqualsCalls { get; private set; }
            public int GetHashCodeCalls { get; private set; }

            public bool Equals(int x, int y)
            {
                EqualsCalls++;
                return x == y;
            }

            public int GetHashCode(int obj)
            {
                GetHashCodeCalls++;
                return obj;
            }

            public void Reset()
            {
                EqualsCalls = 0;
                GetHashCodeCalls = 0;
            }
        }
        /// <summary>
        /// The select-all checkbox must follow the rows as they are checked one at a time.
        /// </summary>
        /// <remarks>
        /// The header used to pick this up only because changing one row re-rendered the whole table.
        /// This case binds nothing, because a bound <c>SelectedItems</c> re-renders the table anyway and hides the problem.
        /// </remarks>
        [Test]
        public void TableMultiSelection_CheckingRowsIndividually_UpdatesSelectAllCheckbox()
        {
            var comp = Context.Render<TableMultiSelectionHeaderStateTest>();
            var header = () => comp.Find("thead .mud-checkbox span").ClassList;
            var rowBoxes = () => comp.FindAll("tbody .mud-checkbox input");
            var rowCount = rowBoxes().Count;

            header().Should().Contain("mud-checkbox-false");

            rowBoxes()[0].Change(true);
            header().Should().Contain("mud-checkbox-null", "some but not all rows are selected");

            for (var i = 1; i < rowCount; i++)
            {
                rowBoxes()[i].Change(true);
            }

            header().Should().Contain("mud-checkbox-true", "every row is selected");

            rowBoxes()[0].Change(false);
            header().Should().Contain("mud-checkbox-null", "a row was deselected again");
        }

        /// <summary>
        /// Content derived from the selection, such as the toolbar and row classes, must follow the row checkboxes.
        /// </summary>
        /// <remarks>
        /// <c>ToolBarContent</c> and <c>RowClassFunc</c> are evaluated while the table renders, so skipping that
        /// render leaves them showing the previous selection. A bound <c>SelectedItems</c> hides the problem.
        /// </remarks>
        [Test]
        public void TableMultiSelection_SelectionDerivedContent_FollowsRowCheckbox()
        {
            var comp = Context.Render<TableSelectionDerivedContentTest>();

            comp.Find("#selected-count").TextContent.Trim().Should().Be("0");
            comp.FindAll("tbody tr")[0].ClassList.Should().NotContain("row-selected");

            comp.FindAll("tbody .mud-checkbox input")[0].Change(true);

            comp.Find("#selected-count").TextContent.Trim().Should().Be("1");
            comp.FindAll("tbody tr")[0].ClassList.Should().Contain("row-selected");
        }

        /// <summary>
        /// Content derived from the selection must follow the select-all checkbox, like it follows the row checkboxes.
        /// </summary>
        [Test]
        public async Task TableMultiSelection_SelectionDerivedContent_FollowsSelectAllCheckbox()
        {
            var comp = Context.Render<TableSelectionDerivedContentTest>();

            await comp.Find("thead .mud-checkbox input").ChangeAsync(true);

            comp.Find("#selected-count").TextContent.Trim().Should().Be("4");
            comp.FindAll("tbody tr.row-selected").Should().HaveCount(4);

            await comp.Find("thead .mud-checkbox input").ChangeAsync(false);

            comp.Find("#selected-count").TextContent.Trim().Should().Be("0");
            comp.FindAll("tbody tr.row-selected").Should().BeEmpty();
        }

        /// <summary>
        /// Content derived from the selection must follow a group checkbox.
        /// </summary>
        [Test]
        public async Task TableGrouping_SelectionDerivedContent_FollowsGroupCheckbox()
        {
            var comp = Context.Render<TableSelectionDerivedContentTest>();
            var table = comp.FindComponent<MudTable<int>>();
            await table.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.GroupBy, new TableGroupDefinition<int>(item => item % 2))
                .Add(x => x.GroupHeaderTemplate, group => $"<th>{group.Key}</th>"));
            var firstGroup = () => comp.FindComponents<MudTableGroupRow<int>>()[0].FindComponent<MudCheckBox<bool?>>().Find("input");

            await firstGroup().ChangeAsync(true);

            comp.Find("#selected-count").TextContent.Trim().Should().Be("2");
            comp.FindAll("tbody tr.row-selected").Should().HaveCount(2);

            await firstGroup().ChangeAsync(false);

            comp.Find("#selected-count").TextContent.Trim().Should().Be("0");
            comp.FindAll("tbody tr.row-selected").Should().BeEmpty();
        }

        /// <summary>
        /// The checkbox of a collapsed group must follow a selection that the page changes (#7187).
        /// </summary>
        [Test]
        public async Task TableGrouping_CollapsedGroupCheckbox_FollowsSelectedItems()
        {
            var comp = Context.Render<MudTable<int>>(parameters => parameters
                .Add(x => x.Items, [0, 1, 2, 3])
                .Add(x => x.MultiSelection, true)
                .Add(x => x.GroupBy, new TableGroupDefinition<int>(item => item % 2) { Expandable = true, IsInitiallyExpanded = false })
                .Add(x => x.GroupHeaderTemplate, group => $"<th>{group.Key}</th>"));
            var evenGroup = () => comp.FindComponents<MudCheckBox<bool?>>()[0];
            Task SelectAsync(params int[] items) => comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SelectedItems, [.. items]));

            await evenGroup().Find("input").ChangeAsync(true);
            comp.Instance.SelectedItems.Should().BeEquivalentTo([0, 2]);

            await SelectAsync();
            evenGroup().Instance.ReadValue.Should().BeFalse("nothing is selected");

            await SelectAsync(0, 1);
            evenGroup().Instance.ReadValue.Should().BeNull("one of its two items is selected");

            await SelectAsync(0, 2);
            evenGroup().Instance.ReadValue.Should().BeTrue("both of its items are selected");

            await SelectAsync();
            await evenGroup().Find("input").ChangeAsync(true);
            comp.Instance.SelectedItems.Should().BeEquivalentTo([0, 2], "one click selects the group again");
        }

        /// <summary>
        /// A collapsed group stays checked when its items are loaded again and the comparer finds them in the selection.
        /// </summary>
        [Test]
        public async Task TableGrouping_CollapsedGroupCheckbox_UsesComparer()
        {
            var comp = Context.Render<MudTable<string>>(parameters => parameters
                .Add(x => x.Items, ["a", "b"])
                .Add(x => x.Comparer, StringComparer.OrdinalIgnoreCase)
                .Add(x => x.MultiSelection, true)
                .Add(x => x.GroupBy, new TableGroupDefinition<string>(_ => "Letters") { Expandable = true, IsInitiallyExpanded = false })
                .Add(x => x.GroupHeaderTemplate, group => $"<th>{group.Key}</th>"));
            await comp.Find(".mud-checkbox input").ChangeAsync(true);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Items, ["A", "B"]));

            comp.FindComponent<MudCheckBox<bool?>>().Instance.ReadValue.Should().BeTrue();
        }

        /// <summary>
        /// A clicked group checkbox shows what is selected when the page removes items in <c>SelectedItemsChanged</c>.
        /// </summary>
        [Test]
        public async Task TableGrouping_GroupCheckbox_FollowsSelectionTrimmedByCallback([Values] bool expanded)
        {
            var comp = Context.Render<MudTable<int>>(parameters => parameters
                .Add(x => x.Items, [0, 1])
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectedItemsChanged, items => items.Remove(1))
                .Add(x => x.GroupBy, new TableGroupDefinition<int>(_ => "Numbers") { Expandable = true, IsInitiallyExpanded = expanded })
                .Add(x => x.GroupHeaderTemplate, group => $"<th>{group.Key}</th>"));
            var group = () => comp.FindComponent<MudCheckBox<bool?>>();

            await group().Find("input").ChangeAsync(true);

            comp.Instance.SelectedItems.Should().BeEquivalentTo([0]);
            group().Instance.ReadValue.Should().BeNull("one of its two items is selected");
        }

        /// <summary>
        /// A collapsed, checkable group row rendered without a table shows its header and leaves its checkbox unticked.
        /// </summary>
        [Test]
        public void TableGrouping_CollapsedGroupRowWithoutTable_RendersHeader()
        {
            var comp = Context.Render<MudTableGroupRow<int>>(parameters => parameters
                .Add(x => x.GroupDefinition, new TableGroupDefinition<int>(_ => "Numbers") { Expandable = true, IsInitiallyExpanded = false })
                .Add(x => x.Items, new[] { 0, 1 }.GroupBy(_ => (object)"Numbers").Single())
                .Add(x => x.Checkable, true)
                .Add(x => x.HeaderTemplate, group => $"<th>{group.Key}</th>"));

            comp.Find("th").TextContent.Should().Be("Numbers");
            comp.FindComponent<MudCheckBox<bool?>>().Instance.ReadValue.Should().BeFalse();
        }

        /// <summary>
        /// Row selection checkboxes have a localized accessible name.
        /// </summary>
        [Test]
        public void TableMultiSelection_CheckboxesShouldHaveAccessibleNames()
        {
            var comp = Context.Render<TableMultiSelectionTest1>();

            string LabelOf(AngleSharp.Dom.IElement input) =>
                comp.Find($"#{input.GetAttribute("aria-labelledby")}").TextContent.Trim();

            comp.FindAll("tbody input[type=\"checkbox\"]").Count.Should().Be(3);
            foreach (var input in comp.FindAll("tbody input[type=\"checkbox\"]"))
            {
                LabelOf(input).Should().Be("Select row");
            }
        }

        /// <summary>
        /// Select-all, group, and row checkboxes each have a distinct accessible name.
        /// </summary>
        [Test]
        public async Task TableGrouping_GroupCheckboxShouldHaveAccessibleName()
        {
            var comp = Context.Render<TableGroupingTest>();
            var table = comp.FindComponent<MudTable<TableGroupingTest.RacingCar>>();
            await table.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.MultiSelection, true)
                .Add(p => p.GroupBy, new TableGroupDefinition<TableGroupingTest.RacingCar>(rc => rc.Category) { GroupName = "Category" }));

            string LabelOf(AngleSharp.Dom.IElement input) =>
                comp.Find($"#{input.GetAttribute("aria-labelledby")}").TextContent.Trim();

            var inputs = comp.FindAll("input[type=\"checkbox\"]");
            LabelOf(inputs[0]).Should().Be("Select all rows");
            LabelOf(inputs[1]).Should().Be("Select group");
            LabelOf(inputs[2]).Should().Be("Select row");
        }

        /// <summary>
        /// The placeholder row shown while a table has no records is a data cell, so the column headers refer to data cells (#13762).
        /// </summary>
        [Test]
        public void NoRecordsContent_RendersAsDataCell()
        {
            var comp = Context.Render<MudTable<string>>(parameters => parameters
                .Add(p => p.Items, Array.Empty<string>())
                .Add(p => p.HeaderContent, "<th>Name</th>")
                .Add(p => p.NoRecordsContent, "No records"));

            comp.Find("tbody td.mud-table-empty-row").TextContent.Trim().Should().Be("No records");
            comp.FindAll("tbody th").Should().BeEmpty();
        }

        /// <summary>
        /// The loading indicator row is made of data cells for the same reason as the empty row (#13762).
        /// </summary>
        [Test]
        public void LoadingRow_RendersAsDataCell()
        {
            var comp = Context.Render<MudTable<string>>(parameters => parameters
                .Add(p => p.Items, Array.Empty<string>())
                .Add(p => p.Loading, true)
                .Add(p => p.HeaderContent, "<th>Name</th>"));

            comp.Find("tr.mud-table-loading-row > td").Should().NotBeNull();
            comp.FindAll("tr.mud-table-loading-row > th").Should().BeEmpty();
        }


        /// <summary>
        /// The checkbox of a selectable row renders inside a table cell.
        /// </summary>
        [Test]
        public void MultiSelection_RendersCheckboxInsideTableCell()
        {
            var comp = Context.Render<TableMultiSelectionTest1>();

            comp.FindAll("tbody tr td.mud-table-cell .mud-table-cell-checkbox").Count.Should().Be(3);
        }

        private sealed class EditableRowItem
        {
            public string Name { get; set; } = string.Empty;
        }

        /// <summary>
        /// #3279: adding a new item to the bound collection and immediately calling SetEditingItem renders the new row in edit mode.
        /// </summary>
        [Test]
        public async Task TableInlineEdit_AddItemAndSetEditingItem_RendersNewRowInEditMode()
        {
            var items = new List<EditableRowItem>
            {
                new() { Name = "Alpha" },
                new() { Name = "Beta" }
            };

            RenderFragment<EditableRowItem> rowTemplate = item => builder =>
            {
                builder.OpenComponent<MudTd>(0);
                builder.AddComponentParameter(1, nameof(MudTd.ChildContent), (RenderFragment)(cell => cell.AddContent(0, item.Name)));
                builder.CloseComponent();
            };

            RenderFragment<EditableRowItem> rowEditingTemplate = item => builder =>
            {
                builder.OpenComponent<MudTd>(0);
                builder.AddComponentParameter(1, nameof(MudTd.ChildContent), (RenderFragment)(cell =>
                {
                    cell.OpenElement(0, "input");
                    cell.AddAttribute(1, "class", "editing-row-input");
                    cell.AddAttribute(2, "value", item.Name);
                    cell.CloseElement();
                }));
                builder.CloseComponent();
            };

            var comp = Context.Render<MudTable<EditableRowItem>>(p => p
                .Add(x => x.Items, items)
                .Add(x => x.RowTemplate, rowTemplate)
                .Add(x => x.RowEditingTemplate, rowEditingTemplate));

            comp.FindAll("tbody tr.mud-table-row").Count.Should().Be(2);

            var added = new EditableRowItem { Name = "Gamma" };
            items.Add(added);
            await comp.InvokeAsync(() => comp.Instance.SetEditingItem(added));

            // Code that reads the table before it renders again, such as ScrollToItemAsync, already sees the new row.
            var filteredNames = await comp.InvokeAsync(() => comp.Instance.FilteredItems.Select(x => x.Name).ToList());
            filteredNames.Should().Equal("Alpha", "Beta", "Gamma");

            comp.Render();

            comp.FindAll("tbody tr.mud-table-row").Count.Should().Be(3);
            comp.Find("input.editing-row-input").GetAttribute("value").Should().Be("Gamma");
        }

        /// <summary>
        /// #3279 guard: editing an existing row via EditButton (no intermediate MudTable render) still freezes its sort position until editing finishes.
        /// </summary>
        [Test]
        public async Task TableInlineEdit_EditingExistingRow_KeepsPreEditSortOrderUntilExit()
        {
            var alpha = new EditableRowItem { Name = "Alpha" };
            var beta = new EditableRowItem { Name = "Beta" };
            var items = new List<EditableRowItem> { beta, alpha };

            RenderFragment headerContent = builder =>
            {
                builder.OpenComponent<MudTh>(0);
                builder.AddComponentParameter(1, nameof(MudTh.ChildContent), (RenderFragment)(th =>
                {
                    th.OpenComponent<MudTableSortLabel<EditableRowItem>>(0);
                    th.AddComponentParameter(1, nameof(MudTableSortLabel<EditableRowItem>.InitialDirection), SortDirection.Ascending);
                    th.AddComponentParameter(2, nameof(MudTableSortLabel<EditableRowItem>.SortBy), (Func<EditableRowItem, object>)(x => x.Name));
                    th.AddComponentParameter(3, nameof(MudTableSortLabel<EditableRowItem>.ChildContent), (RenderFragment)(c => c.AddContent(0, "Name")));
                    th.CloseComponent();
                }));
                builder.CloseComponent();
            };

            RenderFragment<EditableRowItem> rowTemplate = item => builder =>
            {
                builder.OpenComponent<MudTd>(0);
                builder.AddComponentParameter(1, nameof(MudTd.ChildContent), (RenderFragment)(cell => cell.AddContent(0, item.Name)));
                builder.CloseComponent();
            };

            RenderFragment<EditableRowItem> rowEditingTemplate = item => builder =>
            {
                builder.OpenComponent<MudTd>(0);
                builder.AddComponentParameter(1, nameof(MudTd.ChildContent), (RenderFragment)(cell => cell.AddContent(0, $"Edit:{item.Name}")));
                builder.CloseComponent();
            };

            var comp = Context.Render<MudTable<EditableRowItem>>(p => p
                .Add(x => x.Items, items)
                .Add(x => x.EditTrigger, TableEditTrigger.EditButton)
                .Add(x => x.HeaderContent, headerContent)
                .Add(x => x.RowTemplate, rowTemplate)
                .Add(x => x.RowEditingTemplate, rowEditingTemplate));

            (await FilteredNames()).Should().Equal("Alpha", "Beta");
            var runCountBeforeEdit = comp.Instance.FilteringRunCount;

            // Enter edit mode via the row's EditButton (MudTable itself does not re-render before the first field mutation).
            await comp.FindAll("tbody tr button.mud-icon-button")[0].ClickAsync();

            // Mutate sort key immediately without an intermediate MudTable render: row order must remain frozen.
            alpha.Name = "Zulu";
            comp.Render();
            (await FilteredNames()).Should().Equal("Zulu", "Beta");
            comp.Instance.FilteringRunCount.Should().Be(runCountBeforeEdit);

            // Exiting edit mode re-sorts the table immediately.
            await comp.InvokeAsync(() => comp.Instance.SetEditingItem(null));
            (await FilteredNames()).Should().Equal("Beta", "Zulu");

            Task<List<string>> FilteredNames() => comp.InvokeAsync(() => comp.Instance.FilteredItems.Select(x => x.Name).ToList());
        }

        /// <summary>
        /// #3279 guard: leaving edit mode refreshes FilteredItems before the table renders again.
        /// </summary>
        [Test]
        public async Task TableInlineEdit_ExitEditMode_RefreshesFilteredItemsBeforeRender()
        {
            var alpha = new EditableRowItem { Name = "Alpha" };
            var items = new List<EditableRowItem> { new() { Name = "Beta" }, alpha };
            var comp = Context.Render<MudTable<EditableRowItem>>(p => p
                .Add(x => x.Items, items)
                .Add(x => x.EditTrigger, TableEditTrigger.EditButton)
                .Add(x => x.HeaderContent, AscendingSortHeader<EditableRowItem>(x => x.Name))
                .Add(x => x.RowTemplate, item => $"<td>{item.Name}</td>")
                .Add(x => x.RowEditingTemplate, item => $"<td><input value=\"{item.Name}\" /></td>"));

            // The edit button re-renders only its row, so the table still holds the list it cached when it last rendered.
            await comp.FindAll("tbody tr button.mud-icon-button")[0].ClickAsync();
            alpha.Name = "Zulu";
            await comp.InvokeAsync(() => comp.Instance.SetEditingItem(null));

            var filteredNames = await comp.InvokeAsync(() => comp.Instance.FilteredItems.Select(x => x.Name).ToList());
            filteredNames.Should().Equal("Beta", "Zulu");
        }

        /// <summary>
        /// #3279 guard: a table of value-type rows keeps its order while an existing row is edited.
        /// </summary>
        [Test]
        public async Task TableInlineEdit_ValueTypeRows_KeepPreEditSortOrder()
        {
            var items = new List<int> { 2, 1 };
            var comp = Context.Render<MudTable<int>>(p => p
                .Add(x => x.Items, items)
                .Add(x => x.HeaderContent, AscendingSortHeader<int>(x => x))
                .Add(x => x.RowTemplate, item => $"<td>{item}</td>")
                .Add(x => x.RowEditingTemplate, item => $"<td><input value=\"{item}\" /></td>"));

            await comp.FindAll("tbody tr.mud-table-row")[0].ClickAsync();

            // Value-type rows are edited by replacing them in Items, which must not re-sort the rows until editing ends.
            items[0] = 0;
            comp.Render();

            comp.FindAll("tbody tr.mud-table-row")
                .Select(row => row.QuerySelector("input")?.GetAttribute("value") ?? row.TextContent.Trim())
                .Should().Equal("1", "2");
        }

        private readonly record struct KeyedRow(int Id, string Name);

        private sealed class KeyedRowComparer : IEqualityComparer<KeyedRow>
        {
            public bool Equals(KeyedRow x, KeyedRow y) => x.Id == y.Id;

            public int GetHashCode(KeyedRow obj) => obj.Id;
        }

        /// <summary>
        /// #3279: a replaced value-type row opens in edit mode even when the table's Comparer matches it to the row it replaced.
        /// </summary>
        [Test]
        public async Task TableInlineEdit_ValueTypeRowReplacedWithKeyComparer_RendersReplacementInEditMode()
        {
            var items = new List<KeyedRow> { new(1, "Alpha"), new(2, "Beta") };
            var comp = Context.Render<MudTable<KeyedRow>>(p => p
                .Add(x => x.Items, items)
                .Add(x => x.Comparer, new KeyedRowComparer())
                .Add(x => x.RowTemplate, item => $"<td>{item.Name}</td>")
                .Add(x => x.RowEditingTemplate, item => $"<td><input value=\"{item.Name}\" /></td>"));

            var replacement = new KeyedRow(1, "Alpha edited");
            items[0] = replacement;
            await comp.InvokeAsync(() => comp.Instance.SetEditingItem(replacement));
            comp.Render();

            comp.FindAll("tbody tr.mud-table-row input")
                .Select(input => input.GetAttribute("value"))
                .Should().Equal("Alpha edited");
        }

        /// <summary>
        /// A header cell that sorts rows by <paramref name="sortBy"/>, ascending from the first render.
        /// </summary>
        private static RenderFragment AscendingSortHeader<TItem>(Func<TItem, object> sortBy) => builder =>
        {
            builder.OpenComponent<MudTh>(0);
            builder.AddComponentParameter(1, nameof(MudTh.ChildContent), (RenderFragment)(th =>
            {
                th.OpenComponent<MudTableSortLabel<TItem>>(0);
                th.AddComponentParameter(1, nameof(MudTableSortLabel<TItem>.InitialDirection), SortDirection.Ascending);
                th.AddComponentParameter(2, nameof(MudTableSortLabel<TItem>.SortBy), sortBy);
                th.CloseComponent();
            }));
            builder.CloseComponent();
        };

        /// <summary>
        /// #3279 guard: editing a filtered property in EditButton mode must not hide the editing row mid-edit.
        /// </summary>
        [Test]
        public async Task TableInlineEdit_ActiveFilterWithEditButton_DoesNotHideRowMidEdit()
        {
            var alpha = new EditableRowItem { Name = "Alpha" };
            var items = new List<EditableRowItem> { alpha };

            RenderFragment<EditableRowItem> rowTemplate = item => builder =>
            {
                builder.OpenComponent<MudTd>(0);
                builder.AddComponentParameter(1, nameof(MudTd.ChildContent), (RenderFragment)(cell => cell.AddContent(0, item.Name)));
                builder.CloseComponent();
            };

            RenderFragment<EditableRowItem> rowEditingTemplate = item => builder =>
            {
                builder.OpenComponent<MudTd>(0);
                builder.AddComponentParameter(1, nameof(MudTd.ChildContent), (RenderFragment)(cell =>
                {
                    cell.OpenElement(0, "input");
                    cell.AddAttribute(1, "class", "editing-row-input");
                    cell.AddAttribute(2, "value", item.Name);
                    cell.CloseElement();
                }));
                builder.CloseComponent();
            };

            var comp = Context.Render<MudTable<EditableRowItem>>(p => p
                .Add(x => x.Items, items)
                .Add(x => x.EditTrigger, TableEditTrigger.EditButton)
                .Add(x => x.Filter, x => x.Name.StartsWith('A'))
                .Add(x => x.RowTemplate, rowTemplate)
                .Add(x => x.RowEditingTemplate, rowEditingTemplate));

            await comp.Find("tbody tr button.mud-icon-button").ClickAsync();

            // Mutate the filtered column so it no longer matches Filter, then re-render mid-edit.
            alpha.Name = "Zulu";
            comp.Render();

            comp.FindAll("tbody tr.mud-table-row").Count.Should().Be(1);
            comp.Find("input.editing-row-input").GetAttribute("value").Should().Be("Zulu");

            // After exiting edit mode, the filter applies again.
            await comp.InvokeAsync(() => comp.Instance.SetEditingItem(null));
            comp.Render();
            comp.FindAll("tbody tr.mud-table-row").Count.Should().Be(0);
        }

        private sealed class KeyedEditableRowItem
        {
            public int Id { get; set; }

            public string Name { get; set; } = string.Empty;

            public override bool Equals(object obj) => obj is KeyedEditableRowItem other && Id == other.Id;

            public override int GetHashCode() => Id.GetHashCode();
        }

        /// <summary>
        /// #3279 guard: adding to an empty table or adding a second unsaved item with equal key (Id == 0) still refreshes FilteredItems and enters edit mode.
        /// </summary>
        [Test]
        public async Task TableInlineEdit_EmptyTableAddAndEqualUnsavedItems_RendersEachNewRowInEditMode()
        {
            var items = new List<KeyedEditableRowItem>();

            RenderFragment<KeyedEditableRowItem> rowTemplate = item => builder =>
            {
                builder.OpenComponent<MudTd>(0);
                builder.AddComponentParameter(1, nameof(MudTd.ChildContent), (RenderFragment)(cell => cell.AddContent(0, item.Name)));
                builder.CloseComponent();
            };

            RenderFragment<KeyedEditableRowItem> rowEditingTemplate = item => builder =>
            {
                builder.OpenComponent<MudTd>(0);
                builder.AddComponentParameter(1, nameof(MudTd.ChildContent), (RenderFragment)(cell =>
                {
                    cell.OpenElement(0, "input");
                    cell.AddAttribute(1, "class", "editing-row-input");
                    cell.AddAttribute(2, "value", item.Name);
                    cell.CloseElement();
                }));
                builder.CloseComponent();
            };

            var comp = Context.Render<MudTable<KeyedEditableRowItem>>(p => p
                .Add(x => x.Items, items)
                .Add(x => x.RowTemplate, rowTemplate)
                .Add(x => x.RowEditingTemplate, rowEditingTemplate));

            comp.FindAll("tbody tr.mud-table-row").Count.Should().Be(0);

            var first = new KeyedEditableRowItem { Id = 0, Name = "First" };
            items.Add(first);
            await comp.InvokeAsync(() => comp.Instance.SetEditingItem(first));
            comp.Render();

            comp.FindAll("tbody tr.mud-table-row").Count.Should().Be(1);
            comp.Find("input.editing-row-input").GetAttribute("value").Should().Be("First");

            await comp.InvokeAsync(() => comp.Instance.SetEditingItem(null));
            comp.Render();

            // Second unsaved item has the same default key (Id == 0) so Equals(first, second) is true, but it is a new instance.
            var second = new KeyedEditableRowItem { Id = 0, Name = "Second" };
            items.Add(second);
            await comp.InvokeAsync(() => comp.Instance.SetEditingItem(second));
            comp.Render();

            comp.FindAll("tbody tr.mud-table-row").Count.Should().Be(2);
            comp.FindAll("input.editing-row-input").Select(i => i.GetAttribute("value")).Should().Contain("Second");
        }
    }
}
