// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace MudBlazor.Docs.Services;

#nullable enable

/// <summary>
/// Notifies the host when a docs route resolves to NotFound during prerendering.
/// </summary>
public interface IDocsNotFoundNotifier
{
    void NotifyNotFound();
}

internal sealed class NoOpDocsNotFoundNotifier : IDocsNotFoundNotifier
{
    public void NotifyNotFound()
    {
    }
}
