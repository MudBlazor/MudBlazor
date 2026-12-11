// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace MudBlazor.UnitTests.TestComponents.Tabs;

/// <summary>MudTabs that counts its own renders (bUnit's render count also counts the renders of the panels inside).</summary>
[ViewerHidden]
public class RenderCountingTabs : MudTabs
{
    private readonly List<Task> _afterRenders = [];

    public int OwnRenders { get; private set; }

    /// <summary>Whether an after-render call has not finished yet, such as a layout round that waits for the resize observer.</summary>
    public bool HasRunningAfterRender
    {
        get
        {
            lock (_afterRenders)
                return _afterRenders.Exists(task => !task.IsCompleted);
        }
    }

    /// <summary>Completes when the after-render calls made so far have finished.</summary>
    public Task AfterRendersFinished
    {
        get
        {
            lock (_afterRenders)
                return Task.WhenAll(_afterRenders);
        }
    }

    protected override void OnAfterRender(bool firstRender)
    {
        OwnRenders++;
        base.OnAfterRender(firstRender);
    }

    protected override Task OnAfterRenderAsync(bool firstRender)
    {
        var task = base.OnAfterRenderAsync(firstRender);
        lock (_afterRenders)
            _afterRenders.Add(task);

        return task;
    }
}
