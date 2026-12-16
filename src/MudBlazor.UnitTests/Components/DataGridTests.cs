﻿﻿// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq.Expressions;
using System.Numerics;
using System.Reflection;
using System.Text.Json.Serialization;
using AngleSharp.Css.Dom;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Bunit;
using Bunit.Rendering;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Extensions;
using MudBlazor.Interfaces;
using MudBlazor.UnitTests.TestComponents.DataGrid;
using MudBlazor.Utilities;
using MudBlazor.Utilities.Clone;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    public record TestModel1(string Name, int? Age);
    public record TestModel2(string Name, int? Age, DateTime? Date);
    public record TestModel3(string Name, int? Age, Severity? Status);
    public record TestModel4(string Name, int? Age, bool? Hired);

    [TestFixture]
    public class DataGridTests : BunitTest
    {
        [Test]
        [SetCulture("")]
        [SetUICulture("")]
        public void DataGridPropertyNullCheck()
        {
            var comp = Context.Render<DataGridPropertyColumnNullCheckTest>();
            var cells = comp.FindAll("td").ToArray();

            // First Row
            cells[0].TextContent.Should().Be("01/01/0001 00:00:00");
            cells[1].TextContent.Should().BeEmpty();
            cells[2].TextContent.Should().Be("01/01/0001 00:00:00");
            cells[3].TextContent.Should().BeEmpty();
            cells[4].TextContent.Should().BeEmpty();
            cells[5].TextContent.Should().BeEmpty();

            // Second Row
            cells[6].TextContent.Should().Be("01/01/0001 00:00:00");
            cells[7].TextContent.Should().Be("01/01/0001 00:00:00 +00:00");
            cells[8].TextContent.Should().Be("01/01/0001 00:00:00");
            cells[9].TextContent.Should().Be("01/01/0001 00:00:00");
            cells[10].TextContent.Should().Be("some text");
            cells[11].TextContent.Should().BeEmpty();
        }

        [Test]
        public async Task DataGridSortable()
        {
            var comp = Context.Render<DataGridSortableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSortableTest.Item>>();

            // Count the number of rows including header.
            var rows = dataGrid.FindAll("tr");
            rows.Count.Should().Be(9, because: "1 header row + 7 data rows + 1 footer row");

            var cells = dataGrid.FindAll("td");
            cells.Count.Should().Be(21, because: "We have 7 data rows with three columns");

            // Check the values of rows without sorting
            cells[0].TextContent.Should().Be("B"); cells[1].TextContent.Should().Be("42"); cells[2].TextContent.Should().Be("555");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("73"); cells[5].TextContent.Should().Be("7");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("11"); cells[8].TextContent.Should().Be("4444");
            cells[9].TextContent.Should().Be("C"); cells[10].TextContent.Should().Be("33"); cells[11].TextContent.Should().Be("33333");
            cells[12].TextContent.Should().Be("A"); cells[13].TextContent.Should().Be("99"); cells[14].TextContent.Should().Be("66");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Ascending, x => { return x.Name; }));
            cells = dataGrid.FindAll("td");

            // Check the values of rows - should be sorted ascending by Name.
            cells[0].TextContent.Should().Be("A"); cells[1].TextContent.Should().Be("73"); cells[2].TextContent.Should().Be("7");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("11"); cells[5].TextContent.Should().Be("4444");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("99"); cells[8].TextContent.Should().Be("66");
            cells[9].TextContent.Should().Be("B"); cells[10].TextContent.Should().Be("42"); cells[11].TextContent.Should().Be("555");
            cells[12].TextContent.Should().Be("C"); cells[13].TextContent.Should().Be("33"); cells[14].TextContent.Should().Be("33333");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Descending, x => { return x.Name; }));
            cells = dataGrid.FindAll("td");

            // Check the values of rows - should be sorted descending by Name.
            cells[0].TextContent.Should().Be("C"); cells[1].TextContent.Should().Be("33"); cells[2].TextContent.Should().Be("33333");
            cells[3].TextContent.Should().Be("C"); cells[4].TextContent.Should().Be("44"); cells[5].TextContent.Should().Be("1111111");
            cells[6].TextContent.Should().Be("C"); cells[7].TextContent.Should().Be("55"); cells[8].TextContent.Should().Be("222222");
            cells[9].TextContent.Should().Be("B"); cells[10].TextContent.Should().Be("42"); cells[11].TextContent.Should().Be("555");
            cells[12].TextContent.Should().Be("A"); cells[13].TextContent.Should().Be("73"); cells[14].TextContent.Should().Be("7");
            cells[15].TextContent.Should().Be("A"); cells[16].TextContent.Should().Be("11"); cells[17].TextContent.Should().Be("4444");
            cells[18].TextContent.Should().Be("A"); cells[19].TextContent.Should().Be("99"); cells[20].TextContent.Should().Be("66");

            await comp.InvokeAsync(() => dataGrid.Instance.RemoveSortAsync("Name"));
            cells = dataGrid.FindAll("td");

            // Back to original order without sorting
            cells[0].TextContent.Should().Be("B"); cells[1].TextContent.Should().Be("42"); cells[2].TextContent.Should().Be("555");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("73"); cells[5].TextContent.Should().Be("7");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("11"); cells[8].TextContent.Should().Be("4444");
            cells[9].TextContent.Should().Be("C"); cells[10].TextContent.Should().Be("33"); cells[11].TextContent.Should().Be("33333");
            cells[12].TextContent.Should().Be("A"); cells[13].TextContent.Should().Be("99"); cells[14].TextContent.Should().Be("66");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");

            var column = dataGrid.FindComponent<Column<DataGridSortableTest.Item>>();
            await column.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SortBy, x => x.Name));
            ////await comp.InvokeAsync(() => column.Instance.CompileSortBy());

            // Check the values of rows - should not be sorted and should be in the original order.
            cells[0].TextContent.Should().Be("B"); cells[1].TextContent.Should().Be("42"); cells[2].TextContent.Should().Be("555");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("73"); cells[5].TextContent.Should().Be("7");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("11"); cells[8].TextContent.Should().Be("4444");
            cells[9].TextContent.Should().Be("C"); cells[10].TextContent.Should().Be("33"); cells[11].TextContent.Should().Be("33333");
            cells[12].TextContent.Should().Be("A"); cells[13].TextContent.Should().Be("99"); cells[14].TextContent.Should().Be("66");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");

            // sort through the sort icon
            await dataGrid.Find(".column-options button").ClickAsync();
            cells = dataGrid.FindAll("td");
            // Check the values of rows - should be sorted ascending by Name.
            cells[0].TextContent.Should().Be("A"); cells[1].TextContent.Should().Be("73"); cells[2].TextContent.Should().Be("7");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("11"); cells[5].TextContent.Should().Be("4444");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("99"); cells[8].TextContent.Should().Be("66");
            cells[9].TextContent.Should().Be("B"); cells[10].TextContent.Should().Be("42"); cells[11].TextContent.Should().Be("555");
            cells[12].TextContent.Should().Be("C"); cells[13].TextContent.Should().Be("33"); cells[14].TextContent.Should().Be("33333");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");

            // test other sort methods
            var headerCell = dataGrid.FindComponent<HeaderCell<DataGridSortableTest.Item>>();
            await comp.InvokeAsync(() => headerCell.Instance.SortChangedAsync(new MouseEventArgs()));
            //await comp.InvokeAsync(() => headerCell.Instance.GetDataType());
            await comp.InvokeAsync(() => headerCell.Instance.RemoveSortAsync());
            await comp.InvokeAsync(() => headerCell.Instance.AddFilter(new MouseEventArgs()));
            await comp.InvokeAsync(() => headerCell.Instance.OpenFilters(new MouseEventArgs()));

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SortMode, SortMode.None));
            dataGrid.Instance.DropContainerHasChanged();
            // Since Sortable is now false, the click handler (and element holding it) should no longer exist.
            dataGrid.FindAll(".column-header .sortable-column-header").Should().BeEmpty();
        }

        [Test]
        public async Task DataGridInitialSortDirection()
        {
            var comp = Context.Render<DataGridSortableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSortableTest.Item>>();
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.AllowUnsorted, true));

            var cells = dataGrid.FindAll("td");
            cells.Count.Should().Be(21, because: "We have 7 data rows with three columns");

            // Check the values of rows without sorting
            cells[0].TextContent.Should().Be("B"); cells[1].TextContent.Should().Be("42"); cells[2].TextContent.Should().Be("555");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("73"); cells[5].TextContent.Should().Be("7");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("11"); cells[8].TextContent.Should().Be("4444");
            cells[9].TextContent.Should().Be("C"); cells[10].TextContent.Should().Be("33"); cells[11].TextContent.Should().Be("33333");
            cells[12].TextContent.Should().Be("A"); cells[13].TextContent.Should().Be("99"); cells[14].TextContent.Should().Be("66");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");

            var column = dataGrid.FindComponent<Column<DataGridSortableTest.Item>>();
            await column.SetParametersAndRenderAsync(parameters =>
            {
                parameters.Add(x => x.SortBy, x => x.Name);
                parameters.Add(x => x.InitialSortDirection, SortDirection.Descending);
            });

            var sortButton = dataGrid.Find(".column-options button");
            await sortButton.ClickAsync();
            cells = dataGrid.FindAll("td");

            // Check the values of rows - should be sorted descending by Name.
            cells[0].TextContent.Should().Be("C"); cells[1].TextContent.Should().Be("33"); cells[2].TextContent.Should().Be("33333");
            cells[3].TextContent.Should().Be("C"); cells[4].TextContent.Should().Be("44"); cells[5].TextContent.Should().Be("1111111");
            cells[6].TextContent.Should().Be("C"); cells[7].TextContent.Should().Be("55"); cells[8].TextContent.Should().Be("222222");
            cells[9].TextContent.Should().Be("B"); cells[10].TextContent.Should().Be("42"); cells[11].TextContent.Should().Be("555");
            cells[12].TextContent.Should().Be("A"); cells[13].TextContent.Should().Be("73"); cells[14].TextContent.Should().Be("7");
            cells[15].TextContent.Should().Be("A"); cells[16].TextContent.Should().Be("11"); cells[17].TextContent.Should().Be("4444");
            cells[18].TextContent.Should().Be("A"); cells[19].TextContent.Should().Be("99"); cells[20].TextContent.Should().Be("66");

            await sortButton.ClickAsync();
            cells = dataGrid.FindAll("td");

            // Check the values of rows - should be unsorted
            cells[0].TextContent.Should().Be("B"); cells[1].TextContent.Should().Be("42"); cells[2].TextContent.Should().Be("555");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("73"); cells[5].TextContent.Should().Be("7");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("11"); cells[8].TextContent.Should().Be("4444");
            cells[9].TextContent.Should().Be("C"); cells[10].TextContent.Should().Be("33"); cells[11].TextContent.Should().Be("33333");
            cells[12].TextContent.Should().Be("A"); cells[13].TextContent.Should().Be("99"); cells[14].TextContent.Should().Be("66");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");

            await sortButton.ClickAsync();
            cells = dataGrid.FindAll("td");

            // Check the values of rows - should be sorted ascending by Name.
            cells[0].TextContent.Should().Be("A"); cells[1].TextContent.Should().Be("73"); cells[2].TextContent.Should().Be("7");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("11"); cells[5].TextContent.Should().Be("4444");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("99"); cells[8].TextContent.Should().Be("66");
            cells[9].TextContent.Should().Be("B"); cells[10].TextContent.Should().Be("42"); cells[11].TextContent.Should().Be("555");
            cells[12].TextContent.Should().Be("C"); cells[13].TextContent.Should().Be("33"); cells[14].TextContent.Should().Be("33333");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");
        }

        /// <summary>
        /// A virtualized grid keeps rendering when an edit makes a row's item equal to another row's item and the rows move.
        /// </summary>
        [Test]
        public async Task DataGridVirtualize_RendersItemEditedToEqualAnother()
        {
            var ann = new EntityWithNameKey { Name = "Ann" };
            var bob = new EntityWithNameKey { Name = "Bob" };
            var comp = Context.Render<MudDataGrid<EntityWithNameKey>>(p => p
                .Add(x => x.Items, new List<EntityWithNameKey> { ann, bob })
                .Add(x => x.Virtualize, true)
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<EntityWithNameKey, string>>(0);
                    builder.AddComponentParameter(1, nameof(PropertyColumn<EntityWithNameKey, string>.Property), (Expression<Func<EntityWithNameKey, string>>)(x => x.Name));
                    builder.CloseComponent();
                }));

            bob.Name = "Ann";
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Items, new List<EntityWithNameKey> { new() { Name = "Cid" }, ann, bob }));

            comp.FindAll("tbody tr.mud-table-row").Select(row => row.TextContent.Trim()).Should().Equal("Cid", "Ann", "Ann");
        }

        /// <summary>
        /// An item whose equality reads a property that can change, like an entity compared by a business key.
        /// </summary>
        private sealed class EntityWithNameKey
        {
            public string Name { get; set; } = "";

            public override bool Equals(object obj) => obj is EntityWithNameKey other && other.Name == Name;

            public override int GetHashCode() => Name.GetHashCode();
        }

        [Test]
        public void DataGridVirtualizeSpacerElementsAreTableRows()
        {
            var comp = Context.Render<DataGridServerDataWithVirtualizeTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridServerDataWithVirtualizeTest.Item>>();

            // Virtualize spacer elements must be <tr>, not <div>, so that CSS table layout respects
            // their height. A <div> inside <tbody> has its height ignored, causing scroll-position jumping.
            var tbody = dataGrid.Find("tbody");
            tbody.QuerySelectorAll(":scope > div").Should().BeEmpty(because: "Virtualize spacers that are direct children of <tbody> must be <tr> elements, not <div>s");

            // Virtualize renders one before-spacer and one after-spacer <tr>; neither has the mud-table-row class.
            var spacerTrs = tbody.QuerySelectorAll("tr:not(.mud-table-row)").ToList();
            spacerTrs.Should().HaveCount(2, because: "Virtualize renders exactly one before-spacer and one after-spacer <tr>");
        }

        [Test]
        public void DataGridWithServerDataAndVirtualize()
        {
            var comp = Context.Render<DataGridServerDataWithVirtualizeTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridServerDataWithVirtualizeTest.Item>>();

            // Count data rows using the mud-table-row class; avoids counting Virtualize spacer <tr> elements.
            var dataRows = dataGrid.FindAll("tbody tr.mud-table-row");
            dataRows.Count.Should().Be(5, because: "5 data rows");

            var cells = dataGrid.FindAll("td");
            cells.Count.Should().Be(5, because: "We have 5 data rows with one column");

            cells[0].TextContent.Should().Be("Value_0");
            cells[1].TextContent.Should().Be("Value_1");
            cells[2].TextContent.Should().Be("Value_2");
            cells[3].TextContent.Should().Be("Value_3");
            cells[4].TextContent.Should().Be("Value_4");
        }

        [Test]
        public async Task DataGridSortableVirtualizeServerData()
        {
            var comp = Context.Render<DataGridSortableVirtualizeServerDataTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSortableVirtualizeServerDataTest.Item>>();

            // Count data rows using the mud-table-row class; avoids counting Virtualize spacer <tr> elements.
            var dataRows = dataGrid.FindAll("tbody tr.mud-table-row");
            dataRows.Count.Should().Be(7, because: "7 data rows");

            var cells = dataGrid.FindAll("td");
            cells.Count.Should().Be(21, because: "We have 7 data rows with three columns");

            // Check the values of rows without sorting
            cells[0].TextContent.Should().Be("B"); cells[1].TextContent.Should().Be("42"); cells[2].TextContent.Should().Be("555");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("73"); cells[5].TextContent.Should().Be("7");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("11"); cells[8].TextContent.Should().Be("4444");
            cells[9].TextContent.Should().Be("C"); cells[10].TextContent.Should().Be("33"); cells[11].TextContent.Should().Be("33333");
            cells[12].TextContent.Should().Be("A"); cells[13].TextContent.Should().Be("99"); cells[14].TextContent.Should().Be("66");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Ascending, x => { return x.Name; }));
            cells = dataGrid.FindAll("td");

            // Check the values of rows - should be sorted ascending by Name.
            cells[0].TextContent.Should().Be("A"); cells[1].TextContent.Should().Be("73"); cells[2].TextContent.Should().Be("7");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("11"); cells[5].TextContent.Should().Be("4444");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("99"); cells[8].TextContent.Should().Be("66");
            cells[9].TextContent.Should().Be("B"); cells[10].TextContent.Should().Be("42"); cells[11].TextContent.Should().Be("555");
            cells[12].TextContent.Should().Be("C"); cells[13].TextContent.Should().Be("33"); cells[14].TextContent.Should().Be("33333");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Descending, x => { return x.Name; }));
            cells = dataGrid.FindAll("td");

            // Check the values of rows - should be sorted descending by Name.
            cells[0].TextContent.Should().Be("C"); cells[1].TextContent.Should().Be("33"); cells[2].TextContent.Should().Be("33333");
            cells[3].TextContent.Should().Be("C"); cells[4].TextContent.Should().Be("44"); cells[5].TextContent.Should().Be("1111111");
            cells[6].TextContent.Should().Be("C"); cells[7].TextContent.Should().Be("55"); cells[8].TextContent.Should().Be("222222");
            cells[9].TextContent.Should().Be("B"); cells[10].TextContent.Should().Be("42"); cells[11].TextContent.Should().Be("555");
            cells[12].TextContent.Should().Be("A"); cells[13].TextContent.Should().Be("73"); cells[14].TextContent.Should().Be("7");
            cells[15].TextContent.Should().Be("A"); cells[16].TextContent.Should().Be("11"); cells[17].TextContent.Should().Be("4444");
            cells[18].TextContent.Should().Be("A"); cells[19].TextContent.Should().Be("99"); cells[20].TextContent.Should().Be("66");

            await comp.InvokeAsync(() => dataGrid.Instance.RemoveSortAsync("Name"));
            cells = dataGrid.FindAll("td");

            // Back to original order without sorting
            cells[0].TextContent.Should().Be("B"); cells[1].TextContent.Should().Be("42"); cells[2].TextContent.Should().Be("555");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("73"); cells[5].TextContent.Should().Be("7");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("11"); cells[8].TextContent.Should().Be("4444");
            cells[9].TextContent.Should().Be("C"); cells[10].TextContent.Should().Be("33"); cells[11].TextContent.Should().Be("33333");
            cells[12].TextContent.Should().Be("A"); cells[13].TextContent.Should().Be("99"); cells[14].TextContent.Should().Be("66");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");

            var column = dataGrid.FindComponent<Column<DataGridSortableVirtualizeServerDataTest.Item>>();
            await column.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SortBy, x => x.Name));

            // Check the values of rows - should not be sorted and should be in the original order.
            cells[0].TextContent.Should().Be("B"); cells[1].TextContent.Should().Be("42"); cells[2].TextContent.Should().Be("555");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("73"); cells[5].TextContent.Should().Be("7");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("11"); cells[8].TextContent.Should().Be("4444");
            cells[9].TextContent.Should().Be("C"); cells[10].TextContent.Should().Be("33"); cells[11].TextContent.Should().Be("33333");
            cells[12].TextContent.Should().Be("A"); cells[13].TextContent.Should().Be("99"); cells[14].TextContent.Should().Be("66");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");

            // sort through the sort icon
            await dataGrid.Find(".column-options button").ClickAsync();
            cells = dataGrid.FindAll("td");
            // Check the values of rows - should be sorted ascending by Name.
            cells[0].TextContent.Should().Be("A"); cells[1].TextContent.Should().Be("73"); cells[2].TextContent.Should().Be("7");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("11"); cells[5].TextContent.Should().Be("4444");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("99"); cells[8].TextContent.Should().Be("66");
            cells[9].TextContent.Should().Be("B"); cells[10].TextContent.Should().Be("42"); cells[11].TextContent.Should().Be("555");
            cells[12].TextContent.Should().Be("C"); cells[13].TextContent.Should().Be("33"); cells[14].TextContent.Should().Be("33333");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");

            // test other sort methods
            var headerCell = dataGrid.FindComponent<HeaderCell<DataGridSortableVirtualizeServerDataTest.Item>>();
            await comp.InvokeAsync(() => headerCell.Instance.SortChangedAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
            //await comp.InvokeAsync(() => headerCell.Instance.GetDataType());
            await comp.InvokeAsync(() => headerCell.Instance.RemoveSortAsync());
            await comp.InvokeAsync(() => headerCell.Instance.AddFilter(new MouseEventArgs()));
            await comp.InvokeAsync(() => headerCell.Instance.OpenFilters(new MouseEventArgs()));

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SortMode, SortMode.None));
            dataGrid.Instance.DropContainerHasChanged();
            // Since Sortable is now false, the click handler (and element holding it) should no longer exist.
            dataGrid.FindAll(".column-header .sortable-column-header").Should().BeEmpty();
        }

        [Test]
        public async Task DataGridSortableHeaderRow()
        {
            var comp = Context.Render<DataGridSortableHeaderRowTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSortableHeaderRowTest.Item>>();

            // Count the number of rows including header.
            var rows = dataGrid.FindAll("tr");
            rows.Count.Should().Be(6, because: "2 header rows + 3 data rows + 1 footer row");

            var cells = dataGrid.FindAll("td");
            cells.Count.Should().Be(9, because: "We have 3 data rows with three columns");

            // Check the values of rows without sorting
            cells[0].TextContent.Should().Be("B"); cells[1].TextContent.Should().Be("42"); cells[2].TextContent.Should().Be("555");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("73"); cells[5].TextContent.Should().Be("7");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("11"); cells[8].TextContent.Should().Be("4444");

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Ascending, x => { return x.Name; }));
            cells = dataGrid.FindAll("td");

            cells[0].TextContent.Should().Be("A"); cells[1].TextContent.Should().Be("73"); cells[2].TextContent.Should().Be("7");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("11"); cells[5].TextContent.Should().Be("4444");
            cells[6].TextContent.Should().Be("B"); cells[7].TextContent.Should().Be("42"); cells[8].TextContent.Should().Be("555");
        }

        [Test]
        public async Task DataGridSortableTemplateColumn()
        {
            var comp = Context.Render<DataGridSortableTemplateColumnTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSortableTemplateColumnTest.Item>>();

            // Count the number of rows including header.
            var rows = dataGrid.FindAll("tr");
            rows.Count.Should().Be(9, because: "1 header row + 7 data rows + 1 footer row");

            var cells = dataGrid.FindAll("td");
            cells.Count.Should().Be(7, because: "We have 7 data rows with one column");

            // Check the values of rows without sorting
            cells[0].TextContent.Should().Be("B");
            cells[1].TextContent.Should().Be("A");
            cells[2].TextContent.Should().Be("A");
            cells[3].TextContent.Should().Be("C");
            cells[4].TextContent.Should().Be("A");
            cells[5].TextContent.Should().Be("C");
            cells[6].TextContent.Should().Be("C");

            // property name is the hash code of the template column
            var templatePropertyName = dataGrid.Instance.RenderedColumns.FirstOrDefault().PropertyName;

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync(templatePropertyName, SortDirection.Ascending, x => { return x.Name; }));
            cells = dataGrid.FindAll("td");

            // Check the values of rows - should be sorted ascending by Name.
            cells[0].TextContent.Should().Be("A");
            cells[1].TextContent.Should().Be("A");
            cells[2].TextContent.Should().Be("A");
            cells[3].TextContent.Should().Be("B");
            cells[4].TextContent.Should().Be("C");
            cells[5].TextContent.Should().Be("C");
            cells[6].TextContent.Should().Be("C");

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync(templatePropertyName, SortDirection.Descending, x => { return x.Name; }));
            cells = dataGrid.FindAll("td");

            // Check the values of rows - should be sorted descending by Name.
            cells[0].TextContent.Should().Be("C");
            cells[1].TextContent.Should().Be("C");
            cells[2].TextContent.Should().Be("C");
            cells[3].TextContent.Should().Be("B");
            cells[4].TextContent.Should().Be("A");
            cells[5].TextContent.Should().Be("A");
            cells[6].TextContent.Should().Be("A");

            await comp.InvokeAsync(() => dataGrid.Instance.RemoveSortAsync(templatePropertyName));
            cells = dataGrid.FindAll("td");

            // Back to original order without sorting
            cells[0].TextContent.Should().Be("B");
            cells[1].TextContent.Should().Be("A");
            cells[2].TextContent.Should().Be("A");
            cells[3].TextContent.Should().Be("C");
            cells[4].TextContent.Should().Be("A");
            cells[5].TextContent.Should().Be("C");
            cells[6].TextContent.Should().Be("C");

            // sort through the sort icon
            await dataGrid.Find(".column-options button").ClickAsync();
            cells = dataGrid.FindAll("td");
            // Check the values of rows - should be sorted ascending by Name.
            cells[0].TextContent.Should().Be("A");
            cells[1].TextContent.Should().Be("A");
            cells[2].TextContent.Should().Be("A");
            cells[3].TextContent.Should().Be("B");
            cells[4].TextContent.Should().Be("C");
            cells[5].TextContent.Should().Be("C");
            cells[6].TextContent.Should().Be("C");
        }

        [Test]
        public async Task DataGridFilterableVirtualizeServerData()
        {
            var comp = Context.Render<DataGridFilterableVirtualizeServerDataTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterableVirtualizeServerDataTest.Item>>();

            // Count data rows using the mud-table-row class; avoids counting Virtualize spacer <tr> elements.
            dataGrid.FindAll("tbody tr.mud-table-row").Count.Should().Be(4, because: "four data rows");

            // Check the values of rows
            dataGrid.FindAll("td")[0].TextContent.Trim().Should().Be("B");
            dataGrid.FindAll("td")[1].TextContent.Trim().Should().Be("A");
            dataGrid.FindAll("td")[2].TextContent.Trim().Should().Be("C");
            dataGrid.FindAll("td")[3].TextContent.Trim().Should().Be("C");

            // Add a FilterDefinition to filter where the Name = "C".
            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(new FilterDefinition<DataGridFilterableVirtualizeServerDataTest.Item>
            {
                Column = dataGrid.Instance.RenderedColumns.First(),
                Operator = FilterOperator.String.Equal,
                Value = "C"
            }));

            // Check the values of rows
            dataGrid.FindAll("td")[0].TextContent.Trim().Should().Be("C");
            dataGrid.FindAll("td")[1].TextContent.Trim().Should().Be("C");

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Filterable, false));
        }

        [Test]
        public async Task DataGridFilterable()
        {
            var comp = Context.Render<DataGridFilterableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterableTest.Item>>();

            // Count the number of rows including header.
            dataGrid.FindAll("tr").Count.Should().Be(6); // header row + four rows + footer row

            // Check the values of rows
            dataGrid.FindAll("td")[0].TextContent.Trim().Should().Be("B");
            dataGrid.FindAll("td")[1].TextContent.Trim().Should().Be("A");
            dataGrid.FindAll("td")[2].TextContent.Trim().Should().Be("C");
            dataGrid.FindAll("td")[3].TextContent.Trim().Should().Be("C");

            // Add a FilterDefinition to filter where the Name = "C".
            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(new FilterDefinition<DataGridFilterableTest.Item>
            {
                Column = dataGrid.Instance.RenderedColumns.First(),
                Operator = FilterOperator.String.Equal,
                Value = "C"
            }));

            // Check the values of rows
            dataGrid.FindAll("td")[0].TextContent.Trim().Should().Be("C");
            dataGrid.FindAll("td")[1].TextContent.Trim().Should().Be("C");

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Filterable, false));
        }

        [Test]
        public void DataGrid_SetParameters_ServerData_Items_Throw()
        {
            var serverDataFunc =
                new Func<GridState<TestModel1>, CancellationToken, Task<GridData<TestModel1>>>((x, c) => throw new NotImplementedException());
            var exception = Assert.Throws<InvalidOperationException>(() =>
                Context.Render<MudDataGrid<TestModel1>>(parameters => parameters
                    .Add(p => p.ServerData, serverDataFunc)
                    .Add(p => p.Items, Array.Empty<TestModel1>())
                )
            );
            exception.Message.Should().Be(
                """
                MudBlazor.MudDataGrid`1[MudBlazor.UnitTests.Components.TestModel1] can only accept one item source from its parameters. Do not supply both 'Items' and 'ServerData'.
                """
            );
        }

        [Test]
        public void DataGrid_SetParameters_ServerData_QuickFilter_Throw()
        {
            var serverDataFunc =
                new Func<GridState<TestModel1>, CancellationToken, Task<GridData<TestModel1>>>((x, c) => throw new NotImplementedException());
            var exception = Assert.Throws<InvalidOperationException>(() =>
                Context.Render<MudDataGrid<TestModel1>>(parameters => parameters
                    .Add(p => p.ServerData, serverDataFunc)
                    .Add(p => p.QuickFilter, (TestModel1 x) => true)
                )
            );
            exception.Message.Should().Be("Do not supply both 'ServerData' and 'QuickFilter'.");
        }

        [Test]
        public void DataGrid_SetParameters_VirtualizeServerData_QuickFilter_Throw()
        {
            var virtualizeServerDataFunc =
                new Func<GridStateVirtualize<TestModel1>, CancellationToken, Task<GridData<TestModel1>>>((x, c) => throw new NotImplementedException());
            var exception = Assert.Throws<InvalidOperationException>(() =>
                Context.Render<MudDataGrid<TestModel1>>(parameters => parameters
                    .Add(p => p.VirtualizeServerData, virtualizeServerDataFunc)
                    .Add(p => p.QuickFilter, (TestModel1 x) => true)
                )
            );
            exception.Message.Should().Be("Do not supply both 'VirtualizeServerData' and 'QuickFilter'.");
        }

        [Test]
        public void DataGrid_SetParameters_ServerData_VirtualizeServerData_Throw()
        {
            var serverDataFunc =
                new Func<GridState<TestModel1>, CancellationToken, Task<GridData<TestModel1>>>((x, c) => throw new NotImplementedException());
            var virtualizeServerDataFunc =
                new Func<GridStateVirtualize<TestModel1>, CancellationToken, Task<GridData<TestModel1>>>((x, c) => throw new NotImplementedException());
            var exception = Assert.Throws<InvalidOperationException>(() =>
                Context.Render<MudDataGrid<TestModel1>>(parameters => parameters
                    .Add(p => p.ServerData, serverDataFunc)
                    .Add(p => p.VirtualizeServerData, virtualizeServerDataFunc)
                )
            );

            exception.Message.Should().Be(
                """
                MudBlazor.MudDataGrid`1[MudBlazor.UnitTests.Components.TestModel1] can only accept one item source from its parameters. Do not supply both 'VirtualizeServerData' and 'ServerData'.
                """
            );
        }

        [Test]
        public void DataGrid_SetParameters_Items_VirtualizeServerData_Throw()
        {
            var virtualizeServerDataFunc =
                new Func<GridStateVirtualize<TestModel1>, CancellationToken, Task<GridData<TestModel1>>>((x, c) => throw new NotImplementedException());
            var exception = Assert.Throws<InvalidOperationException>(() =>
                Context.Render<MudDataGrid<TestModel1>>(parameters => parameters
                    .Add(p => p.Items, Array.Empty<TestModel1>())
                    .Add(p => p.VirtualizeServerData, virtualizeServerDataFunc)
                )
            );

            exception.Message.Should().Be(
                """
                MudBlazor.MudDataGrid`1[MudBlazor.UnitTests.Components.TestModel1] can only accept one item source from its parameters. Do not supply both 'Items' and 'VirtualizeServerData'.
                """
            );
        }

        [Test]
        public async Task DataGridFilterableServerData()
        {
            var comp = Context.Render<DataGridFilterableServerDataTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterableServerDataTest.Item>>();

            // Count the number of rows including header.
            dataGrid.FindAll("tr").Count.Should().Be(6); // header row + four rows + footer row

            // Check the values of rows
            dataGrid.FindAll("td")[0].TextContent.Trim().Should().Be("B");
            dataGrid.FindAll("td")[1].TextContent.Trim().Should().Be("A");
            dataGrid.FindAll("td")[2].TextContent.Trim().Should().Be("C");
            dataGrid.FindAll("td")[3].TextContent.Trim().Should().Be("C");

            // Add a FilterDefinition to filter where the Name = "C".
            await comp.InvokeAsync(() =>
            {
                return dataGrid.Instance.AddFilterAsync(new FilterDefinition<DataGridFilterableServerDataTest.Item>
                {
                    Column = dataGrid.Instance.RenderedColumns.FirstOrDefault(),
                    Operator = FilterOperator.String.Equal,
                    Value = "C"
                });
            });

            // Check the values of rows
            dataGrid.FindAll("td")[0].TextContent.Trim().Should().Be("C");
            dataGrid.FindAll("td")[1].TextContent.Trim().Should().Be("C");

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Filterable, false));
        }

        [Test]
        public async Task DataGridCustomComparer()
        {
            var comp = Context.Render<DataGridSelectionComparerTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSelectionComparerTest.Person>>();

            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);

            // click the first row
            await dataGrid.FindAll("td")[1].ClickAsync();
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(1);
            dataGrid.Instance.Selection.Comparer.Should().BeOfType<DataGridSelectionComparerTest.IdComparer>();

            //select a chip
            var chipSet = comp.FindComponent<MudChipSet<string>>();

            await chipSet.FindAll(".mud-chip")[2].ClickAsync();
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(1); //only 1 item is set
            dataGrid.FindAll("input[type=checkbox]").Where(checkbox => checkbox.IsChecked()).ToArray().Length.Should().Be(2); //two items are checked
            dataGrid.Instance.Selection.Comparer.Should().BeOfType<DataGridSelectionComparerTest.RoleComparer>();
        }

        /// <summary>
        /// Rows bound through SelectedItems render selected when the instances only match under a custom Comparer.
        /// </summary>
        [Test]
        public async Task DataGridSelectedItemsHonorCustomComparer()
        {
            var comp = Context.Render<DataGridSelectedItemsComparerTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSelectedItemsComparerTest.Person>>();

            var checkboxes = dataGrid.FindAll("tbody input[type=checkbox]");
            checkboxes[0].IsChecked().Should().BeTrue();
            checkboxes[1].IsChecked().Should().BeFalse();
            checkboxes[2].IsChecked().Should().BeTrue();

            dataGrid.Instance.Selection.Comparer.Should().BeSameAs(comp.Instance.ItemComparer);

            // The rows are checked because the comparer was consulted, not because the instances happened to match.
            comp.Instance.ItemComparer.EqualsCallCount.Should().BeGreaterThan(0);

            await comp.InvokeAsync(comp.Instance.ReapplySelectedItems);

            checkboxes = dataGrid.FindAll("tbody input[type=checkbox]");
            checkboxes[0].IsChecked().Should().BeFalse();
            checkboxes[1].IsChecked().Should().BeTrue();
            checkboxes[2].IsChecked().Should().BeFalse();
        }

        /// <summary>
        /// An expanded hierarchy row stays expanded when a refetch replaces the items with equal-but-new instances under a custom Comparer.
        /// </summary>
        [Test]
        public async Task DataGridHierarchyExpansionHonorsCustomComparerAcrossRefetch()
        {
            var comp = Context.Render<DataGridHierarchyComparerTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyComparerTest.Model>>();

            // Expand the first row through its hierarchy toggle button.
            await dataGrid.FindAll("tbody button.mud-icon-button")[0].ClickAsync();

            await comp.WaitForAssertionAsync(() =>
                dataGrid.FindAll("td.hierarchy-detail").Select(x => x.TextContent.Trim()).Should().Equal("Details for Sam"));

            await comp.InvokeAsync(comp.Instance.Refetch);

            await comp.WaitForAssertionAsync(() =>
                dataGrid.FindAll("td.hierarchy-detail").Select(x => x.TextContent.Trim()).Should().Equal("Details for Sam"));
        }

        /// <summary>
        /// Swapping Comparer to a coarser instance at runtime collapses the live selection and fires SelectedItemsChanged with the collapsed set.
        /// </summary>
        [Test]
        public async Task DataGridComparerSwapCollapsesSelection()
        {
            var comp = Context.Render<DataGridComparerSelectionCollapseTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridComparerSelectionCollapseTest.Person>>();

            // Alpha (GroupId 1, SubId 1) and Bravo (GroupId 1, SubId 2) are distinct under the initial composite comparer.
            var checkboxes = dataGrid.FindAll("tbody input[type=checkbox]");
            await checkboxes[0].ChangeAsync(true);
            checkboxes = dataGrid.FindAll("tbody input[type=checkbox]");
            await checkboxes[1].ChangeAsync(true);

            comp.Instance.SelectedItems.Count.Should().Be(2);
            comp.Instance.SelectedItemsChangedCount.Should().Be(2);

            await comp.InvokeAsync(comp.Instance.SwapToGroupComparer);

            // Alpha and Bravo share GroupId 1, so the coarser comparer collapses them into a single selected entry.
            await comp.WaitForAssertionAsync(() => comp.Instance.SelectedItems.Count.Should().Be(1));
            comp.Instance.SelectedItems.Single().GroupId.Should().Be(1);
            comp.Instance.SelectedItemsChangedCount.Should().Be(3);
        }

        [Test]
        public async Task DataGridSingleSelection()
        {
            var comp = Context.Render<DataGridSingleSelectionTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSingleSelectionTest.Item>>();

            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);

            // select first item programmatically
            var firstItem = dataGrid.Instance.Items.ElementAt(0);
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectedItemAsync(true, firstItem));
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(1);
            dataGrid.Instance.GetState(x => x.SelectedItem).Should().Be(firstItem);

            // select second item programmatically (still should be only one item selected)
            var secondItem = dataGrid.Instance.Items.ElementAt(1);
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectedItemAsync(true, secondItem));
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(1);
            dataGrid.Instance.GetState(x => x.SelectedItem).Should().Be(secondItem);

            // deselect an item programmatically
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectedItemAsync(false, secondItem));
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);
            dataGrid.Instance.GetState(x => x.SelectedItem).Should().BeNull();
        }

        [Test]
        public async Task DataGridMultiSelection()
        {
            var comp = Context.Render<DataGridMultiSelectionTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridMultiSelectionTest.Item>>();

            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);
            await dataGrid.FindAll("input")[0].ChangeAsync(true);
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(4);

            // deselect an item programmatically
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectedItemAsync(false, dataGrid.Instance.GetState(x => x.SelectedItems).First()));
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(3);

            // select an item programmatically
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectedItemAsync(dataGrid.Instance.Items.First()));
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(4);

            // deselect all programmatically
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectAllAsync(false));
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);

            // select all programmatically
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectAllAsync(true));
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(4);

            // deselect from the footer
            await dataGrid.Find("tfoot input").ChangeAsync(false);
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);
        }

        [Test]
        public void DataGridMultiSelection_Should_Not_Render_Footer_If_ShowInFooter_Is_False()
        {
            var comp = Context.Render<DataGridMultiSelectionTest>(parameters => parameters
                .Add(p => p.ShowInFooter, false));
            comp.FindAll("td.footer-cell").Should().BeEmpty();
        }

        [Test]
        public async Task DataGridSelectAllWithFilter()
        {
            var comp = Context.Render<DataGridMultiSelectionTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridMultiSelectionTest.Item>>();

            dataGrid.FindAll("tbody tr").Count.Should().Be(4, because: "all four rows shown by default");
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0, because: "no selected items by default");

            var twoBFilter = new FilterDefinition<DataGridMultiSelectionTest.Item>
            {
                Column = dataGrid.Instance.RenderedColumns.FirstOrDefault(c => c.PropertyName == "Name"),
                Operator = FilterOperator.String.Equal,
                Value = "B"
            };

            // Add a FilterDefinition to filter where the Name == "B".
            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(twoBFilter));

            dataGrid.FindAll("tbody tr").Count.Should().Be(2, because: "two 'B' rows shown per the filter");

            // select-all
            await dataGrid.FindAll("input[type=checkbox]")[0].ChangeAsync(true);
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(2, because: "only the two 'B' rows that are visible should get selected");

            await comp.InvokeAsync(() => dataGrid.Instance.ClearFiltersAsync());
            dataGrid.Render();

            dataGrid.FindAll("tbody tr").Count.Should().Be(4, because: "all rows should be shown when filter disapplied");
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(2, because: "selection should not have changed when filter disapplied");
            dataGrid.FindAll("input")[0].IsChecked().Should().BeFalse(because: "select all checkbox should reflect 'not all selected' state");
            dataGrid.FindAll("tfoot input")[0].IsChecked().Should().BeFalse(because: "select all checkbox should reflect 'not all selected' state");

            // ClearFiltersAsync() has cleared the value, so it needs to be set again
            twoBFilter.Value = "B";
            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(twoBFilter));
            dataGrid.FindAll("input[type=checkbox]")[0].IsChecked().Should().BeTrue(because: "select all checkbox should reflect 'all selected' state");
            dataGrid.FindAll("tfoot input[type=checkbox]")[0].IsChecked().Should().BeTrue(because: "select all checkbox should reflect 'all selected' state");
        }

        [Test]
        public async Task DataGridServerMultiSelection()
        {
            var comp = Context.Render<DataGridServerMultiSelectionTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridServerMultiSelectionTest.Item>>();

            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);
            await dataGrid.FindAll("input")[0].ChangeAsync(true);
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(3);

            // deselect an item programmatically
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectedItemAsync(false, dataGrid.Instance.GetState(x => x.SelectedItems).First()));
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(2);

            // select an item programmatically
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectedItemAsync(dataGrid.Instance.ServerItems.First()));
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(3);

            // deselect all programmatically
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectAllAsync(false));
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);

            // deselect all programmatically
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectAllAsync(true));
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(3);

            // deselect from the footer
            await dataGrid.Find("tfoot input").ChangeAsync(false);
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);
        }

        [Test]
        public async Task DataGridEditableSelection()
        {
            var comp = Context.Render<DataGridEditableWithSelectColumnTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEditableWithSelectColumnTest.Item>>();

            // test that all rows, header and footer have cell with a checkbox
            dataGrid.FindAll("input.mud-checkbox-input").Count.Should().Be(dataGrid.Instance.Items.Count() + 2);

            //test that changing header sets all items selected
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);
            await dataGrid.FindAll("input.mud-checkbox-input")[0].ChangeAsync(true);
            comp.Render();
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(dataGrid.Instance.Items.Count());
            //test that changing footer unselects all items
            await dataGrid.FindAll("input.mud-checkbox-input")[^1].ChangeAsync(false);
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);
            //test that changing value in each row selects an item in grid
            for (var i = 1; i < dataGrid.Instance.Items.Count(); i++)
            {
                await dataGrid.FindAll("input.mud-checkbox-input")[i].ChangeAsync(true);
                dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(i);
            }
        }

        [Test]
        public async Task DataGridInlineEditVirtualizeServerData()
        {
            var comp = Context.Render<DataGridCellEditVirtualizeServerDataTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCellEditVirtualizeServerDataTest.Item>>();

            dataGrid.FindAll("td input")[0].GetAttribute("value").Trim().Should().Be("John");
            dataGrid.FindAll("td input")[1].GetAttribute("value").Trim().Should().Be("45");
            dataGrid.FindAll("td input")[2].GetAttribute("value").Trim().Should().Be("Johanna");
            dataGrid.FindAll("td input")[3].GetAttribute("value").Trim().Should().Be("23");
            dataGrid.FindAll("td input")[4].GetAttribute("value").Trim().Should().Be("Steve");
            dataGrid.FindAll("td input")[5].GetAttribute("value").Trim().Should().Be("32");
            await dataGrid.FindAll(".mud-table-body tr td input")[0].ChangeAsync("Jonathan");
            await dataGrid.FindAll(".mud-table-body tr td input")[1].ChangeAsync(52d);
            dataGrid.FindAll(".mud-table-body tr td input")[0].GetAttribute("value").Trim().Should().Be("Jonathan");
            dataGrid.FindAll(".mud-table-body tr td input")[1].GetAttribute("value").Trim().Should().Be("52");
        }

        /// <summary>
        /// Ensures that multiple calls to reload the data grid data properly flag the CancellationToken.
        /// </summary>
        /// <returns>A <see cref="Task"/> object.</returns>
        [Test]
        public async Task DataGridVirtualizeServerDataLoadingWithCancel()
        {
            var comp = Context.Render<DataGridVirtualizeCancelTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<int>>();

            // Make a cancellation token we can monitor
            CancellationToken? cancelToken = null;
            // Make a task completion source
            var first = new TaskCompletionSource<GridData<int>>();
            // Set the ServerData function
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(p =>
                p.VirtualizeServerData,
                new Func<GridStateVirtualize<int>, CancellationToken, Task<GridData<int>>>((_, cancellationToken) =>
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

            // Arrange a server data refresh
            var second = new TaskCompletionSource<GridData<int>>();
            // Set the VirtualizeServerData function to a new method...
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(p =>
                p.VirtualizeServerData,
                new Func<GridStateVirtualize<int>, CancellationToken, Task<GridData<int>>>((_, _) => second.Task)));

            await Task.Delay(20);

            // Test

            // Make sure this second request DID cancel the first request's token
            await comp.WaitForAssertionAsync(() => cancelToken?.IsCancellationRequested.Should().BeTrue());
        }

        /// <summary>
        /// A ServerData load that ignores its token and finishes after a newer load does not replace the newer load's data (#13943).
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task DataGridServerData_OlderLoadFinishingLast_DoesNotReplaceNewerData()
        {
            var loads = new List<TaskCompletionSource<GridData<string>>>();
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.ServerData, (_, _) =>
                {
                    var load = new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
                    loads.Add(load);
                    return load.Task;
                }));
            await dataGrid.WaitForAssertionAsync(() => loads.Should().HaveCount(1));

            var reload = dataGrid.InvokeAsync(() => dataGrid.Instance.ReloadServerData());
            await dataGrid.WaitForAssertionAsync(() => loads.Should().HaveCount(2));

            loads[1].SetResult(new GridData<string> { Items = ["Apple Pie"], TotalItems = 1 });
            await reload.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
            dataGrid.Instance.ServerItems.Should().Equal("Apple Pie");

            loads[0].SetResult(new GridData<string> { Items = ["Apple", "Apple Cider", "Apple Pie"], TotalItems = 3 });
            await dataGrid.InvokeAsync(() => loads[0].Task);

            dataGrid.Instance.ServerItems.Should().Equal("Apple Pie");
            dataGrid.Instance.Loading.Should().BeFalse();
        }

        /// <summary>
        /// A ServerData load that observes its token and is cancelled by a newer load ends quietly instead of throwing (#13943).
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task DataGridServerData_CancelledLoad_DoesNotThrow()
        {
            var loads = 0;
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.ServerData, (_, token) =>
                {
                    if (++loads != 2)
                        return Task.FromResult(new GridData<string> { Items = ["Apple Pie"], TotalItems = 1 });

                    // The second load waits until a newer load cancels it, as an observing HttpClient call would.
                    var pending = new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
                    token.Register(() => pending.TrySetCanceled(token));
                    return pending.Task;
                }));
            await dataGrid.WaitForAssertionAsync(() => loads.Should().Be(1));

            var cancelled = dataGrid.InvokeAsync(() => dataGrid.Instance.ReloadServerData());
            await dataGrid.WaitForAssertionAsync(() => loads.Should().Be(2));
            await dataGrid.InvokeAsync(() => dataGrid.Instance.ReloadServerData());

            Func<Task> awaitCancelled = () => cancelled.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
            await awaitCancelled.Should().NotThrowAsync();
            dataGrid.Instance.ServerItems.Should().Equal("Apple Pie");
            dataGrid.Instance.Loading.Should().BeFalse();
        }

        /// <summary>
        /// A ServerData load cancelled by a newer load ends quietly even when its data source reports the cancellation as its own exception type (#13943).
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task DataGridServerData_CancelledLoadThrowingOtherException_DoesNotThrow()
        {
            var loads = 0;
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.ServerData, (_, token) =>
                {
                    if (++loads != 2)
                        return Task.FromResult(new GridData<string> { Items = ["Apple Pie"], TotalItems = 1 });

                    // An API wrapper that reports an aborted request as its own failure rather than as a cancellation.
                    var pending = new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
                    token.Register(() => pending.TrySetException(new InvalidOperationException("The request was aborted.")));
                    return pending.Task;
                }));
            await dataGrid.WaitForAssertionAsync(() => loads.Should().Be(1));

            var cancelled = dataGrid.InvokeAsync(() => dataGrid.Instance.ReloadServerData());
            await dataGrid.WaitForAssertionAsync(() => loads.Should().Be(2));
            await dataGrid.InvokeAsync(() => dataGrid.Instance.ReloadServerData());

            Func<Task> awaitCancelled = () => cancelled.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
            await awaitCancelled.Should().NotThrowAsync();
            dataGrid.Instance.ServerItems.Should().Equal("Apple Pie");
            dataGrid.Instance.Loading.Should().BeFalse();
        }

        /// <summary>
        /// A load whose cancellation resumes a superseded load, which starts another load, still loses to that newer load when it finishes last (#13943).
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task DataGridServerData_LoadStartedDuringCancellation_DoesNotReplaceNewerData()
        {
            var requestedPages = new List<int>();
            var gates = new List<TaskCompletionSource<GridData<string>>>();
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.ServerData, (state, token) =>
                {
                    requestedPages.Add(state.Page);
                    if (requestedPages.Count == 1)
                        return Task.FromResult(RecipePage(state.Page));

                    if (requestedPages.Count == 2)
                    {
                        // Without RunContinuationsAsynchronously, cancelling resumes this load inside the newer load's cancel, as Task.Delay(delay, token) does.
                        var cancelledInline = new TaskCompletionSource<GridData<string>>();
                        token.Register(() => cancelledInline.TrySetCanceled(token));
                        return cancelledInline.Task;
                    }

                    var gate = new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
                    gates.Add(gate);
                    return gate.Task;
                }));
            await dataGrid.WaitForAssertionAsync(() => dataGrid.Instance.ServerItems.Should().HaveCount(10));

            // The superseded reload's caller goes to the next page as soon as its reload ends.
            var navigating = dataGrid.InvokeAsync(async () =>
            {
                await dataGrid.Instance.ReloadServerData();
                dataGrid.Instance.NavigateTo(Page.Next);
            });
            var reload = dataGrid.InvokeAsync(() => dataGrid.Instance.ReloadServerData());
            await navigating.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            // The page 1 load starts inside the page 0 reload's cancel, so it asks for data first.
            requestedPages.Should().Equal(0, 0, 1, 0);

            gates[0].SetResult(RecipePage(1));
            await dataGrid.InvokeAsync(() => gates[0].Task);
            dataGrid.Instance.ServerItems.First().Should().Be("Recipe 11");

            gates[1].SetResult(RecipePage(0));
            await reload.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            dataGrid.Instance.CurrentPage.Should().Be(1);
            dataGrid.Instance.ServerItems.First().Should().Be("Recipe 11");
            dataGrid.Instance.Loading.Should().BeFalse();

            static GridData<string> RecipePage(int page) => new()
            {
                Items = Enumerable.Range((page * 10) + 1, 10).Select(i => $"Recipe {i}").ToList(),
                TotalItems = 30,
            };
        }

        /// <summary>
        /// Sorting while the first ServerData load runs asks for sorted rows, and the first load's late answer does not replace them.
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task DataGridServerData_SortDuringFirstLoad_LoadsSortedRows()
        {
            var loads = new List<(GridState<string> State, TaskCompletionSource<GridData<string>> Result)>();
            var sortChanges = 0;
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.ServerData, (state, _) =>
                {
                    loads.Add((state, new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously)));
                    return loads[^1].Result.Task;
                })
                .Add(x => x.SortChanged, () => sortChanges++)
                .Add(x => x.Columns, RecipeColumn()));
            await dataGrid.WaitForAssertionAsync(() => loads.Should().HaveCount(1));

            var sorting = dataGrid.Find("th .sortable-column-header").ClickAsync();
            await dataGrid.WaitForAssertionAsync(() => loads.Should().HaveCount(2));
            loads[1].State.SortDefinitions.Should().ContainSingle().Which.Descending.Should().BeFalse();
            sortChanges.Should().Be(1);

            loads[1].Result.SetResult(new GridData<string> { Items = ["Apple Pie", "Pancakes"], TotalItems = 2 });
            await sorting.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
            loads[0].Result.SetResult(new GridData<string> { Items = ["Pancakes", "Apple Pie"], TotalItems = 2 });
            await dataGrid.InvokeAsync(() => loads[0].Result.Task);

            dataGrid.FindAll("tbody td").Select(cell => cell.TextContent.Trim()).Should().Equal("Apple Pie", "Pancakes");
            dataGrid.Instance.Loading.Should().BeFalse();
        }

        /// <summary>
        /// Removing the initial sort while the first ServerData load runs asks for unsorted rows.
        /// </summary>
        [Test]
        public async Task DataGridServerData_RemoveSortDuringFirstLoad_LoadsUnsortedRows()
        {
            var firstLoad = new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.ServerData, (state, _) => state.SortDefinitions.Count > 0
                    ? firstLoad.Task
                    : Task.FromResult(new GridData<string> { Items = ["Pancakes", "Apple Pie"], TotalItems = 2 }))
                .Add(x => x.Columns, RecipeColumn(SortDirection.Ascending)));
            dataGrid.Instance.ServerItems.Should().BeEmpty();

            await dataGrid.Find("th .sortable-column-header").ClickAsync(new MouseEventArgs { AltKey = true });

            dataGrid.Instance.ServerItems.Should().Equal("Pancakes", "Apple Pie");
        }

        /// <summary>
        /// A page or page size picked in the pager while the first ServerData load runs is loaded, and the grid then works normally even when that first load never ends.
        /// </summary>
        [Test]
        public async Task DataGridServerData_PagingDuringFirstLoad_LoadsThatPage([Values] bool changePageSize)
        {
            var requests = new List<(int Page, int PageSize)>();
            var dataGrid = Context.Render<MudDataGrid<int>>(parameters => parameters
                .Add(x => x.CurrentPage, 2)
                .Add(x => x.ServerData, (state, _) =>
                {
                    requests.Add((state.Page, state.PageSize));
                    return requests.Count == 1
                        ? new TaskCompletionSource<GridData<int>>(TaskCreationOptions.RunContinuationsAsynchronously).Task
                        : Task.FromResult(new GridData<int> { Items = Enumerable.Range(state.Page * state.PageSize, state.PageSize), TotalItems = 100 });
                })
                .Add(x => x.PagerContent, builder =>
                {
                    builder.OpenComponent<MudDataGridPager<int>>(0);
                    builder.CloseComponent();
                }));
            await dataGrid.WaitForAssertionAsync(() => requests.Should().Equal((2, 10)));

            if (changePageSize)
                await dataGrid.InvokeAsync(() => dataGrid.FindComponent<MudSelect<int>>().Instance.ValueChanged.InvokeAsync(25));
            else
                await dataGrid.Find("button[aria-label='Previous page']").ClickAsync();

            var expected = changePageSize ? (Page: 0, PageSize: 25) : (Page: 1, PageSize: 10);
            requests.Should().Equal((2, 10), expected);
            dataGrid.Instance.ServerItems.Should().Equal(Enumerable.Range(expected.Page * expected.PageSize, expected.PageSize));
            dataGrid.Instance.Loading.Should().BeFalse();

            await dataGrid.InvokeAsync(() => dataGrid.Instance.NavigateTo(Page.Next));
            requests.Should().Equal((2, 10), expected, (expected.Page + 1, expected.PageSize));
        }

        /// <summary>
        /// Sorting while the first VirtualizeServerData load runs asks for sorted rows.
        /// </summary>
        [Test]
        public async Task DataGridVirtualizeServerData_SortDuringFirstLoad_LoadsSortedRows([Values] bool virtualize)
        {
            var firstLoad = new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.Virtualize, virtualize)
                .Add(x => x.VirtualizeServerData, (state, _) => state.SortDefinitions.Count == 0
                    ? firstLoad.Task
                    : Task.FromResult(new GridData<string> { Items = ["Apple Pie", "Pancakes"], TotalItems = 2 }))
                .Add(x => x.Columns, RecipeColumn()));

            await dataGrid.Find("th .sortable-column-header").ClickAsync();

            await dataGrid.WaitForAssertionAsync(() => dataGrid.Instance.ServerItems.Should().Equal("Apple Pie", "Pancakes"));
        }

        /// <summary>
        /// Opening with an initial sort and a pager that only shows once the total is known asks ServerData for the rows once.
        /// </summary>
        [Test]
        public async Task DataGridServerData_PagerShownWithFirstRows_LoadsOnce()
        {
            var requests = new List<GridState<string>>();
            var firstLoad = new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.ServerData, (state, _) =>
                {
                    requests.Add(state);
                    return firstLoad.Task;
                })
                .Add(x => x.Columns, RecipeColumn(SortDirection.Ascending))
                .Add(x => x.PagerContent, builder =>
                {
                    if (!firstLoad.Task.IsCompleted)
                        return;

                    builder.OpenComponent<MudDataGridPager<string>>(0);
                    builder.CloseComponent();
                }));

            firstLoad.SetResult(new GridData<string> { Items = ["Apple Pie", "Pancakes"], TotalItems = 20 });
            await dataGrid.WaitForAssertionAsync(() => dataGrid.FindAll(".mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-10 of 20"));

            requests.Should().ContainSingle().Which.SortDefinitions.Should().ContainSingle();
        }

        /// <summary>
        /// An app that sets the saved sort before it answers the first ServerData request isn't kept waiting for that request.
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task DataGridServerData_SetSortDuringFirstLoad_DoesNotWaitForTheLoad()
        {
            var requests = 0;
            var restored = new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.ServerData, (_, _) =>
                {
                    requests++;
                    return restored.Task;
                })
                .Add(x => x.Columns, RecipeColumn()));
            await dataGrid.WaitForAssertionAsync(() => requests.Should().Be(1));

            var sorting = dataGrid.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Ascending, x => x));
            await sorting.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            requests.Should().Be(1);
        }

        /// <summary>
        /// A sortable column for a grid of recipe names.
        /// </summary>
        private static RenderFragment RecipeColumn(SortDirection initialDirection = SortDirection.None) => builder =>
        {
            builder.OpenComponent<PropertyColumn<string, string>>(0);
            builder.AddAttribute(1, nameof(PropertyColumn<string, string>.Property), (Expression<Func<string, string>>)(x => x));
            builder.AddAttribute(2, nameof(PropertyColumn<string, string>.InitialDirection), initialDirection);
            builder.CloseComponent();
        };

        /// <summary>
        /// Disposing the grid cancels a ServerData load that is still running.
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task DataGridServerData_Dispose_CancelsPendingLoad()
        {
            var token = CancellationToken.None;
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.ServerData, (_, cancellationToken) =>
                {
                    token = cancellationToken;
                    return new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously).Task;
                }));
            await dataGrid.WaitForAssertionAsync(() => token.CanBeCanceled.Should().BeTrue());

            await dataGrid.InvokeAsync(dataGrid.Instance.Dispose);

            token.IsCancellationRequested.Should().BeTrue();
        }

        /// <summary>
        /// A VirtualizeServerData load that runs before any rows render, ignores its token and finishes after a newer load does not replace the newer load's data (#13943).
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task DataGridVirtualizeServerData_OlderLoadFinishingLast_DoesNotReplaceNewerData()
        {
            var loads = new List<TaskCompletionSource<GridData<string>>>();
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.VirtualizeServerData, (_, _) =>
                {
                    var load = new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
                    loads.Add(load);
                    return load.Task;
                }));
            await dataGrid.WaitForAssertionAsync(() => loads.Should().HaveCount(1));

            var reload = dataGrid.InvokeAsync(() => dataGrid.Instance.ReloadServerData());
            await dataGrid.WaitForAssertionAsync(() => loads.Should().HaveCount(2));

            loads[1].SetResult(new GridData<string> { Items = ["Apple Pie"], TotalItems = 1 });
            await reload.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
            dataGrid.Instance.ServerItems.Should().Equal("Apple Pie");

            loads[0].SetResult(new GridData<string> { Items = ["Apple", "Apple Cider", "Apple Pie"], TotalItems = 3 });
            await dataGrid.InvokeAsync(() => loads[0].Task);

            dataGrid.Instance.ServerItems.Should().Equal("Apple Pie");
            dataGrid.Instance.Loading.Should().BeFalse();
        }

        /// <summary>
        /// A virtualized VirtualizeServerData request that ignores its token and finishes after a newer one does not replace the rows that select all uses.
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task DataGridVirtualizeServerData_OlderVirtualizedRequestFinishingLast_DoesNotChangeSelectAll()
        {
            var requests = new List<TaskCompletionSource<GridData<string>>>();
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.Virtualize, true)
                .Add(x => x.MultiSelection, true)
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<SelectColumn<string>>(0);
                    builder.CloseComponent();
                })
                .Add(x => x.VirtualizeServerData, (_, _) =>
                {
                    var request = new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
                    requests.Add(request);
                    return request.Task;
                }));

            // Virtualize requests rows again once it has measured the viewport, which cancels the grid's own first request.
            await dataGrid.WaitForAssertionAsync(() => requests.Should().HaveCount(2));

            requests[1].SetResult(new GridData<string> { Items = ["Apple Pie"], TotalItems = 1 });
            await dataGrid.InvokeAsync(() => requests[1].Task);
            requests[0].SetResult(new GridData<string> { Items = ["Apple", "Apple Cider", "Apple Pie"], TotalItems = 3 });
            await dataGrid.InvokeAsync(() => requests[0].Task);

            await dataGrid.Find("thead input[type=checkbox]").ChangeAsync(true);

            dataGrid.Instance.Selection.Should().Equal("Apple Pie");
            dataGrid.Instance.GetFilteredItemsCount().Should().Be(1);
        }

        /// <summary>
        /// A cancelled VirtualizeServerData request that finishes before the newer one still gives the grid its total, so a first load can show it.
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task DataGridVirtualizeServerData_CancelledVirtualizedRequestFinishingFirst_ShowsItsTotal()
        {
            var requests = new List<TaskCompletionSource<GridData<string>>>();
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.Virtualize, true)
                .Add(x => x.VirtualizeServerData, (_, _) =>
                {
                    var request = new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
                    requests.Add(request);
                    return request.Task;
                }));

            // Virtualize requests rows again once it has measured the viewport, which cancels the grid's own first request.
            await dataGrid.WaitForAssertionAsync(() => requests.Should().HaveCount(2));

            requests[0].SetResult(new GridData<string> { Items = ["Apple"], TotalItems = 3 });
            await dataGrid.InvokeAsync(() => requests[0].Task);
            dataGrid.Instance.GetFilteredItemsCount().Should().Be(3);

            requests[1].SetResult(new GridData<string> { Items = ["Apple Pie"], TotalItems = 1 });
            await dataGrid.InvokeAsync(() => requests[1].Task);
            dataGrid.Instance.GetFilteredItemsCount().Should().Be(1);
            dataGrid.Instance.ServerItems.Should().Equal("Apple Pie");
        }

        /// <summary>
        /// A VirtualizeServerData load that runs before any rows render and is cancelled by a newer load ends quietly instead of throwing (#13943).
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task DataGridVirtualizeServerData_CancelledLoad_DoesNotThrow()
        {
            var loads = 0;
            var firstLoad = new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.VirtualizeServerData, (_, token) =>
                {
                    loads++;

                    // Rendered rows would route later loads through MudVirtualize, so the first load stays pending.
                    if (loads == 1)
                        return firstLoad.Task;

                    if (loads > 2)
                        return Task.FromResult(new GridData<string> { Items = ["Apple Pie"], TotalItems = 1 });

                    var pending = new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
                    token.Register(() => pending.TrySetCanceled(token));
                    return pending.Task;
                }));
            await dataGrid.WaitForAssertionAsync(() => loads.Should().Be(1));

            var cancelled = dataGrid.InvokeAsync(() => dataGrid.Instance.ReloadServerData());
            await dataGrid.WaitForAssertionAsync(() => loads.Should().Be(2));
            await dataGrid.InvokeAsync(() => dataGrid.Instance.ReloadServerData());

            Func<Task> awaitCancelled = () => cancelled.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
            await awaitCancelled.Should().NotThrowAsync();
            dataGrid.Instance.ServerItems.Should().Equal("Apple Pie");
            dataGrid.Instance.Loading.Should().BeFalse();
        }

        /// <summary>
        /// A ServerData load that finds its page out of range keeps the grid loading, without the empty message, until the first page it resets to has loaded.
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task DataGridServerData_PageReset_StaysLoadingUntilFirstPageLoads()
        {
            var requestedPages = new List<int>();
            var firstPage = new TaskCompletionSource<GridData<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.ServerData, (state, _) =>
                {
                    requestedPages.Add(state.Page);
                    return requestedPages.Count switch
                    {
                        // The data shrinks to 15 recipes, so page 2 no longer exists.
                        3 => Task.FromResult(new GridData<string> { Items = [], TotalItems = 15 }),
                        4 => firstPage.Task,
                        _ => Task.FromResult(RecipePage(state.Page, 30)),
                    };
                })
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<string, string>>(0);
                    builder.AddAttribute(1, nameof(PropertyColumn<string, string>.Property), (Expression<Func<string, string>>)(x => x));
                    builder.CloseComponent();
                })
                .Add(x => x.NoRecordsContent, builder => builder.AddContent(0, "No recipes found"))
                .Add(x => x.PagerContent, builder =>
                {
                    builder.OpenComponent<MudDataGridPager<string>>(0);
                    builder.AddAttribute(1, nameof(MudDataGridPager<string>.PageSizeSelector), false);
                    builder.CloseComponent();
                }));
            await dataGrid.WaitForAssertionAsync(() => RowTexts().Should().HaveCount(10));
            await dataGrid.InvokeAsync(() => dataGrid.Instance.NavigateTo(Page.Last));
            RowTexts().First().Should().Be("Recipe 21");

            await dataGrid.InvokeAsync(() => dataGrid.Instance.ReloadServerData());

            requestedPages.Should().Equal(0, 2, 2, 0);
            dataGrid.Instance.CurrentPage.Should().Be(0);
            dataGrid.Instance.Loading.Should().BeTrue();
            dataGrid.FindAll(".mud-table-loading-progress").Should().ContainSingle();
            RowTexts().Should().BeEmpty();
            dataGrid.Markup.Should().NotContain("No recipes found");

            firstPage.SetResult(RecipePage(0, 15));
            await dataGrid.WaitForAssertionAsync(() => RowTexts().Should().HaveCount(10));

            RowTexts().First().Should().Be("Recipe 1");
            dataGrid.Find(".mud-table-pagination-caption").TextContent.Trim().Should().Be("1-10 of 15");
            dataGrid.Instance.Loading.Should().BeFalse();
            dataGrid.FindAll(".mud-table-loading-progress").Should().BeEmpty();
            requestedPages.Should().Equal(0, 2, 2, 0);

            IEnumerable<string> RowTexts() => dataGrid.FindAll("tbody tr.mud-table-row").Select(row => row.TextContent.Trim());

            static GridData<string> RecipePage(int page, int totalItems) => new()
            {
                Items = Enumerable.Range((page * 10) + 1, Math.Min(10, totalItems - (page * 10))).Select(i => $"Recipe {i}").ToList(),
                TotalItems = totalItems,
            };
        }

        [Test]
        public async Task DataGridPagination()
        {
            var comp = Context.Render<DataGridPaginationTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridPaginationTest.Item>>();
            // check that the page size dropdown is shown
            comp.FindComponents<MudSelect<int>>().Count.Should().Be(1);

            dataGrid.FindAll(".mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-10 of 20");

            // test that we are on the first page of results
            dataGrid.Find(".mud-table-body td").TextContent.Trim().Should().Be("0");

            // click to go to the next page
            await dataGrid.FindAll(".mud-table-pagination-actions button")[2].ClickAsync();

            // test that we are on the second page of results
            dataGrid.Find(".mud-table-body td").TextContent.Trim().Should().Be("10");
            dataGrid.Instance.RowsPerPage.Should().Be(10);

            // set rows per page programmatically
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetRowsPerPageAsync(4));
            dataGrid.Instance.RowsPerPage.Should().Be(4);

            // navigate to the last page programmatically
            await comp.InvokeAsync(() => dataGrid.Instance.NavigateTo(Page.Last));
            dataGrid.Instance.CurrentPage.Should().Be(4);

            // navigate to the previous page programmatically
            await comp.InvokeAsync(() => dataGrid.Instance.NavigateTo(Page.Previous));
            dataGrid.Instance.CurrentPage.Should().Be(3);

            // navigate back to the first page programmatically
            await comp.InvokeAsync(() => dataGrid.Instance.NavigateTo(Page.First));
            dataGrid.Instance.CurrentPage.Should().Be(0);
        }

        [Test]
        public void DataGridPaginationShouldFormatNumbersWithCommas()
        {
            var comp = Context.Render<DataGridPaginationFormattingTest>();

            comp.FindAll(".mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-10 of 1,000");
        }

        [Test]
        public void DataGridPaginationShouldRespectCustomFormatWithSingleTag()
        {
            var comp = Context.Render<DataGridPaginationCustomFormatTest>();

            comp.FindAll(".mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("Total: 1,000");
        }

        [Test]
        public void DataGridPaginationShouldUseGridCultureForFormatting()
        {
            // de-DE uses "." as a thousands separator, so 1000 is formatted as "1.000"
            var comp = Context.Render<DataGridPaginationCultureTest>();

            comp.FindAll(".mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-10 of 1.000");
        }

        [Test]
        public void DataGridPaginationPageSizeDropDown()
        {
            var comp = Context.Render<DataGridPaginationTest>(self => self.Add(x => x.PageSizeDropDown, false));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridPaginationTest.Item>>();
            dataGrid.FindAll(".mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-10 of 20");

            // test that we are on the first page of results
            dataGrid.Find(".mud-table-body td").TextContent.Trim().Should().Be("0");

            // page size drop-down is not shown
            comp.FindComponents<MudSelect<string>>().Should().BeEmpty();
        }

        /// <summary>
        /// With ScrollToTopOnPageChange, changing the page or the rows per page scrolls the grid's container to its top (#11212).
        /// </summary>
        [Test]
        public async Task DataGridScrollToTopOnPageChange()
        {
            var comp = Context.Render<DataGridPaginationTest>(self => self.Add(x => x.ScrollToTopOnPageChange, true));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridPaginationTest.Item>>();

            // The first render doesn't scroll.
            ResetScrollTopCalls().Should().BeEmpty();

            // Next page.
            await dataGrid.FindAll(".mud-table-pagination-actions button")[2].ClickAsync();
            dataGrid.Find(".mud-table-body td").TextContent.Trim().Should().Be("10");
            ResetScrollTopCalls().Should().ContainSingle()
                .Which.Arguments[0].Should().BeOfType<ElementReference>()
                .Which.Id.Should().NotBeNullOrEmpty();

            // Programmatic navigation.
            await comp.InvokeAsync(() => dataGrid.Instance.NavigateTo(Page.First));
            ResetScrollTopCalls().Should().HaveCount(2);

            // Rows per page.
            await comp.InvokeAsync(() => dataGrid.Instance.SetRowsPerPageAsync(4));
            ResetScrollTopCalls().Should().HaveCount(3);

            // A render without a page change doesn't scroll.
            comp.Render();
            ResetScrollTopCalls().Should().HaveCount(3);

            // Only the vertical position is reset: scrollTo, which also sets the horizontal position, isn't used.
            Context.JSInterop.Invocations.Should().NotContain(x => x.Identifier == "mudScrollManager.scrollTo");
        }

        /// <summary>
        /// With ServerData, the scroll waits for the render that shows the loaded page, not the loading render of the old rows.
        /// </summary>
        [Test]
        public async Task DataGridScrollToTopOnPageChangeWaitsForServerData()
        {
            var comp = Context.Render<DataGridServerScrollToTopTest>();
            await comp.InvokeAsync(comp.Instance.Gate.SetResult);
            comp.WaitForAssertion(() => comp.Find(".mud-table-body td").TextContent.Trim().Should().Be("Item 0"));
            ResetScrollTopCalls().Should().BeEmpty();

            var gate = comp.Instance.Gate;
            await comp.FindAll(".mud-table-pagination-actions button")[2].ClickAsync();

            // The second page is still loading.
            comp.FindComponent<MudDataGrid<DataGridServerScrollToTopTest.Item>>().Instance.Loading.Should().BeTrue();
            ResetScrollTopCalls().Should().BeEmpty();

            await comp.InvokeAsync(gate.SetResult);
            comp.WaitForAssertion(() => comp.Find(".mud-table-body td").TextContent.Trim().Should().Be("Item 10"));
            ResetScrollTopCalls().Should().ContainSingle();
        }

        /// <summary>
        /// Without Items or ServerData the grid renders no container, so a page change makes no scroll call.
        /// </summary>
        [Test]
        public async Task DataGridScrollToTopOnPageChangeWithoutContainer()
        {
            var comp = Context.Render<MudDataGrid<DataGridPaginationTest.Item>>(self => self.Add(x => x.ScrollToTopOnPageChange, true));
            comp.FindAll(".mud-table-container").Should().BeEmpty();

            await comp.SetParametersAndRenderAsync(self => self.Add(x => x.CurrentPage, 1));

            comp.Instance.CurrentPage.Should().Be(1);
            ResetScrollTopCalls().Should().BeEmpty();
        }

        /// <summary>
        /// Without ScrollToTopOnPageChange, changing the page doesn't scroll the grid.
        /// </summary>
        [Test]
        public async Task DataGridDoesNotScrollToTopOnPageChangeByDefault()
        {
            var comp = Context.Render<DataGridPaginationTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridPaginationTest.Item>>();

            await dataGrid.FindAll(".mud-table-pagination-actions button")[2].ClickAsync();
            await comp.InvokeAsync(() => dataGrid.Instance.SetRowsPerPageAsync(4));

            dataGrid.Find(".mud-table-body td").TextContent.Trim().Should().Be("0");
            ResetScrollTopCalls().Should().BeEmpty();
        }

        /// <summary>
        /// Returns the calls made to the scroll manager's <c>resetScrollTop</c>, which the grid invokes to scroll its rows to the top.
        /// </summary>
        private List<Bunit.JSRuntimeInvocation> ResetScrollTopCalls()
            => Context.JSInterop.Invocations.Where(x => x.Identifier == "mudScrollManager.resetScrollTop").ToList();

        /// <summary>
        /// Tests that the "All" data grid pager option shows all items
        /// </summary>
        [Test]
        public async Task DataGridPagingAll()
        {
            var comp = Context.Render<DataGridPaginationAllItemsTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridPaginationAllItemsTest.Item>>();
            var pager = comp.FindComponent<MudSelect<int>>().Instance;

            dataGrid.FindAll(".mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-10 of 20"); //check initial value
            // change page size
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetRowsPerPageAsync(int.MaxValue));
            pager.Value.Should().Be(int.MaxValue);
            dataGrid.Instance.RowsPerPage.Should().Be(int.MaxValue);
            comp.FindAll(".mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("1-20 of 20");

            comp.FindAll(".mud-table-pagination-actions button")[0].IsDisabled().Should().Be(true); //buttons are disabled
            comp.FindAll(".mud-table-pagination-actions button")[1].IsDisabled().Should().Be(true);
            comp.FindAll(".mud-table-pagination-actions button")[2].IsDisabled().Should().Be(true);
            comp.FindAll(".mud-table-pagination-actions button")[3].IsDisabled().Should().Be(true);

            comp.FindAll(".mud-table-pagination-select")[^1].TextContent.Trim().Should().Be("All");
        }

        [Test]
        public void DataGridPaginationNoItems()
        {
            var comp = Context.Render<DataGridPaginationNoItemsTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridPaginationNoItemsTest.Item>>();
            // check that the page size dropdown is shown
            comp.FindComponents<MudSelect<int>>().Count.Should().Be(1);

            dataGrid.FindAll(".mud-table-pagination-caption")[^1].TextContent.Trim().Should().Be("0-0 of 0");
        }

        [Test]
        public void DataGridPagerInfoTextIsExcludedFromBrowserTranslation()
        {
            var comp = Context.Render<DataGridPaginationTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridPaginationTest.Item>>();

            dataGrid.FindAll(".mud-table-pagination-caption[translate='no']")[^1]
                .TextContent.Trim().Should().Be("1-10 of 20");
        }

        [Test]
        public async Task DataGridHideNavigation()
        {
            var comp = Context.Render<DataGridPaginationTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridPaginationTest.Item>>();
            var pagerContent = comp.FindComponent<MudDataGridPager<DataGridPaginationTest.Item>>();

            comp.Markup.Should().Contain("mud-table-pagination-actions");
            comp.Markup.Should().Contain("M15.41 7.41L14 6l-6 6 6 6 1.41-1.41L10.83 12z");
            comp.Markup.Should().Contain("1-10 of 20");
            await pagerContent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.ShowNavigation, false));
            comp.Markup.Should().NotContain("mud-table-pagination-actions");
            await pagerContent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.ShowPageNumber, false));
            comp.Markup.Should().NotContain("1-10 of 20");
        }

        [Test]
        public async Task DataGridRowsPerPageTwoWayBinding()
        {
            var comp = Context.Render<DataGridRowsPerPageBindingTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridRowsPerPageBindingTest.Item>>();

            // confirm that BoundRowsPerPage is equal to the initial value of 5 (See DataGridRowsPerPageBindingTest)
            comp.Instance.BoundRowsPerPage.Should().Be(5);

            // programmatically set the datagrid rowsPerPage to 10
            await dataGrid.InvokeAsync(() => dataGrid.Instance.SetRowsPerPageAsync(10));

            // confirm that BoundRowsPerPage changes when rowsPerPage is set to 10
            comp.Instance.BoundRowsPerPage.Should().Be(10);
        }

        [Test]
        public async Task DataGridInlineEdit()
        {
            var comp = Context.Render<DataGridCellEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCellEditTest.Model>>();

            dataGrid.FindAll("td input")[0].GetAttribute("value").Trim().Should().Be("John");
            dataGrid.FindAll("td input")[1].GetAttribute("value").Trim().Should().Be("45");
            dataGrid.FindAll("td input")[2].GetAttribute("value").Trim().Should().Be("Johanna");
            dataGrid.FindAll("td input")[3].GetAttribute("value").Trim().Should().Be("23");
            dataGrid.FindAll("td input")[4].GetAttribute("value").Trim().Should().Be("Steve");
            dataGrid.FindAll("td input")[5].GetAttribute("value").Trim().Should().Be("32");
            await dataGrid.FindAll(".mud-table-body tr td input")[0].ChangeAsync("Jonathan");
            await dataGrid.FindAll(".mud-table-body tr td input")[1].ChangeAsync(52d);
            dataGrid.FindAll(".mud-table-body tr td input")[0].GetAttribute("value").Trim().Should().Be("Jonathan");
            dataGrid.FindAll(".mud-table-body tr td input")[1].GetAttribute("value").Trim().Should().Be("52");

            var name = dataGrid.Instance.Items.First().Name;
            var age = dataGrid.Instance.Items.First().Age;
            name.Should().Be("Jonathan");
            age.Should().Be(52);
        }

        /// <summary>
        /// Cell edit mode already cascades the grid validator once per row, so it must not add another
        /// cascading component around every editable cell (#11860).
        /// </summary>
        [Test]
        public void DataGridCellEditCascadesValidatorOncePerRow()
        {
            var comp = Context.Render<DataGridCellEditTest>();
            var rowCount = comp.FindAll(".mud-table-body tr").Count;

            comp.FindComponents<CascadingValue<IForm>>()
                .Should().HaveCount(rowCount, "per-cell validator cascades multiply component diff work in large editable grids");
        }

        [Test]
        public async Task DataGridInlineEditWithNullableChange()
        {
            var comp = Context.Render<DataGridCellEditWithNullableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCellEditWithNullableTest.Model>>();

            // try setting a value to null
            await dataGrid.FindAll("td input")[1].ChangeAsync("");
            dataGrid.Instance.Items.First().Age.Should().Be(null);

            // try setting the value back to something not null
            await dataGrid.FindAll("td input")[1].ChangeAsync("15");
            dataGrid.Instance.Items.First().Age.Should().Be(15);
        }

        [Test]
        public async Task DataGridInlineEditWithNullable()
        {
            var comp = Context.Render<DataGridCellEditWithNullableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCellEditWithNullableTest.Model>>();

            dataGrid.FindAll("td input")[0].GetAttribute("value").Trim().Should().Be("John");
            dataGrid.FindAll("td input")[1].GetAttribute("value").Trim().Should().Be("45");
            dataGrid.FindAll("td input")[2].GetAttribute("value").Trim().Should().Be("Johanna");
            dataGrid.FindAll("td input")[3].GetAttribute("value").Trim().Should().Be("23");
            dataGrid.FindAll("td input")[4].GetAttribute("value").Trim().Should().Be("Steve");
            dataGrid.FindAll("td input")[5].GetAttribute("value").Should().BeNull();
            await dataGrid.FindAll(".mud-table-body tr td input")[0].ChangeAsync("Jonathan");
            await dataGrid.FindAll(".mud-table-body tr td input")[1].ChangeAsync(52);
            dataGrid.FindAll(".mud-table-body tr td input")[0].GetAttribute("value").Trim().Should().Be("Jonathan");
            dataGrid.FindAll(".mud-table-body tr td input")[1].GetAttribute("value").Trim().Should().Be("52");

            var name = dataGrid.Instance.Items.First().Name;
            var age = dataGrid.Instance.Items.First().Age;
            name.Should().Be("Jonathan");
            age.Should().Be(52);
        }

        [Test]
        public async Task DataGridInlineEditWithTemplate()
        {
            var comp = Context.Render<DataGridCellEditWithTemplateTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCellEditWithTemplateTest.Model>>();

            dataGrid.FindAll("td input")[0].GetAttribute("value").Trim().Should().Be("John");
            dataGrid.FindAll("td input")[1].GetAttribute("value").Trim().Should().Be("45");
            dataGrid.FindAll("td input")[2].HasAttribute("checked").Should().Be(false);
            dataGrid.FindAll("td input")[3].GetAttribute("value").Trim().Should().Be("Johanna");
            dataGrid.FindAll("td input")[4].GetAttribute("value").Trim().Should().Be("23");
            dataGrid.FindAll("td input")[5].HasAttribute("checked").Should().Be(true);
            dataGrid.FindAll("td input")[6].GetAttribute("value").Trim().Should().Be("Steve");
            dataGrid.FindAll("td input")[7].GetAttribute("value").Trim().Should().Be("32");
            dataGrid.FindAll("td input")[8].HasAttribute("value").Should().Be(false);
            await dataGrid.FindAll("td input")[0].ChangeAsync("Jonathan");
            await dataGrid.FindAll("td input")[1].ChangeAsync(52d);
            await dataGrid.FindAll("td input")[2].ChangeAsync(true);
            dataGrid.FindAll("td input")[0].GetAttribute("value").Trim().Should().Be("Jonathan");
            dataGrid.FindAll("td input")[1].GetAttribute("value").Trim().Should().Be("52");
            dataGrid.FindAll("td input")[2].HasAttribute("checked").Should().Be(true);

            var name = dataGrid.Instance.Items.First().Name;
            var age = dataGrid.Instance.Items.First().Age;
            var hired = dataGrid.Instance.Items.First().Hired;
            name.Should().Be("Jonathan");
            age.Should().Be(52);
            hired.Should().Be(true);
        }

        /// <summary>
        /// In cell edit mode, calling <c>Actions.CommitEditingItemAsync</c> after a <see cref="MudSelect{T}"/> in an <c>EditTemplate</c> changes the item raises the committed callbacks (#8782, #6910).
        /// </summary>
        [Test]
        public async Task DataGridCellEditTemplate_CommitAction_CommitsAfterSelectChange()
        {
            var comp = Context.Render<DataGridCellEditTemplateCommitTest>();
            var selects = comp.FindComponents<MudSelect<string>>().Where(x => x.Instance.Class == "committing-select").ToList();
            selects.Should().HaveCount(2);

            await comp.InvokeAsync(() => selects[1].Instance.ValueChanged.InvokeAsync("QA"));

            var grid = comp.FindComponent<MudDataGrid<DataGridCellEditTemplateCommitTest.Model>>();
            grid.Instance.Items.ElementAt(1).Position.Should().Be("QA");
            grid.Instance.Items.ElementAt(0).Position.Should().Be("Dev");
            // The handler sees the new value, because the commit runs after the binding has updated the item.
            comp.Instance.CommittedItemChangesCalls.Should().Equal(("Johanna", "QA"));
            comp.Instance.CommittedItemChangedCount.Should().Be(1);
        }

        /// <summary>
        /// An <c>EditTemplate</c> that does not call the commit action keeps its existing behavior of updating the item without raising the committed callbacks.
        /// </summary>
        [Test]
        public async Task DataGridCellEditTemplate_WithoutCommitAction_DoesNotCommit()
        {
            var comp = Context.Render<DataGridCellEditTemplateCommitTest>();
            var selects = comp.FindComponents<MudSelect<string>>().Where(x => x.Instance.Class == "plain-select").ToList();
            selects.Should().HaveCount(2);

            await comp.InvokeAsync(() => selects[0].Instance.ValueChanged.InvokeAsync("Blue"));

            var grid = comp.FindComponent<MudDataGrid<DataGridCellEditTemplateCommitTest.Model>>();
            grid.Instance.Items.ElementAt(0).Team.Should().Be("Blue");
            comp.Instance.CommittedItemChangesCalls.Should().BeEmpty();
            comp.Instance.CommittedItemChangedCount.Should().Be(0);
        }

        [Test]
        public async Task DataGridDialogEdit()
        {
            var comp = Context.Render<DataGridFormEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFormEditTest.Model>>();

            //verify values before opening dialog
            dataGrid.FindAll("td")[0].Html().Trim().Should().Be("John");
            dataGrid.FindAll("td")[1].Html().Trim().Should().Be("45");
            dataGrid.FindAll("td")[2].Html().Trim().Should().Be("snakex64");
            dataGrid.FindAll("td")[3].Html().Trim().Should().Be("Johanna");
            dataGrid.FindAll("td")[4].Html().Trim().Should().Be("23");
            dataGrid.FindAll("td")[5].Html().Trim().Should().Be("snakex64");
            dataGrid.FindAll("td")[6].Html().Trim().Should().Be("Steve");
            dataGrid.FindAll("td")[7].Html().Trim().Should().Be("32");
            dataGrid.FindAll("td")[8].Html().Trim().Should().Be("snakex64");

            //open edit dialog
            await dataGrid.FindAll("tbody tr")[1].ClickAsync();
            //No close button
            comp.FindAll("button[aria-label=\"Close dialog\"]").Should().BeEmpty();
            //edit data
            await comp.FindAll("div input")[0].ChangeAsync("Galadriel");
            await comp.FindAll("div input")[1].ChangeAsync(1);

            await comp.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();

            //verify values after saving dialog
            dataGrid.FindAll("td")[0].Html().Trim().Should().Be("John");
            dataGrid.FindAll("td")[1].Html().Trim().Should().Be("45");
            dataGrid.FindAll("td")[2].Html().Trim().Should().Be("snakex64");
            dataGrid.FindAll("td")[3].Html().Trim().Should().Be("Galadriel");
            dataGrid.FindAll("td")[4].Html().Trim().Should().Be("1");
            dataGrid.FindAll("td")[5].Html().Trim().Should().Be("snakex64");
            dataGrid.FindAll("td")[6].Html().Trim().Should().Be("Steve");
            dataGrid.FindAll("td")[7].Html().Trim().Should().Be("32");
            dataGrid.FindAll("td")[8].Html().Trim().Should().Be("snakex64");

            //if no crash occurs, we know the datagrid is properly filtering out the GetOnly property when calling set
        }

        /// <summary>
        /// Unparsable text in the form edit dialog's int editor keeps its conversion error and blocks Save, although the grid stores 0 for the failed value.
        /// </summary>
        [Test]
        public async Task DataGridFormEdit_UnparsableNumber_KeepsErrorAndBlocksSave()
        {
            var comp = Context.Render<DataGridFormEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFormEditTest.Model>>();

            await dataGrid.FindAll("tbody tr")[0].ClickAsync();
            await comp.FindAll(".mud-dialog input")[1].ChangeAsync(new ChangeEventArgs { Value = "1..2" });

            comp.FindAll(".mud-dialog input")[1].GetAttribute("aria-invalid").Should().Be("true");

            await comp.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();

            comp.FindAll("div.mud-dialog").Should().ContainSingle();
            dataGrid.Instance.Items.First().Age.Should().Be(45);
        }

        /// <summary>
        /// Closing the form edit dialog by clicking outside it raises CanceledEditingItem and ends the edit (#12856).
        /// </summary>
        [Test]
        public async Task DataGridFormEdit_BackdropClick_RaisesCanceledEditingItem()
        {
            var canceled = new List<DataGridFormEditTest.Model>();
            var committed = new List<DataGridFormEditTest.Model>();
            var provider = Context.Render<MudDialogProvider>();
            var dataGrid = RenderFormEditGrid(canceled, committed);

            await dataGrid.FindAll("tbody tr")[1].ClickAsync();
            await provider.Find(".mud-overlay").ClickAsync();

            provider.FindAll("div.mud-dialog").Should().BeEmpty();
            // The inline dialog reports an outside close from a continuation of the dialog result, so wait for the grid's render.
            await dataGrid.WaitForAssertionAsync(() => canceled.Select(x => x.Name).Should().Equal("Johanna"));
            committed.Should().BeEmpty();
            dataGrid.Instance._editingItem.Should().BeNull();
            dataGrid.Instance._isEditFormOpen.Should().BeFalse();
        }

        /// <summary>
        /// Closing the form edit dialog with Escape raises CanceledEditingItem (#12856).
        /// </summary>
        [Test]
        public async Task DataGridFormEdit_EscapeKey_RaisesCanceledEditingItem()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var canceled = new List<DataGridFormEditTest.Model>();
            var provider = Context.Render<MudDialogProvider>();
            var dataGrid = RenderFormEditGrid(canceled, [], new DialogOptions { CloseOnEscapeKey = true });

            await dataGrid.FindAll("tbody tr")[0].ClickAsync();
            var container = provider.FindComponent<MudDialogContainer>().Instance;
            await provider.InvokeAsync(() => keyInterceptorService.OnKeyDown(container.ElementId, new KeyboardEventArgs { Key = "Escape", Type = "keydown" }));

            provider.FindAll("div.mud-dialog").Should().BeEmpty();
            await dataGrid.WaitForAssertionAsync(() => canceled.Select(x => x.Name).Should().Equal("John"));
        }

        /// <summary>
        /// The form edit dialog's Save and Cancel buttons raise CanceledEditingItem only for Cancel, and only once.
        /// </summary>
        [Test]
        public async Task DataGridFormEdit_SaveAndCancelButtons_RaiseCanceledEditingItemOnce()
        {
            var canceled = new List<DataGridFormEditTest.Model>();
            var committed = new List<DataGridFormEditTest.Model>();
            var provider = Context.Render<MudDialogProvider>();
            var dataGrid = RenderFormEditGrid(canceled, committed);

            await dataGrid.FindAll("tbody tr")[0].ClickAsync();
            await provider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();

            provider.FindAll("div.mud-dialog").Should().BeEmpty();
            committed.Select(x => x.Name).Should().Equal("John");
            canceled.Should().BeEmpty();

            await dataGrid.FindAll("tbody tr")[1].ClickAsync();
            await provider.Find(".mud-dialog-actions .mud-button-filled-default").ClickAsync();

            provider.FindAll("div.mud-dialog").Should().BeEmpty();
            canceled.Select(x => x.Name).Should().Equal("Johanna");
            committed.Should().HaveCount(1);
        }

        /// <summary>
        /// Clicking Save again while the form is being saved doesn't save the item twice.
        /// </summary>
        [Test]
        public async Task DataGridFormEdit_SaveAgainWhileSaving_SavesOnce()
        {
            var committed = new List<DataGridFormEditTest.Model>();
            var saves = new List<string>();
            var saving = new TaskCompletionSource<DataGridEditFormAction>(TaskCreationOptions.RunContinuationsAsynchronously);
            var provider = Context.Render<MudDialogProvider>();
            var dataGrid = RenderFormEditGrid([], committed, save: item =>
            {
                saves.Add(item.Name);
                return saving.Task;
            });

            await dataGrid.FindAll("tbody tr")[0].ClickAsync();
            await provider.Find(".mud-dialog input").ChangeAsync("Jane");
            var firstClick = provider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();
            var secondClick = provider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();
            saving.SetResult(DataGridEditFormAction.Close);
            await Task.WhenAll(firstClick, secondClick);

            saves.Should().Equal("Jane");
            committed.Select(x => x.Name).Should().Equal("Jane");
            dataGrid.FindAll("tbody td").Select(x => x.TextContent.Trim()).Should().Equal("Jane", "Johanna");
            provider.FindAll("div.mud-dialog").Should().BeEmpty();
        }

        /// <summary>
        /// A save that finishes after the form was closed with Cancel or a backdrop click still updates the row.
        /// </summary>
        [TestCase(".mud-dialog-actions .mud-button-filled-default")]
        [TestCase(".mud-overlay")]
        public async Task DataGridFormEdit_CancelWhileSaving_UpdatesRow(string cancelSelector)
        {
            var canceled = new List<DataGridFormEditTest.Model>();
            var committed = new List<DataGridFormEditTest.Model>();
            var saving = new TaskCompletionSource<DataGridEditFormAction>(TaskCreationOptions.RunContinuationsAsynchronously);
            var provider = Context.Render<MudDialogProvider>();
            var dataGrid = RenderFormEditGrid(canceled, committed, save: _ => saving.Task);

            await dataGrid.FindAll("tbody tr")[0].ClickAsync();
            await provider.Find(".mud-dialog input").ChangeAsync("Jane");
            var save = provider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();
            await provider.Find(cancelSelector).ClickAsync();
            await dataGrid.WaitForAssertionAsync(() => canceled.Should().ContainSingle());
            dataGrid.FindAll("tbody td").Select(x => x.TextContent.Trim()).Should().Equal("John", "Johanna");
            saving.SetResult(DataGridEditFormAction.Close);
            await save;

            committed.Select(x => x.Name).Should().Equal("Jane");
            dataGrid.FindAll("tbody td").Select(x => x.TextContent.Trim()).Should().Equal("Jane", "Johanna");
            provider.FindAll("div.mud-dialog").Should().BeEmpty();
        }

        /// <summary>
        /// A save that finishes while another row is being edited updates its own row and leaves the other edit open.
        /// </summary>
        [Test]
        public async Task DataGridFormEdit_EditAnotherRowWhileSaving_KeepsBothEditsApart()
        {
            var saves = new List<string>();
            var firstSaving = new TaskCompletionSource<DataGridEditFormAction>(TaskCreationOptions.RunContinuationsAsynchronously);
            var secondSaving = new TaskCompletionSource<DataGridEditFormAction>(TaskCreationOptions.RunContinuationsAsynchronously);
            var provider = Context.Render<MudDialogProvider>();
            var dataGrid = RenderFormEditGrid([], [], save: item =>
            {
                saves.Add(item.Name);
                return item.Name == "Jane" ? firstSaving.Task : secondSaving.Task;
            });

            await dataGrid.FindAll("tbody tr")[0].ClickAsync();
            await provider.Find(".mud-dialog input").ChangeAsync("Jane");
            var firstSave = provider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();
            await provider.Find(".mud-dialog-actions .mud-button-filled-default").ClickAsync();

            await dataGrid.FindAll("tbody tr")[1].ClickAsync();
            await provider.Find(".mud-dialog input").ChangeAsync("Joan");
            var secondSave = provider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();
            firstSaving.SetResult(DataGridEditFormAction.Close);
            await firstSave;

            dataGrid.FindAll("tbody td").Select(x => x.TextContent.Trim()).Should().Equal("Jane", "Johanna");
            provider.Find(".mud-dialog input").GetAttribute("value").Should().Be("Joan");

            // The second row is still being saved, so Save is still ignored.
            var ignoredClick = provider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();
            secondSaving.SetResult(DataGridEditFormAction.Close);
            await Task.WhenAll(secondSave, ignoredClick);

            saves.Should().Equal("Jane", "Joan");
            dataGrid.FindAll("tbody td").Select(x => x.TextContent.Trim()).Should().Equal("Jane", "Joan");
            provider.FindAll("div.mud-dialog").Should().BeEmpty();
        }

        /// <summary>
        /// Save works again after a save that kept the form open or failed.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public async Task DataGridFormEdit_SaveAgainAfterUnsuccessfulSave_UpdatesRow(bool throws)
        {
            var results = new Queue<Task<DataGridEditFormAction>>([
                throws ? Task.FromException<DataGridEditFormAction>(new InvalidOperationException("Offline")) : Task.FromResult(DataGridEditFormAction.KeepOpen),
                Task.FromResult(DataGridEditFormAction.Close)
            ]);
            var provider = Context.Render<MudDialogProvider>();
            var dataGrid = RenderFormEditGrid([], [], save: _ => results.Dequeue());

            await dataGrid.FindAll("tbody tr")[0].ClickAsync();
            await provider.Find(".mud-dialog input").ChangeAsync("Jane");
            var firstSave = () => provider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();
            if (throws)
            {
                await firstSave.Should().ThrowAsync<InvalidOperationException>();
            }
            else
            {
                await firstSave();
            }

            dataGrid.FindAll("tbody td").Select(x => x.TextContent.Trim()).Should().Equal("John", "Johanna");
            await provider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();

            dataGrid.FindAll("tbody td").Select(x => x.TextContent.Trim()).Should().Equal("Jane", "Johanna");
            provider.FindAll("div.mud-dialog").Should().BeEmpty();
        }

        /// <summary>
        /// Canceling while the form is being validated doesn't save that edit or the one started after it.
        /// </summary>
        [Test]
        public async Task DataGridFormEdit_EditAnotherRowWhileValidating_SavesNothing()
        {
            var saves = new List<string>();
            var validating = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            Func<string, Task<string>> validation = name => name == "John" ? validating.Task : Task.FromResult<string>(null);
            var provider = Context.Render<MudDialogProvider>();
            var dataGrid = RenderFormEditGrid([], [], validation: validation, save: item =>
            {
                saves.Add(item.Name);
                return Task.FromResult(DataGridEditFormAction.Close);
            });

            await dataGrid.FindAll("tbody tr")[0].ClickAsync();
            var save = provider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();
            await provider.Find(".mud-dialog-actions .mud-button-filled-default").ClickAsync();
            await dataGrid.FindAll("tbody tr")[1].ClickAsync();
            validating.SetResult(null);
            await save;

            saves.Should().BeEmpty();
            provider.Find(".mud-dialog input").GetAttribute("value").Should().Be("Johanna");
        }

        /// <summary>
        /// Save isn't ignored while an earlier click is still validating a value that has been corrected since.
        /// </summary>
        [Test]
        public async Task DataGridFormEdit_SaveAgainWhileValidating_SavesCorrectedValue()
        {
            var saves = new List<string>();
            var validating = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            Func<string, Task<string>> validation = name => name == "John" ? validating.Task : Task.FromResult<string>(null);
            var provider = Context.Render<MudDialogProvider>();
            var dataGrid = RenderFormEditGrid([], [], validation: validation, save: item =>
            {
                saves.Add(item.Name);
                return Task.FromResult(DataGridEditFormAction.Close);
            });

            await dataGrid.FindAll("tbody tr")[0].ClickAsync();
            var firstClick = provider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();
            await provider.Find(".mud-dialog input").ChangeAsync("Jane");
            await provider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();
            validating.SetResult("Name is taken");
            await firstClick;

            saves.Should().Equal("Jane");
            dataGrid.FindAll("tbody td").Select(x => x.TextContent.Trim()).Should().Equal("Jane", "Johanna");
        }

        /// <summary>
        /// The edit dialog reporting an open, or a close after the form already closed, doesn't cancel the edit again.
        /// </summary>
        [Test]
        public async Task DataGridFormEdit_DialogVisibleChanged_CancelsOnlyWhileFormOpen()
        {
            var canceled = new List<DataGridFormEditTest.Model>();
            var provider = Context.Render<MudDialogProvider>();
            var dataGrid = RenderFormEditGrid(canceled, []);

            await dataGrid.FindAll("tbody tr")[0].ClickAsync();
            var dialog = dataGrid.FindComponent<MudDialog>().Instance;
            await dataGrid.InvokeAsync(() => dialog.VisibleChanged.InvokeAsync(true));

            canceled.Should().BeEmpty();
            dataGrid.Instance._isEditFormOpen.Should().BeTrue();

            await provider.Find(".mud-dialog-actions .mud-button-filled-default").ClickAsync();
            await dataGrid.InvokeAsync(() => dialog.VisibleChanged.InvokeAsync(false));

            canceled.Select(x => x.Name).Should().Equal("John");
            dataGrid.Instance._isEditFormOpen.Should().BeFalse();
        }

        /// <summary>
        /// Renders a form edit grid that opens its dialog on row click and records canceled and committed items.
        /// </summary>
        private IRenderedComponent<MudDataGrid<DataGridFormEditTest.Model>> RenderFormEditGrid(List<DataGridFormEditTest.Model> canceled, List<DataGridFormEditTest.Model> committed, DialogOptions editDialogOptions = null, Func<DataGridFormEditTest.Model, Task<DataGridEditFormAction>> save = null, Func<string, Task<string>> validation = null)
        {
            return Context.Render<MudDataGrid<DataGridFormEditTest.Model>>(parameters => parameters
                .Add(x => x.Items, [new() { Name = "John", Age = 45 }, new() { Name = "Johanna", Age = 23 }])
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Form)
                .Add(x => x.EditTrigger, DataGridEditTrigger.OnRowClick)
                .Add(x => x.EditDialogOptions, editDialogOptions)
                .Add(x => x.CommittedItemChanges, save)
                .Add(x => x.CanceledEditingItem, item => canceled.Add(item))
                .Add(x => x.CommittedItemChanged, item => committed.Add(item))
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<DataGridFormEditTest.Model, string>>(0);
                    builder.AddComponentParameter(1, nameof(PropertyColumn<DataGridFormEditTest.Model, string>.Property), (Expression<Func<DataGridFormEditTest.Model, string>>)(x => x.Name));
                    if (validation is not null)
                    {
                        builder.AddComponentParameter(2, nameof(PropertyColumn<DataGridFormEditTest.Model, string>.EditTemplate), (RenderFragment<CellContext<DataGridFormEditTest.Model>>)(cell => template =>
                        {
                            template.OpenComponent<MudTextField<string>>(0);
                            template.AddComponentParameter(1, nameof(MudTextField<string>.Value), cell.Item.Name);
                            template.AddComponentParameter(2, nameof(MudTextField<string>.ValueChanged), EventCallback.Factory.Create<string>(this, value => cell.Item.Name = value));
                            template.AddComponentParameter(3, nameof(MudTextField<string>.Validation), validation);
                            template.CloseComponent();
                        }));
                    }

                    builder.CloseComponent();
                }));
        }

        [Theory]
        [TestCase(12, true)]
        [TestCase(-12, false)]
        public async Task DataGridChangesBehaviorTest(int age, bool shouldClose)
        {
            var comp = Context.Render<DataGridEditFormActionTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEditFormActionTest.Model>>();

            //verify values before opening dialog
            dataGrid.FindAll("td")[0].Html().Trim().Should().Be("John");
            dataGrid.FindAll("td")[1].Html().Trim().Should().Be("45");
            dataGrid.FindAll("td")[2].Html().Trim().Should().Be("Johanna");
            dataGrid.FindAll("td")[3].Html().Trim().Should().Be("23");

            //verify no dialog open
            comp.FindAll("div.mud-dialog").Count.Should().Be(0);

            //open edit dialog
            dataGrid.FindAll("tbody tr")[1].Click();

            //verify dialog open
            comp.Find("div.mud-dialog").Should().NotBeNull();

            //edit data
            comp.FindAll("div input")[0].Change("Galadriel");
            comp.FindAll("div input")[1].Change(age);

            comp.Find(".mud-dialog-actions .mud-button-filled-primary").Click();

            if (shouldClose)
            {
                await comp.WaitForAssertionAsync(() =>
                {
                    //verify dialog closed
                    comp.FindAll("div.mud-dialog").Count.Should().Be(0);

                    //verify values changed
                    dataGrid.FindAll("td")[0].Html().Trim().Should().Be("John");
                    dataGrid.FindAll("td")[1].Html().Trim().Should().Be("45");
                    dataGrid.FindAll("td")[2].Html().Trim().Should().Be("Galadriel");
                    dataGrid.FindAll("td")[3].Html().Trim().Should().Be($"{age}");
                });
            }
            else
            {
                await comp.WaitForAssertionAsync(() =>
                {
                    //verify dialog still open
                    comp.Find("div.mud-dialog").Should().NotBeNull();

                    //verify values not changed
                    dataGrid.FindAll("td")[0].Html().Trim().Should().Be("John");
                    dataGrid.FindAll("td")[1].Html().Trim().Should().Be("45");
                    dataGrid.FindAll("td")[2].Html().Trim().Should().Be("Johanna");
                    dataGrid.FindAll("td")[3].Html().Trim().Should().Be("23");
                });
            }
        }

        [Test(Description = "Checks if there is no NRE exception when nested property has a null value somewhere in the middle.")]
        public void DataGridNoNullExceptionWhenNestedPropertyNullValue()
        {
            var comp = Context.Render<DataGridNestedNullPropertyTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridNestedNullPropertyTest.Model>>();
            dataGrid.FindAll("td")[0].Html().Trim().Should().Be("Class A");
            dataGrid.FindAll("td")[1].Html().Trim().Should().Be(string.Empty);

            var alertTextFunc = () => MudAlert().Find("div.mud-alert-message");
            IRenderedComponent<MudAlert> MudAlert() => comp.FindComponent<MudAlert>();
            alertTextFunc.Should().Throw<ComponentNotFoundException>();
        }

        [Test(Description = "Checks if clone strategy is working, if we used default one it would fail as STJ doesn't support abstract classes without additional configuration.")]
        public async Task DataGridDialogEditCloneStrategyTest1()
        {
            var comp = Context.Render<DataGridFormEditCloneStrategyTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFormEditCloneStrategyTest.Movement>>();

            dataGrid.FindAll("td")[0].Html().Trim().Should().Be("James");
            dataGrid.FindAll("td")[1].Html().Trim().Should().Be("Robert");
            dataGrid.FindAll("td")[2].Html().Trim().Should().Be("1");
            dataGrid.FindAll("td")[3].Html().Trim().Should().Be("first");
            dataGrid.FindAll("td")[4].Html().Trim().Should().Be("John");
            dataGrid.FindAll("td")[5].Html().Trim().Should().Be("David");
            dataGrid.FindAll("td")[6].Html().Trim().Should().Be("2");
            dataGrid.FindAll("td")[7].Html().Trim().Should().Be("second");

            //open edit dialog
            await dataGrid.FindAll("tbody tr")[1].ClickAsync();
            //No close button
            comp.FindAll("button[aria-label=\"Close dialog\"]").Should().BeEmpty();
            //edit data
            await comp.FindAll("div input")[0].ChangeAsync("Galadriel");
            await comp.FindAll("div input")[1].ChangeAsync("Steve");
            await comp.FindAll("div input")[2].ChangeAsync("3");

            await comp.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();

            dataGrid.FindAll("td")[0].Html().Trim().Should().Be("James");
            dataGrid.FindAll("td")[1].Html().Trim().Should().Be("Robert");
            dataGrid.FindAll("td")[2].Html().Trim().Should().Be("1");
            dataGrid.FindAll("td")[3].Html().Trim().Should().Be("first");
            dataGrid.FindAll("td")[4].Html().Trim().Should().Be("Galadriel");
            dataGrid.FindAll("td")[5].Html().Trim().Should().Be("Steve");
            dataGrid.FindAll("td")[6].Html().Trim().Should().Be("3");
            dataGrid.FindAll("td")[7].Html().Trim().Should().Be("second");
        }

        [Test]
        public async Task DataGridDialogEditCloneStrategyTest2()
        {
            var comp = Context.Render<DataGridFormEditCloneStrategyTest>(parameters => parameters
                .Add(p => p.CloneStrategy, SystemTextJsonDeepCloneStrategy<DataGridFormEditCloneStrategyTest.Movement>.Instance));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFormEditCloneStrategyTest.Movement>>();

            dataGrid.FindAll("td")[0].Html().Trim().Should().Be("James");
            dataGrid.FindAll("td")[1].Html().Trim().Should().Be("Robert");
            dataGrid.FindAll("td")[2].Html().Trim().Should().Be("1");
            dataGrid.FindAll("td")[3].Html().Trim().Should().Be("first");
            dataGrid.FindAll("td")[4].Html().Trim().Should().Be("John");
            dataGrid.FindAll("td")[5].Html().Trim().Should().Be("David");
            dataGrid.FindAll("td")[6].Html().Trim().Should().Be("2");
            dataGrid.FindAll("td")[7].Html().Trim().Should().Be("second");

            //open edit dialog
            Func<Task> openDialog = () => dataGrid.FindAll("tbody tr")[1].ClickAsync();

            await openDialog.Should().ThrowAsync<NotSupportedException>("STJ doesn't support abstract classes without polymorphic type discriminators.");
        }

        /// <summary>
        /// DataGrid edit form should trigger the FormFieldChanged event
        /// </summary>
        [Test]
        public async Task DataGridFormFieldChanged()
        {
            var comp = Context.Render<DataGridFormFieldChangedTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFormFieldChangedTest.Item>>();
            //open edit dialog
            await dataGrid.FindAll("tbody tr")[0].ClickAsync();

            //edit data
            await comp.Find("div input").ChangeAsync("J K Simmons");
            comp.Instance.FormFieldChangedEventArgs.NewValue.Should().Be("J K Simmons");

            var textfield = comp.FindComponent<MudTextField<string>>();
            textfield.Instance.Should().BeSameAs(comp.Instance.FormFieldChangedEventArgs.Field);
        }

        [Test]
        public async Task DataGridFormValidationErrorsPreventUpdate()
        {
            var comp = Context.Render<DataGridFormValidationTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFormValidationTest.Model>>();

            // open form dialog
            await dataGrid.Find("tbody tr button").ClickAsync();
            dataGrid.Instance._isEditFormOpen.Should().BeTrue();

            var field = comp.FindComponents<MudTextField<string>>()[2];

            // edit data
            field.Instance.Value.Should().Be("Augusta_Homenick26@mud.com");
            await (await field.WaitForElementAsync("input")).ChangeAsync("not-a-valid-email-address");

            // check the change occurred
            field.Instance.Value.Should().Be("not-a-valid-email-address");

            // ensure that validation message is displayed
            field.Markup.Should().Contain("This is not a valid e-mail address");

            var button = comp.FindComponents<MudButton>().Single(b => b.Markup.Contains("Save"));
            await (await button.WaitForElementAsync("button")).ClickAsync();

            // dialog should still be open and the items data should not have been updated
            using AssertionScope scope = new();
            dataGrid.Instance._isEditFormOpen.Should().BeTrue();
            comp.Instance.Items[0].Email.Should().Be("Augusta_Homenick26@mud.com");
        }

        [Test]
        public void DataGridVisualStyling()
        {
            var comp = Context.Render<DataGridVisualStylingTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridVisualStylingTest.Item>>();

            dataGrid.FindAll("td")[1].GetAttribute("style").Should().Contain("background-color:#E5BDE5");
            dataGrid.FindAll("td")[2].GetAttribute("style").Should().Contain("font-weight:bold");

            dataGrid.FindAll("th")[0].GetAttribute("style").Should().Contain("background-color:#E5BDE5");
            dataGrid.FindAll("th")[0].GetAttribute("style").Should().Contain("font-weight:bold");

            dataGrid.FindAll("th")[0].GetAttribute("class").Should().Contain("class-a");
            dataGrid.FindAll("th")[0].GetAttribute("class").Should().Contain("class-b");
            dataGrid.FindAll("th")[0].GetAttribute("class").Should().Contain("class-c");
        }

        [Test]
        public async Task DataGridEventCallbacks()
        {
            var comp = Context.Render<DataGridEventCallbacksTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEventCallbacksTest.Item>>();

            // Include callbacks in test coverage.
            dataGrid.Instance.RowClick.HasDelegate.Should().Be(true);
            dataGrid.Instance.RowContextMenuClick.HasDelegate.Should().Be(true);
            dataGrid.Instance.CellClick.HasDelegate.Should().Be(true);
            dataGrid.Instance.CellContextMenuClick.HasDelegate.Should().Be(true);
            dataGrid.Instance.SortChanged.HasDelegate.Should().Be(true);
            dataGrid.Instance.SelectedItemChanged.HasDelegate.Should().Be(true);
            dataGrid.Instance.FilterChanged.HasDelegate.Should().Be(true);
            dataGrid.Instance.CommittedItemChanges.Should().NotBeNull();
            dataGrid.Instance.StartedEditingItem.HasDelegate.Should().Be(true);
            dataGrid.Instance.CanceledEditingItem.HasDelegate.Should().Be(true);
            dataGrid.Instance.CanceledEditingItem.Should().Be(dataGrid.Instance.CanceledEditingItem);

            // we test to make sure that we can set and get the cancelCallback via the CancelledEditingItem property
            var cancelCallback = dataGrid.Instance.CanceledEditingItem;
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(dg => dg.CanceledEditingItem, () => { }));
            dataGrid.Instance.CanceledEditingItem.Should().NotBe(cancelCallback);
#pragma warning disable BL0005
            dataGrid.Instance.CanceledEditingItem = cancelCallback;
#pragma warning restore BL0005
            dataGrid.Instance.CanceledEditingItem.Should().Be(cancelCallback);

            // Set some parameters manually so that they are covered.
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.MultiSelection, true)
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Cell)
                .Add(x => x.EditTrigger, DataGridEditTrigger.OnRowClick));

            // Make sure that the callbacks have not been fired yet.
            comp.Instance.RowClicked.Should().Be(false);
            comp.Instance.RowContextMenuClicked.Should().Be(false);
            comp.Instance.SortChanged.Should().Be(false);
            comp.Instance.SelectedItemChanged.Should().Be(false);
            comp.Instance.FilterChanged.Should().Be(false);
            comp.Instance.CommittedItemChanges.Should().Be(false);
            comp.Instance.StartedEditingItem.Should().Be(false);
            comp.Instance.CanceledEditingItem.Should().Be(false);

            await dataGrid.InvokeAsync(() => dataGrid.Instance.SetSortAsync(nameof(DataGridEventCallbacksTest.Item.Name), SortDirection.Ascending, x => x.Name));

            // Fire RowClick, SelectedItemChanged, SelectedItemsChanged, and StartedEditingItem callbacks.
            await dataGrid.FindAll(".mud-table-body tr")[0].ClickAsync();

            // Fire RowContextMenuClick
            dataGrid.FindAll(".mud-table-body tr")[0].ContextMenu();

            // Edit an item.
            await dataGrid.FindAll(".mud-table-body tr td input")[0].ChangeAsync("A test");

            // Make sure that the callbacks have been fired.
            comp.Instance.RowClicked.Should().Be(true);
            comp.Instance.RowContextMenuClicked.Should().Be(true);
            comp.Instance.SortChanged.Should().Be(true);
            comp.Instance.SelectedItemChanged.Should().Be(true);
            comp.Instance.FilterChanged.Should().Be(false);
            comp.Instance.CommittedItemChanges.Should().Be(true);
            comp.Instance.StartedEditingItem.Should().Be(true);
            comp.Instance.CanceledEditingItem.Should().Be(false);

            // TODO: Triggering of the CancelEditingItem callback appears to require the Form edit mode
            // but we can brute force it by directly calling the CancelEditingItemAsync method on the datagrid
            await dataGrid.InvokeAsync(dataGrid.Instance.CancelEditingItemAsync);
            comp.Instance.CanceledEditingItem.Should().Be(true);

            // Fire FilterChanged by adding and then clearing a filter
            var nameColumn = dataGrid.Instance.RenderedColumns.First(c => c.PropertyName == nameof(DataGridEventCallbacksTest.Item.Name));
            await dataGrid.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(new FilterDefinition<DataGridEventCallbacksTest.Item>
            {
                Id = Guid.NewGuid(),
                Column = nameColumn,
                Operator = FilterOperator.String.Contains,
                Value = "A"
            }));
            comp.Instance.FilterChanged.Should().Be(true);
            comp.Instance.FilterChangedCallCount.Should().Be(1);

            await dataGrid.InvokeAsync(dataGrid.Instance.ClearFiltersAsync);
            comp.Instance.FilterChangedCallCount.Should().Be(2);
        }

        /// <summary>
        /// Verifies CellClick and CellContextMenuClick fire with correct args: Item, RowIndex, ColumnIndex, Column,
        /// CellContent, and MouseEventArgs.
        /// </summary>
        [Test]
        public async Task DataGridCellEventCallbacks()
        {
            var comp = Context.Render<DataGridEventCallbacksTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEventCallbacksTest.Item>>();

            // Confirm delegates are wired.
            dataGrid.Instance.CellClick.HasDelegate.Should().Be(true);
            dataGrid.Instance.CellContextMenuClick.HasDelegate.Should().Be(true);

            // Nothing fired yet.
            comp.Instance.CellClicked.Should().Be(false);
            comp.Instance.CellContextMenuClicked.Should().Be(false);
            comp.Instance.LastCellClickArgs.Should().BeNull();
            comp.Instance.LastCellContextMenuClickArgs.Should().BeNull();

            // Fire CellClick by clicking the first <td>.
            await dataGrid.FindAll(".mud-table-body tr td")[0].ClickAsync();

            comp.Instance.CellClicked.Should().Be(true);
            var clickArgs = comp.Instance.LastCellClickArgs;
            clickArgs.Should().NotBeNull();
            clickArgs.Item.Should().NotBeNull();
            clickArgs.Item.Name.Should().Be("A");
            clickArgs.RowIndex.Should().Be(0);
            clickArgs.ColumnIndex.Should().Be(0);
            clickArgs.Column.Should().NotBeNull();
            clickArgs.Column.PropertyName.Should().Be(nameof(DataGridEventCallbacksTest.Item.Name));
            clickArgs.Column.CellContent(clickArgs.Item).Should().Be("A");
            clickArgs.MouseEventArgs.Should().NotBeNull();

            // Fire CellContextMenuClick by right-clicking the first <td>.
            dataGrid.FindAll(".mud-table-body tr td")[0].ContextMenu();

            comp.Instance.CellContextMenuClicked.Should().Be(true);
            var contextArgs = comp.Instance.LastCellContextMenuClickArgs;
            contextArgs.Should().NotBeNull();
            contextArgs.Item.Should().NotBeNull();
            contextArgs.Item.Name.Should().Be("A");
            contextArgs.RowIndex.Should().Be(0);
            contextArgs.ColumnIndex.Should().Be(0);
            contextArgs.Column.Should().NotBeNull();
            contextArgs.Column.PropertyName.Should().Be(nameof(DataGridEventCallbacksTest.Item.Name));
            contextArgs.Column.CellContent(contextArgs.Item).Should().Be("A");
            contextArgs.MouseEventArgs.Should().NotBeNull();
        }

        /// <summary>
        /// When CellClick has a delegate, clicking a td fires CellClick and stopPropagation prevents
        /// RowClick from also firing (RowClick is intentionally suppressed; see CellClick API docs).
        /// </summary>
        [Test]
        public async Task DataGridCellClick_WithDelegate_StopsRowClickPropagation()
        {
            var comp = Context.Render<DataGridEventCallbacksTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEventCallbacksTest.Item>>();

            // CellClick is wired — stopPropagation keeps RowClick from also firing.
            await dataGrid.FindAll(".mud-table-body tr td")[0].ClickAsync();

            comp.Instance.CellClicked.Should().BeTrue();
            comp.Instance.LastCellClickArgs.Should().NotBeNull();
            comp.Instance.LastCellClickArgs.Item.Name.Should().Be("A");
            comp.Instance.LastCellClickArgs.RowIndex.Should().Be(0);
            comp.Instance.LastCellClickArgs.ColumnIndex.Should().Be(0);
            comp.Instance.LastCellClickArgs.Column.CellContent(comp.Instance.LastCellClickArgs.Item).Should().Be("A");
            comp.Instance.RowClicked.Should().BeFalse("stopPropagation intentionally suppresses RowClick when CellClick has a delegate");
        }

        /// <summary>
        /// When CellClick has NO delegate, clicking a td bubbles through to RowClick normally.
        /// </summary>
        [Test]
        public async Task DataGridCellClick_WithoutDelegate_BubblesToRowClick()
        {
            // DataGridCellClickBubbleTest wires RowClick but NOT CellClick.
            var comp = Context.Render<DataGridCellClickBubbleTest>();

            await comp.FindAll(".mud-table-body tr td")[0].ClickAsync();

            comp.Instance.RowClicked.Should().BeTrue("without a CellClick delegate the click bubbles to the tr @onclick");
        }

        /// <summary>
        /// With no CellClick or CellContextMenuClick delegate the cells must carry no event handlers at all,
        /// otherwise every td registers a DOM listener that does nothing.
        /// </summary>
        [Test]
        public void DataGridCell_WithoutDelegates_RegistersNoCellEventHandlers()
        {
            // DataGridCellClickBubbleTest wires the row events but neither cell event.
            var comp = Context.Render<DataGridCellClickBubbleTest>();

            var cellHandlers = comp.FindAll(".mud-table-body tr td")
                .SelectMany(td => td.Attributes.Select(attribute => attribute.Name))
                .Where(name => name.Contains("onclick") || name.Contains("oncontextmenu"))
                .ToList();

            cellHandlers.Should().BeEmpty("EventCallback<T>.Empty has a live no-op delegate, so the callbacks must fall back to default instead");
        }

        /// <summary>
        /// With no RowContextMenuClick delegate the rows must carry no context-menu handler, otherwise every row registers a DOM listener that does nothing.
        /// </summary>
        [Test]
        public void DataGridRow_WithoutContextMenuDelegate_RegistersNoContextMenuHandler()
        {
            // DataGridCellClickBubbleTest wires RowClick and RowContextMenuClick.
            var withDelegate = Context.Render<DataGridCellClickBubbleTest>();
            withDelegate.FindAll(".mud-table-body tr")
                .SelectMany(row => row.Attributes.Select(attribute => attribute.Name))
                .Should().Contain(name => name.Contains("oncontextmenu"));

            // DataGridCellValueReadsTest wires neither.
            var withoutDelegate = Context.Render<DataGridCellValueReadsTest>();
            withoutDelegate.FindAll(".mud-table-body tr")
                .SelectMany(row => row.Attributes.Select(attribute => attribute.Name))
                .Should().NotContain(name => name.Contains("oncontextmenu"));
        }

        /// <summary>
        /// When both cell delegates are supplied the cells must carry the click and context-menu handlers.
        /// </summary>
        [Test]
        public void DataGridCell_WithDelegates_RegistersCellEventHandlers()
        {
            var comp = Context.Render<DataGridEventCallbacksTest>();

            var firstCell = comp.FindAll(".mud-table-body tr td")[0];
            var cellHandlers = firstCell.Attributes.Select(attribute => attribute.Name).ToList();

            cellHandlers.Should().Contain(name => name.Contains("onclick"));
            cellHandlers.Should().Contain(name => name.Contains("oncontextmenu"));
        }

        /// <summary>
        /// The select-all checkbox covers every filtered row, so its state must be resolved without walking
        /// the whole data set on each render.
        /// </summary>
        [Test]
        public void DataGridSelectAll_DoesNotScanEveryFilteredRow()
        {
            // 500 items, 10 per page, nothing selected.
            var comp = Context.Render<DataGridSelectAllScanTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSelectAllScanTest.Item>>();

            comp.Instance.DisabledFuncCalls = 0;
            dataGrid.Render();

            comp.Instance.DisabledFuncCalls.Should().BeLessThan(100,
                "the select-all state must not be resolved by scanning all 500 filtered rows");
        }

        /// <summary>
        /// A selection change must render each header cell once; the grid's own StateHasChanged already covers them.
        /// </summary>
        [Test]
        public async Task DataGridHeaderCell_RendersOncePerSelectionChange()
        {
            var comp = Context.Render<DataGridHeaderRenderOnSelectionTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHeaderRenderOnSelectionTest.Item>>();
            var item = dataGrid.Instance.Items.First();

            comp.Instance.HeaderRenders = 0;
            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectedItemAsync(true, item));
            comp.Instance.HeaderRenders.Should().Be(1, "selecting a row should render the header once");

            comp.Instance.HeaderRenders = 0;
            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectAllAsync(true));
            comp.Instance.HeaderRenders.Should().Be(1, "select-all should render the header once");

            // The header must still reflect the new state, so the test cannot pass by rendering zero times.
            comp.FindAll("thead input[type=checkbox]")[0].IsChecked().Should().BeTrue();

            comp.Instance.HeaderRenders = 0;
            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectAllAsync(false));
            comp.Instance.HeaderRenders.Should().Be(1, "deselect-all should render the header once");
            comp.FindAll("thead input[type=checkbox]")[0].IsChecked().Should().BeFalse();
        }

        /// <summary>
        /// Re-rendering the grid must not re-render the header buttons, whose parameters have not changed.
        /// </summary>
        [Test]
        public void DataGridHeaderCell_GridRerender_DoesNotRerenderHeaderButtons()
        {
            var comp = Context.Render<DataGridSortableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSortableTest.Item>>();

            var buttons = comp.FindComponents<MudIconButton>()
                .Where(button => button.Instance.Class?.Contains("sort-direction-icon") == true
                                 || button.Instance.Class?.Contains("filter-button") == true)
                .ToList();
            buttons.Should().NotBeEmpty("the test grid must actually render header buttons");

            var gridRenders = dataGrid.RenderCount;
            var buttonRenders = buttons.Select(button => button.RenderCount).ToList();

            comp.Render();

            // Guards against passing vacuously if the grid itself stops re-rendering.
            dataGrid.RenderCount.Should().BeGreaterThan(gridRenders);
            buttons.Select(button => button.RenderCount).Should().Equal(buttonRenders,
                "a localized aria-label must be a string so Blazor can compare it by value");
        }

        /// <summary>
        /// A cell must read its bound property exactly once per render; the value is used by several
        /// render paths and re-reading it invokes the compiled property expression again.
        /// </summary>
        [Test]
        public void DataGridCell_ReadsBoundPropertyOncePerRender()
        {
            var comp = Context.Render<DataGridCellValueReadsTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCellValueReadsTest.Item>>();

            // 3 rows x 2 property columns.
            const int CellCount = 6;

            comp.Instance.Reads = 0;
            dataGrid.Render();

            comp.Instance.Reads.Should().Be(CellCount, "each cell should read its property once per render");
        }

        /// <summary>
        /// The row callback updates state through the grid, so the row renderer must not also perform its
        /// automatic post-event render and repeat every cell's work (#11860).
        /// </summary>
        [Test]
        public async Task DataGridRowClickRendersCellsOnce()
        {
            var comp = Context.Render<DataGridCellValueReadsTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCellValueReadsTest.Item>>();

            // 3 rows x 2 property columns.
            const int CellCount = 6;

            comp.Instance.Reads = 0;
            await dataGrid.Find(".mud-table-body td").ClickAsync();

            comp.Instance.Reads.Should().Be(CellCount, "the grid render already reflects row selection changes");
        }

        /// <summary>
        /// When CellContextMenuClick has a delegate, right-clicking a td fires CellContextMenuClick and
        /// stopPropagation prevents RowContextMenuClick from also firing.
        /// </summary>
        [Test]
        public async Task DataGridCellContextMenuClick_WithDelegate_StopsRowContextMenuPropagation()
        {
            var comp = Context.Render<DataGridEventCallbacksTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEventCallbacksTest.Item>>();

            // CellContextMenuClick is wired — right-clicking a td must NOT bubble to RowContextMenuClick.
            dataGrid.FindAll(".mud-table-body tr td")[0].ContextMenu();

            comp.Instance.CellContextMenuClicked.Should().BeTrue();
            comp.Instance.LastCellContextMenuClickArgs.Should().NotBeNull();
            comp.Instance.LastCellContextMenuClickArgs.Item.Name.Should().Be("A");
            comp.Instance.LastCellContextMenuClickArgs.RowIndex.Should().Be(0);
            comp.Instance.LastCellContextMenuClickArgs.ColumnIndex.Should().Be(0);
            comp.Instance.LastCellContextMenuClickArgs.Column.CellContent(comp.Instance.LastCellContextMenuClickArgs.Item).Should().Be("A");
            comp.Instance.RowContextMenuClicked.Should().BeFalse("CellContextMenuClick.HasDelegate stops propagation to the tr @oncontextmenu");
        }

        /// <summary>
        /// When CellContextMenuClick has NO delegate, right-clicking a td bubbles through to RowContextMenuClick.
        /// </summary>
        [Test]
        public async Task DataGridCellContextMenuClick_WithoutDelegate_BubblesToRowContextMenuClick()
        {
            // DataGridCellClickBubbleTest wires RowContextMenuClick but NOT CellContextMenuClick.
            var comp = Context.Render<DataGridCellClickBubbleTest>();

            comp.FindAll(".mud-table-body tr td")[0].ContextMenu();

            comp.Instance.RowContextMenuClicked.Should().BeTrue("without a CellContextMenuClick delegate the right-click bubbles to the tr @oncontextmenu");
        }

        /// <summary>
        /// Editor focus selects the row only when enabled and does not render again for an already selected row (#11895).
        /// </summary>
        [TestCase(true, false, true, true)]
        [TestCase(false, false, true, false)]
        [TestCase(true, true, true, false)]
        [TestCase(true, false, false, false)]
        public async Task DataGridCellEditorFocus_SelectsRowWhenEnabled(bool selectOnFocus, bool multiSelection, bool selectOnRowClick, bool selectsRow)
        {
            var first = new TestModel1("A", null);
            var second = new TestModel1("B", null);
            var selected = first;
            var comp = Context.Render<MudDataGrid<TestModel1>>(parameters => parameters
                .Add(p => p.Items, new[] { first, second })
                .Add(p => p.SelectedItem, first)
                .Add(p => p.SelectedItemChanged, item => selected = item)
                .Add(p => p.ReadOnly, false)
                .Add(p => p.EditMode, DataGridEditMode.Cell)
                .Add(p => p.MultiSelection, multiSelection)
                .Add(p => p.SelectOnRowClick, selectOnRowClick)
                .Add(p => p.SelectOnCellEditFocus, selectOnFocus)
                .Add(p => p.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<TestModel1, string>>(0);
                    builder.AddAttribute(1, nameof(PropertyColumn<TestModel1, string>.Property), (Expression<Func<TestModel1, string>>)(item => item.Name));
                    builder.CloseComponent();
                }));

            var editor = comp.FindAll("tbody td input")[1];
            if (selectsRow)
            {
                await editor.TriggerEventAsync("onfocusin", new FocusEventArgs());
                selected.Should().Be(second);
                var renderCount = comp.RenderCount;
                await comp.FindAll("tbody td input")[1].TriggerEventAsync("onfocusin", new FocusEventArgs());
                comp.RenderCount.Should().Be(renderCount);
                await comp.FindAll("tbody td input")[1].ClickAsync();
                selected.Should().Be(second);
            }
            else
            {
                var focus = async () => await editor.TriggerEventAsync("onfocusin", new FocusEventArgs());
                await focus.Should().ThrowAsync<MissingEventHandlerException>();
                selected.Should().Be(first);
            }
        }

        /// <summary>
        /// Regression: when CellClick has a delegate, clicking a cell must still update
        /// the selection (SelectedItemChanged must fire).
        /// </summary>
        [Test]
        public async Task DataGridCellClick_WithDelegate_SelectionStillUpdates()
        {
            var comp = Context.Render<DataGridEventCallbacksTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEventCallbacksTest.Item>>();

            // CellClick and SelectedItemChanged are both wired in DataGridEventCallbacksTest.
            dataGrid.Instance.CellClick.HasDelegate.Should().BeTrue();
            comp.Instance.SelectedItemChanged.Should().BeFalse();

            await dataGrid.FindAll(".mud-table-body tr td")[0].ClickAsync();

            comp.Instance.CellClicked.Should().BeTrue("CellClick should fire");
            comp.Instance.SelectedItemChanged.Should().BeTrue("subscribing CellClick must not suppress SelectedItemChanged");
        }

        /// <summary>
        /// Regression: when CellClick has a delegate, clicking a cell in Cell edit mode with
        /// EditTrigger.OnRowClick must still activate editing (StartedEditingItem must fire).
        /// </summary>
        [Test]
        public async Task DataGridCellClick_WithDelegate_CellEditStillActivates()
        {
            var comp = Context.Render<DataGridEventCallbacksTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEventCallbacksTest.Item>>();

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Cell)
                .Add(x => x.EditTrigger, DataGridEditTrigger.OnRowClick));

            // CellClick and StartedEditingItem are both wired in DataGridEventCallbacksTest.
            dataGrid.Instance.CellClick.HasDelegate.Should().BeTrue();
            comp.Instance.StartedEditingItem.Should().BeFalse();

            await dataGrid.FindAll(".mud-table-body tr td")[0].ClickAsync();

            comp.Instance.CellClicked.Should().BeTrue("CellClick should fire");
            comp.Instance.StartedEditingItem.Should().BeTrue("subscribing CellClick must not suppress StartedEditingItem in cell-edit mode");
        }

        /// <summary>
        /// CellClick fires before selection (mirroring how RowClick fires before ActivateRowBehaviorsAsync).
        /// </summary>
        [Test]
        public async Task DataGridCellClick_WithDelegate_CellClickFiresBeforeSelection()
        {
            var comp = Context.Render<DataGridEventCallbacksTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEventCallbacksTest.Item>>();

            await dataGrid.FindAll(".mud-table-body tr td")[0].ClickAsync();

            comp.Instance.EventOrder.Should().ContainInOrder(
                "OnCellClick",
                "OnSelectedItemChanged");
        }

        /// <summary>
        /// CellClick fires before edit activation (mirroring how RowClick fires before ActivateRowBehaviorsAsync).
        /// </summary>
        [Test]
        public async Task DataGridCellClick_WithDelegate_CellClickFiresBeforeEditActivation()
        {
            var comp = Context.Render<DataGridEventCallbacksTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEventCallbacksTest.Item>>();

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Cell)
                .Add(x => x.EditTrigger, DataGridEditTrigger.OnRowClick));

            await dataGrid.FindAll(".mud-table-body tr td")[0].ClickAsync();

            comp.Instance.EventOrder.Should().ContainInOrder(
                "OnCellClick",
                "OnStartedEditingItem");
        }

        /// <summary>
        /// RowClick and CellClick have the same callback-then-behaviors ordering:
        /// the public callback (RowClick / CellClick) fires before the row-level side effects
        /// (selection, edit activation) in both paths.
        /// </summary>
        [Test]
        public async Task DataGridRowClickAndCellClick_HaveTheSameCallbackOrder()
        {
            var comp = Context.Render<DataGridEventCallbacksTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEventCallbacksTest.Item>>();

            // --- Row click path ---
            await dataGrid.FindAll(".mud-table-body tr")[0].ClickAsync();

            var rowOrder = comp.Instance.EventOrder.ToList();
            comp.Instance.EventOrder.Clear();

            // --- Cell click path ---
            await dataGrid.FindAll(".mud-table-body tr td")[0].ClickAsync();

            var cellOrder = comp.Instance.EventOrder.ToList();

            // Both paths: public callback fires first, selection fires second.
            rowOrder.IndexOf("OnRowClick").Should().BeLessThan(rowOrder.IndexOf("OnSelectedItemChanged"),
                "RowClick should fire before SelectedItemChanged");
            cellOrder.IndexOf("OnCellClick").Should().BeLessThan(cellOrder.IndexOf("OnSelectedItemChanged"),
                "CellClick should fire before SelectedItemChanged");

            // The relative position of the callback to selection is the same in both paths.
            (rowOrder.IndexOf("OnSelectedItemChanged") - rowOrder.IndexOf("OnRowClick"))
                .Should().Be(cellOrder.IndexOf("OnSelectedItemChanged") - cellOrder.IndexOf("OnCellClick"),
                "CellClick and RowClick should have the same callback-to-selection offset");
        }

        /// <summary>
        /// Verifies that GetCellContent returns the bound property value for a PropertyColumn.
        /// </summary>
        [Test]
        public void GetCellContent_PropertyColumn_ReturnsPropertyValue()
        {
            var comp = Context.Render<DataGridGetCellContentTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridGetCellContentTest.Item>>();

            var propertyColumn = dataGrid.Instance.RenderedColumns
                .First(c => c is PropertyColumn<DataGridGetCellContentTest.Item, string>);
            var item = dataGrid.Instance.CurrentPageItems.First();

            propertyColumn.GetCellContent(item).Should().Be(item.Name);
        }

        /// <summary>
        /// Verifies that GetCellContent returns null for a TemplateColumn, which has no backing property.
        /// </summary>
        [Test]
        public void GetCellContent_TemplateColumn_ReturnsNull()
        {
            var comp = Context.Render<DataGridGetCellContentTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridGetCellContentTest.Item>>();

            var templateColumn = dataGrid.Instance.RenderedColumns
                .First(c => c is TemplateColumn<DataGridGetCellContentTest.Item>);
            var item = dataGrid.Instance.CurrentPageItems.First();

            templateColumn.GetCellContent(item).Should().BeNull();
        }

        /// <summary>
        /// Verifies that GetCellContent is consistent with CellContent for a PropertyColumn.
        /// </summary>
        [Test]
        public void GetCellContent_MatchesCellContent_ForPropertyColumn()
        {
            var comp = Context.Render<DataGridGetCellContentTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridGetCellContentTest.Item>>();

            var propertyColumn = dataGrid.Instance.RenderedColumns
                .First(c => c is PropertyColumn<DataGridGetCellContentTest.Item, string>);

            foreach (var item in dataGrid.Instance.CurrentPageItems)
            {
                propertyColumn.GetCellContent(item).Should().Be(propertyColumn.CellContent(item));
            }
        }

        [Test]
        public async Task DataGridStartedEditingItemOccursOnRowClickInCellEditMode()
        {
            var comp = Context.Render<DataGridEventCallbacksTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEventCallbacksTest.Item>>();

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Cell)
                .Add(x => x.EditTrigger, DataGridEditTrigger.OnRowClick));

            comp.Instance.StartedEditingItem.Should().Be(false);

            var item = dataGrid.Instance.CurrentPageItems.First();
            await dataGrid.InvokeAsync(() => dataGrid.Instance.OnRowClickedAsync(new MouseEventArgs(), item, 0));

            comp.Instance.StartedEditingItem.Should().Be(true);
            // Cell edit mode has no working copy and does not open the edit form.
            dataGrid.Instance._editingItem.Should().BeNull();
            dataGrid.Instance._isEditFormOpen.Should().BeFalse();
        }

        [Test]
        public async Task DataGridStartedEditingItemRaisedOncePerItemInCellEditMode()
        {
            var comp = Context.Render<DataGridEventCallbacksTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEventCallbacksTest.Item>>();

            var startedCount = 0;
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Cell)
                .Add(x => x.EditTrigger, DataGridEditTrigger.OnRowClick)
                .Add(x => x.StartedEditingItem, EventCallback.Factory.Create<DataGridEventCallbacksTest.Item>(this, _ => startedCount++)));

            var inputs = dataGrid.FindAll(".mud-table-body tr td input");

            // First edit on the first row starts editing once.
            await inputs[0].ChangeAsync("first edit");
            startedCount.Should().Be(1);

            // A second edit on the same row must not re-raise StartedEditingItem.
            await dataGrid.FindAll(".mud-table-body tr td input")[0].ChangeAsync("second edit");
            startedCount.Should().Be(1);

            // Editing a different row starts editing again.
            await dataGrid.FindAll(".mud-table-body tr td input")[1].ChangeAsync("other row");
            startedCount.Should().Be(2);
        }

        [Test]
        public async Task DataGridSetEditingItemInCellModeDoesNotOpenEditForm()
        {
            var comp = Context.Render<DataGridEventCallbacksTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEventCallbacksTest.Item>>();

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Cell));

            var item = dataGrid.Instance.CurrentPageItems.First();
            await dataGrid.InvokeAsync(() => dataGrid.Instance.SetEditingItemAsync(item));

            comp.Instance.StartedEditingItem.Should().Be(true);
            dataGrid.Instance._editingItem.Should().BeNull();
            dataGrid.Instance._isEditFormOpen.Should().BeFalse();
        }

        [Test]
        public async Task DataGridStartedEditingItemFiresInCellModeForNonCloneableItem()
        {
            var comp = Context.Render<DataGridEditComplexPropertyExpressionTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEditComplexPropertyExpressionTest.Item>>();

            var started = 0;
            DataGridEditComplexPropertyExpressionTest.Item startedItem = null;
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.StartedEditingItem, EventCallback.Factory.Create<DataGridEditComplexPropertyExpressionTest.Item>(this, item => { started++; startedItem = item; })));

            // The item type cannot be round-tripped by the default clone strategy.
            // Cell editing must not attempt to clone it (which would throw), but must still raise StartedEditingItem with the live source item.
            await dataGrid.FindAll(".mud-table-body tr td input")[0].ChangeAsync("Test 1");

            started.Should().Be(1);
            startedItem.Should().BeSameAs(comp.Instance.Items[0]);
            comp.Instance.Items[0].Name.Should().Be("Test 1");
        }

        [Test]
        public async Task DataGridStartedEditingItemHonorsCustomComparerInCellEditMode()
        {
            var comp = Context.Render<DataGridEventCallbacksTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEventCallbacksTest.Item>>();

            var startedCount = 0;
            // A comparer that treats every row as the same identity.
            var allEqual = EqualityComparer<DataGridEventCallbacksTest.Item>.Create((_, _) => true, _ => 0);
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Cell)
                .Add(x => x.Comparer, allEqual)
                .Add(x => x.StartedEditingItem, EventCallback.Factory.Create<DataGridEventCallbacksTest.Item>(this, _ => startedCount++)));

            // The start dedup must follow the grid's Comparer, not hard-coded item equality.
            await dataGrid.FindAll(".mud-table-body tr td input")[0].ChangeAsync("first");
            await dataGrid.FindAll(".mud-table-body tr td input")[1].ChangeAsync("second");

            // Both rows share identity under the comparer, so editing is started only once.
            startedCount.Should().Be(1);
        }

        [Test]
        public async Task DataGridFilterChangedColumnFilterRowApplyAndClear()
        {
            var comp = Context.Render<DataGridFilterChangedCallbacksTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterChangedCallbacksTest.Item>>();
            var popoverProvider = comp.FindComponent<MudPopoverProvider>();

            var filterInput = dataGrid.FindComponents<MudTextField<string>>().Single();
            await comp.InvokeAsync(async () => await filterInput.Instance.ValueChanged.InvokeAsync("second"));
            comp.Instance.FilterChanged.Should().BeTrue();
            comp.Instance.FilterChangedCallCount.Should().Be(1);

            await dataGrid.Find(".column-filter-menu button").ClickAsync();
            var operators = popoverProvider.FindComponents<MudMenuItem>();
            await operators[1].Find(".mud-menu-item").ClickAsync();
            comp.Instance.FilterChangedCallCount.Should().Be(2);

            await dataGrid.Find(".filter-button.clear").ClickAsync();
            comp.Instance.FilterChangedCallCount.Should().Be(3);
            dataGrid.Instance.FilterDefinitions.Should().BeEmpty();
        }

        [Test]
        public async Task DataGridFilterChangedColumnFilterMenuApplyAndClear()
        {
            var comp = Context.Render<DataGridFilterChangedCallbacksTest>(parameters => parameters
                .Add(x => x.FilterMode, DataGridFilterMode.ColumnFilterMenu));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterChangedCallbacksTest.Item>>();

            await comp.Find(".filter-button").ClickAsync();
            var filterInput = comp.FindComponents<MudTextField<string>>().Single();
            await comp.InvokeAsync(async () => await filterInput.Instance.ValueChanged.InvokeAsync("second"));
            await comp.Find(".apply-filter-button").ClickAsync();
            comp.Instance.FilterChanged.Should().BeTrue();
            comp.Instance.FilterChangedCallCount.Should().Be(1);

            await comp.Find(".filter-button").ClickAsync();
            await comp.Find(".clear-filter-button").ClickAsync();
            comp.Instance.FilterChangedCallCount.Should().Be(2);
            dataGrid.Instance.FilterDefinitions.Should().BeEmpty();
        }

        /// <summary>
        /// Picking several values for the is-any-of operator in the filter panel shows the rows matching any of them, and clearing the selection removes the filter.
        /// </summary>
        [Test]
        public async Task DataGridEnumIsAnyOf_FilterPanel_ShowsRowsMatchingAnyValue()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();
            var filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.GetColumnByPropertyName("Status"),
                Operator = FilterOperator.Enum.IsAnyOf
            };
            await comp.InvokeAsync(() => dataGrid.Instance.FilterDefinitions.Add(filterDefinition));
            await comp.InvokeAsync(() => dataGrid.Instance.OpenFilters());

            var valueSelect = comp.FindComponents<MudSelect<Enum>>().Single(x => x.Instance.Class == "filter-input");
            valueSelect.Instance.MultiSelection.Should().BeTrue();
            await comp.InvokeAsync(() => valueSelect.Instance.SelectedValuesChanged.InvokeAsync(new HashSet<Enum> { Severity.Normal, Severity.Info }));

            dataGrid.Instance.FilteredItems.Select(x => x.Name).Should().BeEquivalentTo("Sam", "Alicia");

            await comp.InvokeAsync(() => valueSelect.Instance.SelectedValuesChanged.InvokeAsync(new HashSet<Enum>()));

            filterDefinition.Value.Should().BeNull();
            dataGrid.Instance.FilteredItems.Should().HaveCount(4);
        }

        /// <summary>
        /// Switching the column filter menu between is-any-of and a single-value operator clears the value and swaps the value editor.
        /// </summary>
        [Test]
        public async Task DataGridEnumIsAnyOf_FilterMenu_OperatorSwitchClearsValue()
        {
            var popoverProvider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDataGrid<DataGridFiltersTest.Model>>(parameters => parameters
                .Add(p => p.Items, [new DataGridFiltersTest.Model("Sam", 56, Severity.Normal, null, null, null, null)])
                .Add(p => p.Filterable, true)
                .Add(p => p.FilterMode, DataGridFilterMode.ColumnFilterMenu)
                .Add(p => p.Columns, StatusPropertyColumn));

            await comp.Find(".filter-button").ClickAsync();
            var operatorSelect = popoverProvider.FindComponents<MudSelect<string>>().Single(x => x.Instance.Class == "filter-operator");
            await comp.InvokeAsync(() => operatorSelect.Instance.ValueChanged.InvokeAsync(FilterOperator.Enum.IsAnyOf));
            var valueSelect = popoverProvider.FindComponents<MudSelect<Enum>>().Single(x => x.Instance.Class == "filter-input");
            valueSelect.Instance.MultiSelection.Should().BeTrue();
            await comp.InvokeAsync(() => valueSelect.Instance.SelectedValuesChanged.InvokeAsync(new HashSet<Enum> { Severity.Normal }));

            await comp.InvokeAsync(() => operatorSelect.Instance.ValueChanged.InvokeAsync(FilterOperator.Enum.Is));

            var filterDefinition = comp.Instance.RenderedColumns.Single().FilterContext.FilterDefinition!;
            filterDefinition.Value.Should().BeNull();
            popoverProvider.FindComponents<MudSelect<Enum>>().Single(x => x.Instance.Class == "filter-input").Instance.MultiSelection.Should().BeFalse();
        }

        /// <summary>
        /// The filter row applies an is-any-of selection, picking the same operator again keeps it, and switching back to a single-value operator clears it.
        /// </summary>
        [Test]
        public async Task DataGridEnumIsAnyOf_FilterRow_FiltersAndClearsOnOperatorSwitch()
        {
            var popoverProvider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDataGrid<DataGridFiltersTest.Model>>(parameters => parameters
                .Add(p => p.Items,
                [
                    new DataGridFiltersTest.Model("Sam", 56, Severity.Normal, null, null, null, null),
                    new DataGridFiltersTest.Model("Alicia", 54, Severity.Info, null, null, null, null),
                    new DataGridFiltersTest.Model("John", 32, Severity.Warning, null, null, null, null)
                ])
                .Add(p => p.Filterable, true)
                .Add(p => p.FilterMode, DataGridFilterMode.ColumnFilterRow)
                .Add(p => p.Columns, StatusPropertyColumn));

            await comp.Find(".column-filter-menu button").ClickAsync();
            await popoverProvider.FindAll(".mud-menu-item").Single(x => x.TextContent.Trim() == "is any of").ClickAsync();
            var valueSelect = comp.FindComponents<MudSelect<Enum>>().Single();
            valueSelect.Instance.MultiSelection.Should().BeTrue();
            await comp.InvokeAsync(() => valueSelect.Instance.SelectedValuesChanged.InvokeAsync(new HashSet<Enum> { Severity.Normal, Severity.Info }));

            comp.FindAll("tbody tr").Count.Should().Be(2);

            await comp.Find(".column-filter-menu button").ClickAsync();
            await popoverProvider.FindAll(".mud-menu-item").Single(x => x.TextContent.Trim() == "is any of").ClickAsync();

            comp.FindAll("tbody tr").Count.Should().Be(2);

            await comp.Find(".column-filter-menu button").ClickAsync();
            await popoverProvider.FindAll(".mud-menu-item").Single(x => x.TextContent.Trim() == "is").ClickAsync();

            comp.Instance.FilterDefinitions.Single().Value.Should().BeNull();
            comp.FindComponents<MudSelect<Enum>>().Single().Instance.MultiSelection.Should().BeFalse();
            comp.FindAll("tbody tr").Count.Should().Be(3);
        }

        private static readonly object[] _isAnyOfValuesSetInCode = [new List<Severity> { Severity.Info }, Severity.Info];

        /// <summary>
        /// An is-any-of value set in code, as a typed collection or a single enum, shows in the filter row and filters the rows, and clearing the selection removes the filter.
        /// </summary>
        [TestCaseSource(nameof(_isAnyOfValuesSetInCode))]
        public async Task DataGridEnumIsAnyOf_FilterRow_ShowsValueSetInCode(object value)
        {
            var comp = Context.Render<MudDataGrid<DataGridFiltersTest.Model>>(parameters => parameters
                .Add(p => p.Items,
                [
                    new DataGridFiltersTest.Model("Sam", 56, Severity.Normal, null, null, null, null),
                    new DataGridFiltersTest.Model("Alicia", 54, Severity.Info, null, null, null, null),
                    new DataGridFiltersTest.Model("John", 32, Severity.Warning, null, null, null, null)
                ])
                .Add(p => p.Filterable, true)
                .Add(p => p.FilterMode, DataGridFilterMode.ColumnFilterRow)
                .Add(p => p.Columns, StatusPropertyColumn));
            var statusCell = comp.FindComponent<FilterHeaderCell<DataGridFiltersTest.Model>>();
            var definition = statusCell.Instance.Column.FilterContext.FilterDefinition!;
            definition.Operator = FilterOperator.Enum.IsAnyOf;
            definition.Value = value;

            await comp.InvokeAsync(() => statusCell.Instance.ApplyFilterAsync(definition));

            comp.FindAll("tbody tr").Count.Should().Be(1);
            var valueSelect = comp.FindComponents<MudSelect<Enum>>().Single();
            valueSelect.Instance.SelectedValues.Should().BeEquivalentTo(new Enum[] { Severity.Info });

            await comp.InvokeAsync(() => valueSelect.Instance.SelectedValuesChanged.InvokeAsync(new HashSet<Enum>()));

            definition.Value.Should().BeNull();
            comp.FindAll("tbody tr").Count.Should().Be(3);
        }

        [Test]
        public async Task DataGridFilterChangedSimpleApplyAndClear()
        {
            var comp = Context.Render<DataGridFilterChangedCallbacksTest>(parameters => parameters
                .Add(x => x.FilterMode, DataGridFilterMode.Simple));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterChangedCallbacksTest.Item>>();

            // Open the Simple filter panel with a blank filter on the first column.
            await comp.InvokeAsync(() => dataGrid.Instance.AddFilter());

            // Setting a value fires FilterChanged (previously only clearing did).
            var filterInput = comp.FindComponents<MudTextField<string>>().Single();
            await comp.InvokeAsync(async () => await filterInput.Instance.ValueChanged.InvokeAsync("second"));
            comp.Instance.FilterChanged.Should().BeTrue();
            comp.Instance.FilterChangedCallCount.Should().Be(1);

            // Changing the operator fires FilterChanged.
            var operatorSelect = comp.FindComponents<MudSelect<string>>().Single();
            await comp.InvokeAsync(async () => await operatorSelect.Instance.ValueChanged.InvokeAsync(FilterOperator.String.NotContains));
            comp.Instance.FilterChangedCallCount.Should().Be(2);

            // Clearing the filter fires FilterChanged.
            await comp.Find(".remove-filter-button").ClickAsync();
            comp.Instance.FilterChangedCallCount.Should().Be(3);
            dataGrid.Instance.FilterDefinitions.Should().BeEmpty();
        }

        /// <summary>
        /// Restored filter definitions use the rebuilt column presenter reported in issues #11178 and #12276.
        /// </summary>
        [Test]
        public async Task RestoredFilterDefinitionsUseCurrentColumnPresenter()
        {
            var popoverProvider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<DataGridRestoredFiltersTest>();
            var originalGrid = comp.FindComponent<MudDataGrid<DataGridRestoredFiltersTest.Item>>();

            await comp.InvokeAsync(() => originalGrid.Instance.AddFilter());
            var savedDefinition = originalGrid.Instance.FilterDefinitions.Should().ContainSingle().Subject;
            var originalColumn = originalGrid.Instance.RenderedColumns.Should().ContainSingle().Subject;
            savedDefinition.Column.Should().BeSameAs(originalColumn);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Visible, false));
            comp.FindComponents<MudDataGrid<DataGridRestoredFiltersTest.Item>>().Should().BeEmpty();
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Visible, true));

            var rebuiltGrid = comp.FindComponent<MudDataGrid<DataGridRestoredFiltersTest.Item>>();
            var currentColumn = rebuiltGrid.Instance.RenderedColumns.Should().ContainSingle().Subject;
            currentColumn.Should().NotBeSameAs(originalColumn);
            rebuiltGrid.Instance.FilterDefinitions.Should().ContainSingle().Which.Should().BeSameAs(savedDefinition);
            savedDefinition.Column.Should().BeSameAs(originalColumn);

            await comp.InvokeAsync(() => rebuiltGrid.Instance.OpenFilters());

            popoverProvider.Find(".filters-panel .filter-field .mud-select-input").TrimmedText().Should().Be("Name");
        }

        [Test]
        public async Task DataGridCommittedItemChangedOccursAfterSourceItemUpdateInFormEdit()
        {
            var comp = Context.Render<DataGridCommittedItemChangedTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCommittedItemChangedTest.Model>>();

            await dataGrid.FindAll("tbody tr")[1].ClickAsync();

            await comp.FindAll("div input")[0].ChangeAsync("Galadriel");
            await comp.FindAll("div input")[1].ChangeAsync(12);
            await comp.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();

            await comp.WaitForAssertionAsync(() =>
            {
                comp.Instance.EditedCopyNameWhenCommittedItemChanges.Should().Be("Galadriel");
                comp.Instance.SourceNameWhenCommittedItemChanges.Should().Be("Johanna");
                comp.Instance.CommittedItemChangedCalled.Should().BeTrue();
                comp.Instance.SourceNameWhenCommittedItemChanged.Should().Be("Galadriel");
                dataGrid.FindAll("td")[2].TextContent.Trim().Should().Be("Galadriel");
                dataGrid.FindAll("td")[3].TextContent.Trim().Should().Be("12");
            });
        }

        [Test]
        public async Task DataGridEditComplexPropertyExpression()
        {
            var comp = Context.Render<DataGridEditComplexPropertyExpressionTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEditComplexPropertyExpressionTest.Item>>();

            dataGrid.Render();

            // Make sure that the value is as expected before we try to change it
            comp.Instance.Items[0].Name.Should().Be("A");
            comp.Instance.Items[0].SubItem.SubProperty.Should().Be("A-D");
            comp.Instance.Items[0].SubItem.SubItem2.SubProperty2.Should().Be("A-D-E");

            // Edit an item 'normally'
            await dataGrid.FindAll(".mud-table-body tr td input")[0].ChangeAsync("Test 1");
            comp.Instance.Items[0].Name.Should().Be("Test 1");

            // Edit an item that has a sub property like x.Something.SomethingElse
            await dataGrid.FindAll(".mud-table-body tr td input")[1].ChangeAsync("Test 2");
            comp.Instance.Items[0].SubItem.SubProperty.Should().Be("Test 2");

            // Edit an item that has a sub property like x.Something.SomethingElse.SomethingElseAgain
            await dataGrid.FindAll(".mud-table-body tr td input")[2].ChangeAsync("Test 3");
            comp.Instance.Items[0].SubItem.SubItem2.SubProperty2.Should().Be("Test 3");
        }

        /// <summary>
        /// Clicking a group's expander renders only that group, and the grid keeps the new state when it renders again.
        /// </summary>
        [Test]
        public async Task DataGridGroupExpander_RendersOnlyItsGroup()
        {
            var comp = Context.Render<DataGridGroupExpandedTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridGroupExpandedTest.Fruit>>();
            var groupRows = dataGrid.FindComponents<DataGridGroupRow<DataGridGroupExpandedTest.Fruit>>();
            groupRows.Count.Should().Be(2);
            var otherGroupRenders = groupRows[1].RenderCount;

            await groupRows[0].Find(".mud-table-row-expander").ClickAsync();

            dataGrid.Markup.Should().NotContain("Apple").And.Contain("Orange");
            groupRows[1].RenderCount.Should().Be(otherGroupRenders);

            // A grid render afterwards keeps the collapsed group collapsed and the other one expanded.
            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Count", SortDirection.Descending, x => x.Count));

            dataGrid.Markup.Should().NotContain("Apple").And.Contain("Orange");

            await dataGrid.FindComponents<DataGridGroupRow<DataGridGroupExpandedTest.Fruit>>()[0].Find(".mud-table-row-expander").ClickAsync();

            dataGrid.Markup.Should().Contain("Apple").And.Contain("Orange");
        }

        [Test]
        public void DataGridOnContextMenuClickWhenIsGrouped()
        {
            var comp = Context.Render<DataGridGroupExpandedTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridGroupExpandedTest.Fruit>>();

            // Include callbacks in test coverage.
            dataGrid.Instance.RowContextMenuClick.HasDelegate.Should().Be(true);

            // Make sure that the callbacks have not been fired yet.
            comp.Instance.RowContextMenuClicked.Should().Be(false);

            // Fire RowContextMenuClick
            dataGrid.FindAll(".mud-table-body tr")[1].ContextMenu();

            // Make sure that the callbacks have been fired.
            comp.Instance.RowContextMenuClicked.Should().Be(true);
        }

        [Test]
        public async Task DataGridServerSideSortable()
        {
            var comp = Context.Render<DataGridServerSideSortableTest>(parameters =>
                parameters.Add(x => x.ServerDelay, TimeSpan.Zero));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridServerSideSortableTest.Item>>();

            var cells = dataGrid.FindAll("td");
            cells.Count.Should().Be(21, because: "We have 7 data rows with three columns");

            // Check the values of rows without sorting
            cells[0].TextContent.Should().Be("B"); cells[1].TextContent.Should().Be("42"); cells[2].TextContent.Should().Be("555");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("73"); cells[5].TextContent.Should().Be("7");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("11"); cells[8].TextContent.Should().Be("4444");
            cells[9].TextContent.Should().Be("C"); cells[10].TextContent.Should().Be("33"); cells[11].TextContent.Should().Be("33333");
            cells[12].TextContent.Should().Be("A"); cells[13].TextContent.Should().Be("99"); cells[14].TextContent.Should().Be("66");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Ascending, x => { return x.Name; }));
            cells = dataGrid.FindAll("td");

            // Check the values of rows - should be sorted ascending by Name.
            cells[0].TextContent.Should().Be("A"); cells[1].TextContent.Should().Be("73"); cells[2].TextContent.Should().Be("7");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("11"); cells[5].TextContent.Should().Be("4444");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("99"); cells[8].TextContent.Should().Be("66");
            cells[9].TextContent.Should().Be("B"); cells[10].TextContent.Should().Be("42"); cells[11].TextContent.Should().Be("555");
            cells[12].TextContent.Should().Be("C"); cells[13].TextContent.Should().Be("33"); cells[14].TextContent.Should().Be("33333");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Descending, x => { return x.Name; }));
            cells = dataGrid.FindAll("td");

            // Check the values of rows - should be sorted descending by A.
            cells[0].TextContent.Should().Be("C"); cells[1].TextContent.Should().Be("33"); cells[2].TextContent.Should().Be("33333");
            cells[3].TextContent.Should().Be("C"); cells[4].TextContent.Should().Be("44"); cells[5].TextContent.Should().Be("1111111");
            cells[6].TextContent.Should().Be("C"); cells[7].TextContent.Should().Be("55"); cells[8].TextContent.Should().Be("222222");
            cells[9].TextContent.Should().Be("B"); cells[10].TextContent.Should().Be("42"); cells[11].TextContent.Should().Be("555");
            cells[12].TextContent.Should().Be("A"); cells[13].TextContent.Should().Be("73"); cells[14].TextContent.Should().Be("7");
            cells[15].TextContent.Should().Be("A"); cells[16].TextContent.Should().Be("11"); cells[17].TextContent.Should().Be("4444");
            cells[18].TextContent.Should().Be("A"); cells[19].TextContent.Should().Be("99"); cells[20].TextContent.Should().Be("66");

            await comp.InvokeAsync(() => dataGrid.Instance.RemoveSortAsync("Name"));
            cells = dataGrid.FindAll("td");

            // Check the values of rows - should be the default order of the items.
            cells[0].TextContent.Should().Be("B"); cells[1].TextContent.Should().Be("42"); cells[2].TextContent.Should().Be("555");
            cells[3].TextContent.Should().Be("A"); cells[4].TextContent.Should().Be("73"); cells[5].TextContent.Should().Be("7");
            cells[6].TextContent.Should().Be("A"); cells[7].TextContent.Should().Be("11"); cells[8].TextContent.Should().Be("4444");
            cells[9].TextContent.Should().Be("C"); cells[10].TextContent.Should().Be("33"); cells[11].TextContent.Should().Be("33333");
            cells[12].TextContent.Should().Be("A"); cells[13].TextContent.Should().Be("99"); cells[14].TextContent.Should().Be("66");
            cells[15].TextContent.Should().Be("C"); cells[16].TextContent.Should().Be("44"); cells[17].TextContent.Should().Be("1111111");
            cells[18].TextContent.Should().Be("C"); cells[19].TextContent.Should().Be("55"); cells[20].TextContent.Should().Be("222222");

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SortMode, SortMode.None));
            dataGrid.Instance.DropContainerHasChanged();
            // Since Sortable is now false, the click handler (and element holding it) should no longer exist.
            dataGrid.FindAll(".column-header .sortable-column-header").Should().BeEmpty();
        }

        /// <summary>
        /// Rows loaded through <c>ServerData</c> keep the order the server sorted them in, with or without a pager (#10824).
        /// </summary>
        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        public async Task ServerDataRowsKeepTheServerSortOrder(bool withPager, bool virtualize)
        {
            // The server sorts the names by their number, so "File 2" comes before "File 10".
            // The grid's own comparison puts "File 10" before "File 2", so sorting the rows again would change their order.
            var serverItems = new List<TestDataItem>
            {
                new() { Name = "File 2" },
                new() { Name = "File 10" },
                new() { Name = "File 1" }
            };

            Task<GridData<TestDataItem>> ServerData(GridState<TestDataItem> state, CancellationToken token)
            {
                IEnumerable<TestDataItem> items = serverItems;
                var sortDefinition = state.SortDefinitions.SingleOrDefault();
                if (sortDefinition is not null)
                {
                    Func<TestDataItem, int> fileNumber = item => int.Parse(item.Name["File ".Length..], CultureInfo.InvariantCulture);
                    items = sortDefinition.Descending ? items.OrderByDescending(fileNumber) : items.OrderBy(fileNumber);
                }

                return Task.FromResult(new GridData<TestDataItem> { Items = items.ToList(), TotalItems = serverItems.Count });
            }

            RenderFragment pager = builder =>
            {
                builder.OpenComponent<MudDataGridPager<TestDataItem>>(0);
                builder.CloseComponent();
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.ServerData, ServerData)
                .Add(p => p.Virtualize, virtualize)
                .Add(p => p.PagerContent, withPager ? pager : null)
                .Add(p => p.Columns, NamePropertyColumn));

            string[] RowNames() => comp.FindAll("tbody tr.mud-table-row td").Select(cell => cell.TextContent).ToArray();

            RowNames().Should().Equal("File 2", "File 10", "File 1");

            await comp.Find("th .sortable-column-header").ClickAsync();
            RowNames().Should().Equal("File 1", "File 2", "File 10");

            await comp.Find("th .sortable-column-header").ClickAsync();
            RowNames().Should().Equal("File 10", "File 2", "File 1");
        }

        [Test]
        public async Task FilterDefinitionString()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();
            var nameColumn = dataGrid.Instance.GetColumnByPropertyName("Name");

            var filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>();
            Func<DataGridFiltersTest.Model, bool> func = null;

            #region FilterOperator.String.Contains

            //default Case sensitivity
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.Contains,
                Value = "Joe"
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Does not contain", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("joe", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeFalse();

            //case insensitive
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.Contains,
                Value = "Joe"
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.CaseInsensitive));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Does not contain", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeFalse();

            // null value default case sensitivity
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.Contains,
                Value = null,
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.Default));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Does not contain", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeTrue();

            // null value default case insensitive
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.Contains,
                Value = null
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.CaseInsensitive));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Does not contain", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.String.NotContains

            // default case sensitivity
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.NotContains,
                Value = "Joe"
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.Default));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Does not contain", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeFalse();

            // case insensitive
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.NotContains,
                Value = "Joe"
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.CaseInsensitive));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Does not contain", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("joe", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.NotContains,
                Value = null
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.Default));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Does not contain", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.String.Equal

            //default case sensitivity
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.Equal,
                Value = "Joe"
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Not Joe", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("joe", 45, null, null, null, null, null)).Should().BeFalse();

            //case insensitive
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.Equal,
                Value = "Joe"
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.CaseInsensitive));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Not Joe", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("joe", 45, null, null, null, null, null)).Should().BeTrue();

            // null value default case sensitivity
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.Equal,
                Value = null,
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.Default));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Joe Not", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeTrue();

            // null value case insensitive
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.Equal,
                Value = null
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.CaseInsensitive));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Joe Not", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.String.NotEqual

            //default case sensitivity
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.NotEqual,
                Value = "Joe"
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.Default));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Not Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("joe", 45, null, null, null, null, null)).Should().BeTrue();

            //case insensitive
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.NotEqual,
                Value = "Joe"
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.CaseInsensitive));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Not Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("joe", 45, null, null, null, null, null)).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.NotEqual,
                Value = null
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.Default));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Joe Not", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.String.StartsWith

            //default case sensitivity
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.StartsWith,
                Value = "Joe"
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Not Joe", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("joe", 45, null, null, null, null, null)).Should().BeFalse();

            //case insensitive
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.StartsWith,
                Value = "Joe"
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.CaseInsensitive));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Not Joe", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("joe", 45, null, null, null, null, null)).Should().BeTrue();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.StartsWith,
                Value = null
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.Default));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Not Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.String.EndsWith

            //default case sensitivity
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.EndsWith,
                Value = "Joe"
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Joe Not", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("joe", 45, null, null, null, null, null)).Should().BeFalse();

            //case insensitive
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.EndsWith,
                Value = "Joe"
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.CaseInsensitive));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Joe Not", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("joe", 45, null, null, null, null, null)).Should().BeTrue();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.EndsWith,
                Value = null
            };
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.FilterCaseSensitivity, DataGridFilterCaseSensitivity.Default));
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Joe Not", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.String.Empty

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.Empty,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Joe Not", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new(string.Empty, 45, null, null, null, null, null)).Should().BeTrue();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.NotEmpty,
                Value = null,
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Joe Not", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new(string.Empty, 45, null, null, null, null, null)).Should().BeFalse();

            #endregion

            #region FilterOperator.String.NotEmpty

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.NotEmpty,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Joe Not", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new(string.Empty, 45, null, null, null, null, null)).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.NotEmpty,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Joe Not", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("", 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new(string.Empty, 45, null, null, null, null, null)).Should().BeFalse();

            #endregion

            // handle null operator
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = nameColumn,
                Operator = null,
                Value = "Joe"
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Joe Not", 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new(null, 45, null, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
        }

        [Test]
        public void FilterDefinitionBool()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();
            var hiredColumn = dataGrid.Instance.GetColumnByPropertyName("Hired");

            #region FilterOperator.Boolean.Is

            var filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = hiredColumn,
                Operator = FilterOperator.Boolean.Is,
                Value = true
            };
            var func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, false, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, true, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = hiredColumn,
                Operator = FilterOperator.Boolean.Is,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, false, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, true, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            // null operator
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = hiredColumn,
                Operator = null,
                Value = true
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, false, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, true, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
        }

        [Test]
        public void FilterDefinitionEnum()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();
            var statusColumn = dataGrid.Instance.GetColumnByPropertyName("Status");

            #region FilterOperator.Enum.Is

            var filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = statusColumn,
                Operator = FilterOperator.Enum.Is,
                Value = Severity.Normal
            };
            var func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 456, Severity.Info, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, Severity.Normal, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = statusColumn,
                Operator = FilterOperator.Enum.Is,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 456, Severity.Info, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, Severity.Normal, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.Enum.IsNot

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = statusColumn,
                Operator = FilterOperator.Enum.IsNot,
                Value = Severity.Normal
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 456, Severity.Normal, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, Severity.Info, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = statusColumn,
                Operator = FilterOperator.Enum.IsNot,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 456, Severity.Normal, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, Severity.Info, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            // FilterOperator.Enum.IsAnyOf
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = statusColumn,
                Operator = FilterOperator.Enum.IsAnyOf,
                Value = new List<Enum> { Severity.Normal, Severity.Info }
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 456, Severity.Info, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, Severity.Normal, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, Severity.Warning, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();

            // typed collection
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = statusColumn,
                Operator = FilterOperator.Enum.IsAnyOf,
                Value = new[] { Severity.Warning }
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 456, Severity.Warning, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, Severity.Info, null, null, null, null)).Should().BeFalse();

            // empty collection
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = statusColumn,
                Operator = FilterOperator.Enum.IsAnyOf,
                Value = new List<Enum>()
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 456, Severity.Normal, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #region FilterOperator.Enum.Empty

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = statusColumn,
                Operator = FilterOperator.Enum.Empty
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 456, Severity.Normal, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, Severity.Info, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.Enum.NotEmpty

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = statusColumn,
                Operator = FilterOperator.Enum.NotEmpty
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 456, Severity.Normal, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, Severity.Info, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();

            #endregion

            // null operator
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = statusColumn,
                Operator = null,
                Value = Severity.Normal
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 456, Severity.Normal, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, Severity.Info, null, null, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
        }

        [Test]
        public void FilterDefinitionDateTime()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();
            var dateColumn = dataGrid.Instance.GetColumnByPropertyName("HiredOn");
            var utcnow = DateTime.UtcNow;

            #region FilterOperator.DateTime.Is

            var filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.Is,
                Value = utcnow
            };
            var func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.Is,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.DateTime.IsNot

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.IsNot,
                Value = utcnow
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.IsNot,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.DateTime.After

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.After,
                Value = utcnow
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.After,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.DateTime.OnOrAfter

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.OnOrAfter,
                Value = utcnow
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.OnOrAfter,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.DateTime.Before

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.Before,
                Value = utcnow
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.Before,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.DateTime.OnOrBefore

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.OnOrBefore,
                Value = utcnow
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.OnOrBefore,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.DateTime.Empty

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.Empty,
                Value = utcnow
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.Empty,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.DateTime.NotEmpty

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.NotEmpty,
                Value = utcnow
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateTime.NotEmpty,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();

            #endregion

            // null operator
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dateColumn,
                Operator = null,
                Value = utcnow
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 45, null, null, utcnow, null, null)).Should().BeTrue();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
        }

        [Test]
        public void FilterDefinitionDateOnly()
        {
            var comp = Context.Render<DataGridDateOnlyFilterTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridDateOnlyFilterTest.Model>>();
            var dateColumn = dataGrid.Instance.GetColumnByPropertyName("HiredOn");
            var testDate = new DateOnly(2020, 3, 10);

            #region FilterOperator.DateOnly.Is

            var filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.Is,
                Value = testDate
            };
            var func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeTrue();
            func.Invoke(new("Joe", 32, null)).Should().BeFalse();
            func.Invoke(new("Ira", 27, new DateOnly(2011, 1, 2))).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.Is,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeTrue();
            func.Invoke(new("Joe", 32, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.DateOnly.IsNot

            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.IsNot,
                Value = testDate
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeFalse();
            func.Invoke(new("Joe", 32, null)).Should().BeTrue();
            func.Invoke(new("Ira", 27, new DateOnly(2011, 1, 2))).Should().BeTrue();

            // null value
            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.IsNot,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeTrue();
            func.Invoke(new("Joe", 32, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.DateOnly.After

            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.After,
                Value = testDate
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeFalse();
            func.Invoke(new("Joe", 32, null)).Should().BeFalse();
            func.Invoke(new("John", 32, new DateOnly(2022, 6, 15))).Should().BeTrue();

            // null value
            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.After,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeTrue();
            func.Invoke(new("Joe", 32, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.DateOnly.OnOrAfter

            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.OnOrAfter,
                Value = testDate
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeTrue();
            func.Invoke(new("Joe", 32, null)).Should().BeFalse();
            func.Invoke(new("John", 32, new DateOnly(2022, 6, 15))).Should().BeTrue();

            // null value
            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.OnOrAfter,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeTrue();
            func.Invoke(new("Joe", 32, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.DateOnly.Before

            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.Before,
                Value = testDate
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeFalse();
            func.Invoke(new("Joe", 32, null)).Should().BeFalse();
            func.Invoke(new("Ira", 27, new DateOnly(2011, 1, 2))).Should().BeTrue();

            // null value
            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.Before,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeTrue();
            func.Invoke(new("Joe", 32, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.DateOnly.OnOrBefore

            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.OnOrBefore,
                Value = testDate
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeTrue();
            func.Invoke(new("Joe", 32, null)).Should().BeFalse();
            func.Invoke(new("Ira", 27, new DateOnly(2011, 1, 2))).Should().BeTrue();

            // null value
            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.OnOrBefore,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeTrue();
            func.Invoke(new("Joe", 32, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.DateOnly.Empty

            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.Empty,
                Value = testDate
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeFalse();
            func.Invoke(new("Joe", 32, null)).Should().BeTrue();
            func.Invoke(new("Ira", 27, new DateOnly(2011, 1, 2))).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.Empty,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeFalse();
            func.Invoke(new("Joe", 32, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.DateOnly.NotEmpty

            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.NotEmpty,
                Value = testDate
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeTrue();
            func.Invoke(new("Joe", 32, null)).Should().BeFalse();
            func.Invoke(new("Ira", 27, new DateOnly(2011, 1, 2))).Should().BeTrue();

            // null value
            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = FilterOperator.DateOnly.NotEmpty,
                Value = null
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeTrue();
            func.Invoke(new("Joe", 32, null)).Should().BeFalse();

            #endregion

            // null operator
            filterDefinition = new FilterDefinition<DataGridDateOnlyFilterTest.Model>
            {
                Column = dateColumn,
                Operator = null,
                Value = testDate
            };
            func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 56, testDate)).Should().BeTrue();
            func.Invoke(new("Joe", 32, null)).Should().BeTrue();
        }

        [Test]
        public void FilterDefinitionNumber()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();
            var ageColumn = dataGrid.Instance.GetColumnByPropertyName("Age");

            #region FilterOperator.Number.Equal

            var filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = ageColumn,
                Operator = FilterOperator.Number.Equal,
                Value = 45
            };
            var func = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func.Invoke(new("Sam", 456, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Sam", null, null, null, null, null, null)).Should().BeFalse();
            func.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = ageColumn,
                Operator = FilterOperator.Number.Equal,
                Value = null
            };
            var func2 = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            // data type is an int
            func2.Invoke(new("Sam", 456, null, null, null, null, null)).Should().BeTrue();
            func2.Invoke(new("Sam", null, null, null, null, null, null)).Should().BeTrue();
            func2.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.Number.NotEqual

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = ageColumn,
                Operator = FilterOperator.Number.NotEqual,
                Value = 45
            };
            var func3 = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func3.Invoke(new("Sam", 456, null, null, null, null, null)).Should().BeTrue();
            func3.Invoke(new("Sam", null, null, null, null, null, null)).Should().BeTrue();
            func3.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = ageColumn,
                Operator = FilterOperator.Number.NotEqual,
                Value = null
            };
            var func4 = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func4.Invoke(new("Sam", 456, null, null, null, null, null)).Should().BeTrue();
            func4.Invoke(new("Sam", null, null, null, null, null, null)).Should().BeTrue();
            func4.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.Number.GreaterThan

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = ageColumn,
                Operator = FilterOperator.Number.GreaterThan,
                Value = 45
            };
            var func5 = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func5.Invoke(new("Sam", 456, null, null, null, null, null)).Should().BeTrue();
            func5.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();
            func5.Invoke(new("Joe", null, null, null, null, null, null)).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = ageColumn,
                Operator = FilterOperator.Number.GreaterThan,
                Value = null
            };
            var func6 = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func6.Invoke(new("Sam", 456, null, null, null, null, null)).Should().BeTrue();
            func6.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func6.Invoke(new("Joe", null, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.Number.LessThan

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = ageColumn,
                Operator = FilterOperator.Number.LessThan,
                Value = 45
            };
            var func7 = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func7.Invoke(new("Sam", 4, null, null, null, null, null)).Should().BeTrue();
            func7.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeFalse();
            func7.Invoke(new("Joe", null, null, null, null, null, null)).Should().BeFalse();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = ageColumn,
                Operator = FilterOperator.Number.LessThan,
                Value = null
            };
            var func8 = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func8.Invoke(new("Sam", 4, null, null, null, null, null)).Should().BeTrue();
            func8.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
            func8.Invoke(new("Joe", null, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.Number.GreaterThanOrEqual

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = ageColumn,
                Operator = FilterOperator.Number.GreaterThanOrEqual,
                Value = 45
            };
            var func9 = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func9.Invoke(new("Sam", 4, null, null, null, null, null)).Should().BeFalse();
            func9.Invoke(new("Sam", null, null, null, null, null, null)).Should().BeFalse();
            func9.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = ageColumn,
                Operator = FilterOperator.Number.GreaterThanOrEqual,
                Value = null
            };
            var func10 = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func10.Invoke(new("Sam", 4, null, null, null, null, null)).Should().BeTrue();
            func10.Invoke(new("Sam", null, null, null, null, null, null)).Should().BeTrue();
            func10.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            #region FilterOperator.Number.LessThanOrEqual

            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = ageColumn,
                Operator = FilterOperator.Number.LessThanOrEqual,
                Value = 45
            };
            var func11 = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func11.Invoke(new("Sam", 46, null, null, null, null, null)).Should().BeFalse();
            func11.Invoke(new("Sam", null, null, null, null, null, null)).Should().BeFalse();
            func11.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            // null value
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = ageColumn,
                Operator = FilterOperator.Number.LessThanOrEqual,
                Value = null
            };
            var func12 = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func12.Invoke(new("Sam", 46, null, null, null, null, null)).Should().BeTrue();
            func12.Invoke(new("Sam", null, null, null, null, null, null)).Should().BeTrue();
            func12.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();

            #endregion

            // null operator
            filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = ageColumn,
                Operator = null,
                Value = 45
            };
            var func13 = filterDefinition.GenerateFilterFunction(new FilterOptions
            {
                FilterCaseSensitivity = dataGrid.Instance.FilterCaseSensitivity
            });
            func13.Invoke(new("Sam", 456, null, null, null, null, null)).Should().BeTrue();
            func13.Invoke(new("Sam", null, null, null, null, null, null)).Should().BeTrue();
            func13.Invoke(new("Joe", 45, null, null, null, null, null)).Should().BeTrue();
        }

        [Test]
        public async Task FilterDefinitionReplaceWithCustom()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();
            dataGrid.Instance.SetDefaultFilterDefinition<CustomFilterDefinitionMock<DataGridFiltersTest.Model>>();

            await comp.InvokeAsync(() => dataGrid.Instance.OpenFilters());

            // add a filter via the AddFilter method
            await comp.InvokeAsync(() => dataGrid.Instance.AddFilter());

            // check the number of filters displayed in the filters panel
            comp.FindAll(".filters-panel .mud-grid-item.d-flex").Count.Should().Be(1);

            var filterDefinitionInstance = dataGrid.Instance.FilterDefinitions.FirstOrDefault();
            dataGrid.Instance.FilterDefinitions.Count.Should().Be(1);
            filterDefinitionInstance.Should().NotBeNull();
            filterDefinitionInstance.Should().BeOfType<CustomFilterDefinitionMock<DataGridFiltersTest.Model>>();
        }

        [Test]
        public async Task DataGridClickFilterButton()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();
            IElement FilterButton() => dataGrid.FindAll(".filter-button")[0];

            // click on the filter button
            await FilterButton().ClickAsync();

            // check the number of filters displayed in the filters panel is 1
            comp.FindAll(".filters-panel .mud-grid-item.d-flex").Count.Should().Be(1);
            // click again on the filter button
            await FilterButton().ClickAsync();

            // check the number of filters displayed in the filters panel is still 1 (no duplicate filter)
            comp.FindAll(".filters-panel .mud-grid-item.d-flex").Count.Should().Be(1);
        }

        [Test]
        public async Task DataGrid_OpenFilters_FromHeaderFilterButton_SetsAutoFocusOnMatchingFilter()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();

            var nameColumn = dataGrid.Instance.GetColumnByPropertyName("Name");
            var ageColumn = dataGrid.Instance.GetColumnByPropertyName("Age");

            await comp.InvokeAsync(() =>
            {
                dataGrid.Instance.FilterDefinitions.Add(new FilterDefinition<DataGridFiltersTest.Model>
                {
                    Id = Guid.NewGuid(),
                    Column = nameColumn,
                    Operator = FilterOperator.String.Contains,
                    Value = "Sam"
                });
                dataGrid.Instance.FilterDefinitions.Add(new FilterDefinition<DataGridFiltersTest.Model>
                {
                    Id = Guid.NewGuid(),
                    Column = ageColumn,
                    Operator = FilterOperator.Number.GreaterThan,
                    Value = 30
                });
            });

            var ageHeaderCell = dataGrid.FindComponents<HeaderCell<DataGridFiltersTest.Model>>()
                .First(x => x.Instance.Column?.PropertyName == "Age");

            await comp.InvokeAsync(() => ageHeaderCell.Instance.OpenFilters(new MouseEventArgs
            {
                PageX = 100,
                PageY = 200
            }));

            comp.FindAll(".filters-panel .mud-grid-item.d-flex").Count.Should().Be(2);

            var filterFieldSelects = comp.FindComponents<MudSelect<Column<DataGridFiltersTest.Model>>>()
                .Where(x => x.Instance.Class == "filter-field")
                .ToArray();

            filterFieldSelects.Should().HaveCount(2);
            filterFieldSelects.Count(x => x.Instance.AutoFocus).Should().Be(1);
            filterFieldSelects[0].Instance.AutoFocus.Should().BeFalse();
            filterFieldSelects[1].Instance.AutoFocus.Should().BeTrue();
        }

        [Test]
        public async Task DataGridCloseFilters()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();
            IElement FilterButton() => dataGrid.FindAll(".filter-button")[0];

            // Helper method to select a filter operator and verify the outcome
            async Task SelectFilterOperator(int operatorIndex, int expectedFilterCount)
            {
                // Ensure the filter panel is open before interacting
                if (comp.FindAll(".filters-panel .mud-grid-item.d-flex").Count == 0)
                {
                    await FilterButton().ClickAsync();
                    await comp.WaitForElementAsync(".filter-operator");
                }

                // Open the operator dropdown and select an item
                await comp.Find(".filter-operator").MouseDownAsync(new MouseEventArgs());
                var listItems = await comp.WaitForElementsAsync(".mud-list .mud-list-item");
                await listItems[operatorIndex].ClickAsync();

                // Click the overlay to close the dropdown and commit the selection
                await comp.Find(".mud-overlay").ClickAsync();

                // Assert that the number of active filters is correct
                await comp.WaitForAssertionAsync(() =>
                {
                    dataGrid.Instance.FilterDefinitions.Count.Should().Be(expectedFilterCount);
                });

                // Close the filter panel to ensure a clean state for the next test
                if (comp.FindAll(".filters-panel .mud-grid-item.d-flex").Count > 0)
                {
                    await FilterButton().ClickAsync();
                }
            }

            // 1. Initial state: Open the filter panel and confirm it's visible
            await FilterButton().ClickAsync();
            await comp.WaitForAssertionAsync(() => comp.FindAll(".filters-panel .mud-grid-item.d-flex").Count.Should().Be(1));

            // 2. Test operators that should be removed when their value is empty
            await SelectFilterOperator(0, 0); // "contains"
            await SelectFilterOperator(1, 0); // "not contains"
            await SelectFilterOperator(2, 0); // "equals"
            await SelectFilterOperator(3, 0); // "not equals"
            await SelectFilterOperator(4, 0); // "starts with"
            await SelectFilterOperator(5, 0); // "ends with"

            // 3. Test operators that are valid without a value
            await SelectFilterOperator(6, 1); // "is empty"
            await SelectFilterOperator(7, 1); // "is not empty"
        }

        /// <summary>
        /// Escape from any control in the Simple filters panel closes it and drops the incomplete filter (#13253).
        /// </summary>
        [Test]
        public async Task DataGridSimpleFilter_Escape_ClosesPanel()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();

            await comp.Find(".filter-button").ClickAsync();
            dataGrid.Instance.FilterDefinitions.Should().ContainSingle();

            await comp.Find(".filters-panel .filter-operator").KeyDownAsync(new KeyboardEventArgs { Key = "a" });
            comp.FindAll(".filters-panel").Count.Should().Be(1);

            await comp.Find(".filters-panel .filter-operator").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

            comp.FindAll(".filters-panel").Should().BeEmpty();
            dataGrid.Instance.FilterDefinitions.Should().BeEmpty();
        }

        [Test]
        public async Task DataGridFilters()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();

            // test filter definition on the Name property (string contains)
            var stringFilterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.GetColumnByPropertyName("Name"),
                Operator = "contains",
                Value = "John"
            };

            // test filter definition on the Age property (int >)
            var intFilterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.GetColumnByPropertyName("Age"),
                Operator = ">",
                Value = 30
            };

            // test filter definition on the Status property (Enum is)
            var enumFilterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.GetColumnByPropertyName("Status"),
                Operator = "is",
                Value = Severity.Normal
            };

            // test filter definition on the Hired property (Bool is)
            var boolFilterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.GetColumnByPropertyName("Hired"),
                Operator = "is",
                Value = true
            };

            // test filter definition on the Hired property (Bool null)
            var boolFilterDefinitionWithNull = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.GetColumnByPropertyName("Hired"),
                Value = null
            };

            // test filter definition on the HiredOn property (DateTime is)
            var dateTimeFilterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.GetColumnByPropertyName("HiredOn"),
                Operator = "is",
                Value = DateTime.UtcNow.Date
            };

            // test filter definition on the HiredOn property (DateTime null)
            var dateTimeFilterDefinitionWithNull = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.GetColumnByPropertyName("HiredOn"),
                Value = null
            };

            // test filter definition on the StartDate property (DateOnly is)
            var dateOnlyFilterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.GetColumnByPropertyName("StartDate"),
                Operator = "is",
                Value = new DateOnly(2020, 3, 10)
            };

            // test filter definition on the StartDate property (DateOnly null)
            var dateOnlyFilterDefinitionWithNull = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.GetColumnByPropertyName("StartDate"),
                Value = null
            };

            // test filter definition on the ApplicationId property (Guid equals)
            var guidFilterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.GetColumnByPropertyName("ApplicationId"),
                Operator = "equals",
                Value = Guid.NewGuid()
            };

            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(stringFilterDefinition));
            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(intFilterDefinition));
            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(enumFilterDefinition));
            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(boolFilterDefinition));
            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(dateTimeFilterDefinition));
            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(dateOnlyFilterDefinition));
            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(guidFilterDefinition));
            await comp.InvokeAsync(() => dataGrid.Instance.OpenFilters());

            // check the number of filters displayed in the filters panel
            comp.FindAll(".filters-panel .mud-grid-item.d-flex").Count.Should().Be(7);

            // click the Add Filter button in the filters panel to add a filter
            await comp.FindAll(".filters-panel-content > button")[0].ClickAsync();

            // check the number of filters displayed in the filters panel is 1 more because we added a filter
            comp.FindAll(".filters-panel .mud-grid-item.d-flex").Count.Should().Be(8);

            // add a filter via the AddFilter method
            await comp.InvokeAsync(() => dataGrid.Instance.AddFilter());

            // check the number of filters displayed in the filters panel is 1 more because we added a filter
            comp.FindAll(".filters-panel .mud-grid-item.d-flex").Count.Should().Be(9);

            // add a filter via the AddFilter method
            //await comp.InvokeAsync(() => dataGrid.Instance.AddFilter(Guid.NewGuid(), "Status"));
            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.RenderedColumns.FirstOrDefault(x => x.PropertyName == "Status")
            }));

            // check the number of filters displayed in the filters panel is 1 more because we added a filter
            comp.FindAll(".filters-panel .mud-grid-item.d-flex").Count.Should().Be(10);

            // toggle the filters menu (should be closed after this)
            await comp.InvokeAsync(() => dataGrid.Instance.ToggleFiltersMenu());
            comp.FindAll(".filters-panel").Count.Should().Be(0);

            // test internal filter class for string data type.
            var internalFilter = new Filter<DataGridFiltersTest.Model>(dataGrid.Instance, stringFilterDefinition, null);
            stringFilterDefinition.Column.dataType.Should().Be(typeof(string));
            await comp.InvokeAsync(() => internalFilter.StringValueChangedAsync("J"));
            stringFilterDefinition.Value.Should().Be("J");

            // test internal filter class for number data type.
            internalFilter = new Filter<DataGridFiltersTest.Model>(dataGrid.Instance, intFilterDefinition, null);
            intFilterDefinition.Column.dataType.Should().Be(typeof(int?));
            await comp.InvokeAsync(() => internalFilter.NumberValueChangedAsync(35));
            intFilterDefinition.Value.Should().Be(35);

            // test internal filter class for enum data type.
            internalFilter = new Filter<DataGridFiltersTest.Model>(dataGrid.Instance, enumFilterDefinition, null);
            enumFilterDefinition.Column.dataType.Should().Be(typeof(Severity?));
            await comp.InvokeAsync(() => internalFilter.EnumValueChangedAsync(Severity.Warning));
            enumFilterDefinition.Value.Should().Be(Severity.Warning);
            enumFilterDefinition.FieldType.IsEnum.Should().Be(true);

            // test internal filter class for bool data type.
            internalFilter = new Filter<DataGridFiltersTest.Model>(dataGrid.Instance, boolFilterDefinition, null);
            boolFilterDefinition.Column.dataType.Should().Be(typeof(bool?));
            await comp.InvokeAsync(() => internalFilter.BoolValueChangedAsync(false));
            boolFilterDefinition.Value.Should().Be(false);

            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(boolFilterDefinitionWithNull)); // Test adding Bool filter with null value
            boolFilterDefinitionWithNull.Value.Should().BeNull();

            // test internal filter class for datetime data type
            var date = DateTime.UtcNow;
            internalFilter = new Filter<DataGridFiltersTest.Model>(dataGrid.Instance, dateTimeFilterDefinition, null);
            dateTimeFilterDefinition.Column.dataType.Should().Be(typeof(DateTime?));

            await comp.InvokeAsync(() => internalFilter.DateValueChangedAsync(date));
            dateTimeFilterDefinition.Value.Should().Be(date.Date);

            await comp.InvokeAsync(() => internalFilter.TimeValueChangedAsync(date.TimeOfDay));
            dateTimeFilterDefinition.Value.Should().Be(date);

            await comp.InvokeAsync(() => internalFilter.TimeValueChangedAsync(null));
            dateTimeFilterDefinition.Value.Should().Be(date.Date);

            await comp.InvokeAsync(() => internalFilter.DateValueChangedAsync(null));
            dateTimeFilterDefinition.Value.Should().BeNull();

            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(dateTimeFilterDefinitionWithNull)); // Test adding DateTime filter with null value
            dateTimeFilterDefinitionWithNull.Value.Should().BeNull();

            // test internal filter class for dateonly data type.
            var dateOnlyDateTimeInput = DateTime.UtcNow;
            internalFilter = new Filter<DataGridFiltersTest.Model>(dataGrid.Instance, dateOnlyFilterDefinition, null);
            dateOnlyFilterDefinition.Column.dataType.Should().Be(typeof(DateOnly?));

            await comp.InvokeAsync(() => internalFilter.DateOnlyValueChangedAsync(dateOnlyDateTimeInput));
            dateOnlyFilterDefinition.Value.Should().Be(DateOnly.FromDateTime(dateOnlyDateTimeInput));

            await comp.InvokeAsync(() => internalFilter.DateOnlyValueChangedAsync(null));
            dateOnlyFilterDefinition.Value.Should().BeNull();

            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(dateOnlyFilterDefinitionWithNull)); // Test Adding DateOnly filter with null value
            dateOnlyFilterDefinitionWithNull.Value.Should().BeNull();

            // test internal filter class for guid data type.
            var guid = Guid.NewGuid();
            internalFilter = new Filter<DataGridFiltersTest.Model>(dataGrid.Instance, guidFilterDefinition, null);
            guidFilterDefinition.Column.dataType.Should().Be(typeof(Guid?));
            await comp.InvokeAsync(() => internalFilter.GuidValueChangedAsync(guid));
            guidFilterDefinition.Value.Should().Be(guid);
        }

        [Test]
        public async Task DataGridFilterRemoveAsync()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();

            var filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.GetColumnByPropertyName("Name"),
                Operator = "contains",
                Value = "Test"
            };

            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(filterDefinition));
            await comp.WaitForAssertionAsync(() => dataGrid.Instance.FilterDefinitions.Should().Contain(filterDefinition));

            var filter = new Filter<DataGridFiltersTest.Model>(dataGrid.Instance, filterDefinition, null);
            await comp.InvokeAsync(() => filter.RemoveFilterAsync());

            await comp.WaitForAssertionAsync(() => dataGrid.Instance.FilterDefinitions.Should().NotContain(filterDefinition));
        }

        [Test]
        public async Task DataGridFilterFieldChanged()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();

            var filterDefinition = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.GetColumnByPropertyName("Name")
            };

            var filter = new Filter<DataGridFiltersTest.Model>(dataGrid.Instance, filterDefinition, null);
            var newBoolColumn = dataGrid.Instance.GetColumnByPropertyName("Hired");

            await comp.InvokeAsync(() => filter.FieldChangedAsync(newBoolColumn!));

            filterDefinition.Column.Should().Be(newBoolColumn);
            filterDefinition.Operator.Should().Be(FilterOperator.Boolean.Is);
            filterDefinition.Title.Should().Be(newBoolColumn.Title);
            filterDefinition.Value.Should().BeNull();
        }

        [Test]
        public async Task DataGridFilterPerColumn()
        {
            var comp = Context.Render<DataGridFilterPerColumnTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterPerColumnTest.Model>>();

            IElement FirstnameFilterButton() => dataGrid.FindAll(".filter-button")[0];

            // click on the filter button
            await FirstnameFilterButton().ClickAsync();

            // check the number of filters displayed in the filters panel is 1
            comp.FindAll(".filters-panel .mud-grid-item.d-flex").Count.Should().Be(1);

            // get select menus
            var selects = comp.FindAll(".filters-panel .mud-grid-item .mud-input-control.mud-select");
            selects.Count.Should().Be(2);

            // open operator menu
            await selects[1].MouseDownAsync(new MouseEventArgs());

            //check available operators
            var items = comp.FindAll("div.mud-list-item");

            items.Count.Should().Be(4);
            items.ToMarkup()
                 .Should().Contain("starts with")
                 .And.Contain("ends with")
                 .And.Contain("equals")
                 .And.Contain("contains");
        }

        /// <summary>
        /// A filter from the panel's Add filter button starts with the column's default operator, so it filters as soon as it has a value.
        /// </summary>
        [Test]
        public async Task AddFilterButton_TypedValue_FiltersWithDefaultOperator()
        {
            var comp = Context.Render<DataGridFilterChangedCallbacksTest>(parameters => parameters
                .Add(x => x.FilterMode, DataGridFilterMode.Simple));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterChangedCallbacksTest.Item>>();
            await comp.InvokeAsync(() => dataGrid.Instance.OpenFilters());

            await comp.Find(".filters-panel-content > button").ClickAsync();

            comp.Find(".filter-operator .mud-select-input").TrimmedText().Should().Be("contains");
            dataGrid.FindAll("tbody tr").Count.Should().Be(3, "a filter without a value matches every row");

            await comp.Find(".filter-input input").InputAsync("sec");

            dataGrid.FindAll("tbody tr").Should().ContainSingle().Which.TextContent.Should().Contain("second");
        }

        /// <summary>
        /// A filter from the panel's Add filter button starts with the first of the column's own operators.
        /// </summary>
        [Test]
        public async Task AddFilter_ColumnWithOwnOperators_StartsWithTheFirst()
        {
            var comp = Context.Render<DataGridFilterPerColumnTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterPerColumnTest.Model>>();

            await comp.InvokeAsync(() => dataGrid.Instance.AddFilter());

            dataGrid.Instance.FilterDefinitions.Should().ContainSingle().Which.Operator.Should().Be(FilterOperator.String.StartsWith);
        }

        /// <summary>
        /// An operator set by a custom default filter definition is kept when a filter is added.
        /// </summary>
        [Test]
        public async Task AddFilter_OperatorFromDefaultFilterDefinition_IsKept()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();
            dataGrid.Instance.SetDefaultFilterDefinition(() => new FilterDefinition<DataGridFiltersTest.Model> { Operator = FilterOperator.String.EndsWith });

            await comp.InvokeAsync(() => dataGrid.Instance.AddFilter());

            dataGrid.Instance.FilterDefinitions.Should().ContainSingle().Which.Operator.Should().Be(FilterOperator.String.EndsWith);
        }

        [Test]
        public void DataGridInvalidFilterPerColumn()
        {
            var exception = Assert.Throws<ArgumentException>(() => Context.Render<DataGridFilterPerColumnTest>(parameters => parameters.Add(x => x.AddInvalid, true)));

            exception.Message.Should().Be("Invalid filter operators for Severity: <");
        }

        [Test]
        public async Task DataGridIDictionaryFilters()
        {
            var comp = Context.Render<DataGridIDictionaryFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<IDictionary<string, object>>>();

            // test filter definition on the Name property (string contains)
            var filterDefinition = new FilterDefinition<IDictionary<string, object>>
            {
                Id = Guid.NewGuid(),
                //Field = "Name",
                Operator = "contains",
                Value = "John"
            };
            // test filter definition on the Age property (int >)
            var filterDefinition2 = new FilterDefinition<IDictionary<string, object>>
            {
                Id = Guid.NewGuid(),
                //Field = "Age",
                Operator = ">",
                Value = 30
            };
            // test filter definition on the Status property (Enum is)
            var filterDefinition3 = new FilterDefinition<IDictionary<string, object>>
            {
                Id = Guid.NewGuid(),
                //Field = "Status",
                Operator = "is",
                Value = Severity.Normal
            };

            await comp.InvokeAsync(() => dataGrid.Instance.FilterDefinitions.Add(filterDefinition));
            await comp.InvokeAsync(() => dataGrid.Instance.FilterDefinitions.Add(filterDefinition2));
            await comp.InvokeAsync(() => dataGrid.Instance.FilterDefinitions.Add(filterDefinition3));
            await comp.InvokeAsync(() => dataGrid.Instance.OpenFilters());

            var filters = dataGrid.Instance.FilterDefinitions;

            // assertions for string
            filters[0].Id.Should().Be(filterDefinition.Id);
            filters[0].Operator.Should().Be(filterDefinition.Operator);
            filters[0].Value.Should().Be(filterDefinition.Value);
            filters[0].Value = "Not Joe";
            filterDefinition.Value.Should().Be("Not Joe");

            // assertions for int
            filters[1].Id.Should().Be(filterDefinition2.Id);
            filters[1].Operator.Should().Be(filterDefinition2.Operator);
            filters[1].Value.Should().Be(filterDefinition2.Value);
            filters[1].Value = 45;
            filterDefinition2.Value.Should().Be(45);

            // assertions for Enum
            filters[2].Id.Should().Be(filterDefinition3.Id);
            filters[2].Operator.Should().Be(filterDefinition3.Operator);
            filters[2].Value.Should().Be(filterDefinition3.Value);
            filters[2].Value = Severity.Error;
            filterDefinition3.Value.Should().Be(Severity.Error);
        }

        [Test]
        public void DataGridColGroup()
        {
            var comp = Context.Render<DataGridColGroupTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColGroupTest.Model>>();

            dataGrid.FindAll("col").Count.Should().Be(3);
        }

        [Test]
        public async Task DataGridColReorderRowFilters()
        {
            var comp = Context.Render<DataGridColReorderRowFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColReorderRowFiltersTest.Model>>();

            await comp.InvokeAsync(async () =>
            {
                // Should have 4 entries, 2 headers and an extra
                dataGrid.FindAll("tr").Count.Should().Be(7);

                var switchButton = dataGrid.Find("button.switch-button");
                await switchButton.ClickAsync();

                var filterHeaders = () => dataGrid.FindAll("input");
                var ageFilter = () => filterHeaders()[0];
                var nameFilter = () => filterHeaders()[1];

                await ageFilter().InputAsync(27);
                // Should have 1 entry + 3
                dataGrid.FindAll("tr").Count.Should().Be(4);

                await dataGrid.Instance.ClearFiltersAsync();
                await nameFilter().InputAsync("a");
                // Should have 3 entries + 3
                dataGrid.FindAll("tr").Count.Should().Be(6);
            });
        }

        [Test]
        public async Task DataGridColReorderRowModifiedFilters()
        {
            var comp = Context.Render<DataGridColReorderRowFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColReorderRowFiltersTest.Model>>();

            await comp.InvokeAsync(async () =>
            {
                // Should have 4 entries, 2 headers and an extra
                dataGrid.FindAll("tr").Count.Should().Be(7);

                var ageCol = dataGrid.Instance.RenderedColumns.First(c => c.PropertyName == "Age");
                var modifiedAgeFilter = ageCol.FilterContext.FilterDefinition;
                modifiedAgeFilter.Operator = ">";

                var nameCol = dataGrid.Instance.RenderedColumns.First(c => c.PropertyName == "Name");
                var modifiedNameFilter = nameCol.FilterContext.FilterDefinition;
                modifiedNameFilter.Operator = "not contains";

                await dataGrid.Instance.AddFilterAsync(modifiedAgeFilter);
                await dataGrid.Instance.AddFilterAsync(modifiedNameFilter);

                var switchButton = dataGrid.Find("button.switch-button");
                await switchButton.ClickAsync();

                var filterHeaders = () => dataGrid.FindAll("input");
                var ageFilter = () => filterHeaders()[0];
                var nameFilter = () => filterHeaders()[1];

                await ageFilter().InputAsync(27);
                // Should have 3 entries + 3
                dataGrid.FindAll("tr").Count.Should().Be(6);

                await nameFilter().InputAsync("a");
                // Should have 1 entry + 3
                dataGrid.FindAll("tr").Count.Should().Be(4);
            });
        }

        [Test]
        public void DataGridHeaderTemplate()
        {
            var comp = Context.Render<DataGridHeaderTemplateTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHeaderTemplateTest.Model>>();

            dataGrid.Find("thead th").TextContent.Trim().Should().Be("test");

            dataGrid.Find("span.column-header").FirstChild.NodeName.Should().Be("svg");
            dataGrid.Find("span.column-header span").TextContent.Should().Be("Name");
        }

        [Test]
        public async Task DataGridRowDetailOpen()
        {
            var comp = Context.Render<DataGridHierarchyColumnTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyColumnTest.Model>>();

            await comp.InvokeAsync(() => dataGrid.Instance
            .ToggleHierarchyVisibilityAsync(dataGrid.Instance.Items.First()));

            dataGrid.FindAll("td")[5].TextContent.Trim().Should().StartWith("uid = Sam|56|Normal|");
        }

        [Test]
        public void DataGridRowDetailClosed()
        {
            var comp = Context.Render<DataGridHierarchyColumnTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyColumnTest.Model>>();

            dataGrid.FindAll("td").SingleOrDefault(x => x.TextContent.Trim().StartsWith("uid = Sam|56|Normal|")).Should().BeNull();
        }

        [Test]
        public async Task DataGrid_RowDetail_ExpandCollapseAll()
        {
            var comp = Context.Render<DataGridHierarchyColumnTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyColumnTest.Model>>();

            await dataGrid.WaitForAssertionAsync(() => dataGrid.Instance._openHierarchies.Count.Should().Be(2));
            await dataGrid.InvokeAsync(() => dataGrid.Instance.CollapseAllHierarchy());
            await dataGrid.WaitForAssertionAsync(() => dataGrid.Instance._openHierarchies.Count.Should().Be(0));
            await dataGrid.InvokeAsync(() => dataGrid.Instance.ExpandAllHierarchy());
            // one is disabled and will not be expanded
            await dataGrid.WaitForAssertionAsync(() => dataGrid.Instance._openHierarchies.Count.Should().Be(4));
        }

        [Test]
        public async Task DataGrid_RowDetail_ExpandCollapseAllWithOne()
        {
            var comp = Context.Render<DataGridHierarchyColumnTest>(p => p
                .Add(x => x.LimitRowsToOne, true)
                .Add(x => x.EnableHeaderToggle, true)
            );
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyColumnTest.Model>>();

            await dataGrid.WaitForAssertionAsync(() => dataGrid.Instance._openHierarchies.Count.Should().Be(0));
            var headerToggle = dataGrid.Find("th button.mud-hierarchy-toggle-button");
            await headerToggle.ClickAsync();
            await dataGrid.WaitForAssertionAsync(() => dataGrid.Instance._openHierarchies.Count.Should().Be(1));
            await headerToggle.ClickAsync();
            await dataGrid.WaitForAssertionAsync(() => dataGrid.Instance._openHierarchies.Count.Should().Be(0));
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public void DataGrid_RowDetail_RTL_GroupIcon(bool rightToLeft)
        {
            var comp = Context.Render<DataGridHierarchyColumnTest>(param => param
                .Add(p => p.RightToLeft, rightToLeft)
            );
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyColumnTest.Model>>();
            var svg = dataGrid.Find(".mud-table-body .mud-table-row .mud-table-cell .mud-icon-root");

            if (!rightToLeft)
            {
                // ChevronRight by Default
                svg.InnerHtml.Should().Contain("<path d=\"M0 0h24v24H0z\"")
                    .And.Contain("<path d=\"M10 6L8.59 7.41");
            }
            else
            {
                // ChevronLeft when RTL is true
                svg.InnerHtml.Should().Contain("<path d=\"M0 0h24v24H0z\"")
                    .And.Contain("<path d=\"M15.41 7.41L14 6l-6");
            }
        }

        [Test]
        public void DataGridRowDetailButtonDisabled()
        {
            var comp = Context.Render<DataGridHierarchyColumnTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyColumnTest.Model>>();

            dataGrid.FindAll("button")[10].OuterHtml.Contains("disabled")
                .Should().BeTrue();
        }

        [Test]
        public async Task DataGridRowDetailButtonDisabledClick()
        {
            var comp = Context.Render<DataGridHierarchyColumnTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyColumnTest.Model>>();

            await comp.InvokeAsync(async () =>
            {
                var buttons = dataGrid.FindAll("button.mud-button-root.mud-icon-button.mud-ripple.mud-ripple-icon");
                await buttons[10].ClickAsync();

                dataGrid.FindAll("td")
                .SingleOrDefault(x => x.TextContent.Trim().StartsWith("uid = Alicia|54|Info|")).Should().BeNull();
            });
        }

        [Test]
        public async Task DataGrid_HierarchyColumn_ShowAriaLabel()
        {
            var comp = Context.Render<DataGridHierarchyColumnTest>();
            var button = comp.Find("tbody tr button.mud-icon-button");

            button.GetAttribute("aria-label").Should().Be("Expand group");

            await button.ClickAsync(new MouseEventArgs());

            button.GetAttribute("aria-label").Should().Be("Collapse group");
        }

        /// <summary>
        /// Verifies that HierarchyColumn applies Class to its header and the cell class and style parameters to its body cells (#7529).
        /// </summary>
        [Test]
        public void DataGrid_HierarchyColumn_AppliesClassAndCellStyles()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "First" },
                new() { Id = 2, Name = "Second" }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.Columns, builder =>
                {
                    builder.OpenComponent<HierarchyColumn<TestDataItem>>(0);
                    builder.AddAttribute(1, nameof(HierarchyColumn<TestDataItem>.Class), "hierarchy-class");
                    builder.AddAttribute(2, nameof(HierarchyColumn<TestDataItem>.CellClass), "hierarchy-cell");
                    builder.AddAttribute(3, nameof(HierarchyColumn<TestDataItem>.CellClassFunc), (Func<TestDataItem, string>)(x => $"cell-{x.Id}"));
                    builder.AddAttribute(4, nameof(HierarchyColumn<TestDataItem>.CellStyle), "width:56px");
                    builder.AddAttribute(5, nameof(HierarchyColumn<TestDataItem>.CellStyleFunc), (Func<TestDataItem, string>)(x => $"--row-id:{x.Id}"));
                    builder.CloseComponent();
                    builder.OpenComponent<PropertyColumn<TestDataItem, string>>(6);
                    builder.AddAttribute(7, nameof(PropertyColumn<TestDataItem, string>.Property), (Expression<Func<TestDataItem, string>>)(x => x.Name));
                    builder.CloseComponent();
                }));

            comp.Find("thead th").ClassList.Should().Contain("hierarchy-class");

            var hierarchyCells = comp.FindAll("tbody tr td:first-child");
            hierarchyCells.Should().HaveCount(2);
            hierarchyCells[0].ClassList.Should().Contain(["hierarchy-cell", "cell-1"]);
            hierarchyCells[1].ClassList.Should().Contain(["hierarchy-cell", "cell-2"]);
            hierarchyCells[0].GetAttribute("style").Should().Contain("width:56px").And.Contain("--row-id:1");
            hierarchyCells[1].GetAttribute("style").Should().Contain("width:56px").And.Contain("--row-id:2");
        }

        [Test]
        public void DataGridChildRowContent()
        {
            var comp = Context.Render<DataGridChildRowContentTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridChildRowContentTest.Model>>();

            dataGrid.FindAll("td").SingleOrDefault(x => x.TextContent.Trim().StartsWith("uid = Sam|56|Normal|")).Should().NotBeNull();
        }

        [Test]
        public void DataGridLoadingContent()
        {
            var comp = Context.Render<DataGridLoadingContentTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridLoadingContentTest.Model>>();

            dataGrid.Find("th.mud-table-empty-row div").TextContent.Trim().Should().Be("Data loading, please wait...");
        }

        /// <summary>
        /// Verifies that enabling the loading switch adds a new row to the table header without altering the table body.
        /// </summary>
        [Test]
        public async Task DataGridLoadingProgress()
        {
            // Render the component
            var comp = Context.Render<DataGridLoadingProgressTest>();

            // Initial count of header and body rows
            var initialHeaderRows = comp.FindAll("thead tr");
            var initialBodyRows = comp.FindAll("tbody tr");

            // Verify initial state: 1 row in the header and 3 rows in the body
            initialHeaderRows.Count.Should().Be(1);
            initialBodyRows.Count.Should().Be(3);

            // Toggle the loading switch to the 'loading' state
            var loadingSwitch = comp.Find("#loadingSwitch");
            await loadingSwitch.ChangeAsync(true);

            // Count rows after toggling the switch
            var updatedHeaderRows = comp.FindAll("thead tr");
            var updatedBodyRows = comp.FindAll("tbody tr");

            // Verify updated state:
            // 2 rows in the header (original + loading row) and 3 rows in the body (unchanged)
            updatedHeaderRows.Count.Should().Be(2);
            updatedBodyRows.Count.Should().Be(3);

            // The loading progress bar must have an accessible name
            comp.Find(".mud-table-loading-progress").GetAttribute("aria-label").Should().Be("Loading…");
        }

        [Test]
        public void DataGridNoRecordsContent()
        {
            var comp = Context.Render<DataGridNoRecordsContentTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridNoRecordsContentTest.Model>>();

            dataGrid.Find("th.mud-table-empty-row div").TextContent.Trim().Should().Be("There are no records to view.");
        }

        /// <summary>
        /// Full-width rows span the displayed columns so that `table-layout: fixed` keeps the column widths (#11460).
        /// </summary>
        [Test]
        public void FullWidthRowsSpanDisplayedColumns()
        {
            DataGridColumnSpanTest.Model[] items = [new("Sam", 56, "Oslo")];
            var comp = Context.Render<DataGridColumnSpanTest>();

            comp.Find("th.mud-table-empty-row").GetAttribute("colspan").Should().Be("3");

            comp.Render(p => p.Add(x => x.HideAge, true));
            comp.Find("th.mud-table-empty-row").GetAttribute("colspan").Should().Be("2");

            comp.Render(p => p.Add(x => x.NameHeaderColSpan, 2));
            comp.Find("th.mud-table-empty-row").GetAttribute("colspan").Should().Be("3");

            comp.Render(p => p.Add(x => x.Loading, true));
            comp.Find("th.mud-table-loading").GetAttribute("colspan").Should().Be("3");

            comp.Render(p => p
                .Add(x => x.Loading, false)
                .Add(x => x.NameHeaderColSpan, 1)
                .Add(x => x.Virtualize, true));
            comp.WaitForAssertion(() => comp.Find("th.mud-table-empty-row").GetAttribute("colspan").Should().Be("2"));

            comp.Render(p => p
                .Add(x => x.Virtualize, false)
                .Add(x => x.Items, items)
                .Add(x => x.ShowChildRows, true));
            comp.Find("td.mud-table-child-content").GetAttribute("colspan").Should().Be("2");

            comp.Render(p => p.Add(x => x.Grouped, true));
            comp.WaitForAssertion(() => comp.Find("td.mud-datagrid-group").GetAttribute("colspan").Should().Be("2"));
        }

        /// <summary>
        /// The filters and columns panel rows span the displayed columns when a column is hidden (#11460).
        /// </summary>
        [Test]
        public async Task PanelRowsSpanDisplayedColumns()
        {
            var comp = Context.Render<DataGridColumnSpanTest>(p => p.Add(x => x.HideAge, true));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnSpanTest.Model>>();

            await comp.InvokeAsync(() => dataGrid.Instance.OpenFilters());
            comp.Find("th.mud-filter-panel-cell").GetAttribute("colspan").Should().Be("2");

            await comp.InvokeAsync(() => dataGrid.Instance.ToggleFiltersMenu());
            await comp.InvokeAsync(() => dataGrid.Instance.ShowColumnsPanel());
            comp.Find("th.mud-filter-panel-cell").GetAttribute("colspan").Should().Be("2");
        }

        [Test]
        public void DataGridNoRecordsContentVirtualize()
        {
            var comp = Context.Render<DataGridNoRecordsContentVirtualizeTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridNoRecordsContentVirtualizeTest.Model>>();

            dataGrid.Find("th.mud-table-empty-row div").TextContent.Trim().Should().Be("There are no records to view.");
        }

        [Test]
        public void DataGridFooterTemplate()
        {
            var comp = Context.Render<DataGridFooterTemplateTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFooterTemplateTest.Model>>();

            dataGrid.FindAll("tfoot td").First().TextContent.Trim().Should().Be("Names: Sam, Alicia, Ira, John");
            dataGrid.FindAll("tfoot td").Last().TextContent.Trim().Should().Be($"Highest: {132000:C0} | 2 Over {100000:C0}");
        }

        [Test]
        public async Task DataGridServerPagination()
        {
            var comp = Context.Render<DataGridServerPaginationTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridServerPaginationTest.Model>>();

            // test that we are on the first page of results
            dataGrid.Find(".mud-table-body td").TextContent.Trim().Should().Be("Name 0");

            // click to go to the next page
            await dataGrid.FindAll(".mud-table-pagination-actions button")[2].ClickAsync();

            // test that we are on the second page of results
            dataGrid.Find(".mud-table-body td").TextContent.Trim().Should().Be("Name 10");

            // test reloading server side results programmatically
            await comp.InvokeAsync(async () => await dataGrid.Instance.ReloadServerData());
        }

        /// <summary>
        /// https://github.com/MudBlazor/MudBlazor/issues/8298
        /// </summary>
        [Test]
        public async Task SetRowsPerPageAsync_CallOneTimeServerData()
        {
            // Arrange

            var comp = Context.Render<DataGridServerPaginationTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridServerPaginationTest.Model>>();
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.CurrentPage, 2));
            var serverDataCallCount = 0;
            var originalServerDataFunc = dataGrid.Instance.ServerData;
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.ServerData, (state, token) =>
            {
                serverDataCallCount++;
                return originalServerDataFunc(state, token);
            }));

            // Act

            await dataGrid.InvokeAsync(() => dataGrid.Instance.SetRowsPerPageAsync(25));

            // Assert

            serverDataCallCount.Should().Be(1);
        }

        [Test]
        public void DataGridCellTemplate()
        {
            var comp = Context.Render<DataGridCellTemplateTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCellTemplateTest.Model>>();

            dataGrid.FindAll("td")[0].TextContent.Trim().Should().Be("John");
            dataGrid.FindAll("td")[1].TextContent.Trim().Should().Be("45");
        }

        [Test]
        public async Task DataGridColumnChooser()
        {
            var comp = Context.Render<DataGridColumnChooserTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnChooserTest.Model>>();
            var popoverProvider = comp.FindComponent<MudPopoverProvider>();

            dataGrid.FindAll(".mud-table-head th").Count.Should().Be(6);
            await comp.InvokeAsync(async () =>
            {
                var columnHamburger = dataGrid.FindAll("button.mud-button-root.mud-icon-button.mud-ripple.mud-ripple-icon.mud-icon-button-size-small");
                await columnHamburger[2].ClickAsync();
                var listItems = popoverProvider.FindComponents<MudMenuItem>();
                listItems.Count.Should().Be(2);
                var clickablePopover = listItems[1].Find(".mud-menu-item");
                await clickablePopover.ClickAsync();
                ((IMudStateHasChanged)dataGrid.Instance).StateHasChanged();
            });

            await dataGrid.WaitForAssertionAsync(() =>
            {
                dataGrid.FindAll(".mud-table-head th").Count.Should().Be(5);
            });

            await comp.InvokeAsync(async () =>
            {
                var columnsButton = dataGrid.Find("button.mud-button-root.mud-icon-button.mud-ripple.mud-ripple-icon.mud-icon-button-size-small");
                await columnsButton.ClickAsync();
                var popover = dataGrid.FindComponent<MudPopover>();
                popover.Instance.Open.Should().BeTrue("Should be open once clicked");
                var listItems = popoverProvider.FindComponents<MudMenuItem>();
                listItems.Count.Should().Be(1);
                var clickablePopover = listItems[0].Find(".mud-menu-item");
                await clickablePopover.ClickAsync();
            });

            // Wait for switches, icons and buttons to appear
            await comp.WaitForAssertionAsync(async () =>
            {
                var switches = comp.FindComponents<MudSwitch<bool>>();
                switches.Count.Should().Be(6);
                var iconbuttons = comp.FindComponents<MudIconButton>();
                iconbuttons.Count.Should().Be(29);
                var buttons = comp.FindComponents<MudButton>();
                buttons.Count.Should().BeGreaterThan(1);
                await buttons[1].Find("button").ClickAsync();
            });

            await comp.WaitForAssertionAsync(() =>
            {
                comp.FindAll(".mud-table-head th").Count.Should().Be(7);
            });

            await comp.InvokeAsync(() => dataGrid.Instance.ShowColumnsPanel());
            comp.FindAll(".mud-data-grid-columns-panel").Count.Should().Be(1);
            comp.Find(".mud-data-grid-columns-panel").ClassList.Should().Contain("mud-popover-overflow-flip-onopen");

            await comp.InvokeAsync(() => dataGrid.Instance.HideColumnsPanel());
            comp.FindAll(".mud-data-grid-columns-panel").Count.Should().Be(0);

            await comp.InvokeAsync(() => dataGrid.Instance.HideAllColumnsAsync());
            await dataGrid.WaitForAssertionAsync(() =>
            {
                dataGrid.FindAll(".mud-table-head th").Count.Should().Be(3);
            });

            await comp.InvokeAsync(() => dataGrid.Instance.ShowAllColumnsAsync());
            await dataGrid.WaitForAssertionAsync(() =>
            {
                dataGrid.FindAll(".mud-table-head th").Count.Should().Be(6);
            });
        }

        [Test]
        public async Task DataGridShowMenuIconOpeningFilterDoesNotRepositionColumnsPanel()
        {
            var comp = Context.Render<DataGridShowMenuIconFilterPositionTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridShowMenuIconFilterPositionTest.Item>>();

            await comp.InvokeAsync(() => dataGrid.Instance.ShowColumnsPanel(new MouseEventArgs { PageX = 11, PageY = 22 }));

            IElement columnsPanel = null!;
            await comp.WaitForAssertionAsync(() =>
            {
                columnsPanel = comp.Find(".mud-data-grid-columns-panel");
            });
            columnsPanel.GetAttribute("data-pc-x").Should().Be("11");
            columnsPanel.GetAttribute("data-pc-y").Should().Be("22");
            columnsPanel.ClassList.Should().Contain("mud-popover-overflow-flip-onopen");

            await comp.Find(".mud-data-grid-columns-panel .filter-button").ClickAsync(new MouseEventArgs { PageX = 101, PageY = 202 });

            comp.Find(".filters-panel").ClassList.Should().Contain("mud-popover-overflow-flip-onopen");
            comp.Find(".mud-data-grid-columns-panel").GetAttribute("data-pc-x").Should().Be("11");
            comp.Find(".mud-data-grid-columns-panel").GetAttribute("data-pc-y").Should().Be("22");
        }

        [Test]
        public async Task DataGridColumnHidden()
        {
            var comp = Context.Render<DataGridColumnHiddenTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnHiddenTest.Model>>();

            var popoverProvider = comp.FindComponent<MudPopoverProvider>();

            comp.Markup.Should().NotContain("mud-popover-open");
            var columnsButton = dataGrid.Find("button.mud-button-root.mud-icon-button.mud-ripple.mud-ripple-icon.mud-icon-button-size-small");
            await columnsButton.ClickAsync();

            comp.Markup.Should().Contain("mud-popover-open");
            var listItems = popoverProvider.FindComponents<MudMenuItem>();
            listItems.Count.Should().Be(1);
            var clickablePopover = listItems[0].Find(".mud-menu-item");
            await clickablePopover.ClickAsync();

            // at this point, the column picker should be open
            var switches = comp.FindComponents<MudSwitch<bool>>();
            switches.Count.Should().Be(6);

            switches[0].Instance.ReadValue.Should().BeFalse();
            switches[1].Instance.ReadValue.Should().BeTrue();
            switches[2].Instance.ReadValue.Should().BeFalse();
            switches[3].Instance.ReadValue.Should().BeFalse();
            switches[4].Instance.ReadValue.Should().BeFalse();
            switches[0].Instance.ReadValue.Should().BeFalse();

            var buttons = comp.FindComponents<MudButton>();

            // this is the hide all button
            await buttons[0].Find("button").ClickAsync();
            //all hideable columns should be hidden;
            switches[0].Instance.ReadValue.Should().BeTrue();
            switches[1].Instance.ReadValue.Should().BeTrue();
            switches[2].Instance.ReadValue.Should().BeTrue();
            switches[3].Instance.ReadValue.Should().BeFalse();
            switches[4].Instance.ReadValue.Should().BeFalse();
            switches[5].Instance.ReadValue.Should().BeFalse();

            // 6 columns, 3 hidden (+ already collapsed)
            dataGrid.FindAll(".mud-table-head th").Count.Should().Be(4);

            // this is the show all button
            await buttons[1].Find("button").ClickAsync();
            switches[0].Instance.ReadValue.Should().BeFalse();
            switches[1].Instance.ReadValue.Should().BeFalse();
            switches[2].Instance.ReadValue.Should().BeFalse();
            switches[3].Instance.ReadValue.Should().BeFalse();
            switches[4].Instance.ReadValue.Should().BeFalse();
            switches[5].Instance.ReadValue.Should().BeFalse();

            // 6 columns, 0 hidden (1 permanently collapsed)
            dataGrid.FindAll(".mud-table-head th").Count.Should().Be(7);

            //programmatically changing the hidden which overrides hideable
            await dataGrid.InvokeAsync(async () =>
            {
                foreach (var column in dataGrid.Instance.RenderedColumns)
                {
                    await column.HiddenState.SetValueAsync(true);
                }
            });

            // cannot render the component again there can be only one mudpopoverprovider

            // 6 columns, 6 hidden (1 permanently collapsed)
            dataGrid.FindAll(".mud-table-head th").Count.Should().Be(1);

            //programmatically changing the hidden which overrides hideable
            await dataGrid.InvokeAsync(async () =>
            {
                foreach (var column in dataGrid.Instance.RenderedColumns)
                {
                    await column.HiddenState.SetValueAsync(false);
                }
            });

            // 6 columns, 0 hidden (1 permanently hidden)
            dataGrid.FindAll(".mud-table-head th").Count.Should().Be(7);
        }

        // This is not easily convertible to the new property expression.
        //[Test]
        //public async Task DataGridFilterRowHidden()
        //{
        //    var comp = Context.Render<DataGridFilterRowHiddenTest>();
        //    var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterRowHiddenTest.Model>>();

        //    //there should be only one filter cell visible
        //    dataGrid.FindAll(".mud-input-control-input-container").Count.Should().Be(1);

        //    var popoverProvider = comp.FindComponent<MudPopoverProvider>();
        //    var popover = dataGrid.FindComponent<MudPopover>();
        //    popover.Instance.Open.Should().BeFalse("Should start as closed");

        //    var columnsButton = dataGrid.Find("button.mud-button-root.mud-icon-button.mud-ripple.mud-ripple-icon.mud-icon-button-size-small");
        //    await columnsButton.ClickAsync();

        //    popover.Instance.Open.Should().BeTrue("Should be open once clicked");
        //    var listItems = popoverProvider.FindComponents<MudListItem>();
        //    listItems.Count.Should().Be(1);
        //    var clickablePopover = listItems[0].Find(".mud-menu-item");
        //    await clickablePopover.ClickAsync();

        //    // at this point, the column picker should be open
        //    var switches = dataGrid.FindComponents<MudSwitch<bool>>();
        //    switches.Count.Should().Be(2);

        //    switches[0].Instance.Checked.Should().BeFalse();
        //    switches[1].Instance.Checked.Should().BeTrue();

        //    var buttons = dataGrid.FindComponents<MudButton>();
        //    // this is the hide all button
        //    await buttons[0].Find("button").ClickAsync();
        //    switches[0].Instance.Checked.Should().BeTrue();
        //    switches[1].Instance.Checked.Should().BeTrue();
        //    // 2 columns, 2 hidden
        //    dataGrid.FindAll(".mud-input-control-input-container").Count.Should().Be(0);

        //    // this is the show all button
        //    await buttons[1].Find("button").ClickAsync();
        //    switches[0].Instance.Checked.Should().BeFalse();
        //    switches[1].Instance.Checked.Should().BeFalse();
        //    // 2 columns, 0 hidden
        //    dataGrid.FindAll(".mud-input-control-input-container").Count.Should().Be(2);
        //    dataGrid.Instance.RenderedColumns[0].Filterable = false;
        //    await comp.InvokeAsync(dataGrid.Instance.ExternalStateHasChanged);
        //    //If the column is visible and Filterable is false there still should be the cell
        //    //without the input
        //    dataGrid.FindAll(".mud-table-cell.filter-header-cell").Count.Should().Be(2);
        //    dataGrid.FindAll(".mud-input-control-input-container").Count.Should().Be(1);
        //}

        [Test]
        public async Task DataGridShowMenuIcon()
        {
            var comp = Context.Render<DataGridShowMenuIconTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridShowMenuIconTest.Item>>();
            dataGrid.FindAll(".mud-table-toolbar .mud-menu").Should().BeEmpty();
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.ShowMenuIcon, true));
            dataGrid.FindAll(".mud-table-toolbar .mud-menu").Should().NotBeEmpty();

            // The settings menu activator must have an accessible name
            dataGrid.Find(".mud-table-toolbar .mud-menu button").GetAttribute("aria-label").Should().Be("Columns");
        }

        /// <summary>
        /// ToolBarWrapContent makes both the ToolBarContent toolbar and the default ShowMenuIcon toolbar wrap their content (#7595).
        /// </summary>
        [Test]
        public async Task DataGridToolBarWrapContent()
        {
            var comp = Context.Render<MudDataGrid<TestModel1>>(parameters => parameters
                .Add(p => p.Items, Array.Empty<TestModel1>())
                .Add(p => p.ToolBarContent, "<span>Toolbar</span>")
            );
            comp.Find(".mud-table-toolbar").ClassList.Should().NotContain("mud-toolbar-wrap-content");

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ToolBarWrapContent, true));
            comp.Find(".mud-table-toolbar").ClassList.Should().Contain("mud-toolbar-wrap-content");

            // The default toolbar shown for ShowMenuIcon without ToolBarContent wraps too
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.ToolBarContent, (RenderFragment)null)
                .Add(p => p.ShowMenuIcon, true)
            );
            comp.Find(".mud-table-toolbar").ClassList.Should().Contain("mud-toolbar-wrap-content");
        }

        [Test]
        public async Task DataGridColumnPopupFiltering()
        {
            var comp = Context.Render<DataGridColumnPopupFilteringTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnPopupFilteringTest.Model>>();

            dataGrid.FindAll("tbody tr").Count.Should().Be(4);

            await comp.Find(".filter-button").ClickAsync();
            var input = comp.FindComponent<MudTextField<string>>();
            await input.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, "test"));
            await comp.Find(".apply-filter-button").ClickAsync();

            await comp.InvokeAsync(() =>
            {
                return dataGrid.Instance.AddFilterAsync(new FilterDefinition<DataGridColumnPopupFilteringTest.Model>
                {
                    Column = dataGrid.Instance.RenderedColumns.First(),
                    Operator = FilterOperator.String.Contains,
                    Value = "test"
                });
            });

            dataGrid.Render();
            dataGrid.FindAll("tbody tr").Count.Should().Be(0);
        }

        [Test]
        public async Task DataGridColumnPopupFilteringEnterAppliesFilter()
        {
            var comp = Context.Render<DataGridColumnPopupFilteringTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnPopupFilteringTest.Model>>();
            await comp.Find(".filter-button").ClickAsync();
            var input = comp.FindComponent<MudTextField<string>>();
            await input.Find("input").InputAsync("Sam");
            await input.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = "Enter", Type = "keydown" });

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.FilterDefinitions.Should().ContainSingle();
                dataGrid.FindAll("tbody tr").Count.Should().Be(1);
            });
        }

        /// <summary>
        /// Escape in the column filter menu's value box closes the menu without applying what was typed.
        /// </summary>
        [Test]
        public async Task DataGridColumnPopupFilteringEscapeClosesWithoutApplying()
        {
            var comp = Context.Render<DataGridColumnPopupFilteringTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnPopupFilteringTest.Model>>();
            await comp.Find(".filter-button").ClickAsync();
            await comp.Find(".column-filter-popup .filter-input input").InputAsync("Sam");
            // Query from the root so the keydown bubbles to the menu; a component-scoped Find has no ancestors.
            await comp.Find(".column-filter-popup .filter-input input").KeyDownAsync(new KeyboardEventArgs { Key = "Escape", Type = "keydown" });

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.FilterDefinitions.Should().BeEmpty();
                comp.FindAll(".column-filter-popup.mud-popover-open").Should().BeEmpty();
                dataGrid.FindAll("tbody tr").Count.Should().Be(4);
            });
        }

        [Test]
        public void DataGridColumnShowFilterIcons()
        {
            var comp = Context.Render<DataGridColumnShowFilterIconsTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnShowFilterIconsTest.Model>>();

            // Should have 5 columns, but only two with filter icons
            dataGrid.FindComponents<Column<DataGridColumnShowFilterIconsTest.Model>>().Should().HaveCount(5);
            dataGrid.FindAll(".column-filter-menu").Should().HaveCount(2);
        }

        [Test]
        public async Task DataGridColumnPopupFilteringEmpty()
        {
            var comp = Context.Render<DataGridColumnPopupFilteringTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnPopupFilteringTest.Model>>();

            await comp.InvokeAsync(() => dataGrid.Instance.AddFilter());
            dataGrid.Instance.FilterDefinitions.Count.Should().Be(1);

            await comp.InvokeAsync(() => dataGrid.Instance.CleanupIncompleteFilters());
            dataGrid.Instance.FilterDefinitions.Count.Should().Be(0);
        }

        [Test]
        public async Task DataGridColumnPopupFilteringIntentionalEmpty()
        {
            var comp = Context.Render<DataGridColumnPopupFilteringTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnPopupFilteringTest.Model>>();

            await comp.InvokeAsync(() => dataGrid.Instance.AddFilter());
            dataGrid.Instance.FilterDefinitions.Count.Should().Be(1);
            dataGrid.Instance.FilterDefinitions[0].Operator = FilterOperator.String.Empty;

            await comp.InvokeAsync(() => dataGrid.Instance.CleanupIncompleteFilters());
            dataGrid.Instance.FilterDefinitions.Count.Should().Be(1);
        }

        [Test]
        public async Task DataGridColumnFilterIconShouldIgnoreEmptyValueRequiredFilters()
        {
            var comp = Context.Render<DataGridColumnPopupFilteringTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnPopupFilteringTest.Model>>();
            var nameColumn = dataGrid.Instance.RenderedColumns.First(x => x.PropertyName == nameof(DataGridColumnPopupFilteringTest.Model.Name));

            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(new FilterDefinition<DataGridColumnPopupFilteringTest.Model>
            {
                Column = nameColumn,
                Operator = FilterOperator.String.Contains,
                Value = null
            }));

            var headerCell = dataGrid.FindComponents<HeaderCell<DataGridColumnPopupFilteringTest.Model>>()
                .First(x => x.Instance.Column?.PropertyName == nameof(DataGridColumnPopupFilteringTest.Model.Name));

            headerCell.Instance.hasFilter.Should().BeFalse();
        }

        [Test]
        public async Task DataGridFilterableFalse()
        {
            var comp = Context.Render<DataGridFilterableFalseTest>();

            await comp.Find(".filter-button").ClickAsync();
            comp.FindAll(".filters-panel").Count.Should().Be(1);

            await comp.FindAll("div.mud-input-control")[0].MouseDownAsync(new MouseEventArgs());
            comp.FindAll("div.mud-list-item").Count.Should().Be(3);
        }

        [Test]
        public async Task DataGridColumnPopupCustomFiltering()
        {
            var comp = Context.Render<DataGridColumnPopupCustomFilteringTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnPopupCustomFilteringTest.Model>>();

            dataGrid.FindAll("tbody tr").Count.Should().Be(4);

            comp.Instance.FilterHired = true;
            await comp.InvokeAsync(async () =>
            {
                var filterContext = dataGrid.Instance.RenderedColumns[3].FilterContext;
                await comp.Instance.ApplyFilterAsync(filterContext);
            });

            dataGrid.FindAll("tbody tr").Count.Should().Be(1);
        }

        [Test]
        public async Task DataGridCustomFiltering()
        {
            var comp = Context.Render<DataGridCustomFilteringTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCustomFilteringTest.Model>>();

            dataGrid.FindAll("tbody tr").Count.Should().Be(4);

            await comp.InvokeAsync(async () =>
            {
                await comp.Instance.FilterHiredToggled(true, dataGrid.Instance);
            });

            dataGrid.Render();
            dataGrid.FindAll("tbody tr").Count.Should().Be(1);
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task DataGridColumnFilterMenu_OpeningFilter_ClosesColumnsPanel(bool withExistingFilter)
        {
            var comp = Context.Render<DataGridColumnFilterMenuTest>();
            if (withExistingFilter)
            {
                var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnFilterMenuTest.Model>>();
                var nameColumn = dataGrid.Instance.RenderedColumns.First(c => c.PropertyName == "Name");

                await comp.InvokeAsync(async () =>
                {
                    await dataGrid.Instance.AddFilterAsync(new FilterDefinition<DataGridColumnFilterMenuTest.Model>
                    {
                        Column = nameColumn,
                        Operator = FilterOperator.String.Equal,
                        Value = "Sam"
                    });
                });
            }

            var buttons = comp.FindAll("button.mud-button-root.mud-icon-button.mud-ripple.mud-ripple-icon");
            await buttons[0].ClickAsync();

            var menuItem = comp.Find(".mud-menu-item");
            await menuItem.ClickAsync();

            await comp.WaitForAssertionAsync(() =>
            {
                comp.FindAll(".mud-popover.mud-data-grid-columns-panel").Count.Should().Be(1);
            });

            var filterButtons = comp.FindAll(".mud-data-grid-columns-panel .filter-button");
            await filterButtons[0].ClickAsync();

            await comp.WaitForAssertionAsync(() =>
            {
                comp.FindAll(".mud-popover.mud-data-grid-columns-panel").Count.Should().Be(0);
                comp.FindAll(".mud-popover.column-filter-popup.mud-popover-open").Count.Should().Be(1);
            });
        }

        /// <summary>
        /// Typing into the column filter menu's value box does not re-render the grid, because the filter is not applied until the Filter button is pressed.
        /// </summary>
        /// <remarks>
        /// Re-rendering every row and header cell per keystroke made typing lag badly on a large grid (#13639).
        /// </remarks>
        [Test]
        public async Task DataGridColumnFilterMenu_TypingValue_DoesNotRerenderGrid()
        {
            var comp = Context.Render<DataGridColumnFilterMenuTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnFilterMenuTest.Model>>();

            await comp.Find(".filter-button").ClickAsync();

            var rendersBeforeTyping = dataGrid.RenderCount;

            // Type through the rendered input: a real keystroke fires keydown as well as input, and both used to re-render the whole grid.
            var typed = "";
            foreach (var character in "Ira")
            {
                typed += character;
                await comp.Find(".filter-input input").KeyDownAsync(new KeyboardEventArgs { Key = character.ToString() });
                await comp.Find(".filter-input input").InputAsync(new ChangeEventArgs { Value = typed });
            }

            dataGrid.RenderCount.Should().Be(rendersBeforeTyping);
            dataGrid.FindAll("tbody tr").Count.Should().Be(4);

            // The typed value is still captured, so applying it filters as usual.
            await comp.Find(".apply-filter-button").ClickAsync();
            dataGrid.Instance.FilterDefinitions.Should().ContainSingle().Which.Value.Should().Be("Ira");
            dataGrid.FindAll("tbody tr").Count.Should().Be(1);
        }

        /// <summary>
        /// Opening a column filter menu does not re-render the grid while the columns panel is closed.
        /// </summary>
        [Test]
        public async Task DataGridColumnFilterMenu_OpeningFilter_DoesNotRerenderGrid()
        {
            var comp = Context.Render<DataGridColumnFilterMenuTest>();
            var headerCells = comp.FindComponents<HeaderCell<DataGridColumnFilterMenuTest.Model>>();
            var otherHeaderCellRenders = headerCells.Skip(1).Select(cell => cell.RenderCount).ToList();

            await headerCells[0].Find(".filter-button").ClickAsync();

            comp.FindAll(".mud-popover.column-filter-popup.mud-popover-open").Count.Should().Be(1);
            // A grid render re-renders every header cell, so the other columns' cells show whether the grid rendered.
            headerCells.Skip(1).Select(cell => cell.RenderCount).Should().Equal(otherHeaderCellRenders);
        }

        /// <summary>
        /// Enter in the column filter menu's value box applies the filter, and Escape from another control closes the menu but keeps the applied filter (#13253).
        /// </summary>
        /// <remarks>
        /// Enter shares the value box's keydown handler, which deliberately does not re-render the grid (#13639).
        /// </remarks>
        [Test]
        public async Task DataGridColumnFilterMenu_EnterApplies_EscapeKeepsAppliedFilter()
        {
            var comp = Context.Render<DataGridColumnFilterMenuTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnFilterMenuTest.Model>>();

            await comp.Find(".filter-button").ClickAsync();
            await comp.Find(".filter-input input").InputAsync(new ChangeEventArgs { Value = "Ira" });
            await comp.Find(".filter-input input").KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

            dataGrid.Instance.FilterDefinitions.Should().ContainSingle().Which.Value.Should().Be("Ira");
            dataGrid.FindAll("tbody tr").Count.Should().Be(1);
            comp.FindAll(".mud-popover.column-filter-popup.mud-popover-open").Should().BeEmpty();

            await comp.Find(".filter-button").ClickAsync();
            await comp.Find(".column-filter-popup .filter-operator").KeyDownAsync(new KeyboardEventArgs { Key = "a" });
            comp.FindAll(".mud-popover.column-filter-popup.mud-popover-open").Count.Should().Be(1);

            await comp.Find(".column-filter-popup .filter-operator").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });

            dataGrid.Instance.FilterDefinitions.Should().ContainSingle().Which.Value.Should().Be("Ira");
            dataGrid.FindAll("tbody tr").Count.Should().Be(1);
            comp.FindAll(".mud-popover.column-filter-popup.mud-popover-open").Should().BeEmpty();
        }

        /// <summary>
        /// Enter in the column filter menu closes the menu when applying the filter finishes after an await, whether in a <c>FilterChanged</c> handler or a server load.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public async Task DataGridColumnFilterMenu_EnterAfterAwait_ClosesMenu(bool serverSide)
        {
            var comp = Context.Render<DataGridColumnFilterMenuGateTest>(parameters => parameters.Add(x => x.ServerSide, serverSide));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnFilterMenuGateTest.Model>>();
            comp.WaitForAssertion(() => dataGrid.FindAll("tbody tr").Count.Should().Be(4));

            await comp.Find(".filter-button").ClickAsync();
            await comp.Find(".filter-input input").InputAsync(new ChangeEventArgs { Value = "Ira" });

            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            comp.Instance.Gate = gate;
            var keyDown = comp.Find(".filter-input input").KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });
            gate.SetResult();
            await keyDown;

            comp.WaitForAssertion(() => dataGrid.FindAll("tbody tr").Count.Should().Be(1));
            comp.FindAll(".mud-popover.column-filter-popup.mud-popover-open").Should().BeEmpty();
        }

        /// <summary>
        /// Editing a filter which is already applied still updates the rows as the value changes.
        /// </summary>
        [Test]
        public async Task DataGridColumnFilterMenu_EditingAppliedFilter_UpdatesRows()
        {
            var comp = Context.Render<DataGridColumnFilterMenuTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnFilterMenuTest.Model>>();

            await comp.Find(".filter-button").ClickAsync();
            await comp.InvokeAsync(() => comp.FindComponent<MudTextField<string>>().Instance.ValueChanged.InvokeAsync("Ira"));
            await comp.Find(".apply-filter-button").ClickAsync();
            dataGrid.FindAll("tbody tr").Count.Should().Be(1);

            // Re-open the applied filter and retype: the grid follows the new value without pressing Filter again.
            await comp.Find(".filter-button").ClickAsync();
            await comp.InvokeAsync(() => comp.FindComponent<MudTextField<string>>().Instance.ValueChanged.InvokeAsync("Sam"));

            dataGrid.FindAll("tbody tr").Count.Should().Be(1);
            dataGrid.FindAll("tbody tr td")[0].TextContent.Trim().Should().Be("Sam");
        }

        [Test]
        public async Task DataGridCustomPropertyFilterTemplate()
        {
            var comp = Context.Render<DataGridCustomPropertyFilterTemplateTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCustomPropertyFilterTemplateTest.Model>>();

            dataGrid.FindAll("tbody tr").Count.Should().Be(4);

            await comp.Find(".filter-button").ClickAsync();
            var input = comp.FindComponent<MudTextField<string>>();
            await comp.InvokeAsync(async () => await input.Instance.ValueChanged.InvokeAsync("Ira"));
            await comp.Find(".apply-filter-button").ClickAsync();

            dataGrid.FindAll("tbody tr").Count.Should().Be(1);

            await comp.Find(".filter-button").ClickAsync();
            await comp.Find(".reset-filter-button").ClickAsync();

            dataGrid.FindAll("tbody tr").Count.Should().Be(4);
        }

        [Test]
        public async Task DataGridCustomPropertyFilterTemplateApplyFilterTwice()
        {
            var comp = Context.Render<DataGridCustomPropertyFilterTemplateTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCustomPropertyFilterTemplateTest.Model>>();

            dataGrid.FindAll("tbody tr").Count.Should().Be(4);
            dataGrid.Instance.FilterDefinitions.Count.Should().Be(0);

            // Apply the filter the first time
            await comp.Find(".filter-button").ClickAsync();
            var input = comp.FindComponent<MudTextField<string>>();
            await comp.InvokeAsync(async () => await input.Instance.ValueChanged.InvokeAsync("Ira"));
            await comp.Find(".apply-filter-button").ClickAsync();

            dataGrid.FindAll("tbody tr").Count.Should().Be(1);
            dataGrid.Instance.FilterDefinitions.Count.Should().Be(1);

            // Apply the filter a second time
            await comp.Find(".filter-button").ClickAsync();
            await comp.Find(".apply-filter-button").ClickAsync();

            dataGrid.FindAll("tbody tr").Count.Should().Be(1);
            dataGrid.Instance.FilterDefinitions.Count.Should().Be(1);
        }

        [Test]
        public async Task DataGridFilterTemplateRendersInSimpleMode()
        {
            var comp = Context.Render<DataGridFilterTemplateSimpleModeTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterTemplateSimpleModeTest.Model>>();

            // Initially should show all 4 rows
            dataGrid.FindAll("tbody tr").Count.Should().Be(4);

            var departmentColumn = dataGrid.Instance.RenderedColumns.First(c => c.PropertyName == "Department");

            // Add filter for Department column programmatically
            await comp.InvokeAsync(async () =>
            {
                await dataGrid.Instance.AddFilterAsync(new FilterDefinition<DataGridFilterTemplateSimpleModeTest.Model>
                {
                    Column = departmentColumn,
                    Operator = FilterOperator.String.Equal,
                    Value = "Engineering"
                });
            });

            // Should show only Engineering employees (Sam and Ira)
            dataGrid.FindAll("tbody tr").Count.Should().Be(2);

            // Open filter panel by clicking the filter icon in the header
            await comp.Find(".mud-button-root.filter-button").ClickAsync();

            // The filter panel should now be visible
            comp.FindAll(".filters-panel").Count.Should().Be(1);

            // The FilterTemplate should be rendered in Simple mode - verify the custom filter class is present
            var departmentFilterSelects = comp.FindAll(".filters-panel .department-filter");
            departmentFilterSelects.Count.Should().Be(1, "FilterTemplate should render the custom department filter with 'department-filter' class in Simple mode");
        }

        [Test]
        public async Task DataGridFilterTemplateFiltersDataInSimpleMode()
        {
            var comp = Context.Render<DataGridFilterTemplateSimpleModeTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterTemplateSimpleModeTest.Model>>();

            // Initially should show all 4 rows
            dataGrid.FindAll("tbody tr").Count.Should().Be(4);

            var departmentColumn = dataGrid.Instance.RenderedColumns.First(c => c.PropertyName == "Department");

            // Add filter for Marketing
            await comp.InvokeAsync(async () =>
            {
                await dataGrid.Instance.AddFilterAsync(new FilterDefinition<DataGridFilterTemplateSimpleModeTest.Model>
                {
                    Column = departmentColumn,
                    Operator = FilterOperator.String.Equal,
                    Value = "Marketing"
                });
            });

            // Should show only Marketing employee (Alicia)
            dataGrid.FindAll("tbody tr").Count.Should().Be(1);

            // Change filter value to Sales
            var filterDefinition = dataGrid.Instance.FilterDefinitions.First();
            await comp.InvokeAsync(() =>
            {
                filterDefinition.Value = "Sales";
            });
            dataGrid.Render();

            // Should show only Sales employee (John)
            dataGrid.FindAll("tbody tr").Count.Should().Be(1);

            // Change to Engineering
            await comp.InvokeAsync(() =>
            {
                filterDefinition.Value = "Engineering";
            });
            dataGrid.Render();

            // Should show Engineering employees (Sam and Ira)
            dataGrid.FindAll("tbody tr").Count.Should().Be(2);
        }

        [Test]
        public async Task DataGridFilterTemplateInSimpleMode_ChangingColumnShouldClearCustomFilterFunction()
        {
            var comp = Context.Render<DataGridFilterTemplateSimpleModeTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterTemplateSimpleModeTest.Model>>();

            var departmentColumn = dataGrid.Instance.RenderedColumns.First(c => c.PropertyName == "Department");
            var nameColumn = dataGrid.Instance.RenderedColumns.First(c => c.PropertyName == "Name");
            var filterDefinition = new FilterDefinition<DataGridFilterTemplateSimpleModeTest.Model>
            {
                Column = departmentColumn,
                Operator = FilterOperator.String.Equal,
                Value = "Engineering",
                FilterFunction = item => item.Department == "Engineering"
            };

            await comp.InvokeAsync(async () => await dataGrid.Instance.AddFilterAsync(filterDefinition));

            dataGrid.FindAll("tbody tr").Count.Should().Be(2);

            await comp.Find(".mud-button-root.filter-button").ClickAsync();

            var columnSelect = comp.FindComponents<MudSelect<Column<DataGridFilterTemplateSimpleModeTest.Model>>>()
                .First(x => x.Instance.Class == "filter-field");

            await comp.InvokeAsync(async () => await columnSelect.Instance.ValueChanged.InvokeAsync(nameColumn));
            dataGrid.Render();

            filterDefinition.Column.Should().Be(nameColumn);
            filterDefinition.Value.Should().BeNull();
            filterDefinition.FilterFunction.Should().BeNull("changing the filter row to another column must clear any custom predicate from the previous column");
            dataGrid.FindAll("tbody tr").Count.Should().Be(4);
        }

        [Test]
        public async Task DataGridShowFilterIcon()
        {
            var comp = Context.Render<DataGridCustomFilteringTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCustomFilteringTest.Model>>();
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Filterable, false));
            dataGrid.Instance.DropContainerHasChanged();
            dataGrid.FindAll(".filter-button").Should().BeEmpty();
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Filterable, true));
            dataGrid.Instance.DropContainerHasChanged();
            dataGrid.FindAll(".filter-button").Should().NotBeEmpty();
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.ShowFilterIcons, false));
            dataGrid.Instance.DropContainerHasChanged();
            dataGrid.FindAll(".filter-button").Should().BeEmpty();
        }

        [Test]
        public async Task DataGridServerDataColumnFilterMenu()
        {
            var comp = Context.Render<DataGridServerDataColumnFilterMenuTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridServerDataColumnFilterMenuTest.Model>>();
            var callCountText = comp.FindComponent<MudText>();
            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(4);
            callCountText.Markup.Should().Contain("Server call count: 1");

            await comp.Find(".filter-button").ClickAsync();
            var input = comp.FindComponent<MudTextField<string>>();
            await comp.InvokeAsync(async () => await input.Instance.ValueChanged.InvokeAsync("Sam"));
            await comp.Find(".apply-filter-button").ClickAsync();
            callCountText.Markup.Should().Contain("Server call count: 2");
            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(1);

            await comp.Find(".filter-button").ClickAsync();
            await comp.Find(".clear-filter-button").ClickAsync();
            callCountText.Markup.Should().Contain("Server call count: 3");
            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(4);
        }

        [Test]
        public async Task DataGridColumnFilterMenuCloseAction_ShouldCloseColumnFilterPopup()
        {
            var comp = Context.Render<DataGridServerDataColumnFilterMenuTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridServerDataColumnFilterMenuTest.Model>>();
            var headerCell = dataGrid.FindComponents<HeaderCell<DataGridServerDataColumnFilterMenuTest.Model>>().First();

            await comp.Find(".filter-button").ClickAsync();
            comp.FindAll(".clear-filter-button").Count.Should().Be(1);

            await comp.InvokeAsync(async () =>
            {
                await headerCell.Instance.Column!.FilterContext.Actions.CloseFilterAsync();
            });

            await comp.WaitForAssertionAsync(() => comp.FindAll(".clear-filter-button").Count.Should().Be(0));
        }

        [Test]
        public async Task DataGridFilterTemplateApplyActionInSimpleMode_ShouldKeepSimplePanelOpen()
        {
            var comp = Context.Render<DataGridFilterTemplateSimpleModeTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterTemplateSimpleModeTest.Model>>();
            var departmentColumn = dataGrid.Instance.RenderedColumns.First(c => c.PropertyName == "Department");

            await comp.InvokeAsync(async () =>
            {
                await dataGrid.Instance.AddFilterAsync(new FilterDefinition<DataGridFilterTemplateSimpleModeTest.Model>
                {
                    Column = departmentColumn,
                    Operator = FilterOperator.String.Equal,
                    Value = null
                });
            });

            await comp.Find(".mud-button-root.filter-button").ClickAsync();
            comp.FindAll(".filters-panel").Count.Should().Be(1);

            var departmentFilter = comp.FindComponents<MudSelect<string>>()
                .First(x => x.Instance.Class == "filter-input department-filter");

            await comp.InvokeAsync(async () => await departmentFilter.Instance.SelectedValuesChanged.InvokeAsync(new[] { "Engineering" }));

            comp.FindAll(".filters-panel").Count.Should().Be(1);
            dataGrid.FindAll("tbody tr").Count.Should().Be(2);
        }

        [Test]
        public async Task DataGridFilterTemplateClearActionInSimpleMode_ShouldKeepSimplePanelOpen()
        {
            var comp = Context.Render<DataGridFilterTemplateSimpleModeTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterTemplateSimpleModeTest.Model>>();
            var departmentColumn = dataGrid.Instance.RenderedColumns.First(c => c.PropertyName == "Department");
            var filterDefinition = new FilterDefinition<DataGridFilterTemplateSimpleModeTest.Model>
            {
                Column = departmentColumn,
                Operator = FilterOperator.String.Equal,
                Value = "Engineering",
                FilterFunction = item => item.Department == "Engineering"
            };

            await comp.InvokeAsync(async () => await dataGrid.Instance.AddFilterAsync(filterDefinition));
            dataGrid.FindAll("tbody tr").Count.Should().Be(2);

            await comp.Find(".mud-button-root.filter-button").ClickAsync();
            comp.FindAll(".filters-panel").Count.Should().Be(1);

            var filterContext = dataGrid.Instance.CreateFilterContext(departmentColumn, filterDefinition);

            await comp.InvokeAsync(async () =>
            {
                await filterContext.Actions.ClearFilterAsync(filterDefinition);
            });

            comp.FindAll(".filters-panel").Count.Should().Be(1);
            dataGrid.FindAll("tbody tr").Count.Should().Be(4);
        }

        [Test]
        public async Task DataGridFilterTemplateCloseActionInSimpleMode_ShouldCloseSimplePanel()
        {
            var comp = Context.Render<DataGridFilterTemplateSimpleModeTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterTemplateSimpleModeTest.Model>>();
            var departmentColumn = dataGrid.Instance.RenderedColumns.First(c => c.PropertyName == "Department");
            var filterDefinition = new FilterDefinition<DataGridFilterTemplateSimpleModeTest.Model>
            {
                Column = departmentColumn,
                Operator = FilterOperator.String.Equal,
                Value = "Engineering",
                FilterFunction = item => item.Department == "Engineering"
            };

            await comp.InvokeAsync(async () => await dataGrid.Instance.AddFilterAsync(filterDefinition));
            await comp.Find(".mud-button-root.filter-button").ClickAsync();
            comp.FindAll(".filters-panel").Count.Should().Be(1);

            var filterContext = dataGrid.Instance.CreateFilterContext(departmentColumn, filterDefinition);

            await comp.InvokeAsync(async () =>
            {
                await filterContext.Actions.CloseFilterAsync();
            });

            comp.FindAll(".filters-panel").Count.Should().Be(0);
        }

        [Test]
        public async Task DataGrid_ColumnFilterMenu_OpensAtCursorPosition()
        {
            // https://github.com/MudBlazor/MudBlazor/issues/11518
            var comp = Context.Render<DataGridServerDataColumnFilterMenuTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridServerDataColumnFilterMenuTest.Model>>();

            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(4);

            (double Top, double Left) openPosition = (50, 50);
            var mouseArgs = new MouseEventArgs
            {
                PageY = openPosition.Top,
                PageX = openPosition.Left
            };
            comp.Find(".filter-button").Click(mouseArgs);
            await comp.WaitForAssertionAsync(() =>
            {
                var filterPopup = comp.Find(".column-filter-popup");
                filterPopup.GetAttribute("data-pc-x").Should().Be(openPosition.Left.ToString(CultureInfo.InvariantCulture));
                filterPopup.GetAttribute("data-pc-y").Should().Be(openPosition.Top.ToString(CultureInfo.InvariantCulture));
            });
        }

        [Test]
        public async Task DataGridServerDataColumnFilterMenuApplyTwice()
        {
            var comp = Context.Render<DataGridServerDataColumnFilterMenuTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridServerDataColumnFilterMenuTest.Model>>();

            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(4);
            dataGrid.Instance.FilterDefinitions.Count.Should().Be(0);

            // Apply the filter the first time
            await comp.Find(".filter-button").ClickAsync();
            var input = comp.FindComponent<MudTextField<string>>();
            await comp.InvokeAsync(async () => await input.Instance.ValueChanged.InvokeAsync("Sam"));
            await comp.Find(".apply-filter-button").ClickAsync();

            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(1);
            dataGrid.Instance.FilterDefinitions.Count.Should().Be(1);

            // Apply the filter a second time
            await comp.Find(".filter-button").ClickAsync();
            await comp.Find(".apply-filter-button").ClickAsync();

            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(1);
            dataGrid.Instance.FilterDefinitions.Count.Should().Be(1);
        }

        [Test]
        public async Task DataGridServerDataColumnFilterRow()
        {
            var comp = Context.Render<DataGridServerDataColumnFilterRowTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridServerDataColumnFilterRowTest.Model>>();
            var callCountText = comp.FindComponent<MudText>();
            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(4);
            callCountText.Markup.Should().Contain("Server call count: 1");

            var input = comp.FindComponent<MudTextField<string>>();
            await comp.InvokeAsync(async () => await input.Instance.ValueChanged.InvokeAsync("Sam"));
            callCountText.Markup.Should().Contain("Server call count: 2");
            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(1);

            await comp.Find("th > div > button.mud-button-root").ClickAsync(); // Clear filter button
            callCountText.Markup.Should().Contain("Server call count: 3");
            dataGrid.Render();
            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(4);
        }

        [Test]
        public void DataGridColumnFilterRowProperty()
        {
            var comp = Context.Render<DataGridColumnFilterRowPropertyTest>();

            Assert.DoesNotThrow(() => comp.FindComponent<MudTextField<string>>());
            Assert.DoesNotThrow(() => comp.FindComponent<MudNumericField<double?>>());
            Assert.DoesNotThrow(() => comp.FindComponent<MudSelect<Enum>>());
            Assert.DoesNotThrow(() => comp.FindComponent<MudSelect<bool?>>());
            Assert.DoesNotThrow(() => comp.FindComponent<MudDatePicker>());
        }

        [Test]
        public async Task DataGridColumnFilterRowPropertyClear()
        {
            var comp = Context.Render<DataGridColumnFilterRowPropertyTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnFilterRowPropertyTest.Model>>();

            var inputsBefore = dataGrid.FindAll("input").OfType<IHtmlInputElement>().Select(e => e.Value).ToList();
            var hireDate = new DateTime(2011, 1, 2).ToString(CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern, CultureInfo.CurrentCulture);
            inputsBefore.Should().BeEquivalentTo("Ira", "27", "Success", "True", hireDate, "00:00");

            IReadOnlyList<IElement> ClearButtons() => dataGrid.FindAll(".align-self-center");
            ClearButtons().Should().HaveCount(5);
            await ClearAllFiltersOneByOneAsync();

            var inputsAfter = dataGrid.FindAll("input").OfType<IHtmlInputElement>().Select(e => e.Value).ToList();
            inputsAfter.Should().HaveCount(6).And.AllBe("", because: "clicking the clear buttons should reset all filters");

            Func<Task> action = ClearAllFiltersOneByOneAsync;

            // We had regressions here before https://github.com/MudBlazor/MudBlazor/issues/10034
            await action.Should().NotThrowAsync("We click clear again to make sure that no exception appear when there are no filters left.");

            async Task ClearAllFiltersOneByOneAsync()
            {
                for (var index = 0; index < ClearButtons().Count; index++)
                {
                    var clearButton = ClearButtons()[index];
                    await clearButton.ClickAsync();
                }
            }
        }

        /// <summary>
        /// Applying a filter-row value outside an event, as a select or picker does after an await, renders the grid once.
        /// </summary>
        [Test]
        public async Task DataGridFilterRow_ApplyingValue_RendersGridOnce()
        {
            var items = new List<TestDataItem> { new() { Id = 1, Name = "A" }, new() { Id = 2, Name = "AB" } };
            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.Filterable, true)
                .Add(p => p.FilterMode, DataGridFilterMode.ColumnFilterRow)
                .Add(p => p.Columns, NamePropertyColumnWithTextCell));
            var nameCell = comp.FindComponent<FilterHeaderCell<TestDataItem>>();
            var definition = nameCell.Instance.Column.FilterContext.FilterDefinition!;
            definition.Operator = FilterOperator.String.Contains;
            definition.Value = "A";
            // The MudText in a row's cell renders once per grid render and has nothing of its own to render.
            var rowText = comp.FindComponents<MudText>()[0];
            var rowTextRenders = rowText.RenderCount;

            await comp.InvokeAsync(() => nameCell.Instance.ApplyFilterAsync(definition));

            comp.FindAll("tbody tr").Count.Should().Be(2);
            (rowText.RenderCount - rowTextRenders).Should().Be(1);
        }

        /// <summary>
        /// The filtered rows show while an asynchronous FilterChanged handler is still running.
        /// </summary>
        [Test]
        public async Task DataGridFilterRow_ApplyingValue_ShowsRowsBeforeFilterChangedCompletes()
        {
            var items = new List<TestDataItem> { new() { Id = 1, Name = "A" }, new() { Id = 2, Name = "B" } };
            var filterChangedGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.Filterable, true)
                .Add(p => p.FilterMode, DataGridFilterMode.ColumnFilterRow)
                .Add(p => p.FilterChanged, (IReadOnlyCollection<IFilterDefinition<TestDataItem>> _) => filterChangedGate.Task)
                .Add(p => p.Columns, NamePropertyColumn));
            var nameCell = comp.FindComponent<FilterHeaderCell<TestDataItem>>();
            var definition = nameCell.Instance.Column.FilterContext.FilterDefinition!;
            definition.Operator = FilterOperator.String.Equal;
            definition.Value = "A";

            var applying = comp.InvokeAsync(() => nameCell.Instance.ApplyFilterAsync(definition));

            comp.FindAll("tbody tr").Count.Should().Be(1);
            applying.IsCompleted.Should().BeFalse();

            filterChangedGate.SetResult();
            await applying;

            comp.FindAll("tbody tr").Count.Should().Be(1);
        }

        [Test]
        public async Task DataGridColumnFilterRowPropertyClearAll()
        {
            var comp = Context.Render<DataGridColumnFilterRowPropertyTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnFilterRowPropertyTest.Model>>();

            var inputsBefore = dataGrid.FindAll("input").OfType<IHtmlInputElement>().Select(e => e.Value).ToList();
            var hireDate = new DateTime(2011, 1, 2).ToString(CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern, CultureInfo.CurrentCulture);
            inputsBefore.Should().BeEquivalentTo("Ira", "27", "Success", "True", hireDate, "00:00");

            await dataGrid.Find(".clear-all-filters").ClickAsync();

            var inputsAfter = dataGrid.FindAll("input").OfType<IHtmlInputElement>().Select(e => e.Value).ToList();
            inputsAfter.Should().HaveCount(6).And.AllBe("", because: "clicking the clear button should reset all filters");
        }

        [Test]
        public void DataGridStickyColumns()
        {
            var comp = Context.Render<DataGridStickyColumnsTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridStickyColumnsTest.Model>>();

            dataGrid.Find("th").ClassList.Should().Contain("sticky-left");
            dataGrid.FindAll("th").Last().ClassList.Should().Contain("sticky-right");
        }

        [Test]
        public void DataGridAggregateFooterSticky()
        {
            var comp = Context.Render<DataGridAggregationStickyTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridAggregationStickyTest.Model>>();

            var allFooter = dataGrid.FindAll("tfoot td");
            allFooter.First().ClassList.Should().Contain("sticky-left");
            allFooter.Last().ClassList.Should().Contain("sticky-right");
        }

        [Test]
        public void DataGridStickyColumnsResizer()
        {
            var comp = Context.Render<DataGridStickyColumnsResizerTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridStickyColumnsResizerTest.Model>>();

            var header = dataGrid.Find(".mud-table-toolbar");
            header.GetAttribute("style").Should().Contain("position:sticky");
            header.GetAttribute("style").Should().Contain("left:0px");

            var footer = dataGrid.Find(".mud-table-pagination");
            footer.GetAttribute("style").Should().Contain("position:sticky");
            footer.GetAttribute("style").Should().Contain("left:0px");

            var root = dataGrid.Find(".mud-table-root");
            root.GetAttribute("style").Should().Contain("width:max-content");

            dataGrid.Find("th").ClassList.Should().Contain("sticky-left");
            dataGrid.FindAll("th").Last().ClassList.Should().Contain("sticky-right");
        }

        [Test]
        public async Task DataGridCellContext()
        {
            var comp = Context.Render<DataGridCellContextTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCellContextTest.Model>>();

            var item = dataGrid.Instance.Items.FirstOrDefault();

            var column = dataGrid.Instance.RenderedColumns.First();
            var cell = new Cell<DataGridCellContextTest.Model>(dataGrid.Instance, column, item, item);

            cell.Context.Selected.Should().Be(false);
            await cell.Context.Actions.SetSelectedItemAsync(true);
            cell.Context.Selected.Should().Be(true);

            await cell.Context.Actions.ToggleHierarchyVisibilityForItemAsync();
            cell.Context.OpenHierarchies.Should().Contain(item);
            cell.Context.Open.Should().Be(true);
            await cell.Context.Actions.ToggleHierarchyVisibilityForItemAsync();
            cell.Context.OpenHierarchies.Should().NotContain(item);
            cell.Context.Open.Should().Be(false);
        }

        [Test]
        public void DataGridAggregation()
        {
            var comp = Context.Render<DataGridAggregationTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridAggregationTest.Model>>();

            dataGrid.FindAll("td.footer-cell")[1].TrimmedText().Should().Be("Average age is 56");
            dataGrid.FindAll("tfoot td.footer-cell")[1].TrimmedText().Should().Be("Average age is 43");
        }

        [Test]
        public void DataGridSequenceContainsNoElements()
        {
            // Arrange & Act
            var component = Context.Render<DataGridSequenceContainsNoElementsTest>();
            var dataGridComponent = () => component.FindComponent<MudDataGrid<DataGridSequenceContainsNoElementsTest.Model>>();

            // This test will result in an error if the 'sequence contains no elements' issue is present.
            // Assert
            dataGridComponent.Should().NotThrow();
        }

        [Test]
        public async Task DataGridObservability()
        {
            var comp = Context.Render<DataGridObservabilityTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridObservabilityTest.Model>>();

            var addButton = comp.Find(".add-item-btn");
            var removeButton = comp.Find(".remove-item-btn");

            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(8);

            await addButton.ClickAsync();

            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(9);

            await removeButton.ClickAsync();

            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(8);
        }

        /// <summary>
        /// Checks that when the collection is modified, the change is applied in the rendering.
        /// </summary>
        /// <remarks>
        /// https://github.com/MudBlazor/MudBlazor/issues/11758
        /// </remarks>
        [Test]
        public void DataGridObservabilityTest2()
        {
            // Arrange

            var sup = Context.Render<DataGridObservabilityTest>();
            var comp = sup.Instance;
            var dataGrid = sup.FindComponent<MudDataGrid<DataGridObservabilityTest.Model>>();

            // Assert : Initial state with 8 rows

            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(8);

            // Act : Add 2 items

            comp.AddItem();
            comp.AddItem();

            // Arrange : DataGrid should display 10 rows

            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(10);

            // Act : Remove 3 items

            comp.RemoveItem();
            comp.RemoveItem();
            comp.RemoveItem();

            // Arrange : DataGrid should display 7 rows

            dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(7);
        }

        public void TableFilterGuid()
        {
            var comp = Context.Render<DataGridFilterGuid<Guid>>();
            var grid = comp.Instance.MudGridRef;

            grid.Items.Count().Should().Be(2);
            grid.FilteredItems.Count().Should().Be(2);
            var guidColumn = grid.RenderedColumns.FirstOrDefault(x => x.PropertyName == "Id");

            grid.FilterDefinitions.Add(new FilterDefinition<DataGridFilterGuid<Guid>.WeatherForecast>()
            {
                Column = guidColumn,
                Operator = "equals",
                Value = "invalid guid",
            });
            grid.FilteredItems.Count().Should().Be(0);

            grid.FilterDefinitions.Clear();
            grid.FilterDefinitions.Add(new FilterDefinition<DataGridFilterGuid<Guid>.WeatherForecast>()
            {
                Column = guidColumn,
                Operator = "equals",
                Value = comp.Instance.Guid1,
            });
            grid.FilteredItems.Count().Should().Be(1);
            grid.FilteredItems.FirstOrDefault()?.Id.Should().Be(comp.Instance.Guid1);

            grid.FilterDefinitions.Clear();
            grid.FilterDefinitions.Add(new FilterDefinition<DataGridFilterGuid<Guid>.WeatherForecast>()
            {
                Column = guidColumn,
                Operator = "not equals",
                Value = comp.Instance.Guid1,
            });
            grid.FilteredItems.Count().Should().Be(1);
            grid.FilteredItems.FirstOrDefault()?.Id.Should().Be(comp.Instance.Guid2);
        }

        [Test]
        public void TableFilterNullableGuid()
        {
            var comp = Context.Render<DataGridFilterGuid<Guid?>>();
            var grid = comp.Instance.MudGridRef;

            grid.Items.Count().Should().Be(2);
            grid.FilteredItems.Count().Should().Be(2);
            var guidColumn = grid.RenderedColumns.FirstOrDefault(x => x.PropertyName == "Id");

            grid.FilterDefinitions.Add(new FilterDefinition<DataGridFilterGuid<Guid?>.WeatherForecast>()
            {
                Column = guidColumn,
                Operator = "equals",
                //Value = "invalid guid", cannot be a string here...
                Value = Guid.Empty
            });
            comp.Render();
            grid.FilteredItems.Count().Should().Be(0);

            grid.FilterDefinitions.Clear();
            grid.FilterDefinitions.Add(new FilterDefinition<DataGridFilterGuid<Guid?>.WeatherForecast>()
            {
                Column = guidColumn,
                Operator = "equals",
                Value = comp.Instance.Guid1,
            });
            comp.Render();
            grid.FilteredItems.Count().Should().Be(1);
            grid.FilteredItems.FirstOrDefault()?.Id.Should().Be(comp.Instance.Guid1);

            grid.FilterDefinitions.Clear();
            grid.FilterDefinitions.Add(new FilterDefinition<DataGridFilterGuid<Guid?>.WeatherForecast>()
            {
                Column = guidColumn,
                Operator = "not equals",
                Value = comp.Instance.Guid1,
            });
            comp.Render();
            grid.FilteredItems.Count().Should().Be(1);
            grid.FilteredItems.FirstOrDefault()?.Id.Should().Be(comp.Instance.Guid2);
        }

        /// <summary>
        /// Opening a nullable Guid column's filter keeps every row until a value is typed, and clearing the value brings them back.
        /// </summary>
        [Test]
        public async Task TableFilterNullableGuidKeepsRowsUntilValueIsEntered()
        {
            var popoverProvider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<DataGridFilterGuid<Guid?>>();
            var grid = comp.Instance.MudGridRef;

            // Opening the column's filter adds a definition with no value yet.
            await comp.Find(".filter-button").ClickAsync();
            grid.FilterDefinitions.Single().Value.Should().BeNull();
            comp.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(2);

            await popoverProvider.Find(".filter-input input").InputAsync(comp.Instance.Guid1.ToString());
            comp.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(1);

            await popoverProvider.Find(".filter-input input").InputAsync("");
            comp.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(2);
        }

        /// <summary>
        /// A nullable Guid filter without a value matches every row under both Equal and NotEqual.
        /// </summary>
        [TestCase(FilterOperator.Guid.Equal)]
        [TestCase(FilterOperator.Guid.NotEqual)]
        public void TableFilterNullableGuidWithoutValueMatchesAllRows(string filterOperator)
        {
            var comp = Context.Render<DataGridFilterGuid<Guid?>>();
            var guidColumn = comp.Instance.MudGridRef.RenderedColumns.FirstOrDefault(x => x.PropertyName == "Id");
            var filterDefinition = new FilterDefinition<DataGridFilterGuid<Guid?>.WeatherForecast>
            {
                Column = guidColumn,
                Operator = filterOperator,
                Value = null,
            };

            var matches = filterDefinition.GenerateFilterFunction();

            matches(new() { Id = comp.Instance.Guid1, Date = DateTime.UtcNow, TemperatureC = 14, Summary = "Bracing" }).Should().BeTrue();
            matches(new() { Id = null, Date = DateTime.UtcNow, TemperatureC = 14, Summary = "Bracing" }).Should().BeTrue();
        }

        //[Test]
        //public async Task TableFilterGuidInDictionary()
        //{
        //    var comp = Context.Render<DataGridFilterDictionaryGuid>();
        //    var grid = comp.Instance.MudGridRef;

        //    grid.Items.Count().Should().Be(2);
        //    grid.FilteredItems.Count().Should().Be(2);
        //    var guidColumn = grid.RenderedColumns.FirstOrDefault(x => x.PropertyName == "Id");

        //    grid.FilterDefinitions.Add(new FilterDefinition<IDictionary<string, object>>()
        //    {
        //        Column = guidColumn,
        //        Operator = "equals",
        //        Value = "invalid guid",
        //    });
        //    grid.FilteredItems.Count().Should().Be(0);

        //    grid.FilterDefinitions.Clear();
        //    grid.FilterDefinitions.Add(new FilterDefinition<IDictionary<string, object>>()
        //    {
        //        Column = guidColumn,
        //        Operator = "equals",
        //        Value = comp.Instance.Guid1,
        //    });
        //    grid.FilteredItems.Count().Should().Be(1);
        //    grid.FilteredItems.FirstOrDefault()["Id"].Should().Be(Guid.Parse(comp.Instance.Guid1));

        //    grid.FilterDefinitions.Clear();
        //    grid.FilterDefinitions.Add(new FilterDefinition<IDictionary<string, object>>()
        //    {
        //        Column = guidColumn,
        //        Operator = "not equals",
        //        Value = comp.Instance.Guid1,
        //    });
        //    grid.FilteredItems.Count().Should().Be(1);
        //    grid.FilteredItems.FirstOrDefault()["Id"].Should().Be(Guid.Parse(comp.Instance.Guid2));
        //}

        [Test]
        public void DataGridCultureColumnSimple()
        {
            var comp = Context.Render<DataGridCultureSimpleTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCultureSimpleTest.Model>>();

            dataGrid.FindAll("td")[2].TextContent.Trim().Should().Be("3.5");
            dataGrid.FindAll("td")[3].TextContent.Trim().Should().Be("5,2");
        }

        [Test]
        public void DataGridCultureColumnEditable()
        {
            var comp = Context.Render<DataGridCultureEditableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCultureEditableTest.Model>>();

            dataGrid.FindAll("td input")[2].GetAttribute("value").Trim().Should().Be("3.5");
            dataGrid.FindAll("td input")[3].GetAttribute("value").Trim().Should().Be("5,2");
        }

        [Test]
        public async Task DataGridCultureColumnFilter()
        {
            var comp = Context.Render<DataGridCultureSimpleTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCultureSimpleTest.Model>>();

            // amount with invariant culture (decimals separated by point)
            var amountHeader = dataGrid.FindAll("th .mud-menu button")[2];
            await amountHeader.ClickAsync();

            var filterAmount = comp.FindAll(".mud-menu-item")[1];
            await filterAmount.ClickAsync();

            var filterField = comp.Find(".filters-panel .filter-field .mud-select-input");
            filterField.TextContent.Trim().Should().Be("Amount");

            var filterInput = comp.FindAll(".filters-panel input")[2];
            await filterInput.InputAsync(new ChangeEventArgs() { Value = "2,2" });

            dataGrid.Instance.FilterDefinitions.Count.Should().Be(1);
            dataGrid.Instance.FilterDefinitions[0].Value.Should().Be(22.0);

            dataGrid.Instance.FilterDefinitions.Clear();
            dataGrid.Render();

            // total with es-ES culture (decimals separated by comma)
            var totalHeader = dataGrid.FindAll("th .mud-menu button")[3];
            await totalHeader.ClickAsync();
            var filterTotal = comp.FindAll(".mud-menu-item")[1];
            await filterTotal.ClickAsync();

            var filterTotalField = comp.Find(".filters-panel .filter-field .mud-select-input");
            filterTotalField.TextContent.Trim().Should().Be("Total");

            var filterTotalInput = comp.FindAll(".filters-panel input")[2];
            await filterTotalInput.InputAsync(new ChangeEventArgs() { Value = "2,2" });

            dataGrid.Instance.FilterDefinitions.Count.Should().Be(1);
            dataGrid.Instance.FilterDefinitions[0].Value.Should().Be(2.2);
        }

        [Test]
        public async Task DataGridNumericColumnFilter_CanTypeDecimalCharByChar()
        {
            // Regression test for #13250: typing a decimal value such as "1.008" one character at a time
            // into a numeric column filter (which renders a MudNumericField with Immediate=true and the
            // column Culture bound) must produce 1.008. Previously the field reformatted on every
            // keystroke, so the "." and the leading "0" were stripped and the filter became 1008.
            var comp = Context.Render<DataGridCultureEditableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCultureEditableTest.Model>>();

            // Amount column (index 2) uses InvariantCulture, so "." is the decimal separator.
            IElement AmountFilter() => dataGrid.FindAll("th.filter-header-cell input")[2];
            foreach (var ch in "1.008")
            {
                var current = AmountFilter().GetAttribute("value") ?? string.Empty;
                await AmountFilter().InputAsync(current + ch);
            }

            dataGrid.Instance.FilterDefinitions.Count.Should().Be(1);
            dataGrid.Instance.FilterDefinitions[0].Value.Should().Be(1.008);
        }

        [Test]
        public async Task DataGridCultureColumnFilterHeader()
        {
            var comp = Context.Render<DataGridCultureEditableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCultureEditableTest.Model>>();

            // amount with invariant culture (decimals separated by point)
            var filterAmount = dataGrid.FindAll("th.filter-header-cell input")[2];
            await filterAmount.InputAsync(new ChangeEventArgs() { Value = "2,2" });

            dataGrid.Instance.FilterDefinitions.Count.Should().Be(1);
            dataGrid.Instance.FilterDefinitions[0].Value.Should().Be(22.0);

            dataGrid.Instance.FilterDefinitions.Clear();
            dataGrid.Render();

            var cells = dataGrid.FindAll(".mud-table-body td input[value]");

            // We want to check the cell values since there are cases when something is broken with MudNumericField's culture, and you won't know without checking values
            cells[0].GetAttribute("value").Should().Be("Sam"); cells[1].GetAttribute("value").Should().Be("56"); cells[2].GetAttribute("value").Should().Be("3.5"); cells[3].GetAttribute("value").Should().Be("5,2");
            cells[4].GetAttribute("value").Should().Be("Alicia"); cells[5].GetAttribute("value").Should().Be("54"); cells[6].GetAttribute("value").Should().Be("3.6"); cells[7].GetAttribute("value").Should().Be("4,8");
            cells[8].GetAttribute("value").Should().Be("Ira"); cells[9].GetAttribute("value").Should().Be("27"); cells[10].GetAttribute("value").Should().Be("3.9"); cells[11].GetAttribute("value").Should().Be("6,2");
            cells[12].GetAttribute("value").Should().Be("John"); cells[13].GetAttribute("value").Should().Be("32"); cells[14].GetAttribute("value").Should().Be("4.2"); cells[15].GetAttribute("value").Should().Be("3,2");

            // total with es-ES culture (decimals separated by comma)
            var filterTotal = dataGrid.FindAll("th.filter-header-cell input")[3];
            await filterTotal.InputAsync(new ChangeEventArgs() { Value = "2,2" });

            dataGrid.Instance.FilterDefinitions.Count.Should().Be(1);
            dataGrid.Instance.FilterDefinitions[0].Value.Should().Be(2.2);
        }

        [Test]
        public void DataGridCultureColumnOverrides()
        {
            var comp = Context.Render<DataGridCulturesTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCulturesTest.Model>>();

            // amount with invariant culture (decimals separated by point)
            dataGrid.FindAll("td input")[2].GetAttribute("value").Trim().Should().Be("3.5");
            // total with 'es' culture (decimals separated by commas)
            dataGrid.FindAll("td input")[3].GetAttribute("value").Trim().Should().Be("5,2");
            // distance with custom culture (decimals separated by '#')
            dataGrid.FindAll("td input")[4].GetAttribute("value").Trim().Should().Be("2#1");
        }

        /// <summary>
        /// The date and time filter pickers show the filter value in the column's culture in every filter mode (#13955).
        /// </summary>
        [TestCase(DataGridFilterMode.Simple)]
        [TestCase(DataGridFilterMode.ColumnFilterMenu)]
        [TestCase(DataGridFilterMode.ColumnFilterRow)]
        public async Task DataGridDateFilterPickers_UseColumnCulture(DataGridFilterMode mode)
        {
            // Danish differs from the invariant test culture in both the date pattern and the time separator.
            var danish = CultureInfo.GetCultureInfo("da-DK");
            var popoverProvider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDataGrid<DataGridFiltersTest.Model>>(parameters => parameters
                .Add(p => p.Items, [new DataGridFiltersTest.Model("Sam", 56, null, null, new DateTime(2011, 1, 2, 14, 30, 0), new DateOnly(2011, 1, 2), null)])
                .Add(p => p.Filterable, true)
                .Add(p => p.FilterMode, mode)
                .Add(p => p.Columns, DatePropertyColumns(danish)));
            var hiredOnFilter = comp.Instance.RenderedColumns[0].FilterContext.FilterDefinition!;
            hiredOnFilter.Value = new DateTime(2011, 1, 2, 14, 30, 0);
            var startDateFilter = comp.Instance.RenderedColumns[1].FilterContext.FilterDefinition!;
            startDateFilter.Value = new DateOnly(2011, 1, 2);

            await comp.InvokeAsync(() => comp.Instance.AddFilterAsync(hiredOnFilter));
            await comp.InvokeAsync(() => comp.Instance.AddFilterAsync(startDateFilter));
            // The filter row has no header filter buttons; the other modes open each column's filters from its header.
            for (var i = 0; i < comp.FindAll(".filter-button.filtered").Count; i++)
            {
                await comp.FindAll(".filter-button.filtered")[i].ClickAsync();
            }

            IRenderedComponent<IComponent> pickerHost = mode == DataGridFilterMode.ColumnFilterRow ? comp : popoverProvider;
            pickerHost.FindComponents<MudDatePicker>().Select(x => x.Find("input").GetAttribute("value")).Should().Equal("02.01.2011", "02.01.2011");
            pickerHost.FindComponent<MudTimePicker>().Find("input").GetAttribute("value").Should().Be("14.30");
        }

        /// <summary>
        /// Date cells without a <see cref="Column{T}.ContentFormat"/> show their value in the column's culture.
        /// </summary>
        [Test]
        public void DataGridDateCells_UseColumnCulture()
        {
            var comp = Context.Render<MudDataGrid<DataGridFiltersTest.Model>>(parameters => parameters
                .Add(p => p.Items, [new DataGridFiltersTest.Model("Sam", 56, null, null, new DateTime(2011, 1, 2, 14, 30, 0), new DateOnly(2011, 1, 2), null)])
                .Add(p => p.Columns, DatePropertyColumns(CultureInfo.GetCultureInfo("da-DK"))));

            comp.FindAll("tbody td").Select(x => x.TextContent.Trim()).Should().Equal("02.01.2011 14.30.00", "02.01.2011");
        }

        [Test]
        public async Task DataGridSortIndicator()
        {
            var comp = Context.Render<DataGridSortableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSortableTest.Item>>();

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Value", SortDirection.Ascending, x => x.Value));
            dataGrid.Instance.DropContainerHasChanged();
            dataGrid.FindAll("th .sortable-column-header")[1].TextContent.Trim().Should().Be("Value");
            dataGrid.FindAll("th .sort-direction-icon")[0].ClassList.Contains("mud-direction-asc").Should().Be(false);
            dataGrid.FindAll("th .sort-direction-icon")[1].ClassList.Contains("mud-direction-asc").Should().Be(true);
            dataGrid.Instance.GetColumnSortDirection("Name").Should().Be(SortDirection.None);
            dataGrid.Instance.GetColumnSortDirection("Value").Should().Be(SortDirection.Ascending);

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Value", SortDirection.Descending, x => x.Value));
            dataGrid.Instance.DropContainerHasChanged();
            dataGrid.Instance.GetColumnSortDirection("Name").Should().Be(SortDirection.None);
            dataGrid.Instance.GetColumnSortDirection("Value").Should().Be(SortDirection.Descending);
            dataGrid.FindAll("th .sort-direction-icon")[0].ClassList.Contains("mud-direction-asc").Should().Be(false);
            dataGrid.FindAll("th .sort-direction-icon")[1].ClassList.Contains("mud-direction-desc").Should().Be(true);

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Ascending, x => x.Value));
            dataGrid.Instance.DropContainerHasChanged();
            dataGrid.Instance.GetColumnSortDirection("Name").Should().Be(SortDirection.Ascending);
            dataGrid.Instance.GetColumnSortDirection("Value").Should().Be(SortDirection.None);
            dataGrid.FindAll("th .sort-direction-icon")[0].ClassList.Contains("mud-direction-asc").Should().Be(true);
            dataGrid.FindAll("th .sort-direction-icon")[1].ClassList.Contains("mud-direction-asc").Should().Be(false);
        }

        /// <summary>
        /// Ensures caller-provided sort definitions survive initial single-sort mode binding (#9021) but are cleared by later mode changes.
        /// </summary>
        [Test]
        public async Task DataGridSortDefinitionsPreservedOnInitialSingleModeRender()
        {
            var items = new[]
            {
                new TestModel1("B", 42),
                new TestModel1("A", 73),
                new TestModel1("C", 33)
            };
            var sortDefinitions = new Dictionary<string, SortDefinition<TestModel1>>
            {
                ["Name"] = new("Name", false, 0, item => item.Name)
            };

            var dataGrid = Context.Render<MudDataGrid<TestModel1>>(parameters => parameters
                .Add(x => x.Items, items)
                .Add(x => x.SortMode, SortMode.Single)
                .Add(x => x.SortDefinitions, sortDefinitions));

            dataGrid.Instance.SortDefinitions.Should().ContainKey("Name");
            dataGrid.Instance.Sort(items).Select(x => x.Name).Should().ContainInOrder("A", "B", "C");

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SortMode, SortMode.Multiple));

            dataGrid.Instance.SortDefinitions.Should().BeEmpty();
            dataGrid.Instance.Sort(items).Should().ContainInOrder(items);
        }

        [Test]
        public async Task DataGridParentAndChildSamePropertyNameSort()
        {
            var comp = Context.Render<DataGridChildPropertiesWithSameNameSortTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridChildPropertiesWithSameNameSortTest.Employee>>();

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Manager.Name", SortDirection.Ascending, x => x.Manager.Name));
            dataGrid.Instance.DropContainerHasChanged();
            dataGrid.FindAll("th .sortable-column-header")[1].TextContent.Trim().Should().Be("Name");
            dataGrid.FindAll("th .sort-direction-icon")[0].ClassList.Contains("mud-direction-asc").Should().Be(false);
            dataGrid.FindAll("th .sort-direction-icon")[1].ClassList.Contains("mud-direction-asc").Should().Be(true);
            dataGrid.Instance.GetColumnSortDirection("Name").Should().Be(SortDirection.None);
            dataGrid.Instance.GetColumnSortDirection("Manager.Name").Should().Be(SortDirection.Ascending);

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Ascending, x => x.Name));
            dataGrid.Instance.DropContainerHasChanged();
            dataGrid.FindAll("th .sortable-column-header")[0].TextContent.Trim().Should().Be("Name");
            dataGrid.FindAll("th .sort-direction-icon")[0].ClassList.Contains("mud-direction-asc").Should().Be(true);
            dataGrid.FindAll("th .sort-direction-icon")[1].ClassList.Contains("mud-direction-asc").Should().Be(false);
            dataGrid.Instance.GetColumnSortDirection("Name").Should().Be(SortDirection.Ascending);
            dataGrid.Instance.GetColumnSortDirection("Manager.Name").Should().Be(SortDirection.None);
        }

        [Test]
        public async Task DataGridCustomSort()
        {
            var comp = Context.Render<DataGridCustomSortableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridCustomSortableTest.Item>>();
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SortMode, SortMode.Single));
            dataGrid.Instance.SortMode.Should().Be(SortMode.Single);

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Value", SortDirection.Ascending, x => x.Value, new MudBlazor.Utilities.NaturalComparer()));
            dataGrid.Instance.DropContainerHasChanged();
            dataGrid.FindAll("th .sortable-column-header")[1].TextContent.Trim().Should().Be("Value");
            dataGrid.FindAll("th .sort-direction-icon")[0].ClassList.Contains("mud-direction-asc").Should().Be(false);
            dataGrid.FindAll("th .sort-direction-icon")[1].ClassList.Contains("mud-direction-asc").Should().Be(true);
            dataGrid.Instance.GetColumnSortDirection("Name").Should().Be(SortDirection.None);
            dataGrid.Instance.GetColumnSortDirection("Value").Should().Be(SortDirection.Ascending);

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Value", SortDirection.Descending, x => x.Value, new MudBlazor.Utilities.NaturalComparer()));
            dataGrid.Instance.DropContainerHasChanged();
            dataGrid.Instance.GetColumnSortDirection("Name").Should().Be(SortDirection.None);
            dataGrid.Instance.GetColumnSortDirection("Value").Should().Be(SortDirection.Descending);
            dataGrid.FindAll("th .sort-direction-icon")[0].ClassList.Contains("mud-direction-asc").Should().Be(false);
            dataGrid.FindAll("th .sort-direction-icon")[1].ClassList.Contains("mud-direction-desc").Should().Be(true);

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Value", SortDirection.Ascending, x => x.Value));
            dataGrid.Instance.DropContainerHasChanged();
            dataGrid.FindAll("th .sortable-column-header")[1].TextContent.Trim().Should().Be("Value");
            dataGrid.FindAll("th .sort-direction-icon")[0].ClassList.Contains("mud-direction-asc").Should().Be(false);
            dataGrid.FindAll("th .sort-direction-icon")[1].ClassList.Contains("mud-direction-asc").Should().Be(true);
            dataGrid.Instance.GetColumnSortDirection("Name").Should().Be(SortDirection.None);
            dataGrid.Instance.GetColumnSortDirection("Value").Should().Be(SortDirection.Ascending);

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Ascending, x => x.Name, new MudBlazor.Utilities.NaturalComparer()));
            dataGrid.Instance.DropContainerHasChanged();
            dataGrid.Instance.GetColumnSortDirection("Name").Should().Be(SortDirection.Ascending);
            dataGrid.Instance.GetColumnSortDirection("Value").Should().Be(SortDirection.None);
            dataGrid.FindAll("th .sort-direction-icon")[0].ClassList.Contains("mud-direction-asc").Should().Be(true);
            dataGrid.FindAll("th .sort-direction-icon")[1].ClassList.Contains("mud-direction-asc").Should().Be(false);

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Descending, x => x.Name, new MudBlazor.Utilities.NaturalComparer()));
            dataGrid.Instance.DropContainerHasChanged();
            dataGrid.Instance.GetColumnSortDirection("Name").Should().Be(SortDirection.Descending);
            dataGrid.Instance.GetColumnSortDirection("Value").Should().Be(SortDirection.None);
            dataGrid.FindAll("th .sort-direction-icon")[0].ClassList.Contains("mud-direction-desc").Should().Be(true);
            dataGrid.FindAll("th .sort-direction-icon")[1].ClassList.Contains("mud-direction-asc").Should().Be(false);

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SortMode, SortMode.Multiple));
            dataGrid.Instance.SortMode.Should().Be(SortMode.Multiple);

            //Assign a comparer to a column
            var column = dataGrid.FindComponent<Column<DataGridCustomSortableTest.Item>>();
            await column.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Comparer, new MudBlazor.Utilities.NaturalComparer()));
            //Clear sorting
            await comp.InvokeAsync(() => dataGrid.Instance.RemoveSortAsync("Name"));
            dataGrid.Instance.GetColumnSortDirection("Name").Should().Be(SortDirection.None);
            //Sort by clicking on the header cell
            await dataGrid.Find(".column-options button").ClickAsync();
            var cells = dataGrid.FindAll("td");

            // Check the values of rows - should not be sorted and should be in the original order.
            cells[0].TextContent.Should().Be("0");
            cells[3].TextContent.Should().Be("1");
            cells[6].TextContent.Should().Be("1_2");
            cells[9].TextContent.Should().Be("1_10");
            cells[12].TextContent.Should().Be("1_11");
            cells[15].TextContent.Should().Be("2");
            cells[18].TextContent.Should().Be("10");

            //Multi click second column
            var headerCell = dataGrid.FindComponents<HeaderCell<DataGridCustomSortableTest.Item>>()[1];
            await comp.InvokeAsync(() => headerCell.Instance.SortChangedAsync(new MouseEventArgs() { CtrlKey = true, Button = 0 }));
            headerCell.Instance.SortDirection.Should().Be(SortDirection.Ascending);

            //Multi click second column a second time to change it to descending
            await comp.InvokeAsync(() => headerCell.Instance.SortChangedAsync(new MouseEventArgs() { CtrlKey = true, Button = 0 }));
            headerCell.Instance.SortDirection.Should().Be(SortDirection.Descending);

            //remove first column from sort
            headerCell = dataGrid.FindComponents<HeaderCell<DataGridCustomSortableTest.Item>>()[0];
            await comp.InvokeAsync(() => headerCell.Instance.SortChangedAsync(new MouseEventArgs() { AltKey = true, Button = 0 }));
            headerCell.Instance.SortDirection.Should().Be(SortDirection.None);
        }

        [Test]
        public async Task DataGridPropertyColumnFormat()
        {
            var comp = Context.Render<DataGridFormatTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFormatTest.Employee>>();

            comp.FindAll("tbody.mud-table-body td")[3].TextContent.Should().Be("$87,000.00");
            var column = (PropertyColumn<DataGridFormatTest.Employee, int>)dataGrid.Instance.GetColumnByPropertyName("Salary");
#pragma warning disable BL0005
            await comp.InvokeAsync(() => column.Format = "C0");
#pragma warning restore BL0005
            await comp.Find(".mud-switch-input").ChangeAsync(new ChangeEventArgs { Value = true });
            comp.FindAll("tbody.mud-table-body td")[3].TextContent.Should().Be("$87,000");
        }

        [Test]
        public void DataGridPropertyColumnFormat_IsAppliedToBuiltInNumericEditorInCellEditMode()
        {
            var comp = Context.Render<DataGridEditFormatTest>();

            comp.FindAll("td input")[1].GetAttribute("value").Should().Be("4.00");
            comp.FindAll("td input")[3].GetAttribute("value").Should().Be("6.94");
            comp.FindAll("td input")[5].GetAttribute("value").Should().Be("9.01");
        }

        [Test]
        public async Task DataGridPropertyColumnFormat_IsAppliedToBuiltInNumericEditorInFormEditMode()
        {
            var comp = Context.Render<DataGridEditFormatTest>(parameters => parameters
                .Add(x => x.EditMode, DataGridEditMode.Form));

            await comp.FindAll("tbody tr")[1].ClickAsync();

            comp.FindAll("div input")[1].GetAttribute("value").Should().Be("6.94");
        }

        [Test]
        public async Task DataGridFilteredItemsCache()
        {
            var comp = Context.Render<DataGridSortableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSortableTest.Item>>();

            var initialFilterCount = dataGrid.Instance.FilteringRunCount;

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Ascending, x => x.Name));
            dataGrid.Instance.FilteringRunCount.Should().Be(initialFilterCount + 1);

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Descending, x => x.Name));
            dataGrid.Instance.FilteringRunCount.Should().Be(initialFilterCount + 2);

            await comp.InvokeAsync(() => dataGrid.Instance.RemoveSortAsync("Name"));
            dataGrid.Instance.FilteringRunCount.Should().Be(initialFilterCount + 3);

            var column = dataGrid.FindComponent<Column<DataGridSortableTest.Item>>();
            await column.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SortBy, x => x.Name));
            dataGrid.Render();
            dataGrid.Instance.FilteringRunCount.Should().Be(initialFilterCount + 4);

            // sort through the sort icon
            await dataGrid.Find(".column-options button").ClickAsync();
            dataGrid.Instance.FilteringRunCount.Should().Be(initialFilterCount + 5);

            // test other sort methods
            var headerCell = dataGrid.FindComponent<HeaderCell<DataGridSortableTest.Item>>();
            await comp.InvokeAsync(() => headerCell.Instance.SortChangedAsync(new MouseEventArgs()));
            dataGrid.Instance.FilteringRunCount.Should().Be(initialFilterCount + 6);

            //await comp.InvokeAsync(() => headerCell.Instance.GetDataType());
            await comp.InvokeAsync(() => headerCell.Instance.RemoveSortAsync());
            dataGrid.Instance.FilteringRunCount.Should().Be(initialFilterCount + 7);
            await comp.InvokeAsync(() => headerCell.Instance.AddFilter(new MouseEventArgs()));
            dataGrid.Instance.FilteringRunCount.Should().Be(initialFilterCount + 8);
            await comp.InvokeAsync(() => headerCell.Instance.OpenFilters(new MouseEventArgs()));
            dataGrid.Instance.FilteringRunCount.Should().Be(initialFilterCount + 9);

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SortMode, SortMode.None));
            dataGrid.Instance.FilteringRunCount.Should().Be(initialFilterCount + 10);
            // Since Sortable is now false, the click handler (and element holding it) should no longer exist.
            dataGrid.Instance.DropContainerHasChanged();
            dataGrid.FindAll(".column-header .sortable-column-header").Should().BeEmpty();
        }

        [Test]
        public async Task DataGridMultiSelectOnRowClick()
        {
            var comp = Context.Render<DataGridMultiSelectionTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridMultiSelectionTest.Item>>();

            // click on the first row
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);
            await dataGrid.FindAll("tbody.mud-table-body td")[1].ClickAsync();
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(1);
            dataGrid.FindAll(".mud-checkbox-true").Count.Should().Be(1); //ensure selection is rendered

            // click on the second row
            await dataGrid.FindAll("tbody.mud-table-body td")[2].ClickAsync();
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(2);
            dataGrid.FindAll(".mud-checkbox-true").Count.Should().Be(2);

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SelectOnRowClick, false));

            // deselect all programmatically
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectAllAsync(false));
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);
            dataGrid.FindAll(".mud-checkbox-true").Count.Should().Be(0);

            // click on the first row
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);
            await dataGrid.FindAll("tbody.mud-table-body td")[1].ClickAsync();
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);
            dataGrid.FindAll(".mud-checkbox-true").Count.Should().Be(0);
        }

        [Test]
        public async Task DataGridSingleSelectOnRowClick()
        {
            var comp = Context.Render<DataGridSingleSelectionTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSingleSelectionTest.Item>>();

            // click on the first row
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);
            await dataGrid.FindAll("tbody.mud-table-body td")[1].ClickAsync();
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(1);
            dataGrid.FindAll(".mud-checkbox-true").Count.Should().Be(1); //ensure selection is rendered

            // click on the second row
            await dataGrid.FindAll("tbody.mud-table-body td")[2].ClickAsync();
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(1);
            dataGrid.FindAll(".mud-checkbox-true").Count.Should().Be(1);

            // click on the second row
            await dataGrid.FindAll("tbody.mud-table-body td")[2].ClickAsync();
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);
            dataGrid.FindAll(".mud-checkbox-true").Count.Should().Be(0);

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SelectOnRowClick, false));

            // deselect all programmatically
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectAllAsync(false));
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);

            // click on the first row
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);
            await dataGrid.FindAll("tbody.mud-table-body td")[1].ClickAsync();
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);
            dataGrid.FindAll(".mud-checkbox-true").Count.Should().Be(0);
        }

        /// <summary>
        /// Clicking a row with <c>SelectOnRowClick</c> disabled still raises <c>RowClick</c> while leaving the selection untouched (#10792).
        /// </summary>
        [Test]
        public async Task RowClickFiresWhenSelectOnRowClickDisabled()
        {
            var clickedItems = new List<DataGridMultiSelectionTest.Item>();
            var comp = Context.Render<DataGridMultiSelectionTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridMultiSelectionTest.Item>>();
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.SelectOnRowClick, false)
                .Add(x => x.RowClick, args => clickedItems.Add(args.Item)));

            await dataGrid.FindAll("tbody.mud-table-body td")[1].ClickAsync();

            clickedItems.Should().ContainSingle().Which.Name.Should().Be("A");
            dataGrid.Instance.GetState(x => x.SelectedItem).Should().BeNull();
            dataGrid.Instance.GetState(x => x.SelectedItems).Should().BeEmpty();
            dataGrid.FindAll(".mud-checkbox-true").Should().BeEmpty();
        }

        [Test]
        public async Task DataGridDragAndDrop_SwapMode()
        {
            var comp = Context.Render<DataGridDragAndDropTest_SwapMode>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridDragAndDropTest_SwapMode.Model>>();
            dataGrid.Instance.DropContainerHasChanged();

            var headerValues = dataGrid.FindAll(".sortable-column-header");
            headerValues.Count.Should().Be(5, because: "5 columns in DataGridDragAndDrop_SwapMode");

            headerValues[0].InnerHtml.Should().Be("Name");
            headerValues[1].InnerHtml.Should().Be("Age");
            headerValues[2].InnerHtml.Should().Be("Status");
            headerValues[3].InnerHtml.Should().Be("Hired");
            headerValues[4].InnerHtml.Should().Be("HiredOn");

            var container = dataGrid.Find(".mud-drop-container");
            container.Children.Should().HaveCount(1);

            var zone = dataGrid.FindAll(".mud-drop-zone");
            zone.Count.Should().Be(5, because: "5 columns in DataGridDragAndDrop_SwapMode");

            var firstDropZone = zone[1];
            var firstDropItem = firstDropZone.Children[0];

            var secondDropZone = zone[2];
            var secondDropItem = secondDropZone.Children[0];

            await firstDropItem.DragStartAsync(new DragEventArgs());
            await secondDropItem.DropAsync(new DragEventArgs());

            var newHeaderValues = dataGrid.FindAll(".sortable-column-header");
            newHeaderValues.Count.Should().Be(5, because: "5 columns in DataGridDragAndDrop_SwapMode");

            newHeaderValues[0].InnerHtml.Should().Be("Name");
            newHeaderValues[1].InnerHtml.Should().Be("Status");
            newHeaderValues[2].InnerHtml.Should().Be("Age");
            newHeaderValues[3].InnerHtml.Should().Be("Hired");
            newHeaderValues[4].InnerHtml.Should().Be("HiredOn");
        }

        /// <summary>
        /// Initial bound order values determine the rendered column order (#11570).
        /// </summary>
        [Test]
        public async Task DataGridOrderParameterSetsInitialRenderedOrder()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>();

            await comp.InvokeAsync(() => comp.Instance.SetOrders(nameOrder: 1, ageOrder: 0, statusOrder: 2));

            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().ContainInOrder("Age", "Name", "Status");
            });
        }

        /// <summary>
        /// Duplicate explicit order values use normalized placement without changing bound state or raising a callback.
        /// </summary>
        [Test]
        public async Task DataGridOrderParameterNormalizesDuplicateExplicitStateSilently()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();

            await comp.InvokeAsync(() => comp.Instance.SetOrders(nameOrder: 2, ageOrder: 2, statusOrder: 0));

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().ContainInOrder("Status", "Age", "Name");
                comp.Instance.NameOrder.Should().Be(2);
                comp.Instance.AgeOrder.Should().Be(2);
                comp.Instance.StatusOrder.Should().Be(0);
                comp.Instance.CallbackCount.Should().Be(0);
                comp.Instance.LastArgs.Should().BeNull();
            });
        }

        /// <summary>
        /// The columns-panel arrow updates bound order state and raises one callback (#11570).
        /// </summary>
        [Test]
        public async Task DataGridArrowReorderUpdatesBoundStateAndRaisesOneCallback()
        {
            var popoverProvider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<DataGridColumnOrderStateTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();

            await dataGrid.InvokeAsync(() => dataGrid.Instance.ShowColumnsPanel());
            var statusItem = popoverProvider.FindAll(".mud-data-grid-columns-panel .mud-drop-item")
                .Single(x => x.TextContent.Contains("Status", StringComparison.Ordinal));
            var moveUpButton = statusItem.QuerySelector("button[title='Move up']");
            moveUpButton.Should().NotBeNull();
            await moveUpButton!.ClickAsync(new MouseEventArgs());

            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            comp.Instance.CallbackCount.Should().Be(1);
            comp.Instance.LastArgs.Should().NotBeNull();
            comp.Instance.LastArgs!.Column.PropertyName.Should().Be("Status");
            comp.Instance.LastArgs.PreviousIndex.Should().Be(2);
            comp.Instance.LastArgs.CurrentIndex.Should().Be(1);
            comp.Instance.LastArgs.Columns.Select(x => x.PropertyName).Should().ContainInOrder("Name", "Status", "Age");
            comp.Instance.StatusOrder.Should().Be(1);
            comp.Instance.AgeOrder.Should().Be(2);
        }

        /// <summary>
        /// An awaited binding overlapping a silent parent restore retains the user notification while the parent layout wins (#11570).
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task DataGridAsyncOrderBindingRetainsUserNotificationAcrossParentRestore()
        {
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var blocked = false;
            var comp = Context.Render<DataGridColumnOrderStateTest>(parameters => parameters
                .Add(x => x.StatusBindingChanged, async _ =>
                {
                    if (!blocked)
                    {
                        blocked = true;
                        entered.SetResult();
                        await release.Task.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
                    }
                }));
            var grid = comp.Instance.Grid!;
            var status = grid.RenderedColumns.Single(x => x.PropertyName == "Status");
            var move = comp.InvokeAsync(() => (Task)grid.GetType()
                .GetMethod("ColumnUp", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(grid, [status])!);
            try
            {
                await entered.Task.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
                comp.Instance.StatusOrder.Should().Be(1);
                comp.Instance.CallbackCount.Should().Be(0);
                await comp.InvokeAsync(() => comp.Instance.SetOrders(2, 1, 0));
                await comp.WaitForAssertionAsync(() =>
                {
                    grid.RenderedColumns.Select(x => x.PropertyName).Should().Equal("Status", "Age", "Name");
                    grid.RenderedColumns.Select(x => x._orderState.Value).Should().Equal(0, 1, 2);
                    comp.Instance.CallbackCount.Should().Be(0, "parent restoration itself is silent");
                });
            }
            finally
            {
                release.TrySetResult();
            }

            await move;
            comp.Instance.CallbackCount.Should().Be(1);
            comp.Instance.CallbackValues.Should().Be("2,1,0", "the parent restore supersedes the in-flight user write-back");
            grid.RenderedColumns.Select(x => x.PropertyName).Should().Equal("Status", "Age", "Name");
            grid.RenderedColumns.Select(x => x._orderState.Value).Should().Equal(0, 1, 2);
            comp.Instance.LastArgs!.PreviousIndex.Should().Be(2);
            comp.Instance.LastArgs.CurrentIndex.Should().Be(0);
            comp.Instance.LastArgs.Columns.Select(x => x.PropertyName).Should().Equal("Status", "Age", "Name");

            await comp.InvokeAsync(() => comp.Instance.SetOrders(0, 1, 2));
            await comp.WaitForAssertionAsync(() =>
            {
                grid.RenderedColumns.Select(x => x.PropertyName).Should().Equal("Name", "Age", "Status");
                grid.RenderedColumns.Select(x => x._orderState.Value).Should().Equal(0, 1, 2);
            });
            comp.Instance.NameOrder.Should().Be(0);
            comp.Instance.AgeOrder.Should().Be(1);
            comp.Instance.StatusOrder.Should().Be(2);
            comp.Instance.CallbackCount.Should().Be(1, "a subsequent parent restore is silent");
        }

        /// <summary>
        /// Pinned panel arrow/drop handlers reject moves before touching null bindings (#11570).
        /// </summary>
        [TestCase("ColumnDown", 0, 1)]
        [TestCase("ColumnUp", 1, 0)]
        [TestCase("ColumnOrderUpdated", 0, 2)]
        [TestCase("ColumnOrderUpdated", 1, 0)]
        [TestCase("ColumnOrderUpdated", 3, 0)]
        public async Task DataGridPinnedPanelMovementLeavesNullBindingsUntouched(string handler, int source, int destination)
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>(p => p.Add(x => x.ShowHierarchy, true));
            var grid = comp.Instance.Grid!;
            var before = grid.RenderedColumns.ToArray();
            object argument = handler == "ColumnOrderUpdated"
                ? new MudItemDropInfo<Column<DataGridColumnOrderStateTest.Model>>(before[source], "", destination)
                : before[source];
            await comp.InvokeAsync(() => (Task)grid.GetType()
                .GetMethod(handler, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(grid, [argument])!);

            grid.RenderedColumns.Should().Equal(before);
            grid.RenderedColumns.Select(x => x._orderState.Value).Should().OnlyContain(x => x == null);
            comp.Instance.NameOrder.Should().BeNull();
            comp.Instance.AgeOrder.Should().BeNull();
            comp.Instance.StatusOrder.Should().BeNull();
            comp.Instance.CallbackCount.Should().Be(0);
            comp.Instance.LastArgs.Should().BeNull();
        }

        /// <summary>
        /// A rejected real panel drop restores its cached display order without changing grid bindings (#11570).
        /// </summary>
        [Test]
        public async Task DataGridPinnedPanelDropRestoresDisplayedOrder()
        {
            var popoverProvider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<DataGridColumnOrderStateTest>(p => p.Add(x => x.ShowHierarchy, true));
            var grid = comp.Instance.Grid!;
            var before = grid.RenderedColumns.ToArray();
            await comp.InvokeAsync(() => grid.ShowColumnsPanel());
            var panelContainer = popoverProvider.FindComponent<MudDropContainer<Column<DataGridColumnOrderStateTest.Model>>>().Instance;
            MudDragAndDropTransactionFinishedEventArgs<Column<DataGridColumnOrderStateTest.Model>> ended = null;
            panelContainer.TransactionEnded += (_, args) => ended = args;

            await popoverProvider.FindAll(".mud-data-grid-columns-panel .mud-drop-item")
                .Single(x => x.TextContent.Contains("Status", StringComparison.Ordinal)).DragStartAsync(new DragEventArgs());
            await popoverProvider.Find(".mud-data-grid-columns-panel .mud-drop-item-preview-start").DragEnterAsync(new DragEventArgs());
            await popoverProvider.Find(".mud-data-grid-columns-panel .mud-drop-zone").DropAsync(new DragEventArgs());

            ended.Should().NotBeNull("the actual container transaction must finish before observing the settled panel");
            ended!.Success.Should().BeTrue();
            panelContainer.TransactionInProgress().Should().BeFalse();
            await popoverProvider.WaitForAssertionAsync(() =>
            {
                grid.RenderedColumns.Should().Equal(before);
                popoverProvider.FindComponents<MudDynamicDropItem<Column<DataGridColumnOrderStateTest.Model>>>()
                    .Where(x => x.Instance.Item is not null).Select(x => x.Instance.Item).Should().Equal(before);
            });

            await comp.InvokeAsync(() => comp.Instance.RefreshGrid());
            await popoverProvider.WaitForAssertionAsync(() =>
            {
                grid.RenderedColumns.Should().Equal(before);
                popoverProvider.FindComponents<MudDynamicDropItem<Column<DataGridColumnOrderStateTest.Model>>>()
                    .Where(x => x.Instance.Item is not null).Select(x => x.Instance.Item).Should().Equal(before);
                grid.RenderedColumns.Select(x => x._orderState.Value).Should().OnlyContain(x => x == null);
                comp.Instance.NameOrder.Should().BeNull();
                comp.Instance.AgeOrder.Should().BeNull();
                comp.Instance.StatusOrder.Should().BeNull();
                comp.Instance.CallbackCount.Should().Be(0);
                comp.Instance.LastArgs.Should().BeNull();
            });
        }

        /// <summary>
        /// Actual header drops cannot move the hierarchy or target its pinned position (#11570).
        /// </summary>
        [TestCase(DataGridDragAndDropColumnReorderMode.Swap, true, false)]
        [TestCase(DataGridDragAndDropColumnReorderMode.Swap, false, false)]
        [TestCase(DataGridDragAndDropColumnReorderMode.Insert, true, false)]
        [TestCase(DataGridDragAndDropColumnReorderMode.Insert, false, false)]
        [TestCase(DataGridDragAndDropColumnReorderMode.Insert, false, true)]
        public async Task DataGridPinnedHeaderDropLeavesNullBindingsUntouched(
            DataGridDragAndDropColumnReorderMode mode, bool hierarchySource, bool insertionZone)
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>(p => p
                .Add(x => x.ShowHierarchy, true).Add(x => x.HierarchyDragEnabled, true).Add(x => x.ColumnReorderMode, mode));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            var before = dataGrid.Instance.RenderedColumns.ToArray();
            var source = hierarchySource ? before[0] : before[3];
            var target = hierarchySource ? before[3] : before[0];
            var identifier = (insertionZone ? "__mud_dg_pre__:" : "") + target.PropertyName;
            await dataGrid.FindAll(".mud-drop-zone").Single(x => x.GetAttribute("identifier") == source.PropertyName)
                .Children[0].DragStartAsync(new DragEventArgs());
            await dataGrid.FindAll(".mud-drop-zone").Single(x => x.GetAttribute("identifier") == identifier)
                .DropAsync(new DragEventArgs());

            dataGrid.Instance.RenderedColumns.Should().Equal(before);
            dataGrid.Instance.RenderedColumns.Select(x => x._orderState.Value).Should().OnlyContain(x => x == null);
            comp.Instance.NameOrder.Should().BeNull();
            comp.Instance.AgeOrder.Should().BeNull();
            comp.Instance.StatusOrder.Should().BeNull();
            comp.Instance.CallbackCount.Should().Be(0);
            comp.Instance.LastArgs.Should().BeNull();
        }

        /// <summary>
        /// A partial explicit order positions that column without materializing unset bound values.
        /// </summary>
        [Test]
        public async Task DataGridOrderParameterPreservesPartialExplicitState()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>(parameters => parameters
                .Add(x => x.InitialAgeOrder, 2));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().ContainInOrder("Name", "Status", "Age");
                comp.Instance.AgeOrder.Should().Be(2);
                comp.Instance.NameOrder.Should().BeNull();
                comp.Instance.StatusOrder.Should().BeNull();
            });
        }

        /// <summary>
        /// Header drag-and-drop updates bound order state and raises one callback with the final snapshot (#11570).
        /// </summary>
        [Test]
        [TestCase(DataGridDragAndDropColumnReorderMode.Swap, "Name", "Status", 0, 2, "Status", "Age", "Name")]
        [TestCase(DataGridDragAndDropColumnReorderMode.Insert, "Status", "Age", 2, 1, "Name", "Status", "Age")]
        public async Task DataGridHeaderReorderUpdatesBoundStateAndRaisesOneCallback(
            DataGridDragAndDropColumnReorderMode reorderMode,
            string sourceIdentifier,
            string destinationIdentifier,
            int previousIndex,
            int currentIndex,
            string firstColumn,
            string secondColumn,
            string thirdColumn)
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>(parameters => parameters
                .Add(x => x.ColumnReorderMode, reorderMode));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.DropContainerHasChanged();

            var sourceItem = dataGrid.FindAll(".mud-drop-zone")
                .Single(x => x.GetAttribute("identifier") == sourceIdentifier)
                .Children[0];
            await sourceItem.DragStartAsync(new DragEventArgs());

            var destinationItem = dataGrid.FindAll(".mud-drop-zone")
                .Single(x => x.GetAttribute("identifier") == destinationIdentifier)
                .Children[0];
            await destinationItem.DropAsync(new DragEventArgs());

            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().ContainInOrder(firstColumn, secondColumn, thirdColumn);
            comp.Instance.NameOrder.Should().Be(dataGrid.Instance.RenderedColumns.FindIndex(x => x.PropertyName == "Name"));
            comp.Instance.AgeOrder.Should().Be(dataGrid.Instance.RenderedColumns.FindIndex(x => x.PropertyName == "Age"));
            comp.Instance.StatusOrder.Should().Be(dataGrid.Instance.RenderedColumns.FindIndex(x => x.PropertyName == "Status"));
            comp.Instance.CallbackCount.Should().Be(1);
            comp.Instance.LastArgs.Should().NotBeNull();
            comp.Instance.LastArgs!.Column.PropertyName.Should().Be(sourceIdentifier);
            comp.Instance.LastArgs.PreviousIndex.Should().Be(previousIndex);
            comp.Instance.LastArgs.CurrentIndex.Should().Be(currentIndex);
            comp.Instance.LastArgs.Columns.Select(x => x.PropertyName).Should().ContainInOrder(firstColumn, secondColumn, thirdColumn);
        }

        /// <summary>
        /// Dropping a header on itself leaves bound values unset and raises no callback.
        /// </summary>
        [Test]
        [TestCase(DataGridDragAndDropColumnReorderMode.Swap)]
        [TestCase(DataGridDragAndDropColumnReorderMode.Insert)]
        public async Task DataGridHeaderNoOpDropLeavesBoundStateAndCallbackUntouched(DataGridDragAndDropColumnReorderMode reorderMode)
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>(parameters => parameters
                .Add(x => x.ColumnReorderMode, reorderMode));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.DropContainerHasChanged();

            var sourceItem = dataGrid.FindAll(".mud-drop-zone")
                .Single(x => x.GetAttribute("identifier") == "Name")
                .Children[0];
            await sourceItem.DragStartAsync(new DragEventArgs());

            var destinationItem = dataGrid.FindAll(".mud-drop-zone")
                .Single(x => x.GetAttribute("identifier") == "Name")
                .Children[0];
            await destinationItem.DropAsync(new DragEventArgs());

            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().ContainInOrder("Name", "Age", "Status");
            comp.Instance.NameOrder.Should().BeNull();
            comp.Instance.AgeOrder.Should().BeNull();
            comp.Instance.StatusOrder.Should().BeNull();
            comp.Instance.CallbackCount.Should().Be(0);
            comp.Instance.LastArgs.Should().BeNull();
        }

        /// <summary>
        /// Resetting every order to null restores declaration and default Select placement without another callback (#11570).
        /// </summary>
        [Test]
        public async Task DataGridAllNullResetRestoresDefaultPlacementSilently()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>(parameters => parameters
                .Add(x => x.ShowSelect, true)
                .Add(x => x.ColumnReorderMode, DataGridDragAndDropColumnReorderMode.Insert));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.DropContainerHasChanged();

            var sourceItem = dataGrid.FindAll(".mud-drop-zone")
                .Single(x => x.GetAttribute("identifier") == "Status")
                .Children[0];
            await sourceItem.DragStartAsync(new DragEventArgs());

            var destinationItem = dataGrid.FindAll(".mud-drop-zone")
                .Single(x => x.GetAttribute("identifier") == "Name")
                .Children[0];
            await destinationItem.DropAsync(new DragEventArgs());
            comp.Instance.CallbackCount.Should().Be(1);

            await comp.InvokeAsync(() => comp.Instance.SetOrders(null, null, null, null));

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
                dataGrid.Instance.RenderedColumns[0].Should().BeOfType<SelectColumn<DataGridColumnOrderStateTest.Model>>();
                dataGrid.Instance.RenderedColumns.Skip(1).Select(x => x.PropertyName).Should().ContainInOrder("Name", "Age", "Status");
                comp.Instance.SelectOrder.Should().BeNull();
                comp.Instance.NameOrder.Should().BeNull();
                comp.Instance.AgeOrder.Should().BeNull();
                comp.Instance.StatusOrder.Should().BeNull();
                comp.Instance.CallbackCount.Should().Be(1);
            });
        }

        /// <summary>
        /// Resetting every order to null keeps declaration placement when a replaced column re-entered at its declaration position (#11570).
        /// </summary>
        [Test]
        public async Task DataGridAllNullResetRestoresDeclarationPlacementAfterConditionalReplacement()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().Equal("Name", "Age", "Status");

            await comp.InvokeAsync(() => comp.Instance.SetOrders(nameOrder: 0, ageOrder: 1, statusOrder: 2));
            await comp.WaitForAssertionAsync(() =>
                dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().Equal("Name", "Age", "Status"));

            // Swapping the @if branch replaces the Age column instance, so it re-registers after Name and Status.
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.BindAgeOrder, false));
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.BindAgeOrder, true));
            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().Equal("Name", "Age", "Status");

            await comp.InvokeAsync(() => comp.Instance.SetOrders(null, null, null));

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
                dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().Equal("Name", "Age", "Status");
                comp.Instance.NameOrder.Should().BeNull();
                comp.Instance.AgeOrder.Should().BeNull();
                comp.Instance.StatusOrder.Should().BeNull();
                comp.Instance.CallbackCount.Should().Be(0);
            });
        }

        /// <summary>
        /// Resetting every order to null keeps the re-entry placement of a column that was replaced at an explicit position (#11570).
        /// </summary>
        [Test]
        public async Task DataGridAllNullResetKeepsReentryPlacementAfterConditionalReplacement()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().Equal("Name", "Age", "Status");

            await comp.InvokeAsync(() => comp.Instance.SetOrders(nameOrder: 1, ageOrder: 0, statusOrder: 2));
            await comp.WaitForAssertionAsync(() =>
                dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().Equal("Age", "Name", "Status"));

            // Swapping the @if branch replaces the Age column instance, so it re-enters at its explicit leading position.
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.BindAgeOrder, false));
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.BindAgeOrder, true));
            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().Equal("Age", "Name", "Status");

            await comp.InvokeAsync(() => comp.Instance.SetOrders(null, null, null));

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
                dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().Equal("Age", "Name", "Status");
                comp.Instance.NameOrder.Should().BeNull();
                comp.Instance.AgeOrder.Should().BeNull();
                comp.Instance.StatusOrder.Should().BeNull();
                comp.Instance.CallbackCount.Should().Be(0);
            });
        }

        /// <summary>
        /// Columns-panel drag-and-drop updates bound order state and raises one callback (#11570).
        /// </summary>
        [Test]
        public async Task DataGridColumnsPanelReorderUpdatesBoundStateAndRaisesOneCallback()
        {
            var popoverProvider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<DataGridColumnOrderStateTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();

            await dataGrid.InvokeAsync(() => dataGrid.Instance.ShowColumnsPanel());
            var statusItem = popoverProvider.FindAll(".mud-data-grid-columns-panel .mud-drop-item")
                .Single(x => x.TextContent.Contains("Status", StringComparison.Ordinal));
            await statusItem.DragStartAsync(new DragEventArgs());

            var nameItem = popoverProvider.FindAll(".mud-data-grid-columns-panel .mud-drop-item")
                .Single(x => x.TextContent.Contains("Name", StringComparison.Ordinal));
            await nameItem.DragEnterAsync(new DragEventArgs());

            var columnsPanelDropZone = popoverProvider.Find(".mud-data-grid-columns-panel .mud-drop-zone");
            await columnsPanelDropZone.DropAsync(new DragEventArgs());

            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            comp.Instance.CallbackCount.Should().Be(1);
            comp.Instance.LastArgs.Should().NotBeNull();
            comp.Instance.LastArgs!.Column.PropertyName.Should().Be("Status");
            comp.Instance.LastArgs.PreviousIndex.Should().Be(2);
            comp.Instance.LastArgs.CurrentIndex.Should().Be(1);
            comp.Instance.LastArgs.Columns.Select(x => x.PropertyName).Should().ContainInOrder("Name", "Status", "Age");
        }

        /// <summary>
        /// Parameter-driven restoration reorders columns without raising the grid callback (#11570).
        /// </summary>
        [Test]
        public async Task DataGridOrderParameterRestoreIsSilent()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();

            await comp.InvokeAsync(() => comp.Instance.SetOrders(nameOrder: 2, ageOrder: 1, statusOrder: 0));

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().ContainInOrder("Status", "Age", "Name");
                comp.Instance.StatusOrder.Should().Be(0);
                comp.Instance.AgeOrder.Should().Be(1);
                comp.Instance.NameOrder.Should().Be(2);
                comp.Instance.CallbackCount.Should().Be(0);
                comp.Instance.LastArgs.Should().BeNull();
            });
        }

        /// <summary>
        /// An unordered Select column defaults to the leading position.
        /// </summary>
        [Test]
        public void DataGridSelectColumnDefaultsFirstWhenOrderUnset()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>(parameters => parameters
                .Add(x => x.ShowSelect, true));

            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();

            dataGrid.Instance.RenderedColumns[0].Should().BeOfType<SelectColumn<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Skip(1).Select(x => x.PropertyName).Should().ContainInOrder("Name", "Age", "Status");
            comp.Instance.SelectOrder.Should().BeNull();
        }

        /// <summary>
        /// An unordered Select column defaults immediately after a pinned Hierarchy column.
        /// </summary>
        [Test]
        public void DataGridSelectColumnDefaultsAfterHierarchyWhenOrderUnset()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>(parameters => parameters
                .Add(x => x.ShowHierarchy, true)
                .Add(x => x.ShowSelect, true));

            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();

            dataGrid.Instance.RenderedColumns[0].Tag.Should().Be("hierarchy-column");
            dataGrid.Instance.RenderedColumns[1].Should().BeOfType<SelectColumn<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Skip(2).Select(x => x.PropertyName).Should().ContainInOrder("Name", "Age", "Status");
            comp.Instance.SelectOrder.Should().BeNull();
        }

        /// <summary>
        /// Moving a column ahead of the default Select column materializes the resulting explicit order.
        /// </summary>
        [Test]
        public async Task DataGridReorderAheadOfUnsetSelectMaterializesOrderState()
        {
            var popoverProvider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<DataGridColumnOrderStateTest>(parameters => parameters
                .Add(x => x.ShowSelect, true));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();

            await dataGrid.InvokeAsync(() => dataGrid.Instance.ShowColumnsPanel());
            var nameItem = popoverProvider.FindAll(".mud-data-grid-columns-panel .mud-drop-item")
                .Single(x => x.TextContent.Contains("Name", StringComparison.Ordinal));
            var moveUpButton = nameItem.QuerySelector("button[title='Move up']");
            moveUpButton.Should().NotBeNull();
            await moveUpButton!.ClickAsync(new MouseEventArgs());

            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns[0].PropertyName.Should().Be("Name");
            dataGrid.Instance.RenderedColumns[1].Should().BeOfType<SelectColumn<DataGridColumnOrderStateTest.Model>>();
            comp.Instance.NameOrder.Should().Be(0);
            comp.Instance.SelectOrder.Should().Be(1);
            comp.Instance.AgeOrder.Should().Be(2);
            comp.Instance.StatusOrder.Should().Be(3);
            comp.Instance.CallbackCount.Should().Be(1);
            comp.Instance.LastArgs.Should().NotBeNull();
            comp.Instance.LastArgs!.Columns[0].PropertyName.Should().Be("Name");
        }

        /// <summary>
        /// Parameter restoration keeps an unordered Select leading and remains silent.
        /// </summary>
        [Test]
        public async Task DataGridOrderParameterRestoreKeepsDefaultSelectLeadingSilently()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>(parameters => parameters
                .Add(x => x.ShowSelect, true));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();

            await comp.InvokeAsync(() => comp.Instance.SetOrders(nameOrder: 2, ageOrder: 0, statusOrder: 1));

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.RenderedColumns[0].Should().BeOfType<SelectColumn<DataGridColumnOrderStateTest.Model>>();
                dataGrid.Instance.RenderedColumns.Skip(1).Select(x => x.PropertyName).Should().ContainInOrder("Age", "Status", "Name");
                comp.Instance.SelectOrder.Should().BeNull();
                comp.Instance.AgeOrder.Should().Be(0);
                comp.Instance.StatusOrder.Should().Be(1);
                comp.Instance.NameOrder.Should().Be(2);
                comp.Instance.CallbackCount.Should().Be(0);
                comp.Instance.LastArgs.Should().BeNull();
            });
        }

        /// <summary>
        /// Reordering with an unbound column preserves rendered order and updates only bound values.
        /// </summary>
        [Test]
        public async Task DataGridReorderWithUnboundColumnUpdatesOnlyBoundState()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>(parameters => parameters
                .Add(x => x.BindAgeOrder, false));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.DropContainerHasChanged();

            var sourceItem = dataGrid.FindAll(".mud-drop-zone")
                .Single(x => x.GetAttribute("identifier") == "Status")
                .Children[0];
            await sourceItem.DragStartAsync(new DragEventArgs());

            var destinationItem = dataGrid.FindAll(".mud-drop-zone")
                .Single(x => x.GetAttribute("identifier") == "Age")
                .Children[0];
            await destinationItem.DropAsync(new DragEventArgs());

            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().ContainInOrder("Name", "Status", "Age");
            comp.Instance.NameOrder.Should().Be(0);
            comp.Instance.AgeOrder.Should().BeNull();
            comp.Instance.StatusOrder.Should().Be(1);
            comp.Instance.LastArgs.Should().NotBeNull();
            comp.Instance.LastArgs!.Columns.Select(x => x.PropertyName).Should().ContainInOrder("Name", "Status", "Age");
        }

        /// <summary>
        /// A newly rendered grid restores the column order from persisted bound values (#11570).
        /// </summary>
        [Test]
        public async Task DataGridReopenedRestoresColumnOrderFromBoundState()
        {
            var popoverProvider = Context.Render<MudPopoverProvider>();
            var firstComp = Context.Render<DataGridColumnOrderStateTest>(parameters => parameters
                .Add(x => x.ShowSelect, true));
            var firstGrid = firstComp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();

            await firstGrid.InvokeAsync(() => firstGrid.Instance.ShowColumnsPanel());
            var nameItem = popoverProvider.FindAll(".mud-data-grid-columns-panel .mud-drop-item")
                .Single(x => x.TextContent.Contains("Name", StringComparison.Ordinal));
            var moveUpButton = nameItem.QuerySelector("button[title='Move up']");
            moveUpButton.Should().NotBeNull();
            await moveUpButton!.ClickAsync(new MouseEventArgs());

            firstComp.Instance.LastArgs.Should().NotBeNull();
            var selectOrder = firstComp.Instance.SelectOrder;
            var nameOrder = firstComp.Instance.NameOrder;
            var ageOrder = firstComp.Instance.AgeOrder;
            var statusOrder = firstComp.Instance.StatusOrder;

            firstComp.Dispose();

            var restoredComp = Context.Render<DataGridColumnOrderStateTest>(parameters => parameters
                .Add(x => x.ShowSelect, true)
                .Add(x => x.InitialSelectOrder, selectOrder)
                .Add(x => x.InitialNameOrder, nameOrder)
                .Add(x => x.InitialAgeOrder, ageOrder)
                .Add(x => x.InitialStatusOrder, statusOrder));
            var restoredGrid = restoredComp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();

            restoredGrid.Instance.RenderedColumns[0].PropertyName.Should().Be("Name");
            restoredGrid.Instance.RenderedColumns[1].Should().BeOfType<SelectColumn<DataGridColumnOrderStateTest.Model>>();
            restoredGrid.Instance.RenderedColumns[2].PropertyName.Should().Be("Age");
            restoredGrid.Instance.RenderedColumns[3].PropertyName.Should().Be("Status");
            restoredComp.Instance.SelectOrder.Should().Be(selectOrder);
            restoredComp.Instance.NameOrder.Should().Be(nameOrder);
            restoredComp.Instance.AgeOrder.Should().Be(ageOrder);
            restoredComp.Instance.StatusOrder.Should().Be(statusOrder);
        }

        /// <summary>
        /// Conditional Select removal preserves the remaining order and re-addition restores the full order.
        /// </summary>
        [Test]
        public async Task DataGridConditionalSelectNormalizesRemovalAndRestoresOrderOnReAddition()
        {
            var popoverProvider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<DataGridColumnOrderStateTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();

            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().ContainInOrder("Name", "Age", "Status");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ShowSelect, true));

            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns[0].Should().BeOfType<SelectColumn<DataGridColumnOrderStateTest.Model>>();

            await dataGrid.InvokeAsync(() => dataGrid.Instance.ShowColumnsPanel());
            var nameItem = popoverProvider.FindAll(".mud-data-grid-columns-panel .mud-drop-item")
                .Single(x => x.TextContent.Contains("Name", StringComparison.Ordinal));
            var moveUpButton = nameItem.QuerySelector("button[title='Move up']");
            moveUpButton.Should().NotBeNull();
            await moveUpButton!.ClickAsync(new MouseEventArgs());

            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns[0].PropertyName.Should().Be("Name");
            dataGrid.Instance.RenderedColumns[1].Should().BeOfType<SelectColumn<DataGridColumnOrderStateTest.Model>>();
            comp.Instance.NameOrder.Should().Be(0);
            comp.Instance.SelectOrder.Should().Be(1);

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ShowSelect, false));

            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().ContainInOrder("Name", "Age", "Status");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ShowSelect, true));

            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns[0].PropertyName.Should().Be("Name");
            dataGrid.Instance.RenderedColumns[1].Should().BeOfType<SelectColumn<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns[2].PropertyName.Should().Be("Age");
            dataGrid.Instance.RenderedColumns[3].PropertyName.Should().Be("Status");
        }

        /// <summary>
        /// Multiple additions insert around, rather than sort, existing legacy survivors.
        /// </summary>
        [Test]
        public async Task DataGridMultipleAddedColumnsPreserveLegacySurvivors()
        {
            var comp = Context.Render<ColumnOrderAdditionsTest>();
            await comp.InvokeAsync(() =>
            {
                comp.Instance.Grid!.RenderedColumns.Reverse();
                comp.Instance.AddColumns();
            });
            comp.Instance.Grid!.RenderedColumns.Select(c => c.Title).Should().Equal("First", "Age", "Name", "Last");
            comp.FindAll("thead th .column-header").Select(c => c.TextContent.Trim()).Should().Equal("First", "Age", "Name", "Last");
        }

        /// <summary>
        /// Unrelated renders and special-column changes preserve a direct legacy override before any user reorder.
        /// </summary>
        [Test]
        public async Task DataGridLegacyOrderSurvivesSpecialColumnLifecycle()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>();
            var grid = comp.Instance.Grid!;
            await comp.InvokeAsync(() =>
            {
                var age = grid.RenderedColumns.Single(c => c.PropertyName == "Age");
                grid.RenderedColumns.Remove(age);
                grid.RenderedColumns.Insert(0, age);
            });
            await comp.SetParametersAndRenderAsync(p => p.Add(c => c.ShowSelect, true).Add(c => c.ShowHierarchy, true));
            comp.Instance.Grid!.RenderedColumns.Skip(2).Select(c => c.PropertyName).Should().Equal("Age", "Name", "Status");
            await comp.SetParametersAndRenderAsync(p => p.Add(c => c.ShowSelect, false).Add(c => c.ShowHierarchy, false));
            comp.FindAll(".sortable-column-header").Select(c => c.TextContent.Trim()).Should().Equal("Age", "Name", "Status");
            comp.Instance.CallbackCount.Should().Be(0);
        }

        /// <summary>
        /// Bound values have already been updated when a successful user reorder notifies the grid callback (#11570).
        /// </summary>
        [Test]
        public async Task DataGridOrderCallbackSeesUpdatedBoundValues()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>();
            var grid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            grid.Instance.DropContainerHasChanged();
            await grid.FindAll(".mud-drop-zone").Single(c => c.GetAttribute("identifier") == "Status").Children[0].DragStartAsync(new DragEventArgs());
            await grid.FindAll(".mud-drop-zone").Single(c => c.GetAttribute("identifier") == "Name").Children[0].DropAsync(new DragEventArgs());
            comp.Instance.CallbackValues.Should().Be("1,2,0");
            comp.Instance.CallbackCount.Should().Be(1);
            await comp.SetParametersAndRenderAsync(p => p.Add(c => c.ColumnReorderMode, DataGridDragAndDropColumnReorderMode.Insert));
            comp.Instance.CallbackCount.Should().Be(1);
            comp.Instance.Grid!.RenderedColumns.Select(c => c.PropertyName).Should().Equal("Status", "Name", "Age");
        }

        /// <summary>
        /// A real parent update queued by a later sibling during registration must not be swallowed until after render.
        /// </summary>
        [Test]
        public async Task DataGridOrderParentUpdateDuringAddedColumnRender()
        {
            var comp = Context.Render<ColumnOrderSameRenderTest>();
            await comp.InvokeAsync(() => comp.Instance.AddStatus());
            await comp.WaitForAssertionAsync(() =>
            {
                comp.Instance.Grid!.RenderedColumns.Select(c => c.Title).Should().Equal("Status", "Name", "Age");
                comp.FindAll("thead th .column-header").Select(c => c.TextContent.Trim()).Should().Equal("Status", "Name", "Age");
            });
        }

        /// <summary>
        /// Legacy RenderedColumns reorders survive rerender and conditional column lifecycle after a user reorder populated order state.
        /// </summary>
        [Test]
        public async Task DataGridLegacyRenderedColumnsReorderSurvivesConditionalStatusLifecycleAfterUserReorder()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>(parameters => parameters
                .Add(x => x.BindAgeOrder, false)
                .Add(x => x.BindStatusOrder, false)
                .Add(x => x.ColumnReorderMode, DataGridDragAndDropColumnReorderMode.Insert));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.DropContainerHasChanged();

            var statusItem = dataGrid.FindAll(".mud-drop-zone")
                .Single(x => x.GetAttribute("identifier") == "Status")
                .Children[0];
            await statusItem.DragStartAsync(new DragEventArgs());

            var ageItem = dataGrid.FindAll(".mud-drop-zone")
                .Single(x => x.GetAttribute("identifier") == "Age")
                .Children[0];
            await ageItem.DropAsync(new DragEventArgs());

            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().ContainInOrder("Name", "Status", "Age");
            comp.Instance.CallbackCount.Should().Be(1);

            await dataGrid.InvokeAsync(() =>
            {
                var ageColumn = dataGrid.Instance.RenderedColumns.Single(x => x.PropertyName == "Age");
                dataGrid.Instance.RenderedColumns.Remove(ageColumn);
                dataGrid.Instance.RenderedColumns.Insert(0, ageColumn);
            });

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.BindAgeOrder, false)
                .Add(x => x.BindStatusOrder, false)
                .Add(x => x.ColumnReorderMode, DataGridDragAndDropColumnReorderMode.Insert));

            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().ContainInOrder("Age", "Name", "Status");
            dataGrid.FindAll(".sortable-column-header").Select(x => x.TextContent.Trim()).Should().ContainInOrder("Age", "Name", "Status");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.BindAgeOrder, false)
                .Add(x => x.BindStatusOrder, false)
                .Add(x => x.ShowStatus, false)
                .Add(x => x.ColumnReorderMode, DataGridDragAndDropColumnReorderMode.Insert));

            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().ContainInOrder("Age", "Name");
            dataGrid.FindAll(".sortable-column-header").Select(x => x.TextContent.Trim()).Should().ContainInOrder("Age", "Name");
            comp.Instance.CallbackCount.Should().Be(1);

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.BindAgeOrder, false)
                .Add(x => x.BindStatusOrder, false)
                .Add(x => x.ShowStatus, true)
                .Add(x => x.ColumnReorderMode, DataGridDragAndDropColumnReorderMode.Insert));

            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().ContainInOrder("Age", "Name", "Status");
            dataGrid.FindAll(".sortable-column-header").Select(x => x.TextContent.Trim()).Should().ContainInOrder("Age", "Name", "Status");
            comp.Instance.CallbackCount.Should().Be(1);
        }

        /// <summary>
        /// A conditional column with explicit order inserts without changing the surviving legacy RenderedColumns sequence.
        /// </summary>
        [Test]
        [TestCase(0, "Status", "Age", "Name")]
        [TestCase(2, "Age", "Name", "Status")]
        [TestCase(99, "Age", "Name", "Status")]
        [TestCase(-1, "Age", "Name", "Status")]
        public async Task DataGridConditionalExplicitColumnPreservesLegacySurvivorOrder(int statusOrder, string first, string second, string third)
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>(parameters => parameters
                .Add(x => x.ShowStatus, false)
                .Add(x => x.BindAgeOrder, false)
                .Add(x => x.InitialStatusOrder, statusOrder));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();

            await dataGrid.InvokeAsync(() =>
            {
                var ageColumn = dataGrid.Instance.RenderedColumns.Single(x => x.PropertyName == "Age");
                dataGrid.Instance.RenderedColumns.Remove(ageColumn);
                dataGrid.Instance.RenderedColumns.Insert(0, ageColumn);
            });
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ShowStatus, true)
                .Add(x => x.BindAgeOrder, false));

            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().ContainInOrder(first, second, third);
            dataGrid.FindAll(".sortable-column-header").Select(x => x.TextContent.Trim()).Should().ContainInOrder(first, second, third);
            comp.Instance.CallbackCount.Should().Be(0);
        }

        /// <summary>
        /// Survivors of a conditional removal keep their relative order through the next parameter-driven normalization (#11570).
        /// </summary>
        [Test]
        public async Task DataGridConditionalRemovalKeepsSparseSurvivorOrderOnNormalization()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>(parameters => parameters
                .Add(x => x.InitialStatusOrder, 0)
                .Add(x => x.InitialNameOrder, 1)
                .Add(x => x.InitialAgeOrder, 2));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().ContainInOrder("Status", "Name", "Age");

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.ShowStatus, false));
            dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();
            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().Equal("Name", "Age");

            // Any later parameter-driven change replays normalization over every column, so drive that exact path with the sparse survivor values (1, 2).
            var pendingFlag = typeof(MudDataGrid<DataGridColumnOrderStateTest.Model>)
                .GetField("_pendingParameterDrivenColumnOrderNormalization", BindingFlags.Instance | BindingFlags.NonPublic)!;
            pendingFlag.SetValue(dataGrid.Instance, true);
            await comp.InvokeAsync(() => comp.Instance.RefreshGrid());
            await comp.WaitForAssertionAsync(() => pendingFlag.GetValue(dataGrid.Instance).Should().Be(false));

            dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().Equal("Name", "Age");
            comp.Instance.NameOrder.Should().Be(1);
            comp.Instance.AgeOrder.Should().Be(2);
            comp.Instance.CallbackCount.Should().Be(0);
        }

        /// <summary>
        /// A null column mixed with sparse explicit values keeps the explicit columns in relative order (#11570).
        /// </summary>
        [Test]
        public async Task DataGridSparseExplicitStateKeepsRelativeOrderWithNullColumn()
        {
            var comp = Context.Render<DataGridColumnOrderStateTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnOrderStateTest.Model>>();

            await comp.InvokeAsync(() => comp.Instance.SetOrders(nameOrder: null, ageOrder: 5, statusOrder: 2));

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.RenderedColumns.Select(x => x.PropertyName).Should().Equal("Name", "Status", "Age");
                comp.Instance.NameOrder.Should().BeNull();
                comp.Instance.AgeOrder.Should().Be(5);
                comp.Instance.StatusOrder.Should().Be(2);
                comp.Instance.CallbackCount.Should().Be(0);
            });
        }

        /// <summary>
        /// Header column drag handles have an accessible name (#13979).
        /// </summary>
        [Test]
        public void DataGridDragAndDrop_HeaderDragHandles_HaveAccessibleName()
        {
            var comp = Context.Render<DataGridDragAndDropTest_InsertMode>();

            // Columns with DragAndDropEnabled="false" (Name, Hired) render no drag handle
            var dragHandles = comp.FindAll("th button.drag-icon-options");
            dragHandles.Should().HaveCount(3);
            dragHandles.Should().AllSatisfy(handle => handle.GetAttribute("aria-label").Should().Be("Reorder column"));
        }

        /// <summary>
        /// Insert drop zones take pointer events only during a column drag, so header buttons stay clickable (#14132).
        /// </summary>
        [Test]
        public async Task DataGridDragAndDrop_InsertMode_DropZonesActiveOnlyDuringDrag()
        {
            var comp = Context.Render<DataGridDragAndDropTest_InsertMode>(param => param
                .Add(p => p.DragIndicatorIcon, null));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridDragAndDropTest_InsertMode.Model>>();
            await comp.InvokeAsync(() => dataGrid.Instance.DropContainerHasChanged());

            // When no drag is in progress, insert drop zones remain inactive so pointer-events stay disabled
            var idleZones = dataGrid.FindAll(".grid-dropzone");
            idleZones.Should().HaveCount(6);
            idleZones.Should().AllSatisfy(zone => zone.ClassList.Should().NotContain("grid-dropzone-active"));

            // Header column options menu remains reachable with DragIndicatorIcon=null
            await dataGrid.FindAll("th .mud-menu button")[4].ClickAsync();
            comp.FindAll(".mud-menu-item").Should().NotBeEmpty();

            // Starting a drag activates all insert drop zones
            await dataGrid.FindAll(".mud-drop-zone")
                .Single(entry => entry.GetAttribute("identifier") == "HiredOn")
                .Children[0]
                .DragStartAsync(new DragEventArgs());

            var activeZones = dataGrid.FindAll(".grid-dropzone");
            activeZones.Should().HaveCount(6);
            activeZones.Should().AllSatisfy(zone => zone.ClassList.Should().Contain("grid-dropzone-active"));

            // Canceling the drag deactivates all insert drop zones again
            await dataGrid.FindAll(".mud-drop-zone")
                .Single(entry => entry.GetAttribute("identifier") == "HiredOn")
                .Children[0]
                .DragEndAsync(new DragEventArgs());

            var canceledZones = dataGrid.FindAll(".grid-dropzone");
            canceledZones.Should().HaveCount(6);
            canceledZones.Should().AllSatisfy(zone => zone.ClassList.Should().NotContain("grid-dropzone-active"));

            // Completing a drop onto an insert drop zone reorders columns and deactivates drop zones afterward
            await dataGrid.FindAll(".mud-drop-zone")
                .Single(entry => entry.GetAttribute("identifier") == "HiredOn")
                .Children[0]
                .DragStartAsync(new DragEventArgs());

            var draggingZones = dataGrid.FindAll(".grid-dropzone");
            draggingZones.Should().HaveCount(6);
            draggingZones.Should().AllSatisfy(zone => zone.ClassList.Should().Contain("grid-dropzone-active"));

            await dataGrid.FindAll(".mud-drop-zone")
                .Single(entry => entry.GetAttribute("identifier") == "__mud_dg_pre__:Status")
                .Children[0]
                .DropAsync(new DragEventArgs());

            var reorderedHeaders = dataGrid.FindAll(".sortable-column-header");
            reorderedHeaders.Select(header => header.InnerHtml).Should().Equal("Name", "Age", "HiredOn", "Status", "Hired");

            var settledZones = dataGrid.FindAll(".grid-dropzone");
            settledZones.Should().HaveCount(6);
            settledZones.Should().AllSatisfy(zone => zone.ClassList.Should().NotContain("grid-dropzone-active"));
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public async Task DataGridDragAndDrop_InsertMode_DropOnColumn(bool rightToLeft)
        {
            var comp = Context.Render<DataGridDragAndDropTest_InsertMode>(param => param
                .Add(p => p.RightToLeft, rightToLeft)
            );
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridDragAndDropTest_InsertMode.Model>>();
            dataGrid.Instance.DropContainerHasChanged();

            var headerValues = dataGrid.FindAll(".sortable-column-header");
            headerValues.Count.Should().Be(5, because: "5 columns in DataGridDragAndDropTest_InsertMode");

            headerValues[0].InnerHtml.Should().Be("Name");
            headerValues[1].InnerHtml.Should().Be("Age");
            headerValues[2].InnerHtml.Should().Be("Status");
            headerValues[3].InnerHtml.Should().Be("Hired");
            headerValues[4].InnerHtml.Should().Be("HiredOn");

            var container = dataGrid.Find(".mud-drop-container");
            container.Children.Should().HaveCount(1);

            var zone = dataGrid.FindAll(".mud-drop-zone");
            zone.Count.Should().Be(11, because: "5 columns with 1 pre drop zone each + one extra trailing after the last column in DataGridDragAndDropTest_InsertMode");

            var firstDropZone = zone.Where(entry => entry.GetAttribute("identifier") == "HiredOn").FirstOrDefault();
            firstDropZone.Should().NotBeNull(because: "the HiredOn drop zone should exist before starting the drag operation");
            firstDropZone!.Children.Should().NotBeEmpty(because: "the HiredOn drop zone should contain a draggable item");
            var firstDropItem = firstDropZone.Children[0];

            var secondDropZone = zone.Where(entry => entry.GetAttribute("identifier") == "Age").FirstOrDefault();
            secondDropZone.Should().NotBeNull(because: "the Age drop zone should exist before dropping the dragged item");
            secondDropZone!.Children.Should().NotBeEmpty(because: "the Age drop zone should contain a drop target item");
            var secondDropItem = secondDropZone.Children[0];

            await firstDropItem.DragStartAsync(new DragEventArgs());
            await secondDropItem.DropAsync(new DragEventArgs());

            var newHeaderValues = dataGrid.FindAll(".sortable-column-header");
            newHeaderValues.Count.Should().Be(5, because: "5 columns in DataGridDragAndDropTest_InsertMode");

            newHeaderValues[0].InnerHtml.Should().Be("Name");
            newHeaderValues[1].InnerHtml.Should().Be("HiredOn");
            newHeaderValues[2].InnerHtml.Should().Be("Age");
            newHeaderValues[3].InnerHtml.Should().Be("Status");
            newHeaderValues[4].InnerHtml.Should().Be("Hired");
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public async Task DataGridDragAndDrop_InsertMode_ResizeThenDropOnColumn(bool rightToLeft)
        {
            var comp = Context.Render<DataGridDragAndDropTest_InsertMode>(param => param
                .Add(p => p.RightToLeft, rightToLeft)
            );
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridDragAndDropTest_InsertMode.Model>>();
            dataGrid.Instance.DropContainerHasChanged();

            var gridElement = (ElementReference)dataGrid.Instance.GetType()
                .GetField("_gridElement", BindingFlags.NonPublic | BindingFlags.Instance)!
                .GetValue(dataGrid.Instance)!;

            Context.JSInterop
                .Setup<Interop.BoundingClientRect>("mudElementRef.getBoundingClientRect", gridElement)
                .SetResult(new Interop.BoundingClientRect { Width = 500 });

            var colComps = comp.FindComponents<HeaderCell<DataGridDragAndDropTest_InsertMode.Model>>();
            foreach (var colComp in colComps)
            {
                var col = colComp.Instance;
                if (!col.Column.HiddenState.Value)
                {
                    var headerElement = (ElementReference)col.GetType()
                        .GetField("_headerElement", BindingFlags.NonPublic | BindingFlags.Instance)!
                        .GetValue(col)!;

                    Context.JSInterop
                        .Setup<Interop.BoundingClientRect>("mudElementRef.getBoundingClientRect", headerElement)
                        .SetResult(new Interop.BoundingClientRect { Width = 100 });
                }
            }

            var headerValues = dataGrid.FindAll(".sortable-column-header");
            headerValues.Count.Should().Be(5, because: "5 columns in DataGridDragAndDropTest_InsertMode");

            headerValues[2].InnerHtml.Should().Be("Status");

            var getStatusResizer = () => comp.FindAll(".mud-resizer").ElementAt(2);

            var moveTarget = rightToLeft ? 80 : 120;

            await getStatusResizer().PointerDownAsync(new PointerEventArgs { ClientX = 100, PointerId = 1, Detail = 1 });
            await getStatusResizer().PointerMoveAsync(new PointerEventArgs { ClientX = moveTarget, PointerId = 1 });
            await getStatusResizer().PointerUpAsync(new PointerEventArgs { ClientX = moveTarget, PointerId = 1 });

            var thElements = comp.FindAll("th");
            var headerStyle = thElements.ElementAt(2).GetStyle();
            headerStyle.Should().Contain(cssProp => cssProp.Name == "width", because: "the dragged column should retain its resized inline width style");

            var zone = dataGrid.FindAll(".mud-drop-zone");
            zone.Count.Should().Be(11);

            var firstDropZone = zone.FirstOrDefault(entry => entry.GetAttribute("identifier") == "Status");
            firstDropZone.Should().NotBeNull();
            var firstDropItem = firstDropZone!.Children[0];

            var secondDropZone = zone.FirstOrDefault(entry => entry.GetAttribute("identifier") == "__mud_dg_post__:HiredOn");
            secondDropZone.Should().NotBeNull();
            var secondDropItem = secondDropZone!.Children[0];

            await firstDropItem.DragStartAsync(new DragEventArgs());
            await secondDropItem.DropAsync(new DragEventArgs());

            var newHeaderValues = dataGrid.FindAll(".sortable-column-header");
            newHeaderValues[0].InnerHtml.Should().Be("Name");
            newHeaderValues[1].InnerHtml.Should().Be("Age");
            newHeaderValues[2].InnerHtml.Should().Be("Hired");
            newHeaderValues[3].InnerHtml.Should().Be("HiredOn");
            newHeaderValues[4].InnerHtml.Should().Be("Status");

            thElements = comp.FindAll("th");

            var movedHeaderStyle = thElements.ElementAt(4).GetStyle();
            movedHeaderStyle.Should().Contain(cssProp => cssProp.Name == "width", because: "the dragged column should retain its resized inline width style");
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public async Task DataGridDragAndDrop_InsertMode_DropPreColumn(bool rightToLeft)
        {
            var comp = Context.Render<DataGridDragAndDropTest_InsertMode>(param => param
                .Add(p => p.RightToLeft, rightToLeft)
            );
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridDragAndDropTest_InsertMode.Model>>();
            dataGrid.Instance.DropContainerHasChanged();

            var headerValues = dataGrid.FindAll(".sortable-column-header");
            headerValues.Count.Should().Be(5, because: "5 columns in DataGridDragAndDropTest_InsertMode");

            headerValues[0].InnerHtml.Should().Be("Name");
            headerValues[1].InnerHtml.Should().Be("Age");
            headerValues[2].InnerHtml.Should().Be("Status");
            headerValues[3].InnerHtml.Should().Be("Hired");
            headerValues[4].InnerHtml.Should().Be("HiredOn");

            var container = dataGrid.Find(".mud-drop-container");
            container.Children.Should().HaveCount(1);

            var zone = dataGrid.FindAll(".mud-drop-zone");
            zone.Count.Should().Be(11, because: "5 columns with 1 pre drop zone each + one extra trailing after the last column in DataGridDragAndDropTest_InsertMode");

            var firstDropZone = zone.Where(entry => entry.GetAttribute("identifier") == "HiredOn").FirstOrDefault();
            firstDropZone.Should().NotBeNull(because: "the HiredOn drop zone should exist before starting the drag operation");
            firstDropZone!.Children.Should().NotBeEmpty(because: "the HiredOn drop zone should contain a draggable item");
            var firstDropItem = firstDropZone.Children[0];

            var secondDropZone = zone.Where(entry => entry.GetAttribute("identifier") == "__mud_dg_pre__:Status").FirstOrDefault();
            secondDropZone.Should().NotBeNull(because: "the pre-insert drop zone for Status should exist before dropping the dragged item");
            secondDropZone!.Children.Should().NotBeEmpty(because: "the pre-insert drop zone for Status should contain a drop target item");
            var secondDropItem = secondDropZone.Children[0];

            await firstDropItem.DragStartAsync(new DragEventArgs());
            await secondDropItem.DropAsync(new DragEventArgs());

            var newHeaderValues = dataGrid.FindAll(".sortable-column-header");
            newHeaderValues.Count.Should().Be(5, because: "5 columns in DataGridDragAndDropTest_InsertMode");

            newHeaderValues[0].InnerHtml.Should().Be("Name");
            newHeaderValues[1].InnerHtml.Should().Be("Age");
            newHeaderValues[2].InnerHtml.Should().Be("HiredOn");
            newHeaderValues[3].InnerHtml.Should().Be("Status");
            newHeaderValues[4].InnerHtml.Should().Be("Hired");
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public async Task DataGridDragAndDrop_InsertMode_DropOnDisabledPreColumn(bool rightToLeft)
        {
            var comp = Context.Render<DataGridDragAndDropTest_InsertMode>(param => param
                .Add(p => p.RightToLeft, rightToLeft)
            );
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridDragAndDropTest_InsertMode.Model>>();
            dataGrid.Instance.DropContainerHasChanged();

            var headerValues = dataGrid.FindAll(".sortable-column-header");
            headerValues.Count.Should().Be(5, because: "5 columns in DataGridDragAndDropTest_InsertMode");

            headerValues[0].InnerHtml.Should().Be("Name");
            headerValues[1].InnerHtml.Should().Be("Age");
            headerValues[2].InnerHtml.Should().Be("Status");
            headerValues[3].InnerHtml.Should().Be("Hired");
            headerValues[4].InnerHtml.Should().Be("HiredOn");

            var container = dataGrid.Find(".mud-drop-container");
            container.Children.Should().HaveCount(1);

            var zone = dataGrid.FindAll(".mud-drop-zone");
            zone.Count.Should().Be(11, because: "5 columns with 1 pre drop zone each + one extra trailing after the last column in DataGridDragAndDropTest_InsertMode");

            var firstDropZone = zone.Where(entry => entry.GetAttribute("identifier") == "Age").FirstOrDefault();
            firstDropZone.Should().NotBeNull(because: "the Age drop zone should exist before starting the drag operation");
            firstDropZone!.Children.Should().NotBeEmpty(because: "the Age drop zone should contain a draggable item");
            var firstDropItem = firstDropZone.Children[0];

            var secondDropZone = zone.Where(entry => entry.GetAttribute("identifier") == "__mud_dg_pre__:HiredOn").FirstOrDefault();
            secondDropZone.Should().NotBeNull(because: "the pre-insert drop zone for HiredOn should exist before dropping the dragged item");
            secondDropZone!.Children.Should().BeEmpty(because: "the pre-insert drop zone for HiredOn should not contain a drop target item");
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public async Task DataGridDragAndDrop_InsertMode_DropPostColumn(bool rightToLeft)
        {
            var comp = Context.Render<DataGridDragAndDropTest_InsertMode>(param => param
                .Add(p => p.RightToLeft, rightToLeft)
            );
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridDragAndDropTest_InsertMode.Model>>();
            dataGrid.Instance.DropContainerHasChanged();

            var headerValues = dataGrid.FindAll(".sortable-column-header");
            headerValues.Count.Should().Be(5, because: "5 columns in DataGridDragAndDropTest_InsertMode");

            headerValues[0].InnerHtml.Should().Be("Name");
            headerValues[1].InnerHtml.Should().Be("Age");
            headerValues[2].InnerHtml.Should().Be("Status");
            headerValues[3].InnerHtml.Should().Be("Hired");
            headerValues[4].InnerHtml.Should().Be("HiredOn");

            var container = dataGrid.Find(".mud-drop-container");
            container.Children.Should().HaveCount(1);

            var zone = dataGrid.FindAll(".mud-drop-zone");
            zone.Count.Should().Be(11, because: "5 columns with 1 pre drop zone each + one extra trailing after the last column in DataGridDragAndDropTest_InsertMode");

            var firstDropZone = zone.Where(entry => entry.GetAttribute("identifier") == "Age").FirstOrDefault();
            firstDropZone.Should().NotBeNull(because: "the Age drop zone should exist before starting the drag operation");
            firstDropZone!.Children.Should().NotBeEmpty(because: "the Age drop zone should contain a draggable item");
            var firstDropItem = firstDropZone.Children[0];

            var secondDropZone = zone.Where(entry => entry.GetAttribute("identifier") == "__mud_dg_post__:HiredOn").FirstOrDefault();
            secondDropZone.Should().NotBeNull(because: "the post-insert drop zone for HiredOn should exist before dropping the dragged item");
            secondDropZone!.Children.Should().NotBeEmpty(because: "the post-insert drop zone for HiredOn should contain a drop target item");
            var secondDropItem = secondDropZone.Children[0];

            await firstDropItem.DragStartAsync(new DragEventArgs());
            await secondDropItem.DropAsync(new DragEventArgs());

            var newHeaderValues = dataGrid.FindAll(".sortable-column-header");
            newHeaderValues.Count.Should().Be(5, because: "5 columns in DataGridDragAndDropTest_InsertMode");

            newHeaderValues[0].InnerHtml.Should().Be("Name");
            newHeaderValues[1].InnerHtml.Should().Be("Status");
            newHeaderValues[2].InnerHtml.Should().Be("Hired");
            newHeaderValues[3].InnerHtml.Should().Be("HiredOn");
            newHeaderValues[4].InnerHtml.Should().Be("Age");
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public async Task DataGridDragAndDrop_InsertMode_DropOnDisabledDropZone(bool rightToLeft)
        {
            var comp = Context.Render<DataGridDragAndDropTest_InsertMode>(param => param
                .Add(p => p.RightToLeft, rightToLeft)
            );
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridDragAndDropTest_InsertMode.Model>>();
            dataGrid.Instance.DropContainerHasChanged();

            var headerValues = dataGrid.FindAll(".sortable-column-header");
            headerValues.Count.Should().Be(5, because: "5 columns in DataGridDragAndDropTest_InsertMode");

            headerValues[0].InnerHtml.Should().Be("Name");
            headerValues[1].InnerHtml.Should().Be("Age");
            headerValues[2].InnerHtml.Should().Be("Status");
            headerValues[3].InnerHtml.Should().Be("Hired");
            headerValues[4].InnerHtml.Should().Be("HiredOn");

            var container = dataGrid.Find(".mud-drop-container");
            container.Children.Should().HaveCount(1);

            var zone = dataGrid.FindAll(".mud-drop-zone");
            zone.Count.Should().Be(11, because: "5 columns with 1 pre drop zone each + one extra trailing after the last column in DataGridDragAndDropTest_InsertMode");

            var firstDropZone = zone.Where(entry => entry.GetAttribute("identifier") == "Age").FirstOrDefault();
            firstDropZone.Should().NotBeNull(because: "the Age drop zone should exist before starting the drag operation");
            firstDropZone!.Children.Should().NotBeEmpty(because: "the Age drop zone should contain a draggable item");
            var firstDropItem = firstDropZone.Children[0];

            var secondDropZone = zone.Where(entry => entry.GetAttribute("identifier") == "__mud_dg_pre__:Hired").FirstOrDefault();
            secondDropZone.Should().NotBeNull(because: "the pre-insert drop zone for Hired should exist before dropping the dragged item");
            secondDropZone!.Children.Should().BeEmpty(because: "the pre-insert drop zone for Hired should not contain a drop target item");
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public async Task DataGridDragAndDrop_InsertMode_DropOnSelf(bool rightToLeft)
        {
            var comp = Context.Render<DataGridDragAndDropTest_InsertMode>(param => param
                .Add(p => p.RightToLeft, rightToLeft)
            );
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridDragAndDropTest_InsertMode.Model>>();
            dataGrid.Instance.DropContainerHasChanged();

            var headerValues = dataGrid.FindAll(".sortable-column-header");
            headerValues.Count.Should().Be(5, because: "5 columns in DataGridDragAndDropTest_InsertMode");

            headerValues[0].InnerHtml.Should().Be("Name");
            headerValues[1].InnerHtml.Should().Be("Age");
            headerValues[2].InnerHtml.Should().Be("Status");
            headerValues[3].InnerHtml.Should().Be("Hired");
            headerValues[4].InnerHtml.Should().Be("HiredOn");

            var container = dataGrid.Find(".mud-drop-container");
            container.Children.Should().HaveCount(1);

            var zone = dataGrid.FindAll(".mud-drop-zone");
            zone.Count.Should().Be(11, because: "5 columns with 1 pre drop zone each + one extra trailing after the last column in DataGridDragAndDropTest_InsertMode");

            var firstDropZone = zone.Where(entry => entry.GetAttribute("identifier") == "Age").FirstOrDefault();
            firstDropZone.Should().NotBeNull(because: "the Age drop zone should exist before starting the drag operation");
            firstDropZone!.Children.Should().NotBeEmpty(because: "the Age drop zone should contain a draggable item");
            var firstDropItem = firstDropZone.Children[0];

            var secondDropZone = zone.Where(entry => entry.GetAttribute("identifier") == "Age").FirstOrDefault();
            secondDropZone.Should().NotBeNull(because: "the Age drop zone should still exist when dropping the column onto itself");
            secondDropZone!.Children.Should().NotBeEmpty(because: "the Age drop zone should contain a drop target item");
            var secondDropItem = secondDropZone.Children[0];

            await firstDropItem.DragStartAsync(new DragEventArgs());
            await secondDropItem.DropAsync(new DragEventArgs());

            var newHeaderValues = dataGrid.FindAll(".sortable-column-header");
            newHeaderValues.Count.Should().Be(5, because: "5 columns in DataGridDragAndDropTest_InsertMode");

            newHeaderValues[0].InnerHtml.Should().Be("Name");
            newHeaderValues[1].InnerHtml.Should().Be("Age");
            newHeaderValues[2].InnerHtml.Should().Be("Status");
            newHeaderValues[3].InnerHtml.Should().Be("Hired");
            newHeaderValues[4].InnerHtml.Should().Be("HiredOn");
        }

        [Test]
        public async Task DataGridEditFormDialogIsCustomizable()
        {
            var comp = Context.Render<DataGridEditFormCustomizedDialogTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEditFormCustomizedDialogTest.Model>>();

            //open edit dialog
            await dataGrid.FindAll("tbody tr")[1].ClickAsync();
            //check if dialog is open
            comp.FindAll("div.mud-dialog-container").Should().NotBeEmpty();
            //find button with arialabel close in dialog
            var closeButton = comp.Find("button[aria-label=\"Close\"]");
            closeButton.Should().NotBeNull();
            //click close button
            await comp.Find("button[aria-label=\"Close\"]").ClickAsync();
            //check if dialog is closed
            comp.FindAll("div.mud-dialog-container").Should().BeEmpty();
        }

        [Test]
        public async Task DataGridDragAndDropWithDynamicColumns()
        {
            var comp = Context.Render<DataGridDragAndDropWithDynamicColumnsTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridDragAndDropWithDynamicColumnsTest.Model>>();
            dataGrid.Instance.DropContainerHasChanged();

            var headerValues = dataGrid.FindAll(".sortable-column-header");
            headerValues.Count.Should().Be(5, because: "5 columns in DataGridFiltersTest");

            headerValues[0].InnerHtml.Should().Be("Name");
            headerValues[1].InnerHtml.Should().Be("Age");
            headerValues[2].InnerHtml.Should().Be("Status");
            headerValues[3].InnerHtml.Should().Be("Hired");
            headerValues[4].InnerHtml.Should().Be("HiredOn");

            var container = dataGrid.Find(".mud-drop-container");
            container.Children.Should().HaveCount(1);

            var zone = dataGrid.FindAll(".mud-drop-zone");
            zone.Count.Should().Be(5, because: "5 columns in DataGridFiltersTest");

            var firstDropZone = zone[1];
            var firstDropItem = firstDropZone.Children[0];

            var secondDropZone = zone[2];
            var secondDropItem = secondDropZone.Children[0];

            await firstDropItem.DragStartAsync(new DragEventArgs());
            await secondDropItem.DropAsync(new DragEventArgs());

            var newHeaderValues = dataGrid.FindAll(".sortable-column-header");
            newHeaderValues.Count.Should().Be(5, because: "5 columns in DataGridFiltersTest");

            newHeaderValues[0].InnerHtml.Should().Be("Name");
            newHeaderValues[1].InnerHtml.Should().Be("Status");
            newHeaderValues[2].InnerHtml.Should().Be("Age");
            newHeaderValues[3].InnerHtml.Should().Be("Hired");
            newHeaderValues[4].InnerHtml.Should().Be("HiredOn");
        }

        [Test]
        public async Task DataGridRedundantMenu()
        {
            var comp = Context.Render<DataGridRedundantMenuTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridRedundantMenuTest.Model>>();

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.FilterMode, DataGridFilterMode.ColumnFilterRow)
                .Add(x => x.SortMode, SortMode.None));

            // Assert that the `column-options` span is present but empty
            var columnOptionsSpan = comp.Find(".column-options");
            columnOptionsSpan.Should().NotBeNull();
            columnOptionsSpan.TextContent.Trim().Should().BeEmpty();
        }

        /// <summary>
        /// A column which is only hideable still shows its column options menu with a reachable Hide entry (#8111).
        /// </summary>
        [Test]
        public async Task DataGridHideableColumnShowsColumnOptions()
        {
            var comp = Context.Render<DataGridHideableColumnOptionsTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHideableColumnOptionsTest.Model>>();

            dataGrid.FindAll("th .mud-menu button").Count.Should().Be(1, because: "a hideable column must offer its column options menu");

            await dataGrid.FindAll("th .mud-menu button")[0].ClickAsync();

            await comp.FindAll(".mud-menu-item").Single(item => item.TextContent.Trim() == "Hide").ClickAsync();

            dataGrid.FindAll("th").Count.Should().Be(0, because: "the only column was hidden");
        }

        /// <summary>
        /// A column which is neither sortable, filterable, groupable, nor hideable shows no column options menu (#8111).
        /// </summary>
        [Test]
        public async Task DataGridNonHideableColumnHasNoColumnOptions()
        {
            var comp = Context.Render<DataGridHideableColumnOptionsTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHideableColumnOptionsTest.Model>>();

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Hideable, false));

            dataGrid.FindAll("th .mud-menu button").Count.Should().Be(0, because: "a column with no enabled options must not offer a menu");
        }

        [Test]
        public void DataGridDynamicColumns()
        {
            var comp = Context.Render<DataGridDynamicColumnsTest>();

            comp.Instance.GridRenderedColumnsCount.Should().Be(0);

            comp.Instance.AddColumns();

            comp.Instance.GridRenderedColumnsCount.Should().Be(3);

            comp.Instance.RemoveColumn();

            comp.Instance.GridRenderedColumnsCount.Should().Be(2);

            comp.Instance.RemoveAllColumns();

            comp.Instance.GridRenderedColumnsCount.Should().Be(0);
        }

        [Test]
        public async Task DataGridSelectColumn()
        {
            var comp = Context.Render<DataGridSelectColumnTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<int>>();
            var rowCheckbox = dataGrid.FindAll("td input");
            var selectAllCheckboxes = dataGrid.FindComponents<MudCheckBox<bool?>>();

            selectAllCheckboxes[0].Instance.ReadValue.Should().BeFalse();
            selectAllCheckboxes[1].Instance.ReadValue.Should().BeFalse();

            await rowCheckbox[0].ChangeAsync(true);

            selectAllCheckboxes[0].Instance.ReadValue.Should().BeNull();
            selectAllCheckboxes[1].Instance.ReadValue.Should().BeNull();

            await rowCheckbox[1].ChangeAsync(true);

            selectAllCheckboxes[0].Instance.ReadValue.Should().BeTrue();
            selectAllCheckboxes[1].Instance.ReadValue.Should().BeTrue();

            await rowCheckbox[1].ChangeAsync(false);

            selectAllCheckboxes[0].Instance.ReadValue.Should().BeNull();
            selectAllCheckboxes[1].Instance.ReadValue.Should().BeNull();

            await rowCheckbox[0].ChangeAsync(false);

            selectAllCheckboxes[0].Instance.ReadValue.Should().BeFalse();
            selectAllCheckboxes[1].Instance.ReadValue.Should().BeFalse();
        }

        [Test]
        [SetCulture("")]
        [SetUICulture("")]
        public void SelectColumn_DefaultAriaLabels_AreApplied()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "First" },
                new() { Id = 2, Name = "Second" }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, builder =>
                {
                    builder.OpenComponent<SelectColumn<TestDataItem>>(0);
                    builder.AddAttribute(1, nameof(SelectColumn<TestDataItem>.ShowInFooter), true);
                    builder.CloseComponent();
                    builder.OpenComponent<PropertyColumn<TestDataItem, string>>(2);
                    builder.AddAttribute(3, nameof(PropertyColumn<TestDataItem, string>.Property), (Expression<Func<TestDataItem, string>>)(x => x.Name));
                    builder.CloseComponent();
                }));

            var headerCheckbox = comp.Find("thead .mud-checkbox input");
            headerCheckbox.GetAttribute("aria-label").Should().Be("Select all rows");

            var footerCheckbox = comp.Find("tfoot .mud-checkbox input");
            footerCheckbox.GetAttribute("aria-label").Should().Be("Select all rows");

            var rowCheckboxes = comp.FindAll("tbody .mud-checkbox input");
            var firstRowLabelId = rowCheckboxes[0].GetAttribute("aria-labelledby");
            var secondRowLabelId = rowCheckboxes[1].GetAttribute("aria-labelledby");
            comp.Find($"#{firstRowLabelId}").TextContent.Should().Be("Select row");
            comp.Find($"#{secondRowLabelId}").TextContent.Should().Be("Select row");
            rowCheckboxes[0].HasAttribute("aria-label").Should().BeFalse();
            rowCheckboxes[1].HasAttribute("aria-label").Should().BeFalse();
        }

        [Test]
        public void DataGrid_WithoutSelectColumn_DoesNotRenderAriaSelected()
        {
            var items = new List<int> { 1, 2 };

            var comp = Context.Render<MudDataGrid<int>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<int, int>>(0);
                    builder.AddAttribute(1, nameof(PropertyColumn<int, int>.Property), (Expression<Func<int, int>>)(x => x));
                    builder.CloseComponent();
                }));

            var rows = comp.FindAll("tbody tr");
            rows[0].HasAttribute("aria-selected").Should().BeFalse();
            rows[1].HasAttribute("aria-selected").Should().BeFalse();
        }

        [Test]
        public async Task SelectColumn_SetsAriaSelectedOnRows()
        {
            var items = new List<int> { 1, 2 };

            var comp = Context.Render<MudDataGrid<int>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, builder =>
                {
                    builder.OpenComponent<SelectColumn<int>>(0);
                    builder.CloseComponent();
                    builder.OpenComponent<PropertyColumn<int, int>>(1);
                    builder.AddAttribute(2, nameof(PropertyColumn<int, int>.Property), (Expression<Func<int, int>>)(x => x));
                    builder.CloseComponent();
                }));

            List<IElement> Rows() => comp.FindAll("tbody tr").ToList();
            List<IElement> RowCheckboxes() => comp.FindAll("tbody .mud-checkbox input").ToList();
            IElement HeaderCheckbox() => comp.Find("thead .mud-checkbox input");

            Rows()[0].GetAttribute("aria-selected").Should().Be("false");
            Rows()[1].GetAttribute("aria-selected").Should().Be("false");

            await RowCheckboxes()[0].ChangeAsync(true);

            Rows()[0].GetAttribute("aria-selected").Should().Be("true");
            Rows()[1].GetAttribute("aria-selected").Should().Be("false");

            await HeaderCheckbox().ChangeAsync(true);

            Rows()[0].GetAttribute("aria-selected").Should().Be("true");
            Rows()[1].GetAttribute("aria-selected").Should().Be("true");

            await HeaderCheckbox().ChangeAsync(false);

            Rows()[0].GetAttribute("aria-selected").Should().Be("false");
            Rows()[1].GetAttribute("aria-selected").Should().Be("false");
        }

        [Test]
        public void SelectColumn_DoesNotRenderAriaSelected_ForDisabledRows()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "Enabled", ShouldBeDisabled = false },
                new() { Id = 2, Name = "Disabled", ShouldBeDisabled = true }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, SelectColumnWithFunc));

            var rows = comp.FindAll("tbody tr");
            rows[0].GetAttribute("aria-selected").Should().Be("false");
            rows[1].HasAttribute("aria-selected").Should().BeFalse();
        }

        [Test]
        public void SelectColumn_AriaLabelFunc_OverridesDefaultRowLabeling()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "First" },
                new() { Id = 2, Name = "Second" }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, builder =>
                {
                    builder.OpenComponent<SelectColumn<TestDataItem>>(0);
                    builder.AddAttribute(1, nameof(SelectColumn<TestDataItem>.AriaLabelFunc), (Func<TestDataItem, string>)(item => $"Select {item.Name}"));
                    builder.CloseComponent();
                    builder.OpenComponent<PropertyColumn<TestDataItem, string>>(2);
                    builder.AddAttribute(3, nameof(PropertyColumn<TestDataItem, string>.Property), (Expression<Func<TestDataItem, string>>)(x => x.Name));
                    builder.CloseComponent();
                }));

            var rowCheckboxes = comp.FindAll("tbody .mud-checkbox input");
            comp.Find($"#{rowCheckboxes[0].GetAttribute("aria-labelledby")}").TextContent.Should().Be("Select First");
            comp.Find($"#{rowCheckboxes[1].GetAttribute("aria-labelledby")}").TextContent.Should().Be("Select Second");
            rowCheckboxes[0].HasAttribute("aria-label").Should().BeFalse();
            rowCheckboxes[1].HasAttribute("aria-label").Should().BeFalse();
        }

        [Test]
        public void SelectColumn_AriaLabelFunc_FallsBackToDefaultRowLabeling()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "First" },
                new() { Id = 2, Name = "Second" }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, builder =>
                {
                    builder.OpenComponent<SelectColumn<TestDataItem>>(0);
                    builder.AddAttribute(1, nameof(SelectColumn<TestDataItem>.AriaLabelFunc), (Func<TestDataItem, string>)(_ => " "));
                    builder.CloseComponent();
                    builder.OpenComponent<PropertyColumn<TestDataItem, string>>(2);
                    builder.AddAttribute(3, nameof(PropertyColumn<TestDataItem, string>.Property), (Expression<Func<TestDataItem, string>>)(x => x.Name));
                    builder.CloseComponent();
                }));

            var rowCheckbox = comp.Find("tbody .mud-checkbox input");
            comp.Find($"#{rowCheckbox.GetAttribute("aria-labelledby")}").TextContent.Should().Be("Select row");
            rowCheckbox.HasAttribute("aria-label").Should().BeFalse();
        }

        [Test]
        public async Task FilterDefinitionTestHasFilterProperty()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();

            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(new FilterDefinition<DataGridFiltersTest.Model>
            { Column = dataGrid.Instance.GetColumnByPropertyName("Name"), Operator = FilterOperator.String.Empty }));

            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(new FilterDefinition<DataGridFiltersTest.Model>
            { Column = dataGrid.Instance.GetColumnByPropertyName("Age"), Operator = FilterOperator.Number.GreaterThan, Value = 30 }));

            // test filter definition without value
            var nameHeaderCell = dataGrid.FindComponents<HeaderCell<DataGridFiltersTest.Model>>()[0];
            nameHeaderCell.Instance.hasFilter.Should().BeTrue();

            // test filter definition with value
            var ageHeaderCell = dataGrid.FindComponents<HeaderCell<DataGridFiltersTest.Model>>()[1];
            ageHeaderCell.Instance.hasFilter.Should().BeTrue();

            // test filter not applied
            var statusHeaderCell = dataGrid.FindComponents<HeaderCell<DataGridFiltersTest.Model>>()[2];
            statusHeaderCell.Instance.hasFilter.Should().BeFalse();
        }

        /// <summary>
        /// Reproduce the bug from https://github.com/MudBlazor/MudBlazor/issues/9585
        /// When a column is hidden by the menu and the precedent column is resized, then the app crash
        /// </summary>
        [Test]
        public async Task DataGrid_ResizeColumn_WhenNeighboringColumnIsHidden()
        {
            // Arrange

            var comp = Context.Render<DataGridHideAndResizeTest>();
            var dgComp = comp.FindComponent<MudDataGrid<DataGridHideAndResizeTest.Model>>();

            // Act : Hide the middle column and resize the first column

            // Open column the second column header menu
            var columnMenu = comp.FindAll("th .mud-menu button").ElementAt(1);
            await columnMenu.ClickAsync();

            // Click on the menu item 'Hide'
            await comp.WaitForAssertionAsync(() => comp.FindAll(".mud-menu-item").ElementAt(1));
            var hideMenuItem = comp.FindAll(".mud-menu-item").ElementAt(1);
            await hideMenuItem.ClickAsync();

            // Mock mudElementRef.getBoundingClientRect for DataGrid and visible columns
            var gridElement = (ElementReference)dgComp.Instance.GetType()
                .GetField("_gridElement", BindingFlags.NonPublic | BindingFlags.Instance)!
                .GetValue(dgComp.Instance)!;
            Context.JSInterop
              .Setup<Interop.BoundingClientRect>("mudElementRef.getBoundingClientRect", gridElement)
              .SetResult(new Interop.BoundingClientRect { Width = 50 });
            var colComps = comp.FindComponents<HeaderCell<DataGridHideAndResizeTest.Model>>();
            foreach (var colComp in colComps)
            {
                var col = colComp.Instance;
                if (!col.Column.HiddenState.Value)
                {
                    var headerElement = (ElementReference)col.GetType()
                        .GetField("_headerElement", BindingFlags.NonPublic | BindingFlags.Instance)!
                        .GetValue(col)!;
                    Context.JSInterop
                        .Setup<Interop.BoundingClientRect>("mudElementRef.getBoundingClientRect", headerElement)
                        .SetResult(new Interop.BoundingClientRect { Width = 50 });
                }
            }

            // Mouse click down
            var resizer = () => comp.FindAll(".mud-resizer").ElementAt(0);
            await resizer().PointerDownAsync(new PointerEventArgs { ClientX = 100, PointerId = 1, Detail = 1 });

            // Simulate pointer move and release (simplified since we're using pointer events directly)
            await resizer().PointerMoveAsync(new PointerEventArgs { ClientX = 90, PointerId = 1 });
            await resizer().PointerUpAsync(new PointerEventArgs { ClientX = 90, PointerId = 1 });

            // Assert
            comp.FindAll("th").Count.Should().Be(2, "Two columns are displayed");
            comp.Find("th").GetStyle().Should().Contain(cssProp => cssProp.Name == "width", "The first column is resized");
        }

        [Test]
        public void QueryFilterExtension()
        {
            var comp = Context.Render<DataGridFiltersTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFiltersTest.Model>>();

            var nameFilter = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.GetColumnByPropertyName("Name"),
                Operator = FilterOperator.String.Contains,
                Value = "Sam",
            };
            var ageFilter = new FilterDefinition<DataGridFiltersTest.Model>
            {
                Column = dataGrid.Instance.GetColumnByPropertyName("Age"),
                Operator = FilterOperator.Number.GreaterThan,
                Value = 42,
            };

            var query = Array.Empty<DataGridFiltersTest.Model>().AsQueryable().Where([nameFilter, ageFilter]);
            query.ToString().Should().Match("*x.Name.Contains(*x.Age > Convert(42*");
        }

        [Test]
        public void QuerySortExtension()
        {
            var nameSort = new SortDefinition<DataGridFiltersTest.Model>("Name", Descending: true, 0, default!);
            var ageSort = new SortDefinition<DataGridFiltersTest.Model>("Age", Descending: false, 1, default!);

            var query = Array.Empty<DataGridFiltersTest.Model>().AsQueryable().OrderBy([nameSort, ageSort]);
            query.ToString().Should().Be("MudBlazor.UnitTests.TestComponents.DataGrid.DataGridFiltersTest+Model[].OrderByDescending(x => x.Name).ThenBy(x => x.Age)");
        }

        [Test]
        public void QuerySortExtensionTestAscendingThenDescending()
        {
            var nameSort = new SortDefinition<DataGridFiltersTest.Model>("Name", Descending: false, 0, default!);
            var ageSort = new SortDefinition<DataGridFiltersTest.Model>("Age", Descending: true, 1, default!);

            var query = Array.Empty<DataGridFiltersTest.Model>().AsQueryable().OrderBy([nameSort, ageSort]);
            query.ToString().Should().Be("MudBlazor.UnitTests.TestComponents.DataGrid.DataGridFiltersTest+Model[].OrderBy(x => x.Name).ThenByDescending(x => x.Age)");
        }

        [Test]
        public void QuerySortExtensionTestEmptyDefinitions()
        {
            var source = Array.Empty<DataGridFiltersTest.Model>().AsQueryable();
            var query = source.OrderBy([]);
            query.Should().BeSameAs(source);
        }

        [Test]
        public async Task DataGridEnumLocalization()
        {
            var comp = Context.Render<DataGridFilterEnumLocalizationTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterEnumLocalizationTest.Item>>();

            IElement FilterButton() => dataGrid.FindAll(".filter-button")[0];

            // click on the filter button
            await FilterButton().ClickAsync();

            IElement SelectElement() => comp.Find("div.mud-select.filter-input");
            await SelectElement().MouseDownAsync(new MouseEventArgs());

            var items = comp.FindAll("div.mud-list-item").ToArray();

            items.Length.Should().Be(4);
            items[0].TextContent.Should().BeEmpty();
            items[1].TextContent.Should().Be("Free education");
            items[2].TextContent.Should().Be("Paid training");
            items[3].TextContent.Should().Be("Untranslated");
        }

        [Test]
        public async Task DataGridValidatorFormBinding()
        {
            var comp = Context.Render<DataGridValidatorTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridValidatorTest.Item>>().Instance;
            dataGrid.Validator.Should().BeSameAs(form);

            var textField = comp.FindComponent<MudTextField<string>>();
            form.IsTouched.Should().BeFalse();
            form.IsValid.Should().BeFalse();

            // input valid value into text field
            await textField.Find("input").InputAsync("not empty");

            form.IsTouched.Should().BeTrue();
            form.IsValid.Should().BeTrue();

            // input invalid value into text field
            await textField.Find("input").InputAsync("");

            form.IsTouched.Should().BeTrue();
            form.IsValid.Should().BeFalse();
        }

        /// <summary>
        /// Tests two-way binding on the CurrentPage parameter.
        /// The table should re-render with the newly provided value as the CurrentPage.
        /// </summary>
        [Test]
        public async Task TestCurrentPageParameterTwoWayBinding()
        {
            var comp = Context.Render<DataGridCurrentPageBindTest>();
            var dataGridComponent = comp.FindComponent<MudDataGrid<int>>();
            var dataGrid = dataGridComponent.Instance;

            // Assert starting page index is 0 (default).
            await comp.WaitForAssertionAsync(() => dataGrid.CurrentPage.Should().Be(0));
            await comp.WaitForAssertionAsync(() => comp.Find(".mud-table-body .mud-table-row .mud-table-cell").TextContent.Should().Be("1"));

            // Assert modification via code correctly renders the corresponding page.
            await dataGridComponent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.CurrentPage, 1));
            await comp.WaitForAssertionAsync(() => dataGrid.CurrentPage.Should().Be(1));
            await comp.WaitForAssertionAsync(() => comp.Find(".mud-table-body .mud-table-row .mud-table-cell").TextContent.Should().Be("2"));

            // Assert user input correctly updates the CurrentPage parameter value by clicking the "Next Page" button in the pager.
            await comp.FindAll(".mud-table-pagination-actions .mud-button-root")[2].ClickAsync();
            await comp.WaitForAssertionAsync(() => dataGrid.CurrentPage.Should().Be(2));
            await comp.WaitForAssertionAsync(() => comp.Find(".mud-table-body .mud-table-row .mud-table-cell").TextContent.Should().Be("3"));
        }

        /// <summary>
        /// The ServerData reset path: when a load reveals the current page no longer exists, the grid resets to page 0
        /// (MudDataGrid.InvokeServerLoadFunc).
        /// </summary>
        [Test]
        public async Task ServerDataResetsToFirstPageWhenCurrentPageOverflows()
        {
            var comp = Context.Render<DataGridServerDataPageResetTest>();
            var component = comp.Instance;
            var dataGridComponent = comp.FindComponent<MudDataGrid<int>>();
            var dataGrid = dataGridComponent.Instance;

            await comp.WaitForAssertionAsync(() => comp.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(10));

            await dataGridComponent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.CurrentPage, 5));
            await comp.WaitForAssertionAsync(() => component.LastRequestedPage.Should().Be(5));

            // Data shrinks so page 5 no longer exists; the next load must snap back to page 0.
            await comp.InvokeAsync(() =>
            {
                component.ShrinkTo(20);
                return dataGrid.ReloadServerData();
            });
            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.CurrentPage.Should().Be(0);
                component.LastRequestedPage.Should().Be(0);
                comp.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(10);
            });
        }

        /// <summary>
        /// Boundary of the reset path: TotalItems equal to the offset of the current page also means the page is empty,
        /// so the grid must reset to page 0 instead of showing an empty page (#13948).
        /// </summary>
        [Test]
        public async Task ServerDataResetsToFirstPageWhenTotalItemsEqualsPageOffset()
        {
            var comp = Context.Render<DataGridServerDataPageResetTest>();
            var component = comp.Instance;
            var dataGridComponent = comp.FindComponent<MudDataGrid<int>>();
            var dataGrid = dataGridComponent.Instance;

            await comp.WaitForAssertionAsync(() => comp.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(10));

            await dataGridComponent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.CurrentPage, 2));
            await comp.WaitForAssertionAsync(() => component.LastRequestedPage.Should().Be(2));

            // 20 items with 10 rows per page: page 2 starts exactly at the end of the data and is empty.
            await comp.InvokeAsync(() =>
            {
                component.ShrinkTo(20);
                return dataGrid.ReloadServerData();
            });
            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.CurrentPage.Should().Be(0);
                component.LastRequestedPage.Should().Be(0);
                comp.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(10);
            });
        }

        /// <summary>
        /// Verifies data grid does not reuse row child components for different items (the @key for the row is set to the user supplied item).
        /// </summary>
        [Test]
        public async Task DataGridUniqueRowKey()
        {
            //Test the normal case
            var comp = Context.Render<DataGridUniqueRowKeyTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<string>>();

            var sortByColumnName = dataGrid.Instance.RenderedColumns.FirstOrDefault().PropertyName;

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync(sortByColumnName, SortDirection.Ascending, x => x));
            var before = dataGrid.FindComponent<MudInput<string>>();
            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync(sortByColumnName, SortDirection.Descending, x => x));
            var after = dataGrid.FindComponent<MudInput<string>>();

            before.Should().NotBeSameAs(after, because: "If the @key is correctly set to the row item, child components will be recreated on row reordering.");

            //Test the expanded group case
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Group, true));
            await comp.InvokeAsync(() => dataGrid.Instance.ExpandAllGroupsAsync());

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync(sortByColumnName, SortDirection.Ascending, x => x));
            before = dataGrid.FindComponent<MudInput<string>>();
            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync(sortByColumnName, SortDirection.Descending, x => x));
            after = dataGrid.FindComponent<MudInput<string>>();

            before.Should().NotBeSameAs(after, because: "If the @key is correctly set to the row item, child components will be recreated on row reordering.");
        }

        [Test]
        public async Task DataGrid_TwoWayBind_SelectedItem_SelectedItems()
        {
            int selectedItem = 3;
            var items = new List<int> { 1, 2, 3, 4, 5 };
            HashSet<int> selectedItems = new HashSet<int> { selectedItem };
            var comp = Context.Render<MudDataGrid<int>>(parameters =>
            {
                parameters.Add(x => x.Items, items);
                parameters.Bind(x => x.SelectedItem, selectedItem, x => selectedItem = x);
                parameters.Bind(x => x.SelectedItems, selectedItems, x => selectedItems = x);
                parameters.Add(x => x.MultiSelection, false);
            });

            comp.Instance.Items.Count().Should().Be(items.Count);
            comp.Instance.GetState(x => x.SelectedItem).Should().Be(selectedItem);
            comp.Instance.GetState(x => x.SelectedItems).Should().Contain(selectedItem);

            // in single selection toggle selection using row click method
            await comp.Instance.SetSelectedItemAsync(5);

            // two way binding should have updated
            selectedItems.Should().Contain(5);
            selectedItems.Count.Should().Be(1);
            selectedItem.Should().Be(5);

            // in multi selection toggle selection using row click method
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.MultiSelection, true));
            comp.Render();
            await comp.Instance.SetSelectedItemAsync(4);

            // two way binding should have updated
            selectedItems.Should().Contain(4);
            selectedItems.Should().Contain(5);
            selectedItems.Count.Should().Be(2);
            selectedItem.Should().Be(4);
        }

        /// <summary>
        /// With a bound SelectedItem, clicked rows stay selected, and so does a selected row that the app assigns again.
        /// </summary>
        [Test]
        public async Task DataGrid_BoundSelectedItem_ShouldKeepRowsSelected()
        {
            string selectedItem = null;
            var comp = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.Items, ["Latte", "Mocha"])
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectedItemChanged, item => selectedItem = item));

            await ClickRowAndPassBackSelectedItemAsync(comp, 0, () => selectedItem);
            comp.Instance.Selection.Should().BeEquivalentTo("Latte");

            await ClickRowAndPassBackSelectedItemAsync(comp, 1, () => selectedItem);
            comp.Instance.Selection.Should().BeEquivalentTo("Latte", "Mocha");

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SelectedItem, "Latte"));
            comp.Instance.Selection.Should().BeEquivalentTo("Latte", "Mocha");
        }

        /// <summary>
        /// Deselecting a value-type row leaves nothing selected when SelectedItem is bound, although the cleared value is an item like 0.
        /// The app can still select that item by assigning it.
        /// </summary>
        [Test]
        public async Task DataGrid_BoundSelectedItem_ShouldClearValueType([Values] bool multiSelection)
        {
            var selectedItem = 0;
            var comp = Context.Render<MudDataGrid<int>>(parameters => parameters
                .Add(x => x.Items, [0, 1])
                .Add(x => x.MultiSelection, multiSelection)
                .Add(x => x.SelectedItemChanged, item => selectedItem = item));

            await ClickRowAndPassBackSelectedItemAsync(comp, 1, () => selectedItem);
            comp.Instance.Selection.Should().BeEquivalentTo([1]);

            await ClickRowAndPassBackSelectedItemAsync(comp, 1, () => selectedItem);
            comp.Instance.Selection.Should().BeEmpty();

            await ClickRowAndPassBackSelectedItemAsync(comp, 1, () => selectedItem);
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SelectedItem, 0));
            comp.Instance.Selection.Should().Contain(0);
        }

        /// <summary>
        /// An app that clears SelectedItem, for example when it closes a details panel, deselects the row, so the next click selects it again.
        /// </summary>
        [Test]
        public async Task DataGrid_BoundSelectedItem_ShouldDeselectRowWhenCleared()
        {
            string selectedItem = null;
            var selections = new List<HashSet<string>>();
            var comp = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.Items, ["Latte", "Mocha"])
                .Add(x => x.SelectedItemChanged, item => selectedItem = item)
                .Add(x => x.SelectedItemsChanged, selections.Add));
            await ClickRowAndPassBackSelectedItemAsync(comp, 0, () => selectedItem);
            selections.Clear();

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SelectedItem, null));
            comp.Instance.Selection.Should().BeEmpty();
            selections.Should().ContainSingle().Which.Should().BeEmpty();

            await ClickRowAndPassBackSelectedItemAsync(comp, 0, () => selectedItem);
            selectedItem.Should().Be("Latte");
            comp.Instance.Selection.Should().BeEquivalentTo("Latte");
        }

        /// <summary>
        /// Clearing SelectedItem when no row is selected anymore, after a click on the row or after the app cleared SelectedItems, reports nothing new.
        /// </summary>
        [Test]
        public async Task DataGrid_BoundSelectedItem_ShouldNotReportSelectionWhenNothingIsSelected([Values] bool deselectByClick)
        {
            string selectedItem = null;
            var selections = new List<HashSet<string>>();
            var comp = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.Items, ["Latte", "Mocha"])
                .Add(x => x.SelectedItemChanged, item => selectedItem = item)
                .Add(x => x.SelectedItemsChanged, selections.Add));
            await ClickRowAndPassBackSelectedItemAsync(comp, 0, () => selectedItem);

            if (deselectByClick)
            {
                await comp.FindAll("tbody tr")[0].ClickAsync();
            }
            else
            {
                await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SelectedItems, null));
            }

            selections.Clear();
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SelectedItem, null));

            comp.Instance.Selection.Should().BeEmpty();
            selections.Should().BeEmpty();
        }

        /// <summary>
        /// With MultiSelection, SelectedItem is only the last clicked row, so clearing it keeps the selected rows.
        /// </summary>
        [Test]
        public async Task DataGrid_BoundSelectedItem_ShouldKeepMultiSelectionWhenCleared()
        {
            string selectedItem = null;
            var comp = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.Items, ["Latte", "Mocha"])
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectedItemChanged, item => selectedItem = item));
            await ClickRowAndPassBackSelectedItemAsync(comp, 0, () => selectedItem);
            await ClickRowAndPassBackSelectedItemAsync(comp, 1, () => selectedItem);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SelectedItem, null));

            comp.Instance.Selection.Should().BeEquivalentTo("Latte", "Mocha");
        }

        /// <summary>
        /// An app that clears SelectedItem and assigns SelectedItems in the same render gets the rows it assigned.
        /// </summary>
        [Test]
        public async Task DataGrid_BoundSelectedItem_ShouldNotReplaceSelectedItemsWhenCleared()
        {
            string selectedItem = null;
            var selections = new List<HashSet<string>>();
            var comp = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.Items, ["Latte", "Mocha"])
                .Add(x => x.SelectedItemChanged, item => selectedItem = item)
                .Add(x => x.SelectedItemsChanged, selections.Add));
            await ClickRowAndPassBackSelectedItemAsync(comp, 0, () => selectedItem);
            selections.Clear();

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.SelectedItem, null)
                .Add(x => x.SelectedItems, ["Mocha"]));

            comp.Instance.Selection.Should().BeEquivalentTo("Mocha");
            selections.Should().BeEmpty();
        }

        /// <summary>
        /// Clicks a row, then sets SelectedItem to the reported value as a page with <c>@bind-SelectedItem</c> does.
        /// </summary>
        private static async Task ClickRowAndPassBackSelectedItemAsync<T>(IRenderedComponent<MudDataGrid<T>> comp, int index, Func<T> selectedItem)
        {
            await comp.FindAll("tbody tr")[index].ClickAsync();
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SelectedItem, selectedItem()));
        }

        [Test]
        public async Task DataGridSelectedItemEvents()
        {
            var comp = Context.Render<DataGridEventCallbacksTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridEventCallbacksTest.Item>>();

            // Test single selection mode
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.MultiSelection, false));
            comp.Render();

            // Select an item
            var firstItem = dataGrid.Instance.Items.First();
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectedItemAsync(true, firstItem));

            // Verify events
            comp.Instance.SelectedItemChanged.Should().BeTrue();
            comp.Instance.SelectedItemsChanged.Should().BeTrue();

            // Reset event flags
            comp.Instance.SelectedItemChanged = false;
            comp.Instance.SelectedItemsChanged = false;

            // Deselect the item
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectedItemAsync(false, firstItem));

            // Verify events for deselection
            comp.Instance.SelectedItemChanged.Should().BeTrue();
            comp.Instance.SelectedItemsChanged.Should().BeTrue();

            // Reset event flags
            comp.Instance.SelectedItemChanged = false;
            comp.Instance.SelectedItemsChanged = false;

            // Test multi-selection mode
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.MultiSelection, true));
            comp.Render();

            // Select all items
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectAllAsync(true));

            // Verify events
            comp.Instance.SelectedItemChanged.Should().BeFalse();
            comp.Instance.SelectedItemsChanged.Should().BeTrue();

            // Reset event flags
            comp.Instance.SelectedItemChanged = false;
            comp.Instance.SelectedItemsChanged = false;

            // Deselect all items
            await comp.InvokeAsync(async () => await dataGrid.Instance.SetSelectAllAsync(false));

            // Verify events for deselection
            comp.Instance.SelectedItemChanged.Should().BeFalse();
            comp.Instance.SelectedItemsChanged.Should().BeTrue();

            // Reset event flags
            comp.Instance.SelectedItemChanged = false;
            comp.Instance.SelectedItemsChanged = false;

            // Test row click select
            // find first mud-table-row and second mud-table-cell
            var firstRow = dataGrid.FindAll(".mud-table-row")[1];
            await firstRow.ClickAsync();

            // Verify events for row click
            await comp.WaitForAssertionAsync(() => comp.Instance.SelectedItemChanged.Should().BeTrue());
            comp.Instance.SelectedItemsChanged.Should().BeTrue();

            // Reset event flags
            comp.Instance.SelectedItemChanged = false;
            comp.Instance.SelectedItemsChanged = false;
        }

        [Test]
        public async Task DataGridHeaderToggleHierarchy()
        {
            // Render with EnableHeaderToggle = true to enable header toggle functionality
            var comp = Context.Render<DataGridHierarchyColumnTest>(parameters =>
                parameters.Add(p => p.EnableHeaderToggle, true));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyColumnTest.Model>>();

            // Find the header cell that should include hierarchy toggle
            var headerCell = dataGrid.FindComponents<HeaderCell<DataGridHierarchyColumnTest.Model>>().First();

            var headerElement = comp.Find("th.mud-header-togglehierarchy");
            headerElement.Should().NotBeNull("Header should have mud-header-togglehierarchy class when EnableHeaderToggle is true");
            headerCell.Instance.IncludeHierarchyToggle.Should().BeTrue();

            // Check that the HierarchyToggle button exists in the header
            var toggleButton = headerElement.QuerySelector(".mud-hierarchy-toggle-button");
            toggleButton.Should().NotBeNull("HierarchyToggle button should be rendered in header");

            // The initial state should be expanded (Anders and Ira items are initially expanded)
            dataGrid.Instance._openHierarchies.Count.Should().Be(2);

            // Click the toggle button to collapse all hierarchies
            await toggleButton.ClickAsync();
            await comp.WaitForAssertionAsync(() => dataGrid.Instance._openHierarchies.Count.Should().Be(0));

            // Click again to expand all
            toggleButton = headerElement.QuerySelector(".mud-hierarchy-toggle-button");
            await toggleButton.ClickAsync();
            await comp.WaitForAssertionAsync(() => dataGrid.Instance._openHierarchies.Count.Should().Be(4)); // one disabled
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public async Task DataGridHeaderToggleIcon(bool rightToLeft)
        {
            // Render with EnableHeaderToggle = true and set RTL mode
            var comp = Context.Render<DataGridHierarchyColumnTest>(parameters =>
            {
                parameters.Add(p => p.EnableHeaderToggle, true);
                parameters.Add(p => p.RightToLeft, rightToLeft);
            });
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyColumnTest.Model>>();

            // Find the header with toggle
            var headerElement = comp.Find("th.mud-header-togglehierarchy");

            // Find the toggle button in header
            var toggleButton = headerElement.QuerySelector(".mud-hierarchy-toggle-button");
            var icon = toggleButton.QuerySelector(".mud-icon-root");

            // Initial state should show expanded icon (ExpandMore)
            var iconPath = icon.InnerHtml;
            iconPath.Should().Contain("M16.59 8.59L12 13.17 7.41 8.59 6 10l6 6 6-6z",
                "Icon should be ExpandMore when hierarchies are expanded");

            // Click to collapse all
            await toggleButton.ClickAsync();

            // Now the icon should change based on RTL mode
            icon = headerElement.QuerySelector(".mud-hierarchy-toggle-button .mud-icon-root");
            iconPath = icon.InnerHtml;

            if (rightToLeft)
            {
                iconPath.Should().Contain("M15.41 7.41L14 6l-6 6 6 6 1.41-1.41L10.83 12z",
                    "Icon should be ChevronLeft in RTL mode when hierarchies are collapsed");
            }
            else
            {
                iconPath.Should().Contain("M10 6L8.59 7.41 13.17 12l-4.58 4.59L10 18l6-6z",
                    "Icon should be ChevronRight in LTR mode when hierarchies are collapsed");
            }
        }

        [Test]
        public async Task DataGridToggleHierarchyMethod()
        {
            var comp = Context.Render<DataGridHierarchyColumnTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyColumnTest.Model>>();

            var headerCell = dataGrid.FindComponents<HeaderCell<DataGridHierarchyColumnTest.Model>>().First();

            // Initially, there should be 2 expanded items
            dataGrid.Instance._openHierarchies.Count.Should().Be(2);
            var accessor = headerCell.Instance;
            await accessor.ToggleHierarchyAsync();

            // After calling ToggleHierarchy when some hierarchies are open, all should be collapsed
            dataGrid.Instance._openHierarchies.Count.Should().Be(0);

            // Call ToggleHierarchy again
            await accessor.ToggleHierarchyAsync();

            // Now all hierarchies should be expanded (except the disabled one)
            dataGrid.Instance._openHierarchies.Count.Should().Be(4);
        }

        [Test]
        public async Task DataGridGetHierarchyGroupIcon()
        {
            // Create a test component
            var comp = Context.Render<DataGridHierarchyColumnTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyColumnTest.Model>>();

            // Get a reference to a HeaderCell to test GetGroupIcon method
            var headerCell = dataGrid.FindComponents<HeaderCell<DataGridHierarchyColumnTest.Model>>().First();

            // Create a PrivateAccessor to invoke the GetGroupIcon method
            var accessor = headerCell.Instance;

            // When expanded (RTL doesn't matter in this case)
            var expandedIcon = accessor.GetGroupIcon();
            expandedIcon.Should().Be(Icons.Material.Filled.ExpandMore);

            await accessor.ToggleHierarchyAsync(); // collapse all

            // When collapsed + LTR
            var collapsedIcon = accessor.GetGroupIcon();
            await comp.WaitForAssertionAsync(() => collapsedIcon.Should().Be(Icons.Material.Filled.ChevronRight));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.RightToLeft, true));
            // When collapsed + RTL
            await comp.WaitForAssertionAsync(() => accessor.GetGroupIcon().Should().Be(Icons.Material.Filled.ChevronLeft));
        }

        [Test]
        public async Task DataGrid_HierarchyExpandSingleRow()
        {
            var comp = Context.Render<DataGridHierarchyColumnTest>(parameters => parameters
                .Add(p => p.ExpandSingleRow, false));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyColumnTest.Model>>();

            dataGrid.Instance._openHierarchies.Count.Should().Be(2);
            var item = dataGrid.Instance._openHierarchies.First();
            item.Should().NotBeNull();

            await comp.SetParametersAndRenderAsync(p => p.Add(p => p.ExpandSingleRow, true));

            dataGrid.Instance._openHierarchies.Count.Should().Be(1);

            dataGrid.Instance._openHierarchies.First().Should().Be(item);
        }

        public class TestDataItem
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public bool ShouldBeDisabled { get; set; }
        }

        private static RenderFragment NamePropertyColumn => builder =>
        {
            builder.OpenComponent<PropertyColumn<TestDataItem, string>>(0);
            builder.AddAttribute(1, nameof(PropertyColumn<TestDataItem, string>.Property), (Expression<Func<TestDataItem, string>>)(x => x.Name));
            builder.CloseComponent();
        };

        private static RenderFragment StatusPropertyColumn => builder =>
        {
            builder.OpenComponent<PropertyColumn<DataGridFiltersTest.Model, Severity?>>(0);
            builder.AddAttribute(1, nameof(PropertyColumn<DataGridFiltersTest.Model, Severity?>.Property), (Expression<Func<DataGridFiltersTest.Model, Severity?>>)(x => x.Status));
            builder.CloseComponent();
        };

        private static RenderFragment DatePropertyColumns(CultureInfo culture) => builder =>
        {
            builder.OpenComponent<PropertyColumn<DataGridFiltersTest.Model, DateTime?>>(0);
            builder.AddAttribute(1, nameof(PropertyColumn<DataGridFiltersTest.Model, DateTime?>.Property), (Expression<Func<DataGridFiltersTest.Model, DateTime?>>)(x => x.HiredOn));
            builder.AddAttribute(2, nameof(PropertyColumn<DataGridFiltersTest.Model, DateTime?>.Culture), culture);
            builder.CloseComponent();
            builder.OpenComponent<PropertyColumn<DataGridFiltersTest.Model, DateOnly?>>(3);
            builder.AddAttribute(4, nameof(PropertyColumn<DataGridFiltersTest.Model, DateOnly?>.Property), (Expression<Func<DataGridFiltersTest.Model, DateOnly?>>)(x => x.StartDate));
            builder.AddAttribute(5, nameof(PropertyColumn<DataGridFiltersTest.Model, DateOnly?>.Culture), culture);
            builder.CloseComponent();
        };

        private static RenderFragment NamePropertyColumnWithTextCell => builder =>
        {
            builder.OpenComponent<PropertyColumn<TestDataItem, string>>(0);
            builder.AddAttribute(1, nameof(PropertyColumn<TestDataItem, string>.Property), (Expression<Func<TestDataItem, string>>)(x => x.Name));
            builder.CloseComponent();
            builder.OpenComponent<TemplateColumn<TestDataItem>>(2);
            builder.AddAttribute(3, nameof(TemplateColumn<TestDataItem>.Filterable), false);
            builder.AddAttribute(4, nameof(TemplateColumn<TestDataItem>.CellTemplate), (RenderFragment<CellContext<TestDataItem>>)(context => textBuilder =>
            {
                textBuilder.OpenComponent<MudText>(0);
                textBuilder.AddAttribute(1, nameof(MudText.ChildContent), (RenderFragment)(content => content.AddContent(0, context.Item.Name)));
                textBuilder.CloseComponent();
            }));
            builder.CloseComponent();
        };

        private static RenderFragment SelectColumnWithFunc => builder =>
        {
            builder.OpenComponent<SelectColumn<TestDataItem>>(0);
            builder.AddAttribute(1, nameof(SelectColumn<TestDataItem>.DisabledFunc), (Func<TestDataItem, bool>)(item => item.ShouldBeDisabled));
            builder.CloseComponent();
            builder.OpenComponent<PropertyColumn<TestDataItem, int>>(2);
            builder.AddAttribute(3, nameof(PropertyColumn<TestDataItem, int>.Property), (Expression<Func<TestDataItem, int>>)(x => x.Id));
            builder.CloseComponent();
        };

        private static RenderFragment SelectColumnWithFuncInHeaderAndFooter => builder =>
        {
            builder.OpenComponent<SelectColumn<TestDataItem>>(0);
            builder.AddAttribute(1, nameof(SelectColumn<TestDataItem>.DisabledFunc), (Func<TestDataItem, bool>)(item => item.ShouldBeDisabled));
            builder.AddAttribute(2, nameof(SelectColumn<TestDataItem>.ShowInFooter), true);
            builder.CloseComponent();
            builder.OpenComponent<PropertyColumn<TestDataItem, int>>(3);
            builder.AddAttribute(4, nameof(PropertyColumn<TestDataItem, int>.Property), (Expression<Func<TestDataItem, int>>)(x => x.Id));
            builder.CloseComponent();
        };

        private static RenderFragment GroupedSelectColumnWithFuncInFooter => builder =>
        {
            builder.OpenComponent<SelectColumn<TestDataItem>>(0);
            builder.AddAttribute(1, nameof(SelectColumn<TestDataItem>.DisabledFunc), (Func<TestDataItem, bool>)(item => item.ShouldBeDisabled));
            builder.AddAttribute(2, nameof(SelectColumn<TestDataItem>.ShowInFooter), true);
            builder.CloseComponent();
            builder.OpenComponent<PropertyColumn<TestDataItem, int>>(3);
            builder.AddAttribute(4, nameof(PropertyColumn<TestDataItem, int>.Property), (Expression<Func<TestDataItem, int>>)(x => x.Id));
            builder.CloseComponent();
            builder.OpenComponent<PropertyColumn<TestDataItem, string>>(5);
            builder.AddAttribute(6, nameof(PropertyColumn<TestDataItem, string>.Property), (Expression<Func<TestDataItem, string>>)(x => x.Name));
            builder.AddAttribute(7, nameof(PropertyColumn<TestDataItem, string>.Grouping), true);
            builder.CloseComponent();
        };

        private static RenderFragment SelectColumnNoFunc => builder =>
        {
            builder.OpenComponent<SelectColumn<TestDataItem>>(0);
            builder.CloseComponent();
            builder.OpenComponent<PropertyColumn<TestDataItem, int>>(1);
            builder.AddAttribute(2, nameof(PropertyColumn<TestDataItem, int>.Property), (Expression<Func<TestDataItem, int>>)(x => x.Id));
            builder.CloseComponent();
        };

        [Test]
        public void SelectColumn_RowCheckbox_ShouldBeDisabled_WhenDisabledFuncReturnsTrue()
        {
            var items = new List<TestDataItem> { new() { Id = 1, Name = "Item 1", ShouldBeDisabled = true } };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, SelectColumnWithFunc)
            );

            // Find the checkbox input element for the row
            var checkbox = comp.Find("td.mud-table-cell .mud-checkbox input");
            checkbox.Should().NotBeNull();
            checkbox.HasAttribute("disabled").Should().BeTrue();
        }

        [Test]
        public void SelectColumn_RowCheckbox_ShouldBeEnabled_WhenDisabledFuncReturnsFalse()
        {
            var items = new List<TestDataItem> { new() { Id = 1, Name = "Item 1", ShouldBeDisabled = false } };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.Columns, SelectColumnWithFunc)
            );

            var checkbox = comp.Find("td.mud-table-cell .mud-checkbox input");
            checkbox.Should().NotBeNull();
            checkbox.HasAttribute("disabled").Should().BeFalse();
        }

        [Test]
        public void SelectColumn_RowCheckbox_ShouldBeEnabled_WhenNoDisabledFuncIsProvided()
        {
            var items = new List<TestDataItem> { new() { Id = 1, Name = "Item 1" } };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.Columns, SelectColumnNoFunc)
            );

            var checkbox = comp.Find("td.mud-table-cell .mud-checkbox input");
            checkbox.Should().NotBeNull();
            checkbox.HasAttribute("disabled").Should().BeFalse();
        }

        [Test]
        public void SelectColumn_HeaderCheckbox_ShouldNotRender_WhenMultiSelectionIsFalse()
        {
            var items = new List<TestDataItem> { new() { Id = 1, Name = "Item 1" } };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, false) // Explicitly set MultiSelection to false
                .Add(p => p.Columns, SelectColumnNoFunc)
            );

            // Check if the header checkbox is rendered
            var headerCheckbox = comp.FindAll("th.mud-table-cell .mud-checkbox input");
            headerCheckbox.Should().BeEmpty();
        }

        [Test]
        public void SelectColumn_HeaderCheckbox_ShouldRender_WhenMultiSelectionIsTrue()
        {
            var items = new List<TestDataItem> { new TestDataItem { Id = 1, Name = "Item 1" } };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true) // Explicitly set MultiSelection to true
                .Add(p => p.Columns, SelectColumnNoFunc)
            );

            var headerCheckbox = comp.Find("th.mud-table-cell .mud-checkbox input");
            headerCheckbox.Should().NotBeNull();
        }

        [Test]
        public async Task SelectOnRowClick_IgnoresDisabledRows()
        {
            var items = new List<TestDataItem>
            {
                new TestDataItem { Id = 1, Name = "Enabled Item 1", ShouldBeDisabled = false },
                new TestDataItem { Id = 2, Name = "Disabled Item 1", ShouldBeDisabled = true },
                new TestDataItem { Id = 3, Name = "Enabled Item 2", ShouldBeDisabled = false }
            };
            Func<TestDataItem, bool> disabledFunc = item => item.ShouldBeDisabled;

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.SelectOnRowClick, true)
                .Add(p => p.MultiSelection, true) // Enable multi-selection to check SelectedItems
                .Add(p => p.Columns, SelectColumnWithFunc)
            );

            // Simulate click on the disabled row (row index 1 for "Disabled Item 1")
            var rows = comp.FindAll("tbody tr");
            await rows[1].ClickAsync(); // Click on the row of "Disabled Item 1"

            comp.Instance.GetState(x => x.SelectedItems).Should().NotContain(items[1]); // Disabled item should not be selected
            comp.Instance.GetState(x => x.SelectedItems).Should().BeEmpty(); // Or be the previously selected item if any, but not items[1]

            // Simulate click on an enabled row (row index 0 for "Enabled Item 1")
            rows = comp.FindAll("tbody tr");
            await rows[0].ClickAsync(); // Click on the row of "Enabled Item 1"

            comp.Instance.GetState(x => x.SelectedItems).Should().Contain(items[0]);
            comp.Instance.GetState(x => x.SelectedItems).Count.Should().Be(1);

            // Further check: click another enabled item to ensure multi-selection works for enabled items
            // and that the disabled item is still not selected.
            rows = comp.FindAll("tbody tr");
            await rows[2].ClickAsync(); // Click on the row of "Enabled Item 2"
            comp.Instance.GetState(x => x.SelectedItems).Should().Contain(items[0]);
            comp.Instance.GetState(x => x.SelectedItems).Should().Contain(items[2]);
            comp.Instance.GetState(x => x.SelectedItems).Should().NotContain(items[1]);
        }

        /// <summary>
        /// With the default <c>SelectionChangeable</c> the user can still select rows through the checkbox, the select-all checkbox and a row click.
        /// </summary>
        [Test]
        public async Task SelectionChangeable_Default_AllowsUserSelection()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "Item 1" },
                new() { Id = 2, Name = "Item 2" }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, SelectColumnNoFunc));

            comp.Instance.SelectionChangeable.Should().BeTrue();
            comp.Find("td.mud-table-cell .mud-checkbox input").HasAttribute("disabled").Should().BeFalse();
            comp.Find("th.mud-table-cell .mud-checkbox input").HasAttribute("disabled").Should().BeFalse();

            await comp.FindAll("td.mud-table-cell .mud-checkbox input")[0].ChangeAsync(new ChangeEventArgs { Value = true });
            comp.Instance.GetState(x => x.SelectedItems).Should().Contain(items[0]);

            await comp.Find("th.mud-table-cell .mud-checkbox input").ChangeAsync(new ChangeEventArgs { Value = true });
            comp.Instance.GetState(x => x.SelectedItems).Should().HaveCount(2);

            await comp.Find("th.mud-table-cell .mud-checkbox input").ChangeAsync(new ChangeEventArgs { Value = false });
            comp.Instance.GetState(x => x.SelectedItems).Should().BeEmpty();

            await comp.FindAll("tbody tr")[1].ClickAsync();
            comp.Instance.GetState(x => x.SelectedItems).Should().ContainSingle().Which.Should().Be(items[1]);
        }

        /// <summary>
        /// Setting <c>SelectionChangeable</c> to false disables the row checkbox and stops it from changing the selection (#9380).
        /// </summary>
        [Test]
        public async Task SelectionChangeable_False_BlocksRowCheckbox()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "Item 1" },
                new() { Id = 2, Name = "Item 2" }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.SelectionChangeable, false)
                .Add(p => p.Columns, SelectColumnNoFunc));

            var checkbox = comp.Find("td.mud-table-cell .mud-checkbox input");
            checkbox.HasAttribute("disabled").Should().BeTrue();

            await comp.FindAll("td.mud-table-cell .mud-checkbox input")[0].ChangeAsync(new ChangeEventArgs { Value = true });

            comp.Instance.GetState(x => x.SelectedItems).Should().BeEmpty();
        }

        /// <summary>
        /// Setting <c>SelectionChangeable</c> to false disables the select-all checkbox and stops it from changing the selection (#9380).
        /// </summary>
        [Test]
        public async Task SelectionChangeable_False_BlocksSelectAllCheckbox()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "Item 1" },
                new() { Id = 2, Name = "Item 2" }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.SelectionChangeable, false)
                .Add(p => p.Columns, SelectColumnNoFunc));

            var headerCheckbox = comp.Find("th.mud-table-cell .mud-checkbox input");
            headerCheckbox.HasAttribute("disabled").Should().BeTrue();

            await comp.Find("th.mud-table-cell .mud-checkbox input").ChangeAsync(new ChangeEventArgs { Value = true });

            comp.Instance.GetState(x => x.SelectedItems).Should().BeEmpty();
        }

        /// <summary>
        /// Setting <c>SelectionChangeable</c> to false stops a row click from changing the selection while <c>RowClick</c> still fires (#9380).
        /// </summary>
        [Test]
        public async Task SelectionChangeable_False_BlocksRowClickSelection()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "Item 1" },
                new() { Id = 2, Name = "Item 2" }
            };
            var rowClicks = 0;

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.SelectionChangeable, false)
                .Add(p => p.RowClick, _ => rowClicks++)
                .Add(p => p.Columns, SelectColumnNoFunc));

            await comp.FindAll("tbody tr")[0].ClickAsync();

            rowClicks.Should().Be(1);
            comp.Instance.GetState(x => x.SelectedItems).Should().BeEmpty();
            comp.Instance.GetState(x => x.SelectedItem).Should().BeNull();
        }

        /// <summary>
        /// Setting <c>SelectionChangeable</c> to false keeps a programmatic selection working and visible (#9380).
        /// </summary>
        [Test]
        public async Task SelectionChangeable_False_KeepsProgrammaticSelection()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "Item 1" },
                new() { Id = 2, Name = "Item 2" }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.SelectionChangeable, false)
                .Add(p => p.SelectedItems, new HashSet<TestDataItem> { items[0] })
                .Add(p => p.Columns, SelectColumnNoFunc));

            comp.Instance.GetState(x => x.SelectedItems).Should().ContainSingle().Which.Should().Be(items[0]);
            comp.FindAll("tbody tr")[0].GetAttribute("aria-selected").Should().Be("true");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.SelectedItems, new HashSet<TestDataItem> { items[1] }));

            comp.Instance.GetState(x => x.SelectedItems).Should().ContainSingle().Which.Should().Be(items[1]);
            comp.FindAll("tbody tr")[1].GetAttribute("aria-selected").Should().Be("true");
        }

        [Test]
        public async Task SelectAll_IgnoresDisabledRows()
        {
            var items = new List<TestDataItem>
            {
                new TestDataItem { Id = 1, Name = "Enabled Item 1", ShouldBeDisabled = false },
                new TestDataItem { Id = 2, Name = "Disabled Item 1", ShouldBeDisabled = true },
                new TestDataItem { Id = 3, Name = "Enabled Item 2", ShouldBeDisabled = false },
                new TestDataItem { Id = 4, Name = "Disabled Item 2", ShouldBeDisabled = true }
            };
            Func<TestDataItem, bool> disabledFunc = item => item.ShouldBeDisabled;

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, SelectColumnWithFunc)
            );

            await comp.Instance.SetSelectAllAsync(true);

            comp.Instance.GetState(x => x.SelectedItems).Should().Contain(items[0]); // Enabled Item 1
            comp.Instance.GetState(x => x.SelectedItems).Should().NotContain(items[1]); // Disabled Item 1
            comp.Instance.GetState(x => x.SelectedItems).Should().Contain(items[2]); // Enabled Item 2
            comp.Instance.GetState(x => x.SelectedItems).Should().NotContain(items[3]); // Disabled Item 2
            comp.Instance.GetState(x => x.SelectedItems).Count.Should().Be(2);
        }

        [Test]
        public async System.Threading.Tasks.Task SelectAll_WithNoDisabledFunc_StillWorks()
        {
            var items = new List<TestDataItem>
            {
                new TestDataItem { Id = 1, Name = "Item 1" },
                new TestDataItem { Id = 2, Name = "Item 2" }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, SelectColumnNoFunc)
            );

            await comp.Instance.SetSelectAllAsync(true);

            comp.Instance.GetState(x => x.SelectedItems).Should().Contain(items[0]);
            comp.Instance.GetState(x => x.SelectedItems).Should().Contain(items[1]);
            comp.Instance.GetState(x => x.SelectedItems).Count.Should().Be(2);
        }

        [Test]
        public async Task SelectAll_WithDisabledFunc_ReturningAllFalse_StillWorks()
        {
            var items = new List<TestDataItem>
            {
                new TestDataItem { Id = 1, Name = "Item 1", ShouldBeDisabled = false },
                new TestDataItem { Id = 2, Name = "Item 2", ShouldBeDisabled = false }
            };
            Func<TestDataItem, bool> disabledFunc = item => false; // All items are effectively enabled

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, SelectColumnWithFunc)
            );

            await comp.Instance.SetSelectAllAsync(true);

            comp.Instance.GetState(x => x.SelectedItems).Should().Contain(items[0]);
            comp.Instance.GetState(x => x.SelectedItems).Should().Contain(items[1]);
            comp.Instance.GetState(x => x.SelectedItems).Count.Should().Be(2);
        }

        [Test]
        public async Task SelectAll_WithDisabledRows_HeaderCheckboxReachesCheckedState()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "Enabled Item 1", ShouldBeDisabled = false },
                new() { Id = 2, Name = "Enabled Item 2", ShouldBeDisabled = false },
                new() { Id = 3, Name = "Disabled Item", ShouldBeDisabled = true }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, SelectColumnWithFunc)
            );

            var headerCheckbox = comp.FindComponent<MudCheckBox<bool?>>();
            headerCheckbox.Instance.ReadValue.Should().BeFalse();

            await comp.Find("th.mud-table-cell .mud-checkbox input").ChangeAsync(new ChangeEventArgs { Value = true });
            headerCheckbox.Instance.ReadValue.Should().BeTrue();
            comp.Instance.GetState(x => x.SelectedItems).Should().BeEquivalentTo(new[] { items[0], items[1] });

            await comp.Find("th.mud-table-cell .mud-checkbox input").ChangeAsync(new ChangeEventArgs { Value = false });
            headerCheckbox.Instance.ReadValue.Should().BeFalse();
            comp.Instance.GetState(x => x.SelectedItems).Should().BeEmpty();

            await comp.FindAll("td.mud-table-cell .mud-checkbox input")[0].ChangeAsync(new ChangeEventArgs { Value = true });
            headerCheckbox.Instance.ReadValue.Should().BeNull();
        }

        [Test]
        public async Task SelectAll_WithDisabledRows_FooterCheckboxReachesCheckedState()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "Enabled Item 1", ShouldBeDisabled = false },
                new() { Id = 2, Name = "Enabled Item 2", ShouldBeDisabled = false },
                new() { Id = 3, Name = "Disabled Item", ShouldBeDisabled = true }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, SelectColumnWithFuncInHeaderAndFooter)
            );

            var footerCheckbox = comp.FindComponents<MudCheckBox<bool?>>()[1];
            footerCheckbox.Instance.ReadValue.Should().BeFalse();

            await comp.Find("tfoot .mud-checkbox input").ChangeAsync(new ChangeEventArgs { Value = true });
            footerCheckbox.Instance.ReadValue.Should().BeTrue();
            comp.Instance.GetState(x => x.SelectedItems).Should().BeEquivalentTo(new[] { items[0], items[1] });

            await comp.Find("tfoot .mud-checkbox input").ChangeAsync(new ChangeEventArgs { Value = false });
            footerCheckbox.Instance.ReadValue.Should().BeFalse();
            comp.Instance.GetState(x => x.SelectedItems).Should().BeEmpty();

            await comp.FindAll("td.mud-table-cell .mud-checkbox input")[0].ChangeAsync(new ChangeEventArgs { Value = true });
            footerCheckbox.Instance.ReadValue.Should().BeNull();
        }

        [Test]
        public async Task SelectAll_WithEveryRowDisabled_HeaderCheckboxStaysUnchecked()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "Disabled Item 1", ShouldBeDisabled = true },
                new() { Id = 2, Name = "Disabled Item 2", ShouldBeDisabled = true }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, SelectColumnWithFunc)
            );

            var headerCheckbox = comp.FindComponent<MudCheckBox<bool?>>();
            headerCheckbox.Instance.ReadValue.Should().BeFalse();

            await comp.Instance.SetSelectAllAsync(true);

            headerCheckbox.Instance.ReadValue.Should().BeFalse();
            comp.Instance.GetState(x => x.SelectedItems).Should().BeEmpty();
        }

        /// <summary>
        /// A selected disabled row must not stand in for an unselected enabled row in the select-all state: regression from https://github.com/MudBlazor/MudBlazor/pull/13596.
        /// </summary>
        [Test]
        public async Task SelectAll_WithSelectedDisabledRow_HeaderCheckboxNotFalselyChecked()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "Enabled Selected", ShouldBeDisabled = false },
                new() { Id = 2, Name = "Disabled Selected", ShouldBeDisabled = true },
                new() { Id = 3, Name = "Enabled Unselected", ShouldBeDisabled = false },
                new() { Id = 4, Name = "Disabled Unselected", ShouldBeDisabled = true }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, SelectColumnWithFunc)
            );

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.SelectedItems, new HashSet<TestDataItem> { items[0], items[1] }));

            // The selected count matches the selectable count, but the selected disabled row must not stand in for the unselected enabled row.
            var headerCheckbox = comp.FindComponent<MudCheckBox<bool?>>();
            headerCheckbox.Instance.ReadValue.Should().BeNull();
        }

        /// <summary>
        /// Toggling select-all only affects the rows its checkbox controls, so a disabled row selected from code survives: https://github.com/MudBlazor/MudBlazor/pull/13596.
        /// </summary>
        [Test]
        public async Task SelectAll_Toggle_PreservesSelectedDisabledRow()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "Enabled Selected", ShouldBeDisabled = false },
                new() { Id = 2, Name = "Disabled Selected", ShouldBeDisabled = true },
                new() { Id = 3, Name = "Enabled Unselected", ShouldBeDisabled = false }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Columns, SelectColumnWithFunc)
            );

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.SelectedItems, new HashSet<TestDataItem> { items[0], items[1] }));

            var headerCheckbox = comp.FindComponent<MudCheckBox<bool?>>();

            await comp.Find("th.mud-table-cell .mud-checkbox input").ChangeAsync(new ChangeEventArgs { Value = true });
            headerCheckbox.Instance.ReadValue.Should().BeTrue();
            comp.Instance.GetState(x => x.SelectedItems).Should().BeEquivalentTo(items);

            // Deselecting all only removes the rows the header checkbox controls; the disabled row's selection survives.
            await comp.Find("th.mud-table-cell .mud-checkbox input").ChangeAsync(new ChangeEventArgs { Value = false });
            headerCheckbox.Instance.ReadValue.Should().BeFalse();
            comp.Instance.GetState(x => x.SelectedItems).Should().BeEquivalentTo(new[] { items[1] });
        }

        [Test]
        public async Task SelectAll_GroupFooterCheckbox_AppliesToItsOwnGroupOnly()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "A" },
                new() { Id = 2, Name = "A" },
                new() { Id = 3, Name = "B" },
                new() { Id = 4, Name = "B" }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Groupable, true)
                .Add(p => p.GroupExpanded, true)
                .Add(p => p.Columns, GroupedSelectColumnWithFuncInFooter)
            );

            // In render order: header, group "A" footer, group "B" footer, grid footer.
            var checkboxes = comp.FindComponents<MudCheckBox<bool?>>();
            var header = checkboxes[0];
            var groupA = checkboxes[1];
            var groupB = checkboxes[2];
            var gridFooter = checkboxes[3];

            await groupA.Find("input").ChangeAsync(new ChangeEventArgs { Value = true });

            comp.Instance.GetState(x => x.SelectedItems).Should().BeEquivalentTo(new[] { items[0], items[1] });
            groupA.Instance.ReadValue.Should().BeTrue();
            groupB.Instance.ReadValue.Should().BeFalse();
            header.Instance.ReadValue.Should().BeNull();
            gridFooter.Instance.ReadValue.Should().BeNull();

            await groupB.Find("input").ChangeAsync(new ChangeEventArgs { Value = true });

            comp.Instance.GetState(x => x.SelectedItems).Should().BeEquivalentTo(items);
            header.Instance.ReadValue.Should().BeTrue();
            gridFooter.Instance.ReadValue.Should().BeTrue();

            await groupA.Find("input").ChangeAsync(new ChangeEventArgs { Value = false });

            comp.Instance.GetState(x => x.SelectedItems).Should().BeEquivalentTo(new[] { items[2], items[3] });
            groupA.Instance.ReadValue.Should().BeFalse();
            groupB.Instance.ReadValue.Should().BeTrue();

            await gridFooter.Find("input").ChangeAsync(new ChangeEventArgs { Value = true });

            comp.Instance.GetState(x => x.SelectedItems).Should().BeEquivalentTo(items);

            await gridFooter.Find("input").ChangeAsync(new ChangeEventArgs { Value = false });

            comp.Instance.GetState(x => x.SelectedItems).Should().BeEmpty();
            groupA.Instance.ReadValue.Should().BeFalse();
            groupB.Instance.ReadValue.Should().BeFalse();
        }

        [Test]
        public async Task SelectAll_GroupFooterCheckbox_SkipsDisabledRowsAndReportsPartialSelection()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "A" },
                new() { Id = 2, Name = "A" },
                new() { Id = 3, Name = "A", ShouldBeDisabled = true },
                new() { Id = 4, Name = "B" }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, true)
                .Add(p => p.Groupable, true)
                .Add(p => p.GroupExpanded, true)
                .Add(p => p.Columns, GroupedSelectColumnWithFuncInFooter)
            );

            var checkboxes = comp.FindComponents<MudCheckBox<bool?>>();
            var groupA = checkboxes[1];
            var groupB = checkboxes[2];

            await comp.FindAll("tbody td.mud-table-cell .mud-checkbox input")[0].ChangeAsync(new ChangeEventArgs { Value = true });

            comp.Instance.GetState(x => x.SelectedItems).Should().BeEquivalentTo(new[] { items[0] });
            groupA.Instance.ReadValue.Should().BeNull();
            groupB.Instance.ReadValue.Should().BeFalse();

            await groupA.Find("input").ChangeAsync(new ChangeEventArgs { Value = true });

            comp.Instance.GetState(x => x.SelectedItems).Should().BeEquivalentTo(new[] { items[0], items[1] });
            groupA.Instance.ReadValue.Should().BeTrue();
            groupB.Instance.ReadValue.Should().BeFalse();
        }

        /// <summary>
        /// A group footer must not select anything while the grid is in single selection mode, matching the grid-wide select-all.
        /// </summary>
        [Test]
        public async Task SelectAll_GroupFooterCheckbox_DoesNothingWithoutMultiSelection()
        {
            var items = new List<TestDataItem>
            {
                new() { Id = 1, Name = "A" },
                new() { Id = 2, Name = "A" },
                new() { Id = 3, Name = "B" }
            };

            var comp = Context.Render<MudDataGrid<TestDataItem>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.MultiSelection, false)
                .Add(p => p.Groupable, true)
                .Add(p => p.GroupExpanded, true)
                .Add(p => p.Columns, GroupedSelectColumnWithFuncInFooter)
            );

            // SelectColumn hides its own checkbox here, but a custom footer template can still reach the action.
            await comp.Instance.SetGroupSelectAllAsync(true, items.Take(2));

            comp.Instance.GetState(x => x.SelectedItems).Should().BeEmpty();
        }

        [Test]
        public void DataGridRowDetailInitiallyExpandedMultiple()
        {
            // just setting Items
            var comp = Context.Render<DataGridHierarchyColumnTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyColumnTest.Model>>();

            var item = dataGrid.Instance.Items.FirstOrDefault(x => x.Name == "Ira");

            dataGrid.Instance._openHierarchies.Should().Contain(item);

            item = dataGrid.Instance.Items.FirstOrDefault(x => x.Name == "Anders");

            dataGrid.Instance._openHierarchies.Should().Contain(item);

            comp.Markup.Should().Contain("uid = Ira|27|Success|");
            comp.Markup.Should().Contain("uid = Anders|24|Error|");

            comp.Markup.Should().NotContain("uid = Sam|56|Normal|");
            comp.Markup.Should().NotContain("uid = Alicia|54|Info|");
            comp.Markup.Should().NotContain("uid = John|32|Warning|");
        }

        [Test]
        public void DataGridRowDetailInitiallyExpandedObservableMultiple()
        {
            // updating an observable collection of items after initial load
            var comp = Context.Render<DataGridHierarchyInitiallyExpandedItemsTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyInitiallyExpandedItemsTest.Model>>();

            var item = dataGrid.Instance.Items.FirstOrDefault(x => x.Name == "Ira");

            dataGrid.Instance._openHierarchies.Should().Contain(item);

            item = dataGrid.Instance.Items.FirstOrDefault(x => x.Name == "Anders");

            dataGrid.Instance._openHierarchies.Should().Contain(item);

            comp.Markup.Should().Contain("uid = Ira|27|Success|");
            comp.Markup.Should().Contain("uid = Anders|24|Error|");

            comp.Markup.Should().NotContain("uid = Sam|56|Normal|");
            comp.Markup.Should().NotContain("uid = Alicia|54|Info|");
            comp.Markup.Should().NotContain("uid = John|32|Warning|");
        }

        [Test]
        public async Task DataGridRowDetailInitiallyExpandedServerMultiple()
        {
            var comp = Context.Render<DataGridServerHierarchyTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridServerHierarchyTest.Model>>();

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.Loading.Should().BeFalse();
                dataGrid.Instance.ServerItems.Should().Contain(x => x.Name == "Ira");
                dataGrid.Instance.ServerItems.Should().Contain(x => x.Name == "Anders");
                dataGrid.Instance._openHierarchies.Should().Contain(x => x.Name == "Ira");
                dataGrid.Instance._openHierarchies.Should().Contain(x => x.Name == "Anders");
                comp.Markup.Should().Contain("uid = Ira|27|Success|");
                comp.Markup.Should().Contain("uid = Anders|24|Error|");
            });

            comp.Markup.Should().NotContain("uid = Sam|56|Normal|");
            comp.Markup.Should().NotContain("uid = Alicia|54|Info|");
            comp.Markup.Should().NotContain("uid = John|32|Warning|");

            // Collapse Ira
            await comp.InvokeAsync(async () =>
            {
                var iraIndex = comp.FindAll("tr")
                    .Select((row, index) => new { row, index })
                    .First(r => r.row.InnerHtml.Contains("uid = Ira")).index;

                iraIndex.Should().BeGreaterThan(0, "Expected a row above the Ira detail row");

                var toggleButton = comp.FindAll("tr")[iraIndex - 2].QuerySelector("button");
                toggleButton.Should().NotBeNull("Expected a toggle button above the Ira detail row");
                await toggleButton.ClickAsync();
            });

            // Go to next page
            await comp.InvokeAsync(async () =>
            {
                var nextButton = comp.Find("button[aria-label='Next page']");
                nextButton.Should().NotBeNull("Expected a Next Page Button.");
                await nextButton.ClickAsync();
            });

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.Loading.Should().BeFalse();
                dataGrid.Instance.CurrentPage.Should().Be(1);
                dataGrid.Instance.ServerItems.Should().Contain(x => x.Name == "ScarletKuro");
                dataGrid.Instance._openHierarchies.Should().Contain(x => x.Name == "ScarletKuro");
                comp.Markup.Should().Contain("uid = ScarletKuro|27|Success|");
            });

            comp.Markup.Should().NotContain("uid = Versile2|24|Error|");
            comp.Markup.Should().NotContain("uid = Anu6is|56|Normal|");
            comp.Markup.Should().NotContain("uid = Garderoben|32|Warning|");
            comp.Markup.Should().NotContain("uid = Henon|54|Info|");

            // Go back to previous page
            await comp.InvokeAsync(async () =>
            {
                var prevButton = comp.Find("button[aria-label='Previous page']");
                prevButton.Should().NotBeNull("Expected a Previous Page Button.");
                await prevButton.ClickAsync();
            });

            await comp.WaitForAssertionAsync(() => comp.Markup.Should().Contain("uid = Anders|24|Error|"));

            comp.Markup.Should().NotContain("uid = Ira|27|Success|");
            comp.Markup.Should().NotContain("uid = Sam|56|Normal|");
            comp.Markup.Should().NotContain("uid = Alicia|54|Info|");
            comp.Markup.Should().NotContain("uid = John|32|Warning|");
        }

        [Test]
        public async Task DataGridShouldAllowUnsortedAscDescOnly()
        {
            var comp = Context.Render<DataGridAllowUnsortedTest>(parameters => parameters
                .Add(p => p.AllowUnsorted, false));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridAllowUnsortedTest.Item>>();
            var headerCell = dataGrid.FindComponents<HeaderCell<DataGridAllowUnsortedTest.Item>>()[0];

            await comp.InvokeAsync(() => headerCell.Instance.SortChangedAsync(new MouseEventArgs() { Button = 0 }));
            headerCell.Instance.SortDirection.Should().Be(SortDirection.Ascending);
            var cells = dataGrid.FindAll("td");
            cells[0].TextContent.Should().Be("A");
            cells[3].TextContent.Should().Be("B");
            cells[6].TextContent.Should().Be("C");

            await comp.InvokeAsync(() => headerCell.Instance.SortChangedAsync(new MouseEventArgs() { Button = 0 }));
            headerCell.Instance.SortDirection.Should().Be(SortDirection.Descending);
            cells = dataGrid.FindAll("td");
            cells[0].TextContent.Should().Be("C");
            cells[3].TextContent.Should().Be("B");
            cells[6].TextContent.Should().Be("A");

            await comp.InvokeAsync(() => headerCell.Instance.SortChangedAsync(new MouseEventArgs() { Button = 0 }));
            headerCell.Instance.SortDirection.Should().Be(SortDirection.Ascending);
            cells = dataGrid.FindAll("td");
            cells[0].TextContent.Should().Be("A");
            cells[3].TextContent.Should().Be("B");
            cells[6].TextContent.Should().Be("C");

            comp = Context.Render<DataGridAllowUnsortedTest>(parameters => parameters
                .Add(p => p.AllowUnsorted, true));
            dataGrid = comp.FindComponent<MudDataGrid<DataGridAllowUnsortedTest.Item>>();
            headerCell = dataGrid.FindComponents<HeaderCell<DataGridAllowUnsortedTest.Item>>()[0];

            await comp.InvokeAsync(() => headerCell.Instance.SortChangedAsync(new MouseEventArgs() { Button = 0 }));
            headerCell.Instance.SortDirection.Should().Be(SortDirection.Ascending);
            cells = dataGrid.FindAll("td");
            cells[0].TextContent.Should().Be("A");
            cells[3].TextContent.Should().Be("B");
            cells[6].TextContent.Should().Be("C");

            await comp.InvokeAsync(() => headerCell.Instance.SortChangedAsync(new MouseEventArgs() { Button = 0 }));
            headerCell.Instance.SortDirection.Should().Be(SortDirection.Descending);
            cells = dataGrid.FindAll("td");
            cells[0].TextContent.Should().Be("C");
            cells[3].TextContent.Should().Be("B");
            cells[6].TextContent.Should().Be("A");

            await comp.InvokeAsync(() => headerCell.Instance.SortChangedAsync(new MouseEventArgs() { Button = 0 }));
            headerCell.Instance.SortDirection.Should().Be(SortDirection.None);
            cells = dataGrid.FindAll("td");
            cells[0].TextContent.Should().Be("C");
            cells[3].TextContent.Should().Be("A");
            cells[6].TextContent.Should().Be("B");

            comp = Context.Render<DataGridAllowUnsortedTest>(parameters => parameters
                .Add(p => p.AllowUnsorted, false)
                .Add(p => p.InitialSortDirection, SortDirection.Descending));
            dataGrid = comp.FindComponent<MudDataGrid<DataGridAllowUnsortedTest.Item>>();
            headerCell = dataGrid.FindComponents<HeaderCell<DataGridAllowUnsortedTest.Item>>()[0];

            await comp.InvokeAsync(() => headerCell.Instance.SortChangedAsync(new MouseEventArgs() { Button = 0 }));
            headerCell.Instance.SortDirection.Should().Be(SortDirection.Descending);
            cells = dataGrid.FindAll("td");
            cells[0].TextContent.Should().Be("C");
            cells[3].TextContent.Should().Be("B");
            cells[6].TextContent.Should().Be("A");
        }

        [Test]
        public async Task DataGrid_HierarchyVisibilityToggled_SingleRowToggle()
        {
            var comp = Context.Render<DataGridHierarchyVisibilityToggledTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyVisibilityToggledTest.Model>>();
            var testComponent = comp.Instance;

            await comp.InvokeAsync(() => dataGrid.Instance
                .ToggleHierarchyVisibilityAsync(dataGrid.Instance.Items.First()));

            testComponent.ToggledEvents.Should().HaveCount(1);
            testComponent.ToggledEvents[0].Item.Name.Should().Be("John");
            testComponent.ToggledEvents[0].Expanded.Should().BeTrue();

            await comp.InvokeAsync(() => dataGrid.Instance
                .ToggleHierarchyVisibilityAsync(dataGrid.Instance.Items.First()));

            testComponent.ToggledEvents.Should().HaveCount(2);
            testComponent.ToggledEvents[1].Item.Name.Should().Be("John");
            testComponent.ToggledEvents[1].Expanded.Should().BeFalse();
        }

        [Test]
        public async Task DataGrid_HierarchyVisibilityToggled_ExpandSingleRow_RaisesExpandForOpenedItem()
        {
            var comp = Context.Render<DataGridHierarchyVisibilityToggledTest>(p => p.Add(x => x.ExpandSingleRow, true));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyVisibilityToggledTest.Model>>();
            var testComponent = comp.Instance;

            await comp.InvokeAsync(() => dataGrid.Instance.ToggleHierarchyVisibilityAsync(dataGrid.Instance.Items.First()));

            testComponent.ToggledEvents.Should().HaveCount(1);
            testComponent.ToggledEvents[0].Item.Name.Should().Be("John");
            testComponent.ToggledEvents[0].Expanded.Should().BeTrue();
        }

        /// <summary>
        /// Renders a grid whose callback for opened and closed rows is the given function.
        /// </summary>
        private IRenderedComponent<MudDataGrid<TestDataItem>> RenderHierarchyGrid(
            IEnumerable<TestDataItem> items,
            Func<DataGridHierarchyVisibilityToggledEventArgs<TestDataItem>, Task> onToggled,
            Action<ComponentParameterCollectionBuilder<MudDataGrid<TestDataItem>>> configure) =>
            Context.Render<MudDataGrid<TestDataItem>>(parameters =>
            {
                parameters
                    .Add(x => x.Items, items)
                    .Add(x => x.HierarchyVisibilityToggled, onToggled)
                    .Add(x => x.Columns, NamePropertyColumn);
                configure(parameters);
            });

        /// <summary>
        /// With ExpandSingleRow, a row can be opened while the callback for an earlier one is still running.
        /// </summary>
        [Test]
        public async Task DataGrid_HierarchyVisibilityToggled_ExpandSingleRow_AllowsOpeningRowsWhileCallbackRuns()
        {
            var items = Enumerable.Range(1, 3).Select(id => new TestDataItem { Id = id, Name = $"Order {id}" }).ToList();
            var saving = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var events = new List<(int Id, bool Expanded)>();
            var comp = RenderHierarchyGrid(items, args =>
            {
                events.Add((args.Item.Id, args.Expanded));
                return saving.Task;
            }, parameters => parameters.Add(x => x.ExpandSingleRow, true));

            Task ToggleAsync(TestDataItem item) => comp.InvokeAsync(() => comp.Instance.ToggleHierarchyVisibilityAsync(item));
            var first = ToggleAsync(items[0]);
            var second = ToggleAsync(items[1]);
            // A row only opens when its own callback starts, so a page can prepare its details there.
            comp.Instance._openHierarchies.Should().BeEmpty();
            var third = ToggleAsync(items[2]);
            saving.SetResult();
            await Task.WhenAll(first, second, third);

            comp.Instance._openHierarchies.Should().Equal(items[2]);
            events.Should().Equal((1, true), (1, false), (3, true));
        }

        /// <summary>
        /// A row can be opened while turning on ExpandSingleRow is still reporting the rows it closed.
        /// </summary>
        [Test]
        public async Task DataGrid_HierarchyVisibilityToggled_TurningOnExpandSingleRow_AllowsOpeningRowsWhileCallbackRuns()
        {
            var items = Enumerable.Range(1, 3).Select(id => new TestDataItem { Id = id, Name = $"Order {id}" }).ToList();
            var saving = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var events = new List<(int Id, bool Expanded)>();
            var comp = RenderHierarchyGrid(items, args =>
            {
                events.Add((args.Item.Id, args.Expanded));
                return saving.Task;
            }, _ => { });
            await comp.InvokeAsync(() => items.ForEach(item => comp.Instance._openHierarchies.Add(item)));

            var change = comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.ExpandSingleRow, true));
            var toggle = comp.InvokeAsync(() => comp.Instance.ToggleHierarchyVisibilityAsync(items[2]));
            saving.SetResult();
            await Task.WhenAll(change, toggle);

            comp.Instance._openHierarchies.Should().Equal(items[2]);
            events.Should().Equal((2, false), (1, false));
        }

        /// <summary>
        /// With ExpandSingleRow and a Comparer, clicking the open row after a reload keeps it open without reporting that it closed.
        /// </summary>
        [Test]
        public async Task DataGrid_HierarchyVisibilityToggled_ExpandSingleRow_UsesComparerForOpenRow()
        {
            static List<TestDataItem> Load() => [new() { Id = 1, Name = "Order 1" }, new() { Id = 2, Name = "Order 2" }];
            var events = new List<(int Id, bool Expanded)>();
            var comp = RenderHierarchyGrid(Load(), args =>
            {
                events.Add((args.Item.Id, args.Expanded));
                return Task.CompletedTask;
            }, parameters => parameters
                .Add(x => x.ExpandSingleRow, true)
                .Add(x => x.Comparer, EqualityComparer<TestDataItem>.Create((x, y) => x?.Id == y?.Id, x => x.Id)));

            await comp.InvokeAsync(() => comp.Instance.ToggleHierarchyVisibilityAsync(comp.Instance.Items.First()));
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Items, Load()));
            await comp.InvokeAsync(() => comp.Instance.ToggleHierarchyVisibilityAsync(comp.Instance.Items.First()));

            events.Should().Equal((1, true));
            comp.Instance._openHierarchies.Should().Equal(comp.Instance.Items.First());

            await comp.InvokeAsync(() => comp.Instance.ToggleHierarchyVisibilityAsync(comp.Instance.Items.Last()));

            events.Should().Equal((1, true), (1, false), (2, true));
        }

        [Test]
        public async Task DataGrid_HierarchyVisibilityToggled_CollapseAll()
        {
            var comp = Context.Render<DataGridHierarchyVisibilityToggledTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyVisibilityToggledTest.Model>>();
            var testComponent = comp.Instance;

            await comp.InvokeAsync(() => dataGrid.Instance.ExpandAllHierarchy());
            testComponent.ToggledEvents.Clear();

            await comp.InvokeAsync(() => dataGrid.Instance.CollapseAllHierarchy());

            testComponent.ToggledEvents.Should().HaveCount(3);
            testComponent.ToggledEvents.Select(x => x.Item.Name).Should().BeEquivalentTo(["John", "Jane", "Bob"]);
        }

        [Test]
        public async Task DataGrid_HierarchyVisibilityToggled_ExpandAll()
        {
            var comp = Context.Render<DataGridHierarchyVisibilityToggledTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyVisibilityToggledTest.Model>>();
            var testComponent = comp.Instance;

            await comp.InvokeAsync(() => dataGrid.Instance.ExpandAllHierarchy());

            testComponent.ToggledEvents.Should().HaveCount(3);
            testComponent.ToggledEvents.Should().OnlyContain(x => x.Expanded == true);
            testComponent.ToggledEvents.Select(x => x.Item.Name).Should().BeEquivalentTo(["John", "Jane", "Bob"]);
        }

        [Test]
        public async Task DataGrid_HierarchyColumn_HierarchyVisibilityToggled_SingleRowToggle()
        {
            var comp = Context.Render<DataGridHierarchyColumnVisibilityToggledTest>();
            var testComponent = comp.Instance;

            await comp.Find("tbody tr button.mud-icon-button").ClickAsync(new MouseEventArgs());

            testComponent.ToggledEvents.Should().HaveCount(1);
            testComponent.ToggledEvents[0].Item.Name.Should().Be("John");
            testComponent.ToggledEvents[0].Expanded.Should().BeTrue();

            await comp.Find("tbody tr button.mud-icon-button").ClickAsync(new MouseEventArgs());

            testComponent.ToggledEvents.Should().HaveCount(2);
            testComponent.ToggledEvents[1].Item.Name.Should().Be("John");
            testComponent.ToggledEvents[1].Expanded.Should().BeFalse();
        }

        [Test]
        public async Task DataGrid_HierarchyColumn_HierarchyVisibilityToggled_ExpandSingleRow_RaisesExpandForOpenedItem()
        {
            var comp = Context.Render<DataGridHierarchyColumnVisibilityToggledTest>(p => p.Add(x => x.ExpandSingleRow, true));
            var testComponent = comp.Instance;

            await comp.Find("tbody tr button.mud-icon-button").ClickAsync(new MouseEventArgs());

            testComponent.ToggledEvents.Should().HaveCount(1);
            testComponent.ToggledEvents[0].Item.Name.Should().Be("John");
            testComponent.ToggledEvents[0].Expanded.Should().BeTrue();
        }

        [Test]
        public async Task DataGrid_HierarchyColumn_HierarchyVisibilityToggled_ExpandAndCollapseAll()
        {
            var comp = Context.Render<DataGridHierarchyColumnVisibilityToggledTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyColumnVisibilityToggledTest.Model>>();
            var testComponent = comp.Instance;

            await comp.InvokeAsync(() => dataGrid.Instance.ExpandAllHierarchy());

            testComponent.ToggledEvents.Should().HaveCount(3);
            testComponent.ToggledEvents.Should().OnlyContain(x => x.Expanded);

            testComponent.ToggledEvents.Clear();
            await comp.InvokeAsync(() => dataGrid.Instance.CollapseAllHierarchy());

            testComponent.ToggledEvents.Should().HaveCount(3);
            testComponent.ToggledEvents.Should().OnlyContain(x => !x.Expanded);
            testComponent.ToggledEvents.Select(x => x.Item.Name).Should().BeEquivalentTo(["John", "Jane", "Bob"]);
        }

        [Test]
        public async Task DataGrid_HierarchyColumn_HierarchyVisibilityToggled_RemovingColumnClearsCachedCallback()
        {
            var comp = Context.Render<DataGridHierarchyColumnVisibilityToggledTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyColumnVisibilityToggledTest.Model>>();
            var testComponent = comp.Instance;

            await comp.Find("tbody tr button.mud-icon-button").ClickAsync(new MouseEventArgs());
            testComponent.ToggledEvents.Should().HaveCount(1);

            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.ShowHierarchyColumn, false));
            comp.FindAll("tbody tr button.mud-icon-button").Should().BeEmpty();

            await comp.InvokeAsync(() => dataGrid.Instance.ToggleHierarchyVisibilityAsync(dataGrid.Instance.Items.First()));
            testComponent.ToggledEvents.Should().HaveCount(1);
        }

        [Test]
        public async Task DataGridFilterIcons()
        {
            var comp = Context.Render<DataGridFilterIconsTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterIconsTest.Model>>();

            dataGrid.Instance.SortIcon.Should().Be("test_grid_sort_icon");
            dataGrid.Instance.FilterIconEmpty.Should().Be("test_grid_filter_empty_icon");
            dataGrid.Instance.FilterIconFilled.Should().Be("test_grid_filter_filled_icon");
            dataGrid.Instance.FilterIconClear.Should().Be("test_grid_filter_clear_icon");
            dataGrid.Instance.ColumnOptionsIcon.Should().Be("test_grid_column_options_icon");

            await comp.WaitForAssertionAsync(() =>
            {
                comp.Markup.Should().Contain("test_grid_sort_icon");
                comp.Markup.Should().Contain("test_grid_filter_empty_icon");
                comp.Markup.Should().Contain("test_grid_column_options_icon");
            });

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.FilterMode, DataGridFilterMode.ColumnFilterMenu));

            await comp.WaitForAssertionAsync(() =>
            {
                comp.Markup.Should().Contain("test_grid_filter_empty_icon");
            });

            // Check filter buttons when filter applied
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.FilterMode, DataGridFilterMode.Simple));
            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(new FilterDefinition<DataGridFilterIconsTest.Model>
            {
                Column = dataGrid.Instance.RenderedColumns.First(),
                Operator = FilterOperator.String.Contains,
                Value = "Sam"
            }));

            await comp.WaitForAssertionAsync(() =>
            {
                comp.Markup.Should().Contain("test_grid_filter_filled_icon");
            });

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.FilterMode, DataGridFilterMode.ColumnFilterMenu));

            await comp.WaitForAssertionAsync(() =>
            {
                comp.Markup.Should().Contain("test_grid_filter_filled_icon");
            });

            // Check filter buttons when FilterMode is ColumnFilterRow
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.FilterMode, DataGridFilterMode.ColumnFilterRow));

            await comp.WaitForAssertionAsync(() =>
            {
                comp.Markup.Should().Contain("test_grid_filter_filled_icon");
                comp.Markup.Should().Contain("test_grid_filter_clear_icon");
            });
        }

        [Test]
        public async Task DataGridFilterTemplateUsesContextFilterIcon()
        {
            var comp = Context.Render<DataGridFilterIconsTest>(parameters =>
                parameters.Add(x => x.FilterMode, DataGridFilterMode.ColumnFilterRow));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterIconsTest.Model>>();

            MudIconButton CustomFilterButton() =>
                comp.FindComponents<MudIconButton>()
                    .First(x => x.Markup.Contains("custom-filter-template-button"))
                    .Instance;

            CustomFilterButton().Icon.Should().Be("test_grid_filter_empty_icon");

            await comp.InvokeAsync(() => dataGrid.Instance.AddFilterAsync(new FilterDefinition<DataGridFilterIconsTest.Model>
            {
                Column = dataGrid.Instance.RenderedColumns.First(),
                Operator = FilterOperator.String.Contains,
                Value = "Sam"
            }));

            await comp.WaitForAssertionAsync(() =>
                CustomFilterButton().Icon.Should().Be("test_grid_filter_filled_icon"));
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public async Task DataGrid_DenseColumnsPanel(bool dense)
        {
            var comp = Context.Render<DataGridColumnsPanelTest>(parameters =>
                parameters.Add(x => x.Dense, dense));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridColumnsPanelTest.Model>>();

            var buttons = comp.FindAll("button.mud-button-root.mud-icon-button.mud-ripple.mud-ripple-icon");
            await buttons[0].ClickAsync();

            var menuItem = comp.Find(".mud-menu-item");
            await menuItem.ClickAsync();

            await comp.WaitForAssertionAsync(() =>
            {
                var popovers = comp.FindAll(".mud-popover.mud-data-grid-columns-panel");
                popovers.Count.Should().Be(1);
                var columnsPanel = popovers[0];

                if (dense)
                {
                    columnsPanel.ClassList.Should().Contain("mud-data-grid-columns-panel-dense");
                    comp.FindAll(".mud-data-grid-columns-panel-dense").Should().HaveCount(1);
                }
                else
                {
                    columnsPanel.ClassList.Should().NotContain("mud-data-grid-columns-panel-dense");
                    comp.FindAll(".mud-data-grid-columns-panel-dense").Should().BeEmpty();
                }
            });
        }

        /// <summary>
        /// Columns panel drag handles have an accessible name (#13979).
        /// </summary>
        [Test]
        public async Task DataGrid_ColumnsPanelDragHandles_HaveAccessibleName()
        {
            var comp = Context.Render<DataGridColumnsPanelTest>();

            // Open the settings menu and show the columns panel
            await comp.Find(".mud-table-toolbar .mud-menu button").ClickAsync();
            await comp.Find(".mud-menu-item").ClickAsync();

            await comp.WaitForAssertionAsync(() =>
            {
                var dragHandles = comp.FindAll(".mud-data-grid-columns-panel button.drag-icon-options");
                dragHandles.Should().HaveCount(3);
                dragHandles.Should().AllSatisfy(handle => handle.GetAttribute("aria-label").Should().Be("Reorder column"));
            });
        }

        #region Selection Cleanup Tests (ObservableCollection)

        /// <summary>
        /// The grid tracks only its current Items collection, so a replaced collection no longer holds the grid or reaches its selection (found while triaging #10173).
        /// </summary>
        [Test]
        public async Task DataGrid_ItemsReplaced_StopsTrackingOldCollection()
        {
            var first = new SubscriberCountingCollection<string> { "Espresso", "Latte" };
            var second = new SubscriberCountingCollection<string> { "Mocha" };
            var comp = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.Items, first));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Items, second));
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Items, first));

            first.Subscribers.Should().Be(1);
            second.Subscribers.Should().Be(0);
        }

        /// <summary>
        /// A disposed grid stops tracking its Items collection, so a collection that outlives the grid doesn't keep it alive (found while triaging #10173).
        /// </summary>
        [Test]
        public async Task DataGrid_Disposed_StopsTrackingItemsCollection()
        {
            var items = new SubscriberCountingCollection<string> { "Espresso", "Latte" };
            Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.Items, items));

            await Context.DisposeComponentsAsync();

            items.Subscribers.Should().Be(0);
        }

        /// <summary>
        /// A disposed grid ignores later changes to its collection, so removing a selected item neither throws nor reaches the grid's selection callback.
        /// </summary>
        [Test]
        public async Task DataGrid_Disposed_IgnoresLaterCollectionChanges()
        {
            var items = new ObservableCollection<string> { "Espresso", "Latte" };
            var selectionChanges = 0;
            Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.Items, items)
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectedItems, new HashSet<string> { "Espresso" })
                .Add(x => x.SelectedItemsChanged, _ => selectionChanges++));

            await Context.DisposeComponentsAsync();
            var remove = () => items.Remove("Espresso");

            remove.Should().NotThrow();
            selectionChanges.Should().Be(0);
        }

        /// <summary>
        /// A list that counts its CollectionChanged subscribers.
        /// </summary>
        private sealed class SubscriberCountingCollection<T> : List<T>, INotifyCollectionChanged
        {
            public int Subscribers { get; private set; }

            public event NotifyCollectionChangedEventHandler CollectionChanged
            {
                add => Subscribers++;
                remove => Subscribers--;
            }
        }

        [Test]
        public async Task DataGrid_SelectedItems_ShouldUpdateWhenSingleItemRemoved()
        {
            var comp = Context.Render<DataGridSelectionCleanupTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSelectionCleanupTest.Model>>();
            var testComponent = comp.Instance;

            await comp.WaitForAssertionAsync(() =>
                dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(4));
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);

            var firstItem = testComponent.Items.First();
            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectedItemAsync(true, firstItem));

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(1);
                dataGrid.Instance.GetState(x => x.SelectedItems).Should().Contain(firstItem);
            });

            await comp.InvokeAsync(() => testComponent.RemoveItem(firstItem));

            await comp.WaitForAssertionAsync(() => dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0));
            await comp.WaitForAssertionAsync(() =>
                dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(3));
        }

        [Test]
        public async Task DataGrid_SelectedItems_ShouldUpdateWhenMultipleItemsRemoved()
        {
            var comp = Context.Render<DataGridSelectionCleanupTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSelectionCleanupTest.Model>>();
            var testComponent = comp.Instance;

            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectAllAsync(true));
            await comp.WaitForAssertionAsync(() => dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(4));

            var firstItem = testComponent.Items.First();
            var secondItem = testComponent.Items.Skip(1).First();

            await comp.InvokeAsync(() =>
            {
                testComponent.RemoveItem(firstItem);
                testComponent.RemoveItem(secondItem);
            });

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(2);
                dataGrid.Instance.GetState(x => x.SelectedItems).Should().NotContain(firstItem);
                dataGrid.Instance.GetState(x => x.SelectedItems).Should().NotContain(secondItem);
            });

            await comp.WaitForAssertionAsync(() =>
                dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(2));
        }

        [Test]
        public async Task DataGrid_SelectedItems_ShouldClearWhenCollectionCleared()
        {
            var comp = Context.Render<DataGridSelectionCleanupTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSelectionCleanupTest.Model>>();
            var testComponent = comp.Instance;

            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectAllAsync(true));
            await comp.WaitForAssertionAsync(() => dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(4));

            await comp.InvokeAsync(() => testComponent.ClearItems());

            await comp.WaitForAssertionAsync(() => dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0));
            await comp.WaitForAssertionAsync(() =>
                dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(0));
        }

        [Test]
        public async Task DataGrid_SelectedItem_ShouldUpdateWhenItemRemoved()
        {
            var comp = Context.Render<DataGridHierarchyCleanupTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyCleanupTest.Model>>();
            var testComponent = comp.Instance;

            var firstItem = testComponent.Items.First();
            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectedItemAsync(true, firstItem));

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(1);
                dataGrid.Instance.GetState(x => x.SelectedItems).Should().Contain(firstItem);
            });

            await comp.InvokeAsync(() => testComponent.RemoveItem(firstItem));

            await comp.WaitForAssertionAsync(() => dataGrid.Instance.GetState(x => x.SelectedItems).Should().BeEmpty());
            await comp.WaitForAssertionAsync(() => dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0));
        }

        [Test]
        public async Task DataGrid_SelectedItems_ShouldNotAffectNonSelectedItems()
        {
            var comp = Context.Render<DataGridSelectionCleanupTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSelectionCleanupTest.Model>>();
            var testComponent = comp.Instance;

            var firstItem = testComponent.Items.First();
            var secondItem = testComponent.Items.Skip(1).First();

            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectedItemAsync(true, firstItem));
            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectedItemAsync(true, secondItem));

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(2);
                dataGrid.Instance.GetState(x => x.SelectedItems).Should().Contain(firstItem);
                dataGrid.Instance.GetState(x => x.SelectedItems).Should().Contain(secondItem);
            });

            var thirdItem = testComponent.Items.Skip(2).First();
            await comp.InvokeAsync(() => testComponent.RemoveItem(thirdItem));

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(2);
                dataGrid.Instance.GetState(x => x.SelectedItems).Should().Contain(firstItem);
                dataGrid.Instance.GetState(x => x.SelectedItems).Should().Contain(secondItem);
            });

            await comp.WaitForAssertionAsync(() =>
                dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(3));
        }

        [Test]
        public async Task DataGrid_SelectedItem_ShouldNotReferenceRemovedItem_WhenMultipleItemsSelectedAndOneRemoved()
        {
            var comp = Context.Render<DataGridSelectionCleanupTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSelectionCleanupTest.Model>>();
            var testComponent = comp.Instance;

            var firstItem = testComponent.Items.First();
            var secondItem = testComponent.Items.Skip(1).First();

            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectedItemAsync(true, firstItem));
            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectedItemAsync(true, secondItem));

            await comp.WaitForAssertionAsync(() => dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(2));

            await comp.InvokeAsync(() => testComponent.RemoveItem(secondItem));

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(1);
                dataGrid.Instance.GetState(x => x.SelectedItems).Should().Contain(firstItem);
                dataGrid.Instance.GetState(x => x.SelectedItems).Should().NotContain(secondItem);
            });

            // SelectedItem must never reference a removed item.
            // It should either be null or point to an item still in the Items collection.
            await comp.WaitForAssertionAsync(() =>
            {
                var selectedItem = dataGrid.Instance.GetState(x => x.SelectedItem);
                if (selectedItem != null)
                {
                    testComponent.Items.Should().Contain(selectedItem,
                        "SelectedItem must reference an item still in the collection");
                }
            });
        }

        [Test]
        public async Task DataGrid_SelectedItems_ShouldKeepRemainingSelectionsWhenOneRemoved()
        {
            var comp = Context.Render<DataGridSelectionCleanupTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSelectionCleanupTest.Model>>();
            var testComponent = comp.Instance;

            // Select 3 items (not using SelectAll)
            var firstItem = testComponent.Items.ElementAt(0);
            var secondItem = testComponent.Items.ElementAt(1);
            var thirdItem = testComponent.Items.ElementAt(2);

            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectedItemAsync(true, firstItem));
            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectedItemAsync(true, secondItem));
            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectedItemAsync(true, thirdItem));

            await comp.WaitForAssertionAsync(() => dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(3));

            await comp.InvokeAsync(() => testComponent.RemoveItem(secondItem));

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(2);
                dataGrid.Instance.GetState(x => x.SelectedItems).Should().Contain(firstItem);
                dataGrid.Instance.GetState(x => x.SelectedItems).Should().Contain(thirdItem);
                dataGrid.Instance.GetState(x => x.SelectedItems).Should().NotContain(secondItem);
            });

            await comp.WaitForAssertionAsync(() =>
                dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(3));
        }

        /// <summary>
        /// Moving a selected row within the collection keeps it selected and raises no selection change.
        /// </summary>
        [Test]
        public async Task DataGrid_Selection_ShouldStayWhenSelectedItemMoved([Values] bool multiSelection)
        {
            var items = new ObservableCollection<string> { "Espresso", "Latte", "Mocha" };
            var selectionChanges = 0;
            var dataGrid = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.Items, items)
                .Add(x => x.MultiSelection, multiSelection)
                .Add(x => x.SelectedItemChanged, _ => selectionChanges++)
                .Add(x => x.SelectedItemsChanged, _ => selectionChanges++));
            await dataGrid.InvokeAsync(() => dataGrid.Instance.SetSelectedItemAsync("Latte"));
            selectionChanges = 0;

            await dataGrid.InvokeAsync(() => items.Move(1, 0));

            dataGrid.Instance.Selection.Should().Equal("Latte");
            dataGrid.Instance.GetState(x => x.SelectedItem).Should().Be("Latte");
            selectionChanges.Should().Be(0);
        }

        #endregion

        #region Selection Cleanup Tests (List)

        [Test]
        public async Task DataGrid_SelectedItems_ShouldUpdateWhenItemRemovedFromList()
        {
            var comp = Context.Render<DataGridSelectionCleanupListTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSelectionCleanupListTest.Model>>();
            var testComponent = comp.Instance;

            await comp.WaitForAssertionAsync(() =>
                dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(4));
            dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0);

            var firstItem = testComponent.Items.First();
            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectedItemAsync(true, firstItem));

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(1);
                dataGrid.Instance.GetState(x => x.SelectedItems).Should().Contain(firstItem);
            });

            // Remove item by reassigning the Items list (not ObservableCollection)
            await comp.InvokeAsync(() => testComponent.RemoveItem(firstItem));

            await comp.WaitForAssertionAsync(() => dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0));
            await comp.WaitForAssertionAsync(() =>
                dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(3));
        }

        [Test]
        public async Task DataGrid_SelectedItems_ShouldClearWhenListCleared()
        {
            var comp = Context.Render<DataGridSelectionCleanupListTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSelectionCleanupListTest.Model>>();
            var testComponent = comp.Instance;

            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectAllAsync(true));
            await comp.WaitForAssertionAsync(() => dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(4));

            // Clear by reassigning to empty list
            await comp.InvokeAsync(() => testComponent.ClearItems());

            await comp.WaitForAssertionAsync(() => dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0));
            await comp.WaitForAssertionAsync(() =>
                dataGrid.FindAll(".mud-table-body .mud-table-row").Count.Should().Be(0));
        }

        [Test]
        public async Task DataGrid_SelectedItem_ShouldUpdateWhenItemRemovedFromList()
        {
            var comp = Context.Render<DataGridSelectionCleanupListTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSelectionCleanupListTest.Model>>();
            var testComponent = comp.Instance;

            var firstItem = testComponent.Items.First();
            await comp.InvokeAsync(() => dataGrid.Instance.SetSelectedItemAsync(true, firstItem));

            await comp.WaitForAssertionAsync(() =>
            {
                dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(1);
                dataGrid.Instance.GetState(x => x.SelectedItems).Should().Contain(firstItem);
            });

            // Remove by reassigning filtered list
            await comp.InvokeAsync(() => testComponent.RemoveItem(firstItem));

            await comp.WaitForAssertionAsync(() => dataGrid.Instance.GetState(x => x.SelectedItems).Should().BeEmpty());
            await comp.WaitForAssertionAsync(() => dataGrid.Instance.GetState(x => x.SelectedItems).Count.Should().Be(0));
        }

        /// <summary>
        /// An app that passes new items and a new selection in the same render gets that selection, without the rows that are gone.
        /// </summary>
        [Test]
        public async Task DataGrid_SelectedItems_ShouldKeepSelectionPassedWithNewItems([Values] bool includesRemovedItem)
        {
            var selections = new List<HashSet<string>>();
            var comp = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.Items, ["Latte", "Mocha"])
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectedItems, ["Latte", "Mocha"])
                .Add(x => x.SelectedItemsChanged, selections.Add));

            // Mocha is still there, but the app doesn't select it anymore.
            HashSet<string> newSelection = includesRemovedItem ? ["New latte", "Latte"] : ["New latte"];
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Items, ["New latte", "Mocha"])
                .Add(x => x.SelectedItems, newSelection));

            selections.Should().ContainSingle().Which.Should().BeEquivalentTo("New latte");

            // A page with @bind-SelectedItems passes the reported set back.
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.SelectedItems, selections[0]));
            comp.Instance.Selection.Should().BeEquivalentTo("New latte");
        }

        /// <summary>
        /// An app that passes new items and no selection in the same render ends up with nothing selected.
        /// </summary>
        [Test]
        public async Task DataGrid_SelectedItems_ShouldClearWhenNullPassedWithNewItems()
        {
            var selections = new List<HashSet<string>>();
            var comp = Context.Render<MudDataGrid<string>>(parameters => parameters
                .Add(x => x.Items, ["Latte", "Mocha"])
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectedItems, ["Latte", "Mocha"])
                .Add(x => x.SelectedItemsChanged, selections.Add));

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Items, ["New latte", "Mocha"])
                .Add(x => x.SelectedItems, null));

            comp.Instance.Selection.Should().BeEmpty();
            selections.Should().ContainSingle().Which.Should().BeEmpty();
        }

        #endregion

        #region Hierarchy Cleanup Tests (ObservableCollection)

        [Test]
        public async Task DataGrid_OpenHierarchies_ShouldClearWhenExpandedItemRemovedFromObservableCollection()
        {
            var comp = Context.Render<DataGridHierarchyCleanupTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyCleanupTest.Model>>();
            var testComponent = comp.Instance;

            // Ira should be initially expanded
            var iraItem = testComponent.Items.First(x => x.Name == "Ira");

            await comp.WaitForAssertionAsync(() =>
                dataGrid.Instance._openHierarchies.Should().Contain(iraItem));

            // Remove the expanded item
            await comp.InvokeAsync(() => testComponent.RemoveItem(iraItem));

            await comp.WaitForAssertionAsync(() =>
                dataGrid.Instance._openHierarchies.Should().NotContain(iraItem));
        }

        [Test]
        public async Task DataGrid_OpenHierarchies_ShouldClearWhenManuallyExpandedItemRemovedFromObservableCollection()
        {
            var comp = Context.Render<DataGridHierarchyCleanupTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyCleanupTest.Model>>();
            var testComponent = comp.Instance;

            var samItem = testComponent.Items.First(x => x.Name == "Sam");

            // Manually expand Sam
            await comp.InvokeAsync(() => dataGrid.Instance.ToggleHierarchyVisibilityAsync(samItem));

            await comp.WaitForAssertionAsync(() =>
                dataGrid.Instance._openHierarchies.Should().Contain(samItem));

            // Remove Sam
            await comp.InvokeAsync(() => testComponent.RemoveItem(samItem));

            await comp.WaitForAssertionAsync(() =>
                dataGrid.Instance._openHierarchies.Should().NotContain(samItem));
        }

        [Test]
        public async Task DataGrid_OpenHierarchies_ShouldClearWhenObservableCollectionCleared()
        {
            var comp = Context.Render<DataGridHierarchyCleanupTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyCleanupTest.Model>>();
            var testComponent = comp.Instance;

            // Ira should be initially expanded
            await comp.WaitForAssertionAsync(() =>
                dataGrid.Instance._openHierarchies.Count.Should().BeGreaterThan(0));

            // Clear all items
            await comp.InvokeAsync(() => testComponent.ClearItems());

            await comp.WaitForAssertionAsync(() =>
                dataGrid.Instance._openHierarchies.Count.Should().Be(0));
        }

        /// <summary>
        /// Moving a row within the collection keeps it expanded or collapsed, as the user left it.
        /// </summary>
        [Test]
        public async Task DataGrid_OpenHierarchies_ShouldStayWhenItemMoved()
        {
            var comp = Context.Render<DataGridHierarchyCleanupTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyCleanupTest.Model>>();
            var items = comp.Instance.Items;
            var iraItem = items.First(x => x.Name == "Ira");

            await comp.InvokeAsync(() => items.Move(items.IndexOf(iraItem), 0));
            comp.FindAll("td").Select(x => x.TextContent).Should().Contain("Details for Ira");

            await comp.InvokeAsync(() => dataGrid.Instance.ToggleHierarchyVisibilityAsync(iraItem));
            await comp.InvokeAsync(() => items.Move(0, 2));
            comp.FindAll("td").Select(x => x.TextContent).Should().NotContain("Details for Ira");
        }

        #endregion

        #region Hierarchy Cleanup Tests (List)

        [Test]
        public async Task DataGrid_OpenHierarchies_ShouldClearWhenExpandedItemRemovedFromList()
        {
            var comp = Context.Render<DataGridHierarchyCleanupListTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyCleanupListTest.Model>>();
            var testComponent = comp.Instance;

            // Ira should be initially expanded
            var iraItem = testComponent.Items.First(x => x.Name == "Ira");

            await comp.WaitForAssertionAsync(() =>
                dataGrid.Instance._openHierarchies.Should().Contain(iraItem));

            // Remove the expanded item by reassigning the list
            await comp.InvokeAsync(() => testComponent.RemoveItem(iraItem));

            await comp.WaitForAssertionAsync(() =>
                dataGrid.Instance._openHierarchies.Should().NotContain(iraItem));
        }

        [Test]
        public async Task DataGrid_OpenHierarchies_ShouldClearWhenListCleared()
        {
            var comp = Context.Render<DataGridHierarchyCleanupListTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridHierarchyCleanupListTest.Model>>();
            var testComponent = comp.Instance;

            // Ira should be initially expanded
            await comp.WaitForAssertionAsync(() =>
                dataGrid.Instance._openHierarchies.Count.Should().BeGreaterThan(0));

            // Clear all items by reassigning to empty list
            await comp.InvokeAsync(() => testComponent.ClearItems());

            await comp.WaitForAssertionAsync(() =>
                dataGrid.Instance._openHierarchies.Count.Should().Be(0));
        }

        [Test]
        public async Task DataGridFilterDefinitionsPreloadTest()
        {
            var comp = Context.Render<DataGridFilterDefinitionsPreloadTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridFilterDefinitionsPreloadTest.Model>>();

            // Wait for the filter to be applied after OnAfterRenderAsync
            await comp.WaitForAssertionAsync(() =>
                dataGrid.Instance.FilterDefinitions.Count.Should().Be(1));

            // Check that the filter definition has the correct column and value
            var filterDef = dataGrid.Instance.FilterDefinitions.First();
            filterDef.Column.Should().NotBeNull("Filter definition should have a column reference");
            filterDef.Value.Should().Be("Sam", "Filter definition should have the correct value");

            // Get the Name column
            var nameColumn = dataGrid.Instance.GetColumnByPropertyName("Name");
            nameColumn.Should().NotBeNull("Name column should exist");

            // Verify that the filter's column matches the name column
            filterDef.Column.Should().BeSameAs(nameColumn, "Filter definition's column should be the same instance as the Name column");

            // Access FilterContext to verify it picks up the existing filter
            var filterContext = nameColumn!.FilterContext;
            filterContext.Should().NotBeNull("FilterContext should not be null");
            filterContext.FilterDefinition.Should().NotBeNull("FilterContext.FilterDefinition should not be null");

            // This is the key test - the FilterContext should have found the existing filter definition
            filterContext.FilterDefinition.Should().BeSameAs(filterDef, "FilterContext should reference the same filter definition that was added");
            filterContext.FilterDefinition!.Value.Should().Be("Sam", "FilterContext's filter definition should have the correct value");
            filterContext.FilterDefinition.Operator.Should().Be(FilterOperator.String.Contains);
        }

        [Test]
        public async Task DataGridFilterDefinitionsPreloadColumnFilterRowTest()
        {
            var comp = Context.Render<DataGridPreloadFilterRowTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridPreloadFilterRowTest.Model>>();

            // Wait for the filter to be applied after OnAfterRenderAsync
            await comp.WaitForAssertionAsync(() =>
                dataGrid.Instance.FilterDefinitions.Count.Should().Be(1));

            // Check that the filter definition has the correct column and value
            var filterDef = dataGrid.Instance.FilterDefinitions.First();
            filterDef.Column.Should().NotBeNull("Filter definition should have a column reference");
            filterDef.Value.Should().Be("C", "Filter definition should have the correct value as reported in issue #8060");

            // Get the Name column
            var nameColumn = dataGrid.Instance.GetColumnByPropertyName("Name");
            nameColumn.Should().NotBeNull("Name column should exist");

            // Verify that the filter's column matches the name column
            filterDef.Column.Should().BeSameAs(nameColumn, "Filter definition's column should be the same instance as the Name column");

            // Access FilterContext to verify it picks up the existing filter - this is what was broken in #8060
            var filterContext = nameColumn!.FilterContext;
            filterContext.Should().NotBeNull("FilterContext should not be null");
            filterContext.FilterDefinition.Should().NotBeNull("FilterContext.FilterDefinition should not be null");

            // The key fix - the FilterContext should reference the programmatically added filter
            filterContext.FilterDefinition.Should().BeSameAs(filterDef, "FilterContext should reference the same filter definition that was added");
            filterContext.FilterDefinition!.Value.Should().Be("C", "FilterContext should show the filter value 'C' in the UI");
            filterContext.FilterDefinition.Operator.Should().Be(FilterOperator.String.Contains, "FilterContext should show the correct operator");

            // Verify the user can now modify the filter
            filterContext.FilterDefinition.Value = "A";
            filterContext.FilterDefinition.Value.Should().Be("A", "User should be able to modify the filter value");

            // Verify the filter can be removed
            await dataGrid.InvokeAsync(() => dataGrid.Instance.ClearFiltersAsync());
            dataGrid.Instance.FilterDefinitions.Count.Should().Be(0, "Filter should be removable");
        }

        [Test]
        public async Task DataGridTableAttributes_RendersAriaLabel()
        {
            var comp = Context.Render<DataGridCellTemplateTest>();
            var tableEl = comp.Find("table");
            tableEl.HasAttribute("aria-label").Should().BeFalse();

            var table = comp.FindComponent<MudDataGrid<DataGridCellTemplateTest.Model>>();
            await table.SetParametersAndRenderAsync(p => p.Add(x => x.TableAttributes, new Dictionary<string, object> { { "aria-label", "My Accessible Table" } }));

            tableEl = comp.Find("table");
            tableEl.GetAttribute("aria-label").Should().Be("My Accessible Table");
        }
        #endregion

        #region Inline Edit Tests

        [Test]
        public async Task DataGridInlineEdit_StartEditing_ShowsEditControls()
        {
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();

            // Initially, no row should be in edit mode - should have edit buttons, not commit/cancel
            var editButtons = dataGrid.FindAll(".edit-btn");
            editButtons.Count.Should().Be(3, because: "All three rows should have edit buttons");
            dataGrid.FindAll(".commit-btn").Count.Should().Be(0, because: "No row is being edited yet");
            dataGrid.FindAll(".cancel-btn").Count.Should().Be(0, because: "No row is being edited yet");

            // Start editing the first row
            await editButtons[0].ClickAsync();

            // Verify StartedEditingItem was called
            comp.Instance.StartedEditingItemCalled.Should().BeTrue();
            comp.Instance.LastEditedItem.Should().NotBeNull();
            comp.Instance.LastEditedItem!.Name.Should().Be("John");

            // The first row should now show commit/cancel buttons
            dataGrid.FindAll(".commit-btn").Count.Should().Be(1, because: "One row is being edited");
            dataGrid.FindAll(".cancel-btn").Count.Should().Be(1, because: "One row is being edited");

            // The editing row should have input fields
            var inputs = dataGrid.FindAll("tbody tr:first-child input");
            inputs.Count.Should().BeGreaterThan(0, because: "Edit mode should show input fields");
        }

        [Test]
        public async Task DataGridInlineEdit_CancelEditing_RestoresOriginalValues()
        {
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();

            // Start editing the first row
            await dataGrid.FindAll(".edit-btn")[0].ClickAsync();

            // Change the value in the input
            var nameInput = dataGrid.Find("tbody tr:first-child input");
            await nameInput.ChangeAsync("Modified Name");

            // Cancel editing
            await dataGrid.Find(".cancel-btn").ClickAsync();

            // Verify CanceledEditingItem was called
            comp.Instance.CanceledEditingItemCalled.Should().BeTrue();

            // The original value should be preserved
            comp.Instance.Items[0].Name.Should().Be("John", because: "Cancel should not persist changes");

            // Should be back to view mode
            dataGrid.FindAll(".commit-btn").Count.Should().Be(0);
            dataGrid.FindAll(".cancel-btn").Count.Should().Be(0);
            dataGrid.FindAll(".edit-btn").Count.Should().Be(3);
        }

        [Test]
        public async Task DataGridInlineEdit_CommitEditing_PersistsChanges()
        {
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();

            // Start editing the first row
            await dataGrid.FindAll(".edit-btn")[0].ClickAsync();

            // Change the name value
            var nameInput = dataGrid.Find("tbody tr:first-child input");
            await nameInput.ChangeAsync("Modified Name");

            // Commit the changes
            await dataGrid.Find(".commit-btn").ClickAsync();

            // Verify callbacks were called
            comp.Instance.CommittedItemChangesCalled.Should().BeTrue();
            comp.Instance.CommittedItemChangedCalled.Should().BeTrue();
            comp.Instance.EditedNameWhenCommittedItemChanges.Should().Be("Modified Name");
            comp.Instance.SourceNameWhenCommittedItemChanged.Should().Be("Modified Name");

            // The source item should now have the new value
            comp.Instance.Items[0].Name.Should().Be("Modified Name");

            // Should be back to view mode
            dataGrid.FindAll(".commit-btn").Count.Should().Be(0);
            dataGrid.FindAll(".cancel-btn").Count.Should().Be(0);
        }

        [Test]
        public async Task DataGridInlineEdit_CommittedItemChangesKeepOpen_StaysInEditMode()
        {
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();

            // Configure to keep form open on commit
            comp.Instance.NextCommitAction = DataGridEditFormAction.KeepOpen;

            // Start editing the first row
            await dataGrid.FindAll(".edit-btn")[0].ClickAsync();

            // Change the name value
            var nameInput = dataGrid.Find("tbody tr:first-child input");
            await nameInput.ChangeAsync("Modified Name");

            // Try to commit - should stay open due to KeepOpen action
            await dataGrid.Find(".commit-btn").ClickAsync();

            // Verify CommittedItemChanges was called but not CommittedItemChanged
            comp.Instance.CommittedItemChangesCalled.Should().BeTrue();
            comp.Instance.CommittedItemChangedCalled.Should().BeFalse(because: "KeepOpen should prevent final commit");

            // Should still be in edit mode
            dataGrid.FindAll(".commit-btn").Count.Should().Be(1);
            dataGrid.FindAll(".cancel-btn").Count.Should().Be(1);

            // The source item should NOT have the new value yet
            comp.Instance.Items[0].Name.Should().Be("John");
        }

        [Test]
        public async Task DataGridInlineEdit_ValidationFailure_KeepsEditMode()
        {
            var comp = Context.Render<DataGridInlineEditValidationTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditValidationTest.Model>>();

            // Start editing the first row
            await dataGrid.FindAll(".edit-btn")[0].ClickAsync();

            // Clear the name to trigger validation failure
            var nameInput = dataGrid.Find("tbody tr:first-child input");
            await nameInput.ChangeAsync("");

            // Try to commit - should stay open due to validation failure
            await dataGrid.Find(".commit-btn").ClickAsync();

            comp.Instance.CommitAttempts.Should().Be(1);

            // Should still be in edit mode
            dataGrid.FindAll(".commit-btn").Count.Should().Be(1);
            dataGrid.FindAll(".cancel-btn").Count.Should().Be(1);

            // Source item should be unchanged
            comp.Instance.Items[0].Name.Should().Be("John");
        }

        [Test]
        public async Task DataGridInlineEdit_ValidationFailure_ThenSuccess_CommitsChanges()
        {
            var comp = Context.Render<DataGridInlineEditValidationTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditValidationTest.Model>>();

            // Start editing the first row
            await dataGrid.FindAll(".edit-btn")[0].ClickAsync();

            // Clear the name to trigger validation failure
            var nameInput = dataGrid.Find("tbody tr:first-child input");
            await nameInput.ChangeAsync("");

            // Try to commit - should stay open due to validation failure
            await dataGrid.Find(".commit-btn").ClickAsync();
            comp.Instance.CommitAttempts.Should().Be(1);

            // Fix the validation error
            nameInput = dataGrid.Find("tbody tr:first-child input");
            await nameInput.ChangeAsync("Valid Name");

            // Commit again - should succeed now
            await dataGrid.Find(".commit-btn").ClickAsync();
            comp.Instance.CommitAttempts.Should().Be(2);

            // Should be back to view mode
            dataGrid.FindAll(".commit-btn").Count.Should().Be(0);
            dataGrid.FindAll(".cancel-btn").Count.Should().Be(0);

            // Source item should have the new value
            comp.Instance.Items[0].Name.Should().Be("Valid Name");
        }

        [Test]
        public async Task DataGridInlineEdit_RequiredEditor_BlocksCommitWithoutCallback()
        {
            var comp = Context.Render<DataGridInlineRequiredTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineRequiredTest.Model>>();

            await dataGrid.FindAll(".edit-btn")[0].ClickAsync();

            // Clear the Required editor.
            // Nothing else guards the commit, so the editor has to.
            await dataGrid.Find("tbody tr:first-child input").ChangeAsync("");
            await dataGrid.Find(".commit-btn").ClickAsync();

            dataGrid.FindAll(".commit-btn").Count.Should().Be(1, because: "an invalid row stays in edit mode");
            comp.Instance.CommittedItems.Should().BeEmpty();
            comp.Instance.Items[0].Name.Should().Be("John");
        }

        [Test]
        public async Task DataGridInlineEdit_RequiredEditor_CommitsOnceValid()
        {
            var comp = Context.Render<DataGridInlineRequiredTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineRequiredTest.Model>>();

            await dataGrid.FindAll(".edit-btn")[0].ClickAsync();
            await dataGrid.Find("tbody tr:first-child input").ChangeAsync("");
            await dataGrid.Find(".commit-btn").ClickAsync();

            await dataGrid.Find("tbody tr:first-child input").ChangeAsync("Ada");
            await dataGrid.Find(".commit-btn").ClickAsync();

            dataGrid.FindAll(".commit-btn").Count.Should().Be(0);
            comp.Instance.CommittedItems.Should().ContainSingle().Which.Should().Be("Ada");
            comp.Instance.Items[0].Name.Should().Be("Ada");
        }

        [Test]
        public async Task DataGridInlineEdit_OuterFormError_DoesNotBlockCommit()
        {
            var comp = Context.Render<DataGridInlineRowScopeTest>(parameters => parameters
                .Add(x => x.OuterField, true));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineRowScopeTest.Model>>();

            await dataGrid.FindAll(".edit-btn")[0].ClickAsync();
            await dataGrid.Find("tbody tr:first-child input").ChangeAsync("Ada");
            await dataGrid.Find(".commit-btn").ClickAsync();

            dataGrid.FindAll(".commit-btn").Count.Should().Be(0, because: "the unrelated required field is not part of the edited row");
            comp.Instance.CommittedItems.Should().ContainSingle().Which.Should().Be("Ada");
            comp.Instance.Items[0].Name.Should().Be("Ada");
        }

        [Test]
        public async Task DataGridInlineEdit_OtherRowError_DoesNotBlockCommit()
        {
            var comp = Context.Render<DataGridInlineRowScopeTest>(parameters => parameters
                .Add(x => x.CellField, true));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineRowScopeTest.Model>>();

            await dataGrid.FindAll(".edit-btn")[0].ClickAsync();
            await dataGrid.Find("tbody tr:first-child input").ChangeAsync("Ada");
            await dataGrid.Find(".commit-btn").ClickAsync();

            dataGrid.FindAll(".commit-btn").Count.Should().Be(0, because: "the second row's empty required cell belongs to another row");
            comp.Instance.CommittedItems.Should().ContainSingle().Which.Should().Be("Ada");
            comp.Instance.Items[0].Name.Should().Be("Ada");
        }

        [Test]
        public async Task DataGridInlineEdit_Editors_AreStillTrackedByOuterForm()
        {
            var comp = Context.Render<DataGridInlineRowScopeTest>(parameters => parameters
                .Add(x => x.OuterField, true));
            var form = comp.FindComponent<MudForm>().Instance;
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineRowScopeTest.Model>>();

            await dataGrid.FindAll(".edit-btn")[0].ClickAsync();
            form.IsTouched.Should().BeFalse();

            await dataGrid.Find("tbody tr:first-child input").ChangeAsync("Ada");

            form.IsTouched.Should().BeTrue(because: "scoping the commit does not detach the editors from the form they are bound to");
        }

        [Test]
        public async Task DataGridInlineEdit_NullValidator_StillValidatesRow()
        {
            var comp = Context.Render<DataGridInlineRowScopeTest>(parameters => parameters
                .Add(x => x.NullValidator, true));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineRowScopeTest.Model>>();

            await dataGrid.FindAll(".edit-btn")[0].ClickAsync();
            await dataGrid.Find("tbody tr:first-child input").ChangeAsync("");
            await dataGrid.Find(".commit-btn").ClickAsync();

            dataGrid.FindAll(".commit-btn").Count.Should().Be(1, because: "the row's own editors gate the commit even when the grid has no validator to forward to");

            await dataGrid.Find("tbody tr:first-child input").ChangeAsync("Ada");
            await dataGrid.Find(".commit-btn").ClickAsync();

            dataGrid.FindAll(".commit-btn").Count.Should().Be(0);
            comp.Instance.Items[0].Name.Should().Be("Ada");
        }

        [Test]
        public async Task DataGridInlineEdit_ValidatorSwappedDuringEdit_EditorLeavesOldFormOnClose()
        {
            var comp = Context.Render<DataGridInlineRowScopeTest>(parameters => parameters
                .Add(x => x.OuterField, true));
            var form = comp.FindComponent<MudForm>().Instance;
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineRowScopeTest.Model>>();

            // Satisfy the outer form's own field so the editor is the only possible source of errors.
            await comp.Find(".outer-field input").ChangeAsync("filled");

            await dataGrid.FindAll(".edit-btn")[0].ClickAsync();
            await dataGrid.Find("tbody tr:first-child input").ChangeAsync("");

            // The invalid editor registered with the outer form, then the grid is handed a different validator before the edit closes.
            await comp.InvokeAsync(comp.Instance.UnbindOuterForm);
            await dataGrid.Find(".cancel-btn").ClickAsync();

            // Removal must reach the validator the editor registered with, or the outer form stays invalid forever.
            await comp.InvokeAsync(form.ValidateAsync);
            form.IsValid.Should().BeTrue(because: "the editor left the form it registered with even though the grid's validator changed");
        }

        [Test]
        public async Task DataGridInlineEdit_ValidatorSwappedDuringEdit_StillBlocksInvalidCommit()
        {
            var comp = Context.Render<DataGridInlineRowScopeTest>(parameters => parameters
                .Add(x => x.OuterField, true));
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineRowScopeTest.Model>>();

            await dataGrid.FindAll(".edit-btn")[0].ClickAsync();
            await dataGrid.Find("tbody tr:first-child input").ChangeAsync("");

            // The editors registered with the outer form, and the grid is handed a different validator mid-edit.
            await comp.InvokeAsync(comp.Instance.UnbindOuterForm);
            await dataGrid.Find(".commit-btn").ClickAsync();

            dataGrid.FindAll(".commit-btn").Count.Should().Be(1, because: "the editors gate the commit no matter which validator the grid holds");
            comp.Instance.CommittedItems.Should().BeEmpty();
            comp.Instance.Items[0].Name.Should().Be("John");
        }

        [Test]
        public async Task DataGridInlineEdit_IsEditingProperty_ReflectsEditState()
        {
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();

            // Initially no item is being edited
            dataGrid.Instance.IsEditingItem(comp.Instance.Items[0]).Should().BeFalse();
            dataGrid.Instance.IsEditingItem(comp.Instance.Items[1]).Should().BeFalse();

            // Start editing the first row
            await dataGrid.FindAll(".edit-btn")[0].ClickAsync();

            // First item should be in edit mode
            dataGrid.Instance.IsEditingItem(comp.Instance.Items[0]).Should().BeTrue();
            dataGrid.Instance.IsEditingItem(comp.Instance.Items[1]).Should().BeFalse();

            // Cancel editing
            await dataGrid.Find(".cancel-btn").ClickAsync();

            // No item should be in edit mode
            dataGrid.Instance.IsEditingItem(comp.Instance.Items[0]).Should().BeFalse();
            dataGrid.Instance.IsEditingItem(comp.Instance.Items[1]).Should().BeFalse();
        }

        [Test]
        public async Task DataGridInlineEdit_OnlyEditedRowShowsInputs()
        {
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();

            // Start editing the second row
            await dataGrid.FindAll(".edit-btn")[1].ClickAsync();

            // Get all rows
            var rows = dataGrid.FindAll("tbody tr.mud-table-row");
            rows.Count.Should().Be(3);

            // First row should NOT have inputs (not being edited)
            var firstRowInputs = rows[0].QuerySelectorAll("input");
            firstRowInputs.Length.Should().Be(0, because: "First row is not being edited");

            // Second row SHOULD have inputs (being edited)
            var secondRowInputs = rows[1].QuerySelectorAll("input");
            secondRowInputs.Length.Should().BeGreaterThan(0, because: "Second row is being edited");

            // Third row should NOT have inputs (not being edited)
            var thirdRowInputs = rows[2].QuerySelectorAll("input");
            thirdRowInputs.Length.Should().Be(0, because: "Third row is not being edited");
        }

        [Test]
        public async Task DataGridInlineEdit_CommitInlineEditAsync_DirectCall()
        {
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();

            // Start editing the first row via the API
            await dataGrid.InvokeAsync(() => dataGrid.Instance.SetEditingItemAsync(comp.Instance.Items[0]));

            // Verify we're in edit mode
            dataGrid.Instance.IsEditingItem(comp.Instance.Items[0]).Should().BeTrue();

            // Modify the editing copy through the internal API (simulating user input)
            // Then commit via the public API
            await dataGrid.InvokeAsync(() => dataGrid.Instance.CommitInlineEditAsync());

            // Should be back to view mode
            dataGrid.Instance.IsEditingItem(comp.Instance.Items[0]).Should().BeFalse();
            comp.Instance.CommittedItemChangesCalled.Should().BeTrue();
            comp.Instance.CommittedItemChangedCalled.Should().BeTrue();
        }

        [Test]
        public async Task DataGridInlineEdit_CancelEditingItemAsync_DirectCall()
        {
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();

            // Start editing the first row via the API
            await dataGrid.InvokeAsync(() => dataGrid.Instance.SetEditingItemAsync(comp.Instance.Items[0]));

            // Verify we're in edit mode
            dataGrid.Instance.IsEditingItem(comp.Instance.Items[0]).Should().BeTrue();

            // Cancel via the public API
            await dataGrid.InvokeAsync(() => dataGrid.Instance.CancelEditingItemAsync());

            // Should be back to view mode
            dataGrid.Instance.IsEditingItem(comp.Instance.Items[0]).Should().BeFalse();
            comp.Instance.CanceledEditingItemCalled.Should().BeTrue();
        }

        /// <summary>
        /// An inline save that finishes while another row is being edited updates its own row and leaves the other edit open.
        /// </summary>
        [Test]
        public async Task DataGridInlineEdit_EditAnotherRowWhileSaving_KeepsNewEdit()
        {
            var saving = new TaskCompletionSource<DataGridEditFormAction>(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();

            await comp.FindAll(".edit-btn")[0].ClickAsync();
            await comp.Find("tbody input").ChangeAsync("Jane");
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.CommittedItemChanges, _ => saving.Task));
            var save = comp.Find(".commit-btn").ClickAsync();
            await comp.Find(".edit-btn").ClickAsync();
            await comp.Find("tbody input").ChangeAsync("Joan");
            saving.SetResult(DataGridEditFormAction.Close);
            await save;

            comp.Instance.Items[0].Name.Should().Be("Jane");
            dataGrid.Instance.IsEditingItem(comp.Instance.Items[1]).Should().BeTrue();
            comp.Find("tbody input").GetAttribute("value").Should().Be("Joan");
        }

        /// <summary>
        /// An inline save closes its row even when a click on that row started the edit again while it was being saved.
        /// </summary>
        [Test]
        public async Task DataGridInlineEdit_EditSameRowAgainWhileSaving_ClosesRow()
        {
            var saving = new TaskCompletionSource<DataGridEditFormAction>(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();

            await comp.FindAll(".edit-btn")[0].ClickAsync();
            await comp.Find("tbody input").ChangeAsync("Jane");
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.CommittedItemChanges, _ => saving.Task));
            var save = comp.Find(".commit-btn").ClickAsync();
            await dataGrid.InvokeAsync(() => dataGrid.Instance.SetEditingItemAsync(comp.Instance.Items[0]));
            saving.SetResult(DataGridEditFormAction.Close);
            await save;

            comp.Instance.Items[0].Name.Should().Be("Jane");
            comp.FindAll("tbody input").Should().BeEmpty();
        }

        /// <summary>
        /// An inline save closes its row when the callback put the saved copy in the list and a click started editing that copy.
        /// </summary>
        [Test]
        public async Task DataGridInlineEdit_EditSavedCopyWhileSaving_ClosesRow()
        {
            var saving = new TaskCompletionSource<DataGridEditFormAction>(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();

            await comp.FindAll(".edit-btn")[0].ClickAsync();
            await comp.Find("tbody input").ChangeAsync("Jane");
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.CommittedItemChanges, item =>
            {
                comp.Instance.Items[0] = item;
                return saving.Task;
            }));
            var save = comp.Find(".commit-btn").ClickAsync();
            await dataGrid.InvokeAsync(() => dataGrid.Instance.SetEditingItemAsync(comp.Instance.Items[0]));
            saving.SetResult(DataGridEditFormAction.Close);
            await save;

            comp.FindAll("tbody input").Should().BeEmpty();
        }

        /// <summary>
        /// An inline save ends its edit when the edit mode changes while it is being saved, so the row isn't still being edited once inline editing is back.
        /// </summary>
        [Test]
        public async Task DataGridInlineEdit_EditModeChangedWhileSaving_EndsEdit()
        {
            var saving = new TaskCompletionSource<DataGridEditFormAction>(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();

            await comp.FindAll(".edit-btn")[0].ClickAsync();
            await comp.Find("tbody input").ChangeAsync("Jane");
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.CommittedItemChanges, _ => saving.Task));
            var save = comp.Find(".commit-btn").ClickAsync();
            // The component's own callback would render it and set the edit mode back to inline before the save ends.
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.EditMode, null)
                .Add(x => x.CommittedItemChanged, _ => { }));
            saving.SetResult(DataGridEditFormAction.Close);
            await save;
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.EditMode, DataGridEditMode.Inline));

            comp.Instance.Items[0].Name.Should().Be("Jane");
            comp.FindAll("tbody input").Should().BeEmpty();
        }

        /// <summary>
        /// Renders a grid where clicking a row starts an inline edit of a nested value.
        /// </summary>
        private IRenderedComponent<MudDataGrid<NestedOrder>> RenderNestedInlineGrid(NestedOrder order, Func<NestedOrder, Task<DataGridEditFormAction>> save, Func<string, Task<string>> validation = null)
        {
            return Context.Render<MudDataGrid<NestedOrder>>(parameters => parameters
                .Add(x => x.Items, [order])
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Inline)
                .Add(x => x.EditTrigger, DataGridEditTrigger.OnRowClick)
                .Add(x => x.CommittedItemChanges, save)
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<NestedOrder, string>>(0);
                    builder.AddAttribute(1, "Property", (Expression<Func<NestedOrder, string>>)(x => x.Customer.Name));
                    if (validation is not null)
                    {
                        builder.AddAttribute(2, "EditTemplate", (RenderFragment<CellContext<NestedOrder>>)(context => editor =>
                        {
                            editor.OpenComponent<MudTextField<string>>(0);
                            editor.AddAttribute(1, "Value", context.Item.Customer.Name);
                            editor.AddAttribute(2, "Validation", validation);
                            editor.CloseComponent();
                        }));
                    }

                    builder.CloseComponent();
                }));
        }

        /// <summary>
        /// Clicking Save again while an inline edit is being saved doesn't save it twice, and works again once that save failed or kept the row open.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public async Task DataGridInlineEdit_SaveAgainWhileSaving_SavesOnce(bool fails)
        {
            var saves = 0;
            var firstResult = new TaskCompletionSource<DataGridEditFormAction>(TaskCreationOptions.RunContinuationsAsynchronously);
            var order = new NestedOrder { Customer = new NestedCustomer { Name = "Alice" } };
            var comp = RenderNestedInlineGrid(order, _ =>
            {
                saves++;
                return saves == 1 ? firstResult.Task : Task.FromResult(DataGridEditFormAction.Close);
            });

            await comp.Find("tbody tr").ClickAsync();
            await comp.Find("tbody input").ChangeAsync("Alicia");
            var firstSave = comp.InvokeAsync(comp.Instance.CommitInlineEditAsync);
            await comp.InvokeAsync(comp.Instance.CommitInlineEditAsync);

            saves.Should().Be(1);

            if (fails)
            {
                firstResult.SetException(new InvalidOperationException("Offline"));
                await firstSave.Invoking(save => save).Should().ThrowAsync<InvalidOperationException>();
            }
            else
            {
                firstResult.SetResult(DataGridEditFormAction.KeepOpen);
                await firstSave;
            }

            order.Customer.Name.Should().Be("Alice");

            await comp.InvokeAsync(comp.Instance.CommitInlineEditAsync);

            saves.Should().Be(2);
            order.Customer.Name.Should().Be("Alicia");
        }

        /// <summary>
        /// Clicking Save twice while the row is still being validated saves it once.
        /// </summary>
        [Test]
        public async Task DataGridInlineEdit_SaveAgainWhileValidating_SavesOnce()
        {
            var saves = 0;
            var validation = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = RenderNestedInlineGrid(new NestedOrder { Customer = new NestedCustomer { Name = "Alice" } }, _ =>
            {
                saves++;
                return Task.FromResult(DataGridEditFormAction.Close);
            }, _ => validation.Task);

            await comp.Find("tbody tr").ClickAsync();
            var firstSave = comp.InvokeAsync(comp.Instance.CommitInlineEditAsync);
            var secondSave = comp.InvokeAsync(comp.Instance.CommitInlineEditAsync);
            validation.SetResult(null);
            await Task.WhenAll(firstSave, secondSave);

            saves.Should().Be(1);
        }

        /// <summary>
        /// Cancel while an inline edit is still being validated keeps it from being saved.
        /// </summary>
        [Test]
        public async Task DataGridInlineEdit_CancelWhileValidating_DoesNotSave()
        {
            var saves = 0;
            var validation = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = RenderNestedInlineGrid(new NestedOrder { Customer = new NestedCustomer { Name = "Alice" } }, _ =>
            {
                saves++;
                return Task.FromResult(DataGridEditFormAction.Close);
            }, _ => validation.Task);

            await comp.Find("tbody tr").ClickAsync();
            var save = comp.InvokeAsync(comp.Instance.CommitInlineEditAsync);
            await comp.InvokeAsync(comp.Instance.CancelEditingItemAsync);
            validation.SetResult(null);
            await save;

            saves.Should().Be(0);
        }

        /// <summary>
        /// Editing another row while an inline edit is still being validated doesn't stop that edit from being saved.
        /// </summary>
        [Test]
        public async Task DataGridInlineEdit_EditAnotherRowWhileValidating_Saves()
        {
            var saves = 0;
            var validation = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = RenderNestedInlineGrid(new NestedOrder { Customer = new NestedCustomer { Name = "Alice" } }, _ =>
            {
                saves++;
                return Task.FromResult(DataGridEditFormAction.Close);
            }, _ => validation.Task);

            await comp.Find("tbody tr").ClickAsync();
            var save = comp.InvokeAsync(comp.Instance.CommitInlineEditAsync);
            await comp.InvokeAsync(() => comp.Instance.SetEditingItemAsync(new NestedOrder { Customer = new NestedCustomer { Name = "Bob" } }));
            validation.SetResult(null);
            await save;

            saves.Should().Be(1);
        }

        /// <summary>
        /// Another row can be edited and saved while the first one is still being saved.
        /// </summary>
        [Test]
        public async Task DataGridInlineEdit_SaveAnotherRowWhileSaving_SavesBoth()
        {
            var result = new TaskCompletionSource<DataGridEditFormAction>(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();

            await comp.FindAll(".edit-btn")[0].ClickAsync();
            await comp.Find("tbody input").ChangeAsync("Jane");
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.CommittedItemChanges, _ => result.Task));
            var firstSave = dataGrid.InvokeAsync(dataGrid.Instance.CommitInlineEditAsync);
            await comp.Find(".edit-btn").ClickAsync();
            await comp.Find("tbody input").ChangeAsync("Joan");
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.CommittedItemChanges, _ => Task.FromResult(DataGridEditFormAction.Close)));
            await dataGrid.InvokeAsync(dataGrid.Instance.CommitInlineEditAsync);

            comp.Instance.Items[0].Name.Should().Be("John");
            comp.Instance.Items[1].Name.Should().Be("Joan");

            result.SetResult(DataGridEditFormAction.Close);
            await firstSave;

            comp.Instance.Items[0].Name.Should().Be("Jane");
        }

        private sealed record RowClickRow
        {
            public string Name { get; set; }

            public string City { get; set; } = "Oslo";
        }

        /// <summary>
        /// Renders a grid where clicking a row starts an inline edit.
        /// </summary>
        private IRenderedComponent<MudDataGrid<RowClickRow>> RenderRowClickGrid(RowClickRow[] rows, Action<RowClickRow> onStarted = null)
        {
            return Context.Render<MudDataGrid<RowClickRow>>(parameters => parameters
                .Add(x => x.Items, rows)
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Inline)
                .Add(x => x.EditTrigger, DataGridEditTrigger.OnRowClick)
                .Add(x => x.StartedEditingItem, row => onStarted?.Invoke(row))
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<RowClickRow, string>>(0);
                    builder.AddAttribute(1, "Property", (Expression<Func<RowClickRow, string>>)(row => row.Name));
                    builder.CloseComponent();
                    builder.OpenComponent<PropertyColumn<RowClickRow, string>>(2);
                    builder.AddAttribute(3, "Property", (Expression<Func<RowClickRow, string>>)(row => row.City));
                    builder.CloseComponent();
                }));
        }

        /// <summary>
        /// With the row click trigger, a click inside the row being edited keeps what was typed, and a click on another row moves the edit there.
        /// </summary>
        [Test]
        public async Task DataGridInlineEdit_ClickInsideEditedRow_KeepsTypedValue()
        {
            var started = new List<string>();
            var comp = RenderRowClickGrid([new() { Name = "John" }, new() { Name = "Steve" }], row => started.Add(row.Name));

            await comp.FindAll("tbody tr")[0].ClickAsync();
            await comp.FindAll("tbody input")[0].ChangeAsync("Jane");
            await comp.FindAll("tbody input")[1].ClickAsync();

            comp.FindAll("tbody input")[0].GetAttribute("value").Should().Be("Jane");
            started.Should().Equal("John");

            await comp.FindAll("tbody tr")[1].ClickAsync();

            comp.FindAll("tbody input")[0].GetAttribute("value").Should().Be("Steve");
            started.Should().Equal("John", "Steve");
        }

        /// <summary>
        /// A value changed in cell mode is kept when the same row was being edited inline before and is clicked and saved inline afterwards.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public async Task DataGridInlineEdit_ClickRowEditedInCellMode_StartsNewInlineEdit(bool editedInlineBefore)
        {
            RowClickRow[] rows = [new() { Name = "John" }];
            var comp = RenderRowClickGrid(rows);
            if (editedInlineBefore)
            {
                await comp.Find("tbody tr").ClickAsync();
            }

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.EditMode, DataGridEditMode.Cell));
            await comp.Find("tbody tr").ClickAsync();
            await comp.FindAll("tbody input")[0].ChangeAsync("Jane");
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.EditMode, DataGridEditMode.Inline));

            await comp.Find("tbody tr").ClickAsync();
            await comp.FindAll("tbody input")[1].ChangeAsync("Bergen");
            rows[0].City.Should().Be("Oslo");
            await comp.InvokeAsync(comp.Instance.CommitInlineEditAsync);

            rows[0].Name.Should().Be("Jane");
            rows[0].City.Should().Be("Bergen");
        }

        /// <summary>
        /// Rows holding equal records are still different rows, so clicking the second one edits and saves that one.
        /// </summary>
        [Test]
        public async Task DataGridInlineEdit_ClickEqualRecordInAnotherRow_EditsClickedRow()
        {
            RowClickRow[] rows = [new(), new()];
            var comp = RenderRowClickGrid(rows);

            await comp.FindAll("tbody tr")[0].ClickAsync();
            await comp.FindAll("tbody tr")[1].ClickAsync();
            await comp.FindAll("tbody input")[2].ChangeAsync("Jane");
            await comp.InvokeAsync(comp.Instance.CommitInlineEditAsync);

            rows[0].Name.Should().BeNull();
            rows[1].Name.Should().Be("Jane");
        }

        [Test]
        public void DataGridInlineEdit_EditModeInline_NoDialogOpened()
        {
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();

            // Start editing via API
            dataGrid.InvokeAsync(() => dataGrid.Instance.SetEditingItemAsync(comp.Instance.Items[0]));

            // No dialog should be opened for inline mode
            comp.FindAll(".mud-dialog").Count.Should().Be(0, because: "Inline edit mode should not open a dialog");
        }

        [Test]
        public async Task DataGridInlineEdit_CommitInlineEditAsync_NotEditing_NoOp()
        {
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();

            // Not currently editing any row, so committing should be a no-op
            dataGrid.Instance.IsEditingItem(comp.Instance.Items[0]).Should().BeFalse();

            await dataGrid.InvokeAsync(() => dataGrid.Instance.CommitInlineEditAsync());

            comp.Instance.CommittedItemChangesCalled.Should().BeFalse();
            comp.Instance.CommittedItemChangedCalled.Should().BeFalse();
        }

        [Test]
        public void DataGridInlineEdit_CellContext_ItemOnlyConstructor()
        {
            var comp = Context.Render<DataGridInlineEditTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridInlineEditTest.Model>>();
            var item = comp.Instance.Items[0];

            var context = new CellContext<DataGridInlineEditTest.Model>(dataGrid.Instance, item);

            context.Item.Should().BeSameAs(item);
            context.IsEditing.Should().BeFalse();
        }

        #endregion

        /// <summary>
        /// A single-sort grid exposes aria-sort only on its active sorted header (#9716).
        /// </summary>
        [Test]
        public async Task DataGridSortableHeadersExposeAriaSortForActiveSort()
        {
            var comp = Context.Render<DataGridSortableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSortableTest.Item>>();

            dataGrid.FindAll("th[aria-sort]").Should().BeEmpty();

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Ascending, x => x.Name));
            dataGrid.FindAll("th[aria-sort]").Should().ContainSingle()
                .Which.Should().BeSameAs(dataGrid.FindAll("th")[0]);
            dataGrid.Find("th[aria-sort]").GetAttribute("aria-sort").Should().Be("ascending");

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Descending, x => x.Name));
            dataGrid.FindAll("th[aria-sort]").Should().ContainSingle()
                .Which.Should().BeSameAs(dataGrid.FindAll("th")[0]);
            dataGrid.Find("th[aria-sort]").GetAttribute("aria-sort").Should().Be("descending");

            await comp.InvokeAsync(() => dataGrid.Instance.RemoveSortAsync("Name"));
            dataGrid.FindAll("th[aria-sort]").Should().BeEmpty();
        }

        /// <summary>
        /// Duplicate property columns expose aria-sort on only the first matching rendered header (#13774).
        /// </summary>
        [Test]
        public async Task DataGridDuplicatePropertyColumnsExposeSingleAriaSortOwner()
        {
            var items = new[] { new DataGridSortableTest.Item("A", 1, "") };
            var comp = Context.Render<MudDataGrid<DataGridSortableTest.Item>>(parameters => parameters
                .Add(p => p.Items, items)
                .Add(p => p.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<DataGridSortableTest.Item, string>>(0);
                    builder.AddAttribute(1, nameof(PropertyColumn<DataGridSortableTest.Item, string>.Property), (Expression<Func<DataGridSortableTest.Item, string>>)(x => x.Name));
                    builder.AddAttribute(2, nameof(PropertyColumn<DataGridSortableTest.Item, string>.Title), "First Name");
                    builder.CloseComponent();
                    builder.OpenComponent<PropertyColumn<DataGridSortableTest.Item, string>>(3);
                    builder.AddAttribute(4, nameof(PropertyColumn<DataGridSortableTest.Item, string>.Property), (Expression<Func<DataGridSortableTest.Item, string>>)(x => x.Name));
                    builder.AddAttribute(5, nameof(PropertyColumn<DataGridSortableTest.Item, string>.Title), "Second Name");
                    builder.CloseComponent();
                }));

            await comp.InvokeAsync(() => comp.Instance.SetSortAsync("Name", SortDirection.Ascending, x => x.Name));

            comp.FindAll("th[aria-sort]").Should().ContainSingle()
                .Which.TextContent.Should().Contain("First Name");

            await comp.InvokeAsync(async () =>
            {
                await comp.Instance.RenderedColumns[0].HiddenState.SetValueAsync(true);
                ((IMudStateHasChanged)comp.Instance).StateHasChanged();
            });

            comp.FindAll("th[aria-sort]").Should().ContainSingle()
                .Which.TextContent.Should().Contain("Second Name");

            await comp.InvokeAsync(async () =>
            {
                await comp.Instance.RenderedColumns[0].HiddenState.SetValueAsync(false);
                ((IMudStateHasChanged)comp.Instance).StateHasChanged();
            });

            comp.FindAll("th[aria-sort]").Should().ContainSingle()
                .Which.TextContent.Should().Contain("First Name");

            await comp.InvokeAsync(() =>
            {
                var firstColumn = comp.Instance.RenderedColumns[0];
                comp.Instance.RenderedColumns.RemoveAt(0);
                comp.Instance.RenderedColumns.Add(firstColumn);
                ((IMudStateHasChanged)comp.Instance).StateHasChanged();
            });

            comp.FindAll("th[aria-sort]").Should().ContainSingle()
                .Which.TextContent.Should().Contain("Second Name");

            await comp.InvokeAsync(() =>
            {
                comp.Instance.RenderedColumns.RemoveAt(0);
                ((IMudStateHasChanged)comp.Instance).StateHasChanged();
            });

            comp.FindAll("th[aria-sort]").Should().ContainSingle()
                .Which.TextContent.Should().Contain("First Name");

            await comp.InvokeAsync(async () =>
            {
                await comp.Instance.RenderedColumns[0].HiddenState.SetValueAsync(true);
                ((IMudStateHasChanged)comp.Instance).StateHasChanged();
            });

            comp.FindAll("th[aria-sort]").Should().BeEmpty();
        }

        /// <summary>
        /// A multiple-sort grid exposes aria-sort only on the lowest-index sort definition.
        /// </summary>
        [Test]
        public async Task DataGridMultipleSortExposesAriaSortForPrimarySort()
        {
            var comp = Context.Render<DataGridSortableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSortableTest.Item>>();
            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.SortMode, SortMode.Multiple));

            await comp.InvokeAsync(() => dataGrid.Instance.ExtendSortAsync("Name", SortDirection.Ascending, x => x.Name));
            await comp.InvokeAsync(() => dataGrid.Instance.ExtendSortAsync("Value", SortDirection.Descending, x => x.Value));

            dataGrid.Instance.SortDefinitions["Name"].Index.Should().Be(0);
            dataGrid.Instance.SortDefinitions["Value"].Index.Should().Be(1);
            dataGrid.FindAll("th[aria-sort]").Should().ContainSingle()
                .Which.Should().BeSameAs(dataGrid.FindAll("th")[0]);
            dataGrid.Find("th[aria-sort]").GetAttribute("aria-sort").Should().Be("ascending");

            await comp.InvokeAsync(() => dataGrid.Instance.RemoveSortAsync("Name"));

            dataGrid.Instance.SortDefinitions["Value"].Index.Should().Be(0);
            dataGrid.FindAll("th[aria-sort]").Should().ContainSingle()
                .Which.Should().BeSameAs(dataGrid.FindAll("th")[1]);
            dataGrid.Find("th[aria-sort]").GetAttribute("aria-sort").Should().Be("descending");
        }

        /// <summary>
        /// Clearing SortDefinitions directly hides the header sort-index numbers and clears sort directions (#9249).
        /// </summary>
        [Test]
        public async Task DataGridClearSortDefinitions_HidesHeaderSortIndex()
        {
            var comp = Context.Render<DataGridSortableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSortableTest.Item>>();

            await comp.InvokeAsync(() => dataGrid.Instance.ExtendSortAsync("Name", SortDirection.Ascending, x => x.Name));
            await comp.InvokeAsync(() => dataGrid.Instance.ExtendSortAsync("Value", SortDirection.Descending, x => x.Value));

            var sortIndicesBefore = dataGrid.FindAll("thead .mud-sort-index");
            sortIndicesBefore[0].ClassList.Should().NotContain("invisible");
            sortIndicesBefore[0].TextContent.Should().Be("1");
            sortIndicesBefore[1].ClassList.Should().NotContain("invisible");
            sortIndicesBefore[1].TextContent.Should().Be("2");

            await comp.InvokeAsync(() => dataGrid.Instance.SortDefinitions.Clear());
            comp.Render();

            var sortIndicesAfter = dataGrid.FindAll("thead .mud-sort-index");
            sortIndicesAfter.Should().OnlyContain(span => span.ClassList.Contains("invisible"));
            dataGrid.FindAll("thead .sort-direction-icon").Should().OnlyContain(icon =>
                !icon.ClassList.Contains("mud-direction-asc") && !icon.ClassList.Contains("mud-direction-desc"));
        }

        /// <summary>
        /// Caller-supplied SortDefinitions show matching header sort-index numbers immediately and hide them when replaced (#9249).
        /// </summary>
        [Test]
        public async Task DataGridInitialAndReplacedSortDefinitions_SyncHeaderSortIndex()
        {
            var items = new[]
            {
                new TestModel1("B", 42),
                new TestModel1("A", 73),
                new TestModel1("C", 33)
            };
            var sortDefinitions = new Dictionary<string, SortDefinition<TestModel1>>
            {
                ["Name"] = new("Name", false, 0, item => item.Name),
                ["Age"] = new("Age", true, 1, item => item.Age)
            };

            var dataGrid = Context.Render<MudDataGrid<TestModel1>>(parameters => parameters
                .Add(x => x.Items, items)
                .Add(x => x.SortMode, SortMode.Multiple)
                .Add(x => x.SortDefinitions, sortDefinitions)
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<TestModel1, string>>(0);
                    builder.AddAttribute(1, nameof(PropertyColumn<TestModel1, string>.Property), (Expression<Func<TestModel1, string>>)(x => x.Name));
                    builder.CloseComponent();
                    builder.OpenComponent<PropertyColumn<TestModel1, int?>>(2);
                    builder.AddAttribute(3, nameof(PropertyColumn<TestModel1, int?>.Property), (Expression<Func<TestModel1, int?>>)(x => x.Age));
                    builder.CloseComponent();
                }));

            var sortIndicesBefore = dataGrid.FindAll("thead .mud-sort-index");
            sortIndicesBefore[0].ClassList.Should().NotContain("invisible");
            sortIndicesBefore[0].TextContent.Should().Be("1");
            sortIndicesBefore[1].ClassList.Should().NotContain("invisible");
            sortIndicesBefore[1].TextContent.Should().Be("2");
            var sortIconsBefore = dataGrid.FindAll("thead .sort-direction-icon");
            sortIconsBefore[0].ClassList.Should().Contain("mud-direction-asc");
            sortIconsBefore[1].ClassList.Should().Contain("mud-direction-desc");

            await dataGrid.SetParametersAndRenderAsync(parameters =>
                parameters.Add(x => x.SortDefinitions, new Dictionary<string, SortDefinition<TestModel1>>()));

            var sortIndicesAfter = dataGrid.FindAll("thead .mud-sort-index");
            sortIndicesAfter.Should().OnlyContain(span => span.ClassList.Contains("invisible"));
            dataGrid.FindAll("thead .sort-direction-icon").Should().OnlyContain(icon =>
                !icon.ClassList.Contains("mud-direction-asc") && !icon.ClassList.Contains("mud-direction-desc"));
        }

        /// <summary>
        /// Columns with InitialDirection set in multiple-sort mode show their sort-index numbers on initial render (#9249).
        /// </summary>
        [Test]
        public void DataGridInitialDirectionColumns_ShowHeaderSortIndex()
        {
            var items = new[]
            {
                new TestModel1("B", 42),
                new TestModel1("A", 73)
            };

            var dataGrid = Context.Render<MudDataGrid<TestModel1>>(parameters => parameters
                .Add(x => x.Items, items)
                .Add(x => x.SortMode, SortMode.Multiple)
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<TestModel1, string>>(0);
                    builder.AddAttribute(1, nameof(PropertyColumn<TestModel1, string>.Property), (Expression<Func<TestModel1, string>>)(x => x.Name));
                    builder.AddAttribute(2, nameof(Column<TestModel1>.InitialDirection), SortDirection.Ascending);
                    builder.CloseComponent();
                    builder.OpenComponent<PropertyColumn<TestModel1, int?>>(3);
                    builder.AddAttribute(4, nameof(PropertyColumn<TestModel1, int?>.Property), (Expression<Func<TestModel1, int?>>)(x => x.Age));
                    builder.AddAttribute(5, nameof(Column<TestModel1>.InitialDirection), SortDirection.Descending);
                    builder.CloseComponent();
                }));

            var sortIndices = dataGrid.FindAll("thead .mud-sort-index");
            sortIndices[0].ClassList.Should().NotContain("invisible");
            sortIndices[0].TextContent.Should().Be("1");
            sortIndices[1].ClassList.Should().NotContain("invisible");
            sortIndices[1].TextContent.Should().Be("2");
        }

        /// <summary>
        /// A column with InitialDirection uses its Comparer for the first sort, before the header is clicked.
        /// </summary>
        [Test]
        [TestCase(SortDirection.Ascending, new[] { "Item 1", "Item 2", "Item 10" })]
        [TestCase(SortDirection.Descending, new[] { "Item 10", "Item 2", "Item 1" })]
        public void DataGridInitialDirection_UsesColumnComparer(SortDirection direction, string[] expectedNames)
        {
            var items = new[]
            {
                new TestModel1("Item 10", 1),
                new TestModel1("Item 1", 2),
                new TestModel1("Item 2", 3)
            };

            var dataGrid = Context.Render<MudDataGrid<TestModel1>>(parameters => parameters
                .Add(x => x.Items, items)
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<TestModel1, string>>(0);
                    builder.AddAttribute(1, nameof(PropertyColumn<TestModel1, string>.Property), (Expression<Func<TestModel1, string>>)(x => x.Name));
                    builder.AddAttribute(2, nameof(Column<TestModel1>.InitialDirection), direction);
                    builder.AddAttribute(3, nameof(Column<TestModel1>.Comparer), new MudBlazor.Utilities.NaturalComparer());
                    builder.CloseComponent();
                }));

            dataGrid.FindAll("tbody td").Select(cell => cell.TextContent.Trim()).Should().Equal(expectedNames);
        }

        /// <summary>
        /// Items that are ready on the first render open in the order set by InitialDirection (#9776).
        /// </summary>
        [Test]
        public void DataGridInitialDirection_SortsReadyItemsOnFirstRender()
        {
            var items = new[]
            {
                new TestModel1("B", 1),
                new TestModel1("C", 2),
                new TestModel1("A", 3)
            };

            var dataGrid = Context.Render<MudDataGrid<TestModel1>>(parameters => parameters
                .Add(x => x.Items, items)
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<TestModel1, string>>(0);
                    builder.AddAttribute(1, nameof(PropertyColumn<TestModel1, string>.Property), (Expression<Func<TestModel1, string>>)(x => x.Name));
                    builder.AddAttribute(2, nameof(Column<TestModel1>.InitialDirection), SortDirection.Ascending);
                    builder.CloseComponent();
                }));

            dataGrid.FindAll("tbody td").Select(cell => cell.TextContent.Trim()).Should().Equal("A", "B", "C");
        }

        /// <summary>
        /// The initial sort reaches ServerData in a single load and doesn't raise SortChanged.
        /// </summary>
        [Test]
        public void DataGridInitialDirection_LoadsServerDataOnce()
        {
            var loadedSorts = new List<string>();
            var sortChangedCount = 0;

            Context.Render<MudDataGrid<TestModel1>>(parameters => parameters
                .Add(x => x.SortChanged, _ => sortChangedCount++)
                .Add(x => x.ServerData, (state, _) =>
                {
                    loadedSorts.Add(string.Join(",", state.SortDefinitions.Select(x => $"{x.SortBy} {x.Descending}")));
                    return Task.FromResult(new GridData<TestModel1> { Items = [new TestModel1("A", 1)], TotalItems = 1 });
                })
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<TestModel1, string>>(0);
                    builder.AddAttribute(1, nameof(PropertyColumn<TestModel1, string>.Property), (Expression<Func<TestModel1, string>>)(x => x.Name));
                    builder.AddAttribute(2, nameof(Column<TestModel1>.InitialDirection), SortDirection.Descending);
                    builder.CloseComponent();
                }));

            loadedSorts.Should().Equal("Name True");
            sortChangedCount.Should().Be(0);
        }

        /// <summary>
        /// Non-sortable columns keep SortIndex at -1 even when their PropertyName is present in SortDefinitions (#9249).
        /// </summary>
        [Test]
        public async Task DataGridUnsortableColumn_DoesNotShowSortIndexInColumnsPanel()
        {
            var provider = Context.Render<MudPopoverProvider>();
            var items = new[]
            {
                new TestModel1("B", 42),
                new TestModel1("A", 73)
            };
            var sortDefinitions = new Dictionary<string, SortDefinition<TestModel1>>
            {
                ["Name"] = new("Name", false, 0, item => item.Name)
            };

            var dataGrid = Context.Render<MudDataGrid<TestModel1>>(parameters => parameters
                .Add(x => x.Items, items)
                .Add(x => x.SortMode, SortMode.Multiple)
                .Add(x => x.ShowMenuIcon, true)
                .Add(x => x.SortDefinitions, sortDefinitions)
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<TestModel1, string>>(0);
                    builder.AddAttribute(1, nameof(PropertyColumn<TestModel1, string>.Property), (Expression<Func<TestModel1, string>>)(x => x.Name));
                    builder.CloseComponent();
                    builder.OpenComponent<PropertyColumn<TestModel1, string>>(2);
                    builder.AddAttribute(3, nameof(PropertyColumn<TestModel1, string>.Property), (Expression<Func<TestModel1, string>>)(x => x.Name));
                    builder.AddAttribute(4, nameof(Column<TestModel1>.Sortable), false);
                    builder.CloseComponent();
                }));

            dataGrid.Instance.RenderedColumns[0].SortIndex.Should().Be(0);
            dataGrid.Instance.RenderedColumns[1].SortIndex.Should().Be(-1);

            await dataGrid.InvokeAsync(() => dataGrid.Instance.ShowColumnsPanel());
            var panelIndices = provider.FindAll(".mud-popover .mud-sort-index");
            panelIndices.Should().HaveCount(2);
            panelIndices[0].ClassList.Should().NotContain("invisible");
            panelIndices[0].TextContent.Should().Be("1");
            panelIndices[1].ClassList.Should().Contain("invisible");
        }

        private sealed class SortIndexProbeColumn : Column<TestModel1>
        {
            public SortIndexProbeColumn(string propertyName)
            {
                PropertyName = propertyName;
            }

            public override string PropertyName { get; }

            protected internal override object CellContent(TestModel1 item) => null;

            protected internal override object PropertyFunc(TestModel1 item) => null;

            protected internal override void SetProperty(object item, object value) { }
        }

        /// <summary>
        /// Column.SortIndex returns -1 when PropertyName is blank or DataGrid is null (#9249).
        /// </summary>
        [Test]
        public void DataGridColumnSortIndex_HandlesMissingPropertyNameAndDataGrid()
        {
            new SortIndexProbeColumn(null).SortIndex.Should().Be(-1);
            new SortIndexProbeColumn(" ").SortIndex.Should().Be(-1);
            new SortIndexProbeColumn("Name").SortIndex.Should().Be(-1);
        }

        /// <summary>
        /// Header cells omit aria-sort when sorting is disabled.
        /// </summary>
        [Test]
        public async Task DataGridUnsortableHeadersDoNotExposeAriaSort()
        {
            var comp = Context.Render<DataGridSortableTest>();
            var dataGrid = comp.FindComponent<MudDataGrid<DataGridSortableTest.Item>>();

            await comp.InvokeAsync(() => dataGrid.Instance.SetSortAsync("Name", SortDirection.Ascending, x => x.Name));
            dataGrid.FindAll("th[aria-sort]").Should().ContainSingle();

            await dataGrid.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.SortMode, SortMode.None));

            dataGrid.Instance.SortDefinitions.Should().BeEmpty();
            dataGrid.FindAll("th").Should().OnlyContain(header => !header.HasAttribute("aria-sort"));
        }

        public class PricedItem
        {
            public decimal Price { get; set; }

            public decimal? Discount { get; set; }
        }

        /// <summary>
        /// A number filter holds a double, which has to match a decimal column holding the same number as written.
        /// </summary>
        [Test]
        public void FilterDefinitionNumber_DecimalColumn_MatchesFractions()
        {
#pragma warning disable BL0005
            var column = new PropertyColumn<PricedItem, decimal> { Property = x => x.Price };
            var nullableColumn = new PropertyColumn<PricedItem, decimal?> { Property = x => x.Discount };
#pragma warning restore BL0005
            var item = new PricedItem { Price = 0.1m, Discount = 19.99m };

            Func<PricedItem, bool> Filter(Column<PricedItem> filterColumn, string filterOperator, double value) =>
                new FilterDefinition<PricedItem> { Column = filterColumn, Operator = filterOperator, Value = value }.GenerateFilterFunction();

            Filter(column, FilterOperator.Number.Equal, 0.1)(item).Should().BeTrue();
            Filter(column, FilterOperator.Number.NotEqual, 0.1)(item).Should().BeFalse();
            Filter(column, FilterOperator.Number.GreaterThanOrEqual, 0.1)(item).Should().BeTrue();
            Filter(column, FilterOperator.Number.LessThan, 0.1)(item).Should().BeFalse();
            Filter(nullableColumn, FilterOperator.Number.Equal, 19.99)(item).Should().BeTrue();
            Filter(nullableColumn, FilterOperator.Number.LessThanOrEqual, 19.99)(item).Should().BeTrue();
        }

        /// <summary>
        /// A number filter that no decimal can hold still compares as larger or smaller than every value in a decimal column.
        /// </summary>
        [TestCase(1e30)]
        [TestCase(-1e30)]
        [TestCase(1e30f)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        [TestCase(double.NaN)]
        public void FilterDefinitionNumber_DecimalColumn_ComparesNumberOutsideRange(object value)
        {
#pragma warning disable BL0005
            var column = new PropertyColumn<PricedItem, decimal> { Property = x => x.Price };
            var nullableColumn = new PropertyColumn<PricedItem, decimal?> { Property = x => x.Discount };
#pragma warning restore BL0005
            var number = Convert.ToDouble(value);
            var expectations = new Dictionary<string, bool>
            {
                [FilterOperator.Number.Equal] = false,
                [FilterOperator.Number.NotEqual] = true,
                [FilterOperator.Number.GreaterThan] = number < 0,
                [FilterOperator.Number.GreaterThanOrEqual] = number < 0,
                [FilterOperator.Number.LessThan] = number > 0,
                [FilterOperator.Number.LessThanOrEqual] = number > 0
            };

            using var scope = new AssertionScope();
            foreach (var (filterOperator, expected) in expectations)
            {
                var filter = new FilterDefinition<PricedItem> { Column = column, Operator = filterOperator, Value = value }.GenerateFilterFunction();
                var nullableFilter = new FilterDefinition<PricedItem> { Column = nullableColumn, Operator = filterOperator, Value = value }.GenerateFilterFunction();

                foreach (var stored in new[] { decimal.MinValue, 0m, decimal.MaxValue })
                {
                    filter(new PricedItem { Price = stored }).Should().Be(expected, "{0} {1} {2}", stored, filterOperator, value);
                    nullableFilter(new PricedItem { Discount = stored }).Should().Be(expected, "{0} {1} {2}", stored, filterOperator, value);
                }

                // An empty cell only matches "is not", as it does for any other number.
                nullableFilter(new PricedItem()).Should().Be(filterOperator == FilterOperator.Number.NotEqual, "null {0} {1}", filterOperator, value);
            }
        }

        /// <summary>
        /// Queries get a number filter outside decimal's range as a null check, which providers such as EF Core can translate.
        /// </summary>
        [Test]
        public void QueryFilterExtension_DecimalColumn_TranslatesNumberOutsideRange()
        {
#pragma warning disable BL0005
            var column = new PropertyColumn<PricedItem, decimal?> { Property = x => x.Discount };
#pragma warning restore BL0005
            var filter = new FilterDefinition<PricedItem> { Column = column, Operator = FilterOperator.Number.LessThan, Value = 1e30 };

            var query = Array.Empty<PricedItem>().AsQueryable().Where([filter]);

            query.ToString().Should().EndWith(".Where(x => (x.Discount != null))");
        }

        /// <summary>
        /// Editing a decimal cell stores the number as typed, although the editor hands the column a double.
        /// </summary>
        [Test]
        public void PropertyColumn_SetProperty_DecimalKeepsTypedValue()
        {
#pragma warning disable BL0005
            var column = new PropertyColumn<PricedItem, decimal> { Property = x => x.Price };
            var nullableColumn = new PropertyColumn<PricedItem, decimal?> { Property = x => x.Discount };
#pragma warning restore BL0005
            var item = new PricedItem();

            column.SetProperty(item, 19.99d);
            nullableColumn.SetProperty(item, 0.1d);

            item.Price.Should().Be(19.99m);
            item.Discount.Should().Be(0.1m);
        }

        private sealed class NumberRow<TNumber> where TNumber : struct
        {
            public TNumber Amount { get; set; }

            public TNumber? OptionalAmount { get; set; }
        }

        private static RenderFragment NumberColumns<TNumber>() where TNumber : struct => builder =>
        {
            builder.OpenComponent<PropertyColumn<NumberRow<TNumber>, TNumber>>(0);
            builder.AddAttribute(1, nameof(PropertyColumn<NumberRow<TNumber>, TNumber>.Property), (Expression<Func<NumberRow<TNumber>, TNumber>>)(x => x.Amount));
            builder.CloseComponent();
            builder.OpenComponent<PropertyColumn<NumberRow<TNumber>, TNumber?>>(2);
            builder.AddAttribute(3, nameof(PropertyColumn<NumberRow<TNumber>, TNumber?>.Property), (Expression<Func<NumberRow<TNumber>, TNumber?>>)(x => x.OptionalAmount));
            builder.CloseComponent();
        };

        private IRenderedComponent<MudDataGrid<NumberRow<TNumber>>> RenderNumberGrid<TNumber>(NumberRow<TNumber> row, DataGridEditMode editMode) where TNumber : struct =>
            Context.Render<MudDataGrid<NumberRow<TNumber>>>(parameters => parameters
                .Add(x => x.Items, [row])
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, editMode)
                .Add(x => x.Columns, NumberColumns<TNumber>()));

        /// <summary>
        /// A number the column's type can't hold becomes the closest one it can, and the editor shows the stored number.
        /// </summary>
        [TestCase((sbyte)1)]
        [TestCase((byte)1)]
        [TestCase((short)1)]
        [TestCase((ushort)1)]
        [TestCase(1)]
        [TestCase(1u)]
        [TestCase(1L)]
        [TestCase(1ul)]
        public async Task NumberEditor_ValueOutsideTypeRange_StoresClosestValue<TNumber>(TNumber value) where TNumber : struct, IMinMaxValue<TNumber>
        {
            var row = new NumberRow<TNumber> { Amount = value, OptionalAmount = value };
            var comp = RenderNumberGrid(row, DataGridEditMode.Cell);

            foreach (var (typed, stored) in new[] { ("99999999999999999999", TNumber.MaxValue), ("-99999999999999999999", TNumber.MinValue) })
            {
                await comp.FindAll("tbody input")[0].ChangeAsync(typed);
                await comp.FindAll("tbody input")[1].ChangeAsync(typed);

                using var scope = new AssertionScope();
                row.Amount.Should().Be(stored);
                row.OptionalAmount.Should().Be(stored);
                comp.FindAll("tbody input").Select(x => x.GetAttribute("value")).Should().AllBe(Convert.ToDouble(stored).ToString(CultureInfo.InvariantCulture));
            }
        }

        /// <summary>
        /// A decimal column limits a typed number too. The editor works in double, so the limit has the 15 digits a double keeps.
        /// </summary>
        [Test]
        public async Task NumberEditor_ValueOutsideDecimalRange_StoresClosestValue()
        {
            var row = new NumberRow<decimal>();
            var comp = RenderNumberGrid(row, DataGridEditMode.Cell);

            await comp.FindAll("tbody input")[0].ChangeAsync("99999999999999999999999999999");
            await comp.FindAll("tbody input")[1].ChangeAsync("-99999999999999999999999999999");

            row.Amount.Should().Be(79228162514264300000000000000m);
            row.OptionalAmount.Should().Be(-79228162514264300000000000000m);
        }

        /// <summary>
        /// The limits of integer and decimal columns don't apply to float and double columns.
        /// </summary>
        [TestCase(1.5f, 1e30f)]
        [TestCase(1.5d, 1e30d)]
        public async Task NumberEditor_FloatingPointColumn_StoresTypedValue<TNumber>(TNumber value, TNumber typed) where TNumber : struct
        {
            var row = new NumberRow<TNumber> { Amount = value, OptionalAmount = value };
            var comp = RenderNumberGrid(row, DataGridEditMode.Cell);

            await comp.FindAll("tbody input")[0].ChangeAsync("1000000000000000000000000000000");
            await comp.FindAll("tbody input")[1].ChangeAsync("1000000000000000000000000000000");

            row.Amount.Should().Be(typed);
            row.OptionalAmount.Should().Be(typed);
        }

        /// <summary>
        /// The editor of a float column shows a number with decimals without the digits that double adds, and committing that number stores the same float.
        /// </summary>
        [TestCase(1.1f, "1.1")]
        [TestCase(-0.1f, "-0.1")]
        [TestCase(100000008f, "100000008")]
        [TestCase(float.MaxValue, "3.4028234663852886E+38")]
        [TestCase(float.Epsilon, "1E-45")]
        [TestCase(float.NaN, "NaN")]
        public async Task NumberEditor_FloatColumn_ShowsStoredNumber(float value, string shown)
        {
            var row = new NumberRow<float> { Amount = value, OptionalAmount = value };
            var comp = RenderNumberGrid(row, DataGridEditMode.Cell);

            comp.FindAll("tbody input").Select(x => x.GetAttribute("value")).Should().AllBe(shown);

            foreach (var editor in comp.FindComponents<MudNumericField<double?>>())
            {
                var number = editor.Instance.Value;
                await editor.InvokeAsync(() => editor.Instance.ValueChanged.InvokeAsync(0));
                await editor.InvokeAsync(() => editor.Instance.ValueChanged.InvokeAsync(number));
            }

            row.Amount.Should().Be(value);
            row.OptionalAmount.Should().Be(value);
        }

        /// <summary>
        /// A float column with a culture shows the number without the digits that double adds, and a format still rounds the stored number.
        /// </summary>
        [TestCase(1.1f, null, "1,1")]
        [TestCase(0.045f, "N2", "0,05")]
        public void FloatColumn_WithCulture_ShowsStoredNumber(float value, string format, string shown)
        {
            var comp = Context.Render<MudDataGrid<NumberRow<float>>>(parameters => parameters
                .Add(x => x.Items, [new NumberRow<float> { Amount = value }])
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<NumberRow<float>, float>>(0);
                    builder.AddAttribute(1, nameof(PropertyColumn<NumberRow<float>, float>.Property), (Expression<Func<NumberRow<float>, float>>)(x => x.Amount));
                    builder.AddAttribute(2, nameof(PropertyColumn<NumberRow<float>, float>.Format), format);
                    builder.AddAttribute(3, nameof(PropertyColumn<NumberRow<float>, float>.Culture), CultureInfo.GetCultureInfo("de-DE"));
                    builder.CloseComponent();
                }));

            comp.Find("tbody td").TextContent.Trim().Should().Be(shown);
        }

        /// <summary>
        /// Going past the limit a cell already holds keeps the value, and the editor goes back to showing it.
        /// </summary>
        [TestCase((byte)255, "ArrowUp", "256")]
        [TestCase((byte)0, "ArrowDown", "-1")]
        [TestCase(int.MaxValue, "ArrowUp", "2147483648")]
        public async Task NumberEditor_ValueAlreadyAtLimit_ShowsStoredValue<TNumber>(TNumber limit, string key, string typed) where TNumber : struct
        {
            var row = new NumberRow<TNumber> { Amount = limit };
            var comp = RenderNumberGrid(row, DataGridEditMode.Cell);

            await comp.Find("tbody input").KeyDownAsync(new KeyboardEventArgs { Key = key, Type = "keydown" });

            row.Amount.Should().Be(limit);
            comp.Find("tbody input").GetAttribute("value").Should().Be(limit.ToString());

            await comp.Find("tbody input").ChangeAsync(typed);
            await comp.Find("tbody input").BlurAsync();

            row.Amount.Should().Be(limit);
            comp.Find("tbody input").GetAttribute("value").Should().Be(limit.ToString());
        }

        private static readonly object[][] _numberLimits =
        [
            [int.MaxValue, int.MaxValue],
            [long.MaxValue, long.MaxValue],
            [ulong.MaxValue, ulong.MaxValue],
            [decimal.MaxValue, 79228162514264300000000000000m]
        ];

        /// <summary>
        /// Saving a row in the edit form limits a typed number, and keeps the largest value of the type when it was not touched.
        /// </summary>
        [TestCaseSource(nameof(_numberLimits))]
        public async Task NumberEditor_EditForm_LimitsTypedValueAndKeepsUntouchedLimit<TNumber>(TNumber max, TNumber typedMax) where TNumber : struct
        {
            var dialogProvider = Context.Render<MudDialogProvider>();
            var row = new NumberRow<TNumber> { OptionalAmount = max };
            var comp = RenderNumberGrid(row, DataGridEditMode.Form);

            await comp.InvokeAsync(() => comp.Instance.SetEditingItemAsync(row));
            comp.Render();
            await dialogProvider.FindAll("div.mud-dialog input")[0].ChangeAsync("99999999999999999999999999999");
            await dialogProvider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();

            row.Amount.Should().Be(typedMax);
            row.OptionalAmount.Should().Be(max);
        }

        /// <summary>
        /// A column that shows a scaled value, which can be larger than its own type allows.
        /// </summary>
        private sealed class CentsColumn : Column<NumberRow<int>>
        {
            public override string PropertyName => nameof(NumberRow<int>.Amount);

            protected internal override Type PropertyType => typeof(int);

            protected internal override object CellContent(NumberRow<int> item) => item.Amount * 100L;

            protected internal override object PropertyFunc(NumberRow<int> item) => CellContent(item);

            protected internal override void SetProperty(object item, object value) => ((NumberRow<int>)item).Amount = (int)((double)value / 100);
        }

        /// <summary>
        /// Saving a row does not limit the value of a custom column, which decides itself what it can store.
        /// </summary>
        [Test]
        public async Task NumberEditor_CustomColumn_KeepsUntouchedValue()
        {
            var dialogProvider = Context.Render<MudDialogProvider>();
            var row = new NumberRow<int> { Amount = 50_000_000 };
            var comp = Context.Render<MudDataGrid<NumberRow<int>>>(parameters => parameters
                .Add(x => x.Items, [row])
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Form)
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<CentsColumn>(0);
                    builder.CloseComponent();
                }));

            await comp.InvokeAsync(() => comp.Instance.SetEditingItemAsync(row));
            comp.Render();
            await dialogProvider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();

            row.Amount.Should().Be(50_000_000);
        }

        private sealed class NestedOrder
        {
            public NestedCustomer Customer { get; set; }
        }

        private sealed class NestedCustomer
        {
            public string Name { get; set; }

            public int Points { get; set; }

            public int? Discount { get; set; }

            public bool Vip { get; set; }

            public DateTime Since { get; set; }

            public Severity Level { get; set; }

            public NestedAddress Address { get; set; }
        }

        private sealed class NestedAddress
        {
            public string City { get; set; }
        }

        /// <summary>
        /// PropertyFunc guards intermediate nulls when reading nested properties for sorting and grouping.
        /// </summary>
        [Test]
        public void PropertyColumn_PropertyFunc_ReturnsDefaultWhenNestedPropertyIsNull()
        {
#pragma warning disable BL0005
            var twoLevelColumn = new PropertyColumn<NestedOrder, string> { Property = x => x.Customer.Name };
            var threeLevelColumn = new PropertyColumn<NestedOrder, string> { Property = x => x.Customer.Address.City };
#pragma warning restore BL0005

            var missingCustomer = new NestedOrder { Customer = null };
            var missingAddress = new NestedOrder { Customer = new NestedCustomer { Name = "Alice", Address = null } };
            var populated = new NestedOrder { Customer = new NestedCustomer { Name = "Bob", Address = new NestedAddress { City = "Hanoi" } } };

            twoLevelColumn.PropertyFunc(missingCustomer).Should().BeNull();
            twoLevelColumn.PropertyFunc(populated).Should().Be("Bob");
            twoLevelColumn.CellContent(missingCustomer).Should().BeNull();
            twoLevelColumn.CellContent(populated).Should().Be("Bob");

            threeLevelColumn.PropertyFunc(missingCustomer).Should().BeNull();
            threeLevelColumn.PropertyFunc(missingAddress).Should().BeNull();
            threeLevelColumn.PropertyFunc(populated).Should().Be("Hanoi");
            threeLevelColumn.CellContent(missingCustomer).Should().BeNull();
            threeLevelColumn.CellContent(missingAddress).Should().BeNull();
            threeLevelColumn.CellContent(populated).Should().Be("Hanoi");
        }

        /// <summary>
        /// Filtering a nested property treats a row without the parent object as empty, like its cell, instead of throwing.
        /// </summary>
        [Test]
        public async Task Filter_NestedPropertyWithMissingParent_TreatsRowAsEmpty()
        {
            var alice = new NestedOrder { Customer = new NestedCustomer { Name = "Alice" } };
            var bob = new NestedOrder { Customer = new NestedCustomer { Name = "Bob" } };
            var missingCustomer = new NestedOrder { Customer = null };
            var comp = Context.Render<MudDataGrid<NestedOrder>>(parameters => parameters
                .Add(x => x.Items, [alice, missingCustomer, bob])
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<NestedOrder, string>>(0);
                    builder.AddComponentParameter(1, nameof(PropertyColumn<NestedOrder, string>.Property), (Expression<Func<NestedOrder, string>>)(x => x.Customer.Name));
                    builder.CloseComponent();
                }));
            comp.FindAll("tbody tr").Should().HaveCount(3);

            (await FilterAsync(FilterOperator.String.Contains, "Ali")).Should().Equal("Alice");
            (await FilterAsync(FilterOperator.String.Empty)).Should().Equal("");
            (await FilterAsync(FilterOperator.String.NotEmpty)).Should().Equal("Alice", "Bob");

            async Task<IEnumerable<string>> FilterAsync(string filterOperator, string value = null)
            {
                await comp.InvokeAsync(comp.Instance.ClearFiltersAsync);
                await comp.InvokeAsync(() => comp.Instance.AddFilterAsync(new FilterDefinition<NestedOrder>
                {
                    Column = comp.Instance.RenderedColumns.Single(),
                    Operator = filterOperator,
                    Value = value
                }));

                return comp.FindAll("tbody td").Select(cell => cell.TextContent.Trim());
            }
        }

        /// <summary>
        /// Filtering a nested value type compares a missing parent object as the default value, which is what its cell shows.
        /// </summary>
        [Test]
        public void Filter_NestedValueTypeWithMissingParent_ComparesDefaultValue()
        {
            var order = new NestedOrder { Customer = null };

            Matches(order, x => x.Customer.Points, FilterOperator.Number.Equal, 0d).Should().BeTrue();
            Matches(order, x => x.Customer.Points, FilterOperator.Number.GreaterThan, 0d).Should().BeFalse();
            Matches(order, x => x.Customer.Discount, FilterOperator.Number.Empty).Should().BeTrue();
            Matches(order, x => x.Customer.Discount, FilterOperator.Number.Equal, 0d).Should().BeFalse();
            Matches(order, x => x.Customer.Discount.Value, FilterOperator.Number.Equal, 0d).Should().BeTrue();
            Matches(order, x => x.Customer.Vip, FilterOperator.Boolean.Is, false).Should().BeTrue();
            Matches(order, x => x.Customer.Since, FilterOperator.DateTime.Before, new DateTime(2026, 1, 1)).Should().BeTrue();
            Matches(order, x => x.Customer.Level, FilterOperator.Enum.IsAnyOf, new[] { Severity.Normal }).Should().BeTrue();
            Matches(order, x => x.Customer.Address.City.Length, FilterOperator.Number.Equal, 0d).Should().BeTrue();
        }

        /// <summary>
        /// Filtering by a member that works on a nullable value type without a value uses what the member returns, not the default value.
        /// </summary>
        [Test]
        public void Filter_MemberOfNullableWithoutValue_UsesItsResult()
        {
            var order = new NestedOrder { Customer = new NestedCustomer { Discount = null } };

            Matches(order, x => x.Customer.Discount.ToString(), FilterOperator.String.NotEqual, "5").Should().BeTrue();
            Matches(order, x => x.Customer.Discount.GetValueOrDefault(5), FilterOperator.Number.Equal, 5d).Should().BeTrue();
        }

        /// <summary>
        /// Returns whether an in-memory filter on the property keeps the order.
        /// </summary>
        private static bool Matches<TProperty>(NestedOrder order, Expression<Func<NestedOrder, TProperty>> property, string filterOperator, object value = null)
        {
#pragma warning disable BL0005
            var column = new PropertyColumn<NestedOrder, TProperty> { Property = property };
#pragma warning restore BL0005
            var filter = new FilterDefinition<NestedOrder> { Column = column, Operator = filterOperator, Value = value };

            return filter.GenerateFilterFunction()(order);
        }

        /// <summary>
        /// Queries get the property as written, because providers such as EF Core can't translate the null checks added for in-memory filters.
        /// </summary>
        [Test]
        public void QueryFilterExtension_NestedProperty_HasNoNullChecks()
        {
#pragma warning disable BL0005
            var column = new PropertyColumn<NestedOrder, string> { Property = x => x.Customer.Name };
#pragma warning restore BL0005
            var filter = new FilterDefinition<NestedOrder> { Column = column, Operator = FilterOperator.String.Empty };

            var query = Array.Empty<NestedOrder>().AsQueryable().Where([filter]);

            query.ToString().Should().EndWith(".Where(x => IsNullOrWhiteSpace(x.Customer.Name))");
        }

        private sealed class CountingParameterExpression : Expression
        {
            private readonly Expression _inner;

            public CountingParameterExpression(Expression inner) => _inner = inner;

            public int ReduceCount { get; private set; }

            public override ExpressionType NodeType => ExpressionType.Extension;

            public override Type Type => _inner.Type;

            public override bool CanReduce => true;

            public override Expression Reduce()
            {
                ReduceCount++;
                return _inner;
            }
        }

        private sealed class TestablePropertyColumn<[System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicProperties)] TItem, TProp> : PropertyColumn<TItem, TProp>
        {
            public void TriggerParametersSet() => OnParametersSet();
        }

        /// <summary>
        /// Reuses the expression compiled during OnParametersSet in CellContent and PropertyFunc, and recompiles when Property changes.
        /// </summary>
        [Test]
        public void PropertyColumn_ReusesCompiledDelegateAndRecompilesWhenPropertyChanges()
        {
            var parameter = Expression.Parameter(typeof(NestedOrder), "x");
            var countingRoot = new CountingParameterExpression(parameter);
            var customerAccess = Expression.Property(countingRoot, nameof(NestedOrder.Customer));
            var nameAccess = Expression.Property(customerAccess, nameof(NestedCustomer.Name));
            var trackedProperty = Expression.Lambda<Func<NestedOrder, string>>(nameAccess, parameter);

#pragma warning disable BL0005
            var column = new TestablePropertyColumn<NestedOrder, string> { Property = trackedProperty };
#pragma warning restore BL0005

            column.TriggerParametersSet();
            var reductionsAfterParametersSet = countingRoot.ReduceCount;

            var populated = new NestedOrder { Customer = new NestedCustomer { Name = "Bob", Address = new NestedAddress { City = "Hanoi" } } };
            column.CellContent(populated).Should().Be("Bob");
            column.PropertyFunc(populated).Should().Be("Bob");
            countingRoot.ReduceCount.Should().Be(reductionsAfterParametersSet);

#pragma warning disable BL0005
            column.Property = x => x.Customer.Address.City;
#pragma warning restore BL0005

            column.PropertyFunc(populated).Should().Be("Hanoi");
            column.CellContent(populated).Should().Be("Hanoi");

#pragma warning disable BL0005
            column.Property = null;
#pragma warning restore BL0005

            var firstNullCall = () => column.PropertyFunc(populated);
            firstNullCall.Should().Throw<NullReferenceException>();
            var secondNullCall = () => column.PropertyFunc(populated);
            secondNullCall.Should().Throw<NullReferenceException>();
        }

        private sealed record NonNullableFilterModel(int Count, DateTime CreatedAt, DateOnly CreatedOn, Severity Level, int? OptionalCount);

        /// <summary>
        /// Filtering non-nullable value-type columns with Empty matches no items while NotEmpty matches all items.
        /// </summary>
        [Test]
        public void FilterExpression_EmptyAndNotEmptyOnNonNullableValueTypes()
        {
            var items = new[]
            {
                new NonNullableFilterModel(0, new DateTime(2024, 1, 1), new DateOnly(2024, 1, 1), Severity.Normal, null),
                new NonNullableFilterModel(42, new DateTime(2025, 6, 15), new DateOnly(2025, 6, 15), Severity.Error, 10)
            };

#pragma warning disable BL0005
            var countColumn = new PropertyColumn<NonNullableFilterModel, int> { Property = x => x.Count };
            var dateTimeColumn = new PropertyColumn<NonNullableFilterModel, DateTime> { Property = x => x.CreatedAt };
            var dateOnlyColumn = new PropertyColumn<NonNullableFilterModel, DateOnly> { Property = x => x.CreatedOn };
            var enumColumn = new PropertyColumn<NonNullableFilterModel, Severity> { Property = x => x.Level };
            var optionalCountColumn = new PropertyColumn<NonNullableFilterModel, int?> { Property = x => x.OptionalCount };
#pragma warning restore BL0005

            var numberEmpty = FilterExpressionGenerator.GenerateExpression(
                new FilterDefinition<NonNullableFilterModel> { Column = countColumn, Operator = FilterOperator.Number.Empty },
                FilterOptions.Default);
            items.AsQueryable().Where(numberEmpty).Should().BeEmpty();

            var numberNotEmpty = FilterExpressionGenerator.GenerateExpression(
                new FilterDefinition<NonNullableFilterModel> { Column = countColumn, Operator = FilterOperator.Number.NotEmpty },
                FilterOptions.Default);
            items.AsQueryable().Where(numberNotEmpty).Should().HaveCount(2);

            var dateTimeEmpty = FilterExpressionGenerator.GenerateExpression(
                new FilterDefinition<NonNullableFilterModel> { Column = dateTimeColumn, Operator = FilterOperator.DateTime.Empty },
                FilterOptions.Default);
            items.AsQueryable().Where(dateTimeEmpty).Should().BeEmpty();

            var dateTimeNotEmpty = FilterExpressionGenerator.GenerateExpression(
                new FilterDefinition<NonNullableFilterModel> { Column = dateTimeColumn, Operator = FilterOperator.DateTime.NotEmpty },
                FilterOptions.Default);
            items.AsQueryable().Where(dateTimeNotEmpty).Should().HaveCount(2);

            var dateOnlyEmpty = FilterExpressionGenerator.GenerateExpression(
                new FilterDefinition<NonNullableFilterModel> { Column = dateOnlyColumn, Operator = FilterOperator.DateOnly.Empty },
                FilterOptions.Default);
            items.AsQueryable().Where(dateOnlyEmpty).Should().BeEmpty();

            var dateOnlyNotEmpty = FilterExpressionGenerator.GenerateExpression(
                new FilterDefinition<NonNullableFilterModel> { Column = dateOnlyColumn, Operator = FilterOperator.DateOnly.NotEmpty },
                FilterOptions.Default);
            items.AsQueryable().Where(dateOnlyNotEmpty).Should().HaveCount(2);

            var enumEmpty = FilterExpressionGenerator.GenerateExpression(
                new FilterDefinition<NonNullableFilterModel> { Column = enumColumn, Operator = FilterOperator.Enum.Empty },
                FilterOptions.Default);
            items.AsQueryable().Where(enumEmpty).Should().BeEmpty();

            var enumNotEmpty = FilterExpressionGenerator.GenerateExpression(
                new FilterDefinition<NonNullableFilterModel> { Column = enumColumn, Operator = FilterOperator.Enum.NotEmpty },
                FilterOptions.Default);
            items.AsQueryable().Where(enumNotEmpty).Should().HaveCount(2);

            // Nullable value types continue to match null for Empty and non-null for NotEmpty.
            var nullableEmpty = FilterExpressionGenerator.GenerateExpression(
                new FilterDefinition<NonNullableFilterModel> { Column = optionalCountColumn, Operator = FilterOperator.Number.Empty },
                FilterOptions.Default);
            items.AsQueryable().Where(nullableEmpty).Should().ContainSingle(x => x.OptionalCount == null);

            var nullableNotEmpty = FilterExpressionGenerator.GenerateExpression(
                new FilterDefinition<NonNullableFilterModel> { Column = optionalCountColumn, Operator = FilterOperator.Number.NotEmpty },
                FilterOptions.Default);
            items.AsQueryable().Where(nullableNotEmpty).Should().ContainSingle(x => x.OptionalCount == 10);
        }

#nullable enable
        private sealed class JsonIgnoreNavigationInfo
        {
            public string Title { get; set; } = string.Empty;
        }

        private class JsonIgnoreEditBase
        {
            [JsonIgnore]
            public virtual JsonIgnoreNavigationInfo? OverriddenNav { get; set; }
        }

        private sealed class JsonIgnoreEditModel : JsonIgnoreEditBase
        {
            private string? _writeOnlySink;

            public static string StaticTrackedProp
            {
                get => "static";
                set => throw new InvalidOperationException("Static properties must not be copied.");
            }

            public JsonIgnoreEditModel()
            {
            }

            public JsonIgnoreEditModel(
                int internalId,
                JsonIgnoreNavigationInfo? includedPrivateNav,
                string privateGetterSecret,
                JsonIgnoreNavigationInfo? includedPrivateGetterNav)
            {
                InternalId = internalId;
                IncludedPrivateNav = includedPrivateNav;
                PrivateGetterSecret = privateGetterSecret;
                IncludedPrivateGetterNav = includedPrivateGetterNav;
            }

            public string Name { get; set; } = string.Empty;

            [JsonIgnore]
            public JsonIgnoreNavigationInfo? Department { get; set; }

            [JsonIgnore]
            public int TokenWithDefault { get; set; } = 999;

            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public string? OptionalTag { get; set; } = "default-tag";

            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public JsonIgnoreNavigationInfo? ConditionalNullNav { get; set; } = new() { Title = "DefaultNullNav" };

            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
            public int RetryCount { get; set; } = 3;

            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
            public JsonIgnoreNavigationInfo? ConditionalDefaultNav { get; set; } = new() { Title = "DefaultNav" };

            [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
            public JsonIgnoreNavigationInfo? AlwaysIncludedNav { get; set; }

            public int InternalId { get; private set; }

            [JsonInclude]
            public JsonIgnoreNavigationInfo? IncludedPrivateNav { get; private set; }

            public string PrivateGetterSecret { private get; set; } = "default-secret";

            [JsonInclude]
            public JsonIgnoreNavigationInfo? IncludedPrivateGetterNav { private get; set; }

            // Overrides a base [JsonIgnore] property without [JsonIgnore], so System.Text.Json serializes and deep-clones it.
            public override JsonIgnoreNavigationInfo? OverriddenNav { get; set; }

            public string Summary => $"{Name}:{InternalId}";

            [JsonIgnore]
            public string WriteOnlySink
            {
                set => _writeOnlySink = value;
            }

            public string this[int index]
            {
                get => Name;
                set => _writeOnlySink = value;
            }

            public string ReadPrivateGetterSecret() => PrivateGetterSecret;

            public JsonIgnoreNavigationInfo? ReadIncludedPrivateGetterNav() => IncludedPrivateGetterNav;

            public string? ReadWriteOnlySink() => _writeOnlySink;
        }

        private struct JsonIgnoreStructModel
        {
            public JsonIgnoreStructModel()
            {
            }

            public string Name { get; set; } = string.Empty;

            [JsonIgnore]
            public int SecretToken { get; set; } = 999;
        }

        private sealed class DeepCloneDepartmentStrategy : ICloneStrategy<JsonIgnoreEditModel>
        {
            public JsonIgnoreEditModel CloneObject(JsonIgnoreEditModel item) => new(
                item.InternalId,
                item.IncludedPrivateNav is null ? null : new JsonIgnoreNavigationInfo { Title = item.IncludedPrivateNav.Title },
                item.ReadPrivateGetterSecret(),
                item.ReadIncludedPrivateGetterNav() is { } nav ? new JsonIgnoreNavigationInfo { Title = nav.Title } : null)
            {
                Name = item.Name,
                Department = item.Department is null ? null : new JsonIgnoreNavigationInfo { Title = item.Department.Title },
                TokenWithDefault = item.TokenWithDefault,
                OptionalTag = item.OptionalTag,
                ConditionalNullNav = item.ConditionalNullNav is null ? null : new JsonIgnoreNavigationInfo { Title = item.ConditionalNullNav.Title },
                RetryCount = item.RetryCount,
                ConditionalDefaultNav = item.ConditionalDefaultNav is null ? null : new JsonIgnoreNavigationInfo { Title = item.ConditionalDefaultNav.Title },
                OverriddenNav = item.OverriddenNav is null ? null : new JsonIgnoreNavigationInfo { Title = item.OverriddenNav.Title }
            };
        }

        /// <summary>
        /// #6327: Inline row editing with the default System.Text.Json clone strategy must preserve
        /// [JsonIgnore] (Always, WhenWritingNull, WhenWritingDefault) and non-public accessor properties
        /// without clobbering deep-cloned [JsonInclude] or overridden properties or invoking static setters.
        /// </summary>
        [Test]
        public async Task DataGrid_InlineEdit_PreservesJsonIgnoreAndPrivateSetProperties()
        {
            var department = new JsonIgnoreNavigationInfo { Title = "Engineering" };
            var includedPrivateNav = new JsonIgnoreNavigationInfo { Title = "IncludedPrivate" };
            var includedPrivateGetterNav = new JsonIgnoreNavigationInfo { Title = "IncludedPrivateGetter" };
            var conditionalNullNav = new JsonIgnoreNavigationInfo { Title = "CustomNullNav" };
            var conditionalDefaultNav = new JsonIgnoreNavigationInfo { Title = "CustomDefaultNav" };
            var alwaysIncludedNav = new JsonIgnoreNavigationInfo { Title = "AlwaysIncluded" };
            var overriddenNav = new JsonIgnoreNavigationInfo { Title = "DerivedOverride" };

            var item = new JsonIgnoreEditModel(
                internalId: 7,
                includedPrivateNav: includedPrivateNav,
                privateGetterSecret: "top-secret",
                includedPrivateGetterNav: includedPrivateGetterNav)
            {
                Name = "Alice",
                Department = department,
                TokenWithDefault = 42,
                OptionalTag = null,
                ConditionalNullNav = conditionalNullNav,
                RetryCount = 0,
                ConditionalDefaultNav = conditionalDefaultNav,
                AlwaysIncludedNav = alwaysIncludedNav,
                OverriddenNav = overriddenNav
            };
            var items = new List<JsonIgnoreEditModel> { item };

            var comp = Context.Render<MudDataGrid<JsonIgnoreEditModel>>(p => p
                .Add(x => x.Items, items)
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Inline)
                .Add(x => x.EditTrigger, DataGridEditTrigger.Manual)
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<JsonIgnoreEditModel, string>>(0);
                    builder.AddAttribute(1, nameof(PropertyColumn<JsonIgnoreEditModel, string>.Property), (Expression<Func<JsonIgnoreEditModel, string>>)(x => x.Name));
                    builder.CloseComponent();

                    builder.OpenComponent<PropertyColumn<JsonIgnoreEditModel, int>>(2);
                    builder.AddAttribute(3, nameof(PropertyColumn<JsonIgnoreEditModel, int>.Property), (Expression<Func<JsonIgnoreEditModel, int>>)(x => x.RetryCount));
                    builder.CloseComponent();

                    builder.OpenComponent<TemplateColumn<JsonIgnoreEditModel>>(4);
                    builder.AddAttribute(5, nameof(TemplateColumn<JsonIgnoreEditModel>.Title), "Department");
                    builder.AddAttribute(6, nameof(TemplateColumn<JsonIgnoreEditModel>.Editable), false);
                    builder.AddAttribute(7, nameof(TemplateColumn<JsonIgnoreEditModel>.CellTemplate), (RenderFragment<CellContext<JsonIgnoreEditModel>>)(ctx => b => b.AddContent(0, ctx.Item.Department?.Title ?? "MISSING")));
                    builder.CloseComponent();
                }));

            var grid = comp.Instance;

            // Start inline editing and verify omitted properties are preserved while STJ-serialized ones remain deep-cloned.
            await comp.InvokeAsync(() => grid.SetEditingItemAsync(item));
            comp.Render();
            var editingCopy = grid.GetEditingItemOrSource(item);
            using (new AssertionScope())
            {
                editingCopy.Should().NotBeSameAs(item);
                editingCopy.Department.Should().BeSameAs(department);
                editingCopy.TokenWithDefault.Should().Be(42);
                editingCopy.InternalId.Should().Be(7);
                editingCopy.ReadPrivateGetterSecret().Should().Be("top-secret");
                editingCopy.OptionalTag.Should().BeNull();
                editingCopy.RetryCount.Should().Be(0);
                editingCopy.IncludedPrivateNav.Should().NotBeSameAs(includedPrivateNav);
                editingCopy.IncludedPrivateNav?.Title.Should().Be("IncludedPrivate");
                editingCopy.ReadIncludedPrivateGetterNav().Should().NotBeSameAs(includedPrivateGetterNav);
                editingCopy.ReadIncludedPrivateGetterNav()?.Title.Should().Be("IncludedPrivateGetter");
                editingCopy.ConditionalNullNav.Should().NotBeSameAs(conditionalNullNav);
                editingCopy.ConditionalNullNav?.Title.Should().Be("CustomNullNav");
                editingCopy.ConditionalDefaultNav.Should().NotBeSameAs(conditionalDefaultNav);
                editingCopy.ConditionalDefaultNav?.Title.Should().Be("CustomDefaultNav");
                editingCopy.AlwaysIncludedNav.Should().NotBeSameAs(alwaysIncludedNav);
                editingCopy.AlwaysIncludedNav?.Title.Should().Be("AlwaysIncluded");
                editingCopy.OverriddenNav.Should().NotBeSameAs(overriddenNav);
                editingCopy.OverriddenNav?.Title.Should().Be("DerivedOverride");
                comp.Markup.Should().Contain("Engineering");
                comp.Markup.Should().NotContain("MISSING");
            }

            // Cancelling leaves the source item untouched.
            await comp.FindAll("tbody input")[0].ChangeAsync("Temporary");
            await comp.InvokeAsync(() => grid.CancelEditingItemAsync());
            comp.Render();
            item.Name.Should().Be("Alice");
            item.Department.Should().BeSameAs(department);
            item.TokenWithDefault.Should().Be(42);
            item.InternalId.Should().Be(7);
            item.ReadPrivateGetterSecret().Should().Be("top-secret");
            item.OptionalTag.Should().BeNull();
            item.RetryCount.Should().Be(0);

            // Also verify WhenWritingDefault with non-default int (5) and null reference property (stays null, not initializer).
            item.RetryCount = 5;
            item.ConditionalDefaultNav = null;
            await comp.InvokeAsync(() => grid.SetEditingItemAsync(item));
            comp.Render();
            var secondEditingCopy = grid.GetEditingItemOrSource(item);
            using (new AssertionScope())
            {
                secondEditingCopy.RetryCount.Should().Be(5);
                secondEditingCopy.ConditionalDefaultNav.Should().BeNull();
            }

            await comp.FindAll("tbody input")[0].ChangeAsync("Bob");
            await comp.InvokeAsync(() => grid.CommitInlineEditAsync());
            comp.Render();

            using (new AssertionScope())
            {
                item.Name.Should().Be("Bob");
                item.Department.Should().BeSameAs(department);
                item.TokenWithDefault.Should().Be(42);
                item.InternalId.Should().Be(7);
                item.ReadPrivateGetterSecret().Should().Be("top-secret");
                item.OptionalTag.Should().BeNull();
                item.RetryCount.Should().Be(5);
                item.ConditionalDefaultNav.Should().BeNull();
                item.IncludedPrivateNav?.Title.Should().Be("IncludedPrivate");
                item.ReadIncludedPrivateGetterNav()?.Title.Should().Be("IncludedPrivateGetter");
                item.OverriddenNav?.Title.Should().Be("DerivedOverride");
                item.ReadWriteOnlySink().Should().BeNull();
            }
        }

        /// <summary>
        /// #6327: Form row editing preserves unedited [JsonIgnore] and non-public-accessor properties on save,
        /// and still persists intentional edits made to a [JsonIgnore] property during editing or commit.
        /// </summary>
        [Test]
        public async Task DataGrid_FormEdit_PreservesAndCommitsJsonIgnoreProperties()
        {
            var originalDepartment = new JsonIgnoreNavigationInfo { Title = "Platform" };
            var updatedDepartment = new JsonIgnoreNavigationInfo { Title = "Security" };
            var item = new JsonIgnoreEditModel(
                internalId: 19,
                includedPrivateNav: new JsonIgnoreNavigationInfo { Title = "FormPrivate" },
                privateGetterSecret: "form-secret",
                includedPrivateGetterNav: null)
            {
                Name = "Cara",
                Department = originalDepartment,
                TokenWithDefault = 55,
                OptionalTag = "staff",
                RetryCount = 0
            };
            var items = new List<JsonIgnoreEditModel> { item };
            var mutateDepartmentOnCommit = false;

            var dialogProvider = Context.Render<MudDialogProvider>();
            var comp = Context.Render<MudDataGrid<JsonIgnoreEditModel>>(p => p
                .Add(x => x.Items, items)
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Form)
                .Add(x => x.EditTrigger, DataGridEditTrigger.Manual)
                .Add(x => x.CommittedItemChanges, (Func<JsonIgnoreEditModel, Task<DataGridEditFormAction>>)(editing =>
                {
                    if (mutateDepartmentOnCommit)
                    {
                        editing.Department = updatedDepartment;
                    }

                    return Task.FromResult(DataGridEditFormAction.Close);
                }))
                .Add(x => x.Columns, builder =>
                {
                    builder.OpenComponent<PropertyColumn<JsonIgnoreEditModel, string>>(0);
                    builder.AddAttribute(1, nameof(PropertyColumn<JsonIgnoreEditModel, string>.Property), (Expression<Func<JsonIgnoreEditModel, string>>)(x => x.Name));
                    builder.CloseComponent();
                }));

            var grid = comp.Instance;

            // First save: edit Name only; [JsonIgnore] & non-public-accessor properties remain intact.
            await comp.InvokeAsync(() => grid.SetEditingItemAsync(item));
            comp.Render();
            await dialogProvider.Find("div.mud-dialog input").ChangeAsync("Dana");
            await dialogProvider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();

            using (new AssertionScope())
            {
                item.Name.Should().Be("Dana");
                item.Department.Should().BeSameAs(originalDepartment);
                item.TokenWithDefault.Should().Be(55);
                item.InternalId.Should().Be(19);
                item.ReadPrivateGetterSecret().Should().Be("form-secret");
                item.OptionalTag.Should().Be("staff");
                item.RetryCount.Should().Be(0);
            }

            // Second save: intentionally modify [JsonIgnore] property during commit and confirm it persists.
            mutateDepartmentOnCommit = true;
            await comp.InvokeAsync(() => grid.SetEditingItemAsync(item));
            comp.Render();
            await dialogProvider.Find("div.mud-dialog input").ChangeAsync("Eve");
            await dialogProvider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();

            using (new AssertionScope())
            {
                item.Name.Should().Be("Eve");
                item.Department.Should().BeSameAs(updatedDepartment);
                item.TokenWithDefault.Should().Be(55);
                item.InternalId.Should().Be(19);
                item.ReadPrivateGetterSecret().Should().Be("form-secret");
            }

            // Passing a null item does not throw when CloneStrategy returns null.
            await comp.InvokeAsync(() => grid.SetEditingItemAsync(null!));
        }

        /// <summary>
        /// #6327: Custom ICloneStrategy deep-cloning [JsonIgnore] properties is not overwritten with shallow references,
        /// and value-type (struct) rows preserve [JsonIgnore] properties on the returned editing copy without losing mutations to boxing.
        /// </summary>
        [Test]
        public async Task DataGrid_EditClone_RespectsCustomCloneStrategyAndValueTypes()
        {
            var department = new JsonIgnoreNavigationInfo { Title = "CustomStrategy" };
            var item = new JsonIgnoreEditModel(1, null, "secret", null)
            {
                Name = "Frank",
                Department = department
            };

            JsonIgnoreEditModel? startedRefCopy = null;
            var customComp = Context.Render<MudDataGrid<JsonIgnoreEditModel>>(p => p
                .Add(x => x.Items, [item])
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Inline)
                .Add(x => x.CloneStrategy, new DeepCloneDepartmentStrategy())
                .Add(x => x.StartedEditingItem, EventCallback.Factory.Create<JsonIgnoreEditModel>(this, x => startedRefCopy = x)));

            await customComp.InvokeAsync(() => customComp.Instance.SetEditingItemAsync(item));
            startedRefCopy.Should().NotBeNull();
            startedRefCopy!.Department.Should().NotBeSameAs(department);
            startedRefCopy.Department?.Title.Should().Be("CustomStrategy");

            var structItem = new JsonIgnoreStructModel { Name = "Grace", SecretToken = 42 };
            JsonIgnoreStructModel? startedStructCopy = null;
            var structComp = Context.Render<MudDataGrid<JsonIgnoreStructModel>>(p => p
                .Add(x => x.Items, [structItem])
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Inline)
                .Add(x => x.StartedEditingItem, EventCallback.Factory.Create<JsonIgnoreStructModel>(this, x => startedStructCopy = x)));

            await structComp.InvokeAsync(() => structComp.Instance.SetEditingItemAsync(structItem));
            startedStructCopy.Should().NotBeNull();
            startedStructCopy!.Value.Name.Should().Be("Grace");
            startedStructCopy.Value.SecretToken.Should().Be(42);
        }

        private class LazyNavigationOrder
        {
            public string Name { get; set; } = string.Empty;

            [JsonIgnore]
            public virtual JsonIgnoreNavigationInfo? Customer { get; set; }
        }

        // Stands in for an EF Core lazy-loading proxy whose DbContext is disposed: reading the unloaded navigation throws.
        private sealed class DisposedContextOrderProxy : LazyNavigationOrder
        {
            public override JsonIgnoreNavigationInfo? Customer
            {
                get => throw new InvalidOperationException("An attempt was made to lazy-load navigation 'Customer' after the associated DbContext was disposed.");
                set => base.Customer = value;
            }
        }

        private sealed class AddressInfo
        {
            public string Street { get; set; } = string.Empty;
        }

        private sealed class ConstructorBoundOrder
        {
            public ConstructorBoundOrder(string name, AddressInfo shipTo)
            {
                Name = name;
                ShipTo = shipTo;
            }

            public string Name { get; set; }

            public AddressInfo ShipTo { get; private set; }
        }

        /// <summary>
        /// Starting an inline edit still works when a [JsonIgnore] getter throws, as an EF Core lazy-loading navigation does after its DbContext is disposed.
        /// </summary>
        [Test]
        public async Task DataGrid_InlineEdit_JsonIgnoreGetterThatThrows_StillEdits()
        {
            var item = new DisposedContextOrderProxy { Name = "Before" };
            LazyNavigationOrder? editingCopy = null;
            var comp = Context.Render<MudDataGrid<LazyNavigationOrder>>(p => p
                .Add(x => x.Items, [item])
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Inline)
                .Add(x => x.StartedEditingItem, EventCallback.Factory.Create<LazyNavigationOrder>(this, x => editingCopy = x)));

            await comp.InvokeAsync(() => comp.Instance.SetEditingItemAsync(item));
            editingCopy.Should().NotBeNull();

            editingCopy!.Name = "After";
            await comp.InvokeAsync(() => comp.Instance.CommitInlineEditAsync());
            item.Name.Should().Be("After");
        }

        /// <summary>
        /// A property with a private setter that System.Text.Json binds through the constructor is deep-cloned, so cancelling undoes nested edits.
        /// </summary>
        [Test]
        public async Task DataGrid_InlineEdit_ConstructorBoundPrivateSetter_CancelUndoesNestedEdit()
        {
            var shipTo = new AddressInfo { Street = "Main" };
            var item = new ConstructorBoundOrder("Order", shipTo);
            ConstructorBoundOrder? editingCopy = null;
            var comp = Context.Render<MudDataGrid<ConstructorBoundOrder>>(p => p
                .Add(x => x.Items, [item])
                .Add(x => x.ReadOnly, false)
                .Add(x => x.EditMode, DataGridEditMode.Inline)
                .Add(x => x.StartedEditingItem, EventCallback.Factory.Create<ConstructorBoundOrder>(this, x => editingCopy = x)));

            await comp.InvokeAsync(() => comp.Instance.SetEditingItemAsync(item));
            editingCopy.Should().NotBeNull();
            editingCopy!.ShipTo.Should().NotBeSameAs(shipTo);

            editingCopy.ShipTo.Street = "Elm";
            await comp.InvokeAsync(() => comp.Instance.CancelEditingItemAsync());
            item.ShipTo.Street.Should().Be("Main");
        }
#nullable restore

        private sealed class BigIntegerRow
        {
            public string Name { get; set; }

            public BigInteger Units { get; set; }

            public BigInteger? Reserved { get; set; }

            public BigIntegerDetails Details { get; set; }
        }

        private sealed class BigIntegerDetails
        {
            public BigInteger Total { get; set; }
        }

        private static readonly BigInteger _bigIntegerAboveDoublePrecision = BigInteger.Parse("123456789012345678901234567890", CultureInfo.InvariantCulture);

        private static BigIntegerRow[] BigIntegerRows() =>
        [
            new() { Name = "Small", Units = 42, Details = new() { Total = 1 } },
            new() { Name = "Large", Units = _bigIntegerAboveDoublePrecision, Reserved = 7, Details = new() { Total = _bigIntegerAboveDoublePrecision } }
        ];

        private static RenderFragment BigIntegerColumns => builder =>
        {
            builder.OpenComponent<PropertyColumn<BigIntegerRow, string>>(0);
            builder.AddAttribute(1, nameof(PropertyColumn<BigIntegerRow, string>.Property), (Expression<Func<BigIntegerRow, string>>)(x => x.Name));
            builder.CloseComponent();
            builder.OpenComponent<PropertyColumn<BigIntegerRow, BigInteger>>(2);
            builder.AddAttribute(3, nameof(PropertyColumn<BigIntegerRow, BigInteger>.Property), (Expression<Func<BigIntegerRow, BigInteger>>)(x => x.Units));
            builder.CloseComponent();
            builder.OpenComponent<PropertyColumn<BigIntegerRow, BigInteger?>>(4);
            builder.AddAttribute(5, nameof(PropertyColumn<BigIntegerRow, BigInteger?>.Property), (Expression<Func<BigIntegerRow, BigInteger?>>)(x => x.Reserved));
            builder.CloseComponent();
            builder.OpenComponent<PropertyColumn<BigIntegerRow, BigInteger>>(6);
            builder.AddAttribute(7, nameof(PropertyColumn<BigIntegerRow, BigInteger>.Property), (Expression<Func<BigIntegerRow, BigInteger>>)(x => x.Details.Total));
            builder.AddAttribute(8, nameof(PropertyColumn<BigIntegerRow, BigInteger>.Culture), CultureInfo.GetCultureInfo("de-DE"));
            builder.AddAttribute(9, nameof(PropertyColumn<BigIntegerRow, BigInteger>.Format), "N0");
            builder.CloseComponent();
        };

        /// <summary>
        /// #11089: BigInteger columns show every digit, and get no built-in editor because it would round values to a double.
        /// </summary>
        [TestCase(DataGridEditMode.Form, 0)]
        [TestCase(DataGridEditMode.Cell, 2)]
        public void DataGridBigIntegerColumn_ShowsExactValueWithoutEditor(DataGridEditMode editMode, int expectedInputs)
        {
            var comp = Context.Render<MudDataGrid<BigIntegerRow>>(parameters => parameters
                .Add(p => p.Items, BigIntegerRows())
                .Add(p => p.ReadOnly, false)
                .Add(p => p.EditMode, editMode)
                .Add(p => p.Columns, BigIntegerColumns));

            comp.FindAll("tbody td").Select(x => x.TextContent.Trim()).Where((_, index) => index % 4 != 0).Should().Equal(
                "42", "", "1",
                "123456789012345678901234567890", "7", "123.456.789.012.345.678.901.234.567.890");
            // Only the two Name cells are editable.
            comp.FindAll("tbody input").Count.Should().Be(expectedInputs);
        }

        /// <summary>
        /// #11089: Saving a row keeps the BigInteger values the user did not touch, including those in nested objects.
        /// </summary>
        [Test]
        public async Task DataGridBigIntegerColumn_SavingRow_KeepsValues()
        {
            var dialogProvider = Context.Render<MudDialogProvider>();
            var row = BigIntegerRows()[1];
            var comp = Context.Render<MudDataGrid<BigIntegerRow>>(parameters => parameters
                .Add(p => p.Items, [row])
                .Add(p => p.ReadOnly, false)
                .Add(p => p.EditMode, DataGridEditMode.Form)
                .Add(p => p.Columns, BigIntegerColumns));

            await comp.InvokeAsync(() => comp.Instance.SetEditingItemAsync(row));
            comp.Render();
            await dialogProvider.FindAll("div.mud-dialog input").Should().ContainSingle().Subject.ChangeAsync("Renamed");
            await dialogProvider.Find(".mud-dialog-actions .mud-button-filled-primary").ClickAsync();

            using (new AssertionScope())
            {
                row.Name.Should().Be("Renamed");
                row.Units.Should().Be(_bigIntegerAboveDoublePrecision);
                row.Reserved.Should().Be(new BigInteger(7));
                row.Details.Total.Should().Be(_bigIntegerAboveDoublePrecision);
            }
        }

        /// <summary>
        /// #11089: A BigInteger filter value set in code matches exactly and shows in the filter panel, and a number typed there filters the rows.
        /// </summary>
        [Test]
        public async Task DataGridBigIntegerColumn_Filters()
        {
            var popoverProvider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDataGrid<BigIntegerRow>>(parameters => parameters
                .Add(p => p.Items, BigIntegerRows())
                .Add(p => p.Filterable, true)
                .Add(p => p.Columns, BigIntegerColumns));
            IEnumerable<string> VisibleNames() => comp.FindAll("tbody tr").Select(x => x.QuerySelector("td").TextContent.Trim());

            await comp.InvokeAsync(() => comp.Instance.AddFilterAsync(new FilterDefinition<BigIntegerRow>
            {
                Column = comp.Instance.RenderedColumns[1],
                Operator = FilterOperator.Number.Equal,
                Value = _bigIntegerAboveDoublePrecision
            }));

            VisibleNames().Should().Equal("Large");
            var valueField = popoverProvider.FindComponent<MudNumericField<double?>>();
            valueField.Instance.GetState(x => x.Value).Should().Be((double)_bigIntegerAboveDoublePrecision);

            await valueField.Find("input").InputAsync("42");

            VisibleNames().Should().Equal("Small");
        }

        private static readonly object[] _numberFilterValuesSetInCode = [new BigInteger(42), 42];

        /// <summary>
        /// #11089: The filter row shows a number set in code whether or not it is a double.
        /// </summary>
        [TestCaseSource(nameof(_numberFilterValuesSetInCode))]
        public async Task DataGridBigIntegerColumn_FilterRow_ShowsValueSetInCode(object value)
        {
            var comp = Context.Render<MudDataGrid<BigIntegerRow>>(parameters => parameters
                .Add(p => p.Items, BigIntegerRows())
                .Add(p => p.Filterable, true)
                .Add(p => p.FilterMode, DataGridFilterMode.ColumnFilterRow)
                .Add(p => p.Columns, BigIntegerColumns));
            var unitsCell = comp.FindComponents<FilterHeaderCell<BigIntegerRow>>()[1];
            var definition = unitsCell.Instance.Column.FilterContext.FilterDefinition!;
            definition.Operator = FilterOperator.Number.Equal;
            definition.Value = value;

            await comp.InvokeAsync(() => unitsCell.Instance.ApplyFilterAsync(definition));

            comp.FindAll("tbody tr").Should().ContainSingle();
            unitsCell.Find("input").GetAttribute("value").Should().Be("42");
        }
    }
}
