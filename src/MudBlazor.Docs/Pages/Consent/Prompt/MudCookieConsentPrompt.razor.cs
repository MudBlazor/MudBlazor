// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using MudBlazor.Docs.Services;

namespace MudBlazor.Docs.Pages.Consent.Prompt;

#nullable enable
public partial class MudCookieConsentPrompt : ComponentBase, IDisposable
{
    [Inject]
    protected ICookieConsentService ConsentService { get; set; } = null!;

    protected override void OnInitialized()
    {
        ConsentService.StateChanged += OnStateChanged;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await ConsentService.InitializeAsync();
        }
    }

    private Task AcceptAsync(bool all)
    {
        return all
            ? ConsentService.AcceptAllAsync()
            : ConsentService.AcceptNecessaryOnlyAsync();
    }

    private void OnStateChanged()
    {
        _ = InvokeAsync(StateHasChanged);
    }

    public void Dispose()
    {
        ConsentService.StateChanged -= OnStateChanged;
    }
}
