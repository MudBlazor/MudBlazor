// Copyright (c) 2019 Blazored (https://github.com/Blazored)
// See https://github.com/Blazored
// License: MIT
// Copyright (c) 2020 Adapted by MudBlazor

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace MudBlazor
{
    /// <summary>
    /// Handle for an active <see cref="MudDialog"/> instance.
    /// </summary>
    /// <remarks>
    /// Use this to close dialogs, await results, or access the rendered fragment after creation.
    /// </remarks>
    /// <seealso cref="MudDialog"/>
    /// <seealso cref="MudDialogContainer"/>
    /// <seealso cref="MudDialogProvider"/>
    /// <seealso cref="DialogOptions"/>
    /// <seealso cref="DialogParameters{T}"/>
    /// <seealso cref="DialogService"/>
    public class DialogReference : IDialogReference
    {
        private readonly TaskCompletionSource<DialogResult?> _resultCompletion = new();

        private readonly IDialogService _dialogService;

        /// <summary>
        /// Creates a new instance.
        /// </summary>
        /// <param name="dialogInstanceId">The unique ID of the dialog.</param>
        /// <param name="dialogService">The service used to manage dialogs.</param>
        public DialogReference(Guid dialogInstanceId, IDialogService dialogService)
        {
            Id = dialogInstanceId;
            _dialogService = dialogService;
        }

        /// <inheritdoc />
        public void Close()
        {
            _dialogService.Close(this);
        }

        /// <inheritdoc />
        public void Close(DialogResult? result)
        {
            _dialogService.Close(this, result);
        }

        /// <inheritdoc />
        public virtual bool Dismiss(DialogResult? result)
        {
            return _resultCompletion.TrySetResult(result);
        }

        /// <inheritdoc />
        public Guid Id { get; }

        /// <inheritdoc />
        public DialogOptions? Options { get; private set; }

        /// <inheritdoc />
        public object? Dialog { get; private set; }

        /// <inheritdoc />
        public RenderFragment? RenderFragment { get; set; }

        /// <inheritdoc />
        public Task<DialogResult?> Result => _resultCompletion.Task;

        TaskCompletionSource<bool> IDialogReference.RenderCompleteTaskCompletionSource { get; } = new();

        /// <inheritdoc />
        public void InjectDialog(object inst)
        {
            Dialog = inst;
        }

        /// <inheritdoc />
        public void InjectRenderFragment(RenderFragment rf)
        {
            RenderFragment = rf;
        }

        /// <inheritdoc />
        public void InjectOptions(DialogOptions options)
        {
            Options = options;
        }

        /// <inheritdoc />
        public async Task<T?> GetReturnValueAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] T>()
        {
            var result = await Result;
            try
            {
                return result?.Data is null ? default : (T?)result.Data;
            }
            catch (InvalidCastException)
            {
                Debug.WriteLine($"Could not cast return value to {typeof(T)}, returning default.");
                return default;
            }
        }
    }
}
