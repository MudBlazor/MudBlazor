// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using Bunit;
using MudBlazor.Docs.Examples;
using MudBlazor.UnitTests.Shared;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Examples;

[TestFixture]
public class TreeViewFilteringExampleTests : BunitTest
{
    [Test]
    public async Task Filter_TypeClearAndRetype_UpdatesVisibleItemsWithoutError()
    {
        var comp = Context.Render<TreeViewFilteringExample>();

        VisibleItems(comp).Should().Contain("All Mail").And.Contain("Trash").And.Contain("Forums").And.Contain("History");

        await comp.Find("input").InputAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "Forums" });
        comp.WaitForAssertion(() =>
        {
            VisibleItems(comp).Should().Contain("Categories").And.Contain("Forums");
            VisibleItems(comp).Should().NotContain("All Mail").And.NotContain("Trash").And.NotContain("History");
        });

        await comp.Find("button.mud-input-clear-button").ClickAsync();
        comp.WaitForAssertion(() =>
        {
            VisibleItems(comp).Should().Contain("All Mail").And.Contain("Trash").And.Contain("Forums").And.Contain("History");
        });

        await comp.Find("input").InputAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "Trash" });
        comp.WaitForAssertion(() =>
        {
            VisibleItems(comp).Should().Contain("Trash");
            VisibleItems(comp).Should().NotContain("All Mail").And.NotContain("Forums").And.NotContain("History");
        });
    }

    private static IReadOnlyList<string> VisibleItems(IRenderedComponent<TreeViewFilteringExample> comp)
        => comp.FindAll(".mud-treeview-item-label").Select(x => x.TextContent.Trim()).ToList();
}
