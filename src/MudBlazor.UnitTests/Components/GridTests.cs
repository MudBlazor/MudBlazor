// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using Bunit;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components;

public class GridTests : BunitTest
{
    /// <summary>
    /// Removing a responsive size restores inheritance from the previous breakpoint.
    /// </summary>
    [Test]
    public async Task GridItem_ClearsOnlyTheRequestedBreakpoints()
    {
        var item = Context.Render<MudItem>(p => p
            .Add(x => x.xs, 12).Add(x => x.lg, 6).Add(x => x.xl, 4).Add(x => x.xxl, 3));
        item.Find(".mud-grid-item").ClassList.Should().Contain(["mud-grid-item-lg-6", "mud-grid-item-xl-4", "mud-grid-item-xxl-3"]);

        await item.SetParametersAndRenderAsync(p => p.Add(x => x.lg, 0).Add(x => x.xxl, 0));
        var classes = item.Find(".mud-grid-item").ClassList;
        classes.Should().Contain(["mud-grid-item-xs-12", "mud-grid-item-xl-4"]);
        classes.Should().NotContain(c => c.StartsWith("mud-grid-item-lg-", StringComparison.Ordinal) || c.StartsWith("mud-grid-item-xxl-", StringComparison.Ordinal));
    }
}
