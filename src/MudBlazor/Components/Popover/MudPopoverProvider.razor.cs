// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.AspNetCore.Components;
using MudBlazor.Interfaces;

namespace MudBlazor
{

    /// <summary>
    /// A required component which manages all MudBlazor popovers.
    /// </summary>
    /// <remarks>
    /// This component is required for MudBlazor components to display popovers properly.  It is typically added to your main layout page.
    /// </remarks>
    /// <seealso cref="MudThemeProvider"/>
    /// <seealso cref="MudDialogProvider"/>
    /// <seealso cref="MudSnackbarProvider"/>
    public partial class MudPopoverProvider : IDisposable, IPopoverObserver
    {
        private bool _isConnectedToService;
        private bool _providerRendered;

        [Inject]
        internal IPopoverService PopoverService { get; set; } = null!;

        // A custom IPopoverService has no scope id, so the attribute is omitted and the scripts fall back to the container class.
        internal string? ProviderId => (PopoverService as global::MudBlazor.PopoverService)?.ProviderId;

        /// <summary>
        /// Controls whether this provider is enabled.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.
        /// If more than one <see cref="MudPopoverProvider"/> is detected, this property will be <c>false</c> to ensure only one instance is active.
        /// Can be overridden by setting a cascading parameter of <c>UsePopoverProvider</c> to <c>false</c>.
        /// </remarks>
        [CascadingParameter(Name = "UsePopoverProvider")]
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Releases resources used by this provider.
        /// </summary>
        public void Dispose()
        {
            _providerRendered = false;
            PopoverService.Unsubscribe(this);
        }

        /// <inheritdoc />
        protected override void OnInitialized()
        {
            if (!Enabled)
            {
                return;
            }

            PopoverService.Subscribe(this);
            _isConnectedToService = true;
        }

        /// <inheritdoc />
        protected override void OnParametersSet()
        {
            base.OnParametersSet();

            if (!Enabled && _isConnectedToService)
            {
                PopoverService.Unsubscribe(this);
                _isConnectedToService = false;

                return;
            }

            // Let's in our new case ignore _isConnectedToService and always update the subscription except Enabled = false. The manager is specifically designed for it.
            // The reason is because If an observer throws an exception during the PopoverCollectionUpdatedNotification, indicating a malfunction, it will be automatically unsubscribed.
            if (Enabled)
            {
                PopoverService.Subscribe(this);
            }
        }

        /// <inheritdoc />
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            var providerAppeared = Enabled && !_providerRendered;
            _providerRendered = Enabled;
            // Snapshot before the duplicate check yields so new popovers can connect through their own first render.
            var staleHolders = providerAppeared
                ? PopoverService.ActivePopovers.OfType<MudPopoverHolder>().Where(holder => holder.ConnectAttempted).ToArray()
                : [];

            if (firstRender && Enabled && PopoverService.PopoverOptions.ThrowOnDuplicateProvider)
            {
                if (await PopoverService.GetProviderCountAsync() > 1)
                {
                    throw new InvalidOperationException("Duplicate MudPopoverProvider detected. Please ensure there is only one provider, or disable this warning with PopoverOptions.ThrowOnDuplicateProvider.");
                }
            }

            if (providerAppeared && _providerRendered)
            {
                // A replacement container renders new content nodes even when the popover components survived.
                // Use the holders' owning services so decorators that forward ActivePopovers work too.
                foreach (var holder in staleHolders)
                {
                    if (!_providerRendered)
                    {
                        break;
                    }

                    if (holder.Owner is { } owner)
                    {
                        await owner.ReconnectPopoverAsync(holder);
                    }
                }
            }

            await base.OnAfterRenderAsync(firstRender);
        }

        /// <inheritdoc />
        Guid IPopoverObserver.Id { get; } = Guid.NewGuid();

        /// <inheritdoc />
        async Task IPopoverObserver.PopoverCollectionUpdatedNotificationAsync(PopoverHolderContainer container, CancellationToken cancellationToken)
        {
            switch (container.Operation)
            {
                // Update popover individually
                case PopoverHolderOperation.Update:
                    {
                        foreach (var holder in container.Holders)
                        {
                            if (cancellationToken.IsCancellationRequested)
                            {
                                return;
                            }

                            if (holder.ElementReference is IMudStateHasChanged stateHasChanged)
                            {
                                await InvokeAsync(stateHasChanged.StateHasChanged);
                            }
                        }

                        break;
                    }
                // Update whole MudPopoverProvider
                case PopoverHolderOperation.Create:
                case PopoverHolderOperation.Remove:
                    await InvokeAsync(StateHasChanged);
                    break;
            }
        }
    }
}
