// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace MudBlazor.UnitTests.TestComponents.Tabs;

/// <summary>MudTabs that counts its own renders (bUnit's render count also counts the renders of the panels inside).</summary>
public class RenderCountingTabs : MudTabs
{
    public int OwnRenders { get; private set; }

    protected override void OnAfterRender(bool firstRender)
    {
        OwnRenders++;
        base.OnAfterRender(firstRender);
    }
}
