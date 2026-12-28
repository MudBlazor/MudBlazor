// Copyright (c) 2019 Blazored (https://github.com/Blazored)
// See https://github.com/Blazored
// License: MIT
// Copyright (c) 2020 Adapted by MudBlazor

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace MudBlazor
{
    /// <summary>
    /// An instance of a <see cref="MudDialog"/>.
    /// </summary>
    /// <seealso cref="DialogReference" />
    public interface IDialogReference
    {
        /// <summary>
        /// The unique ID of this dialog.
        /// </summary>
        Guid Id { get; }

        /// <summary>
        /// The options used for this dialog.
        /// </summary>
        DialogOptions? Options { get; }

        /// <summary>
        /// The content within this dialog.
        /// </summary>
        RenderFragment? RenderFragment { get; set; }

        /// <summary>
        /// The result of closing the dialog.
        /// </summary>
        Task<DialogResult?> Result { get; }

        TaskCompletionSource<bool> RenderCompleteTaskCompletionSource { get; }

        /// <summary>
        /// Hides the dialog.
        /// </summary>
        void Close();

        /// <summary>
        /// Hides the dialog and returns a result.
        /// </summary>
        /// <param name="result">The result of closing the dialog.</param>
        void Close(DialogResult? result);

        /// <summary>
        /// Notifies that this dialog has been dismissed.
        /// </summary>
        /// <param name="result">The result of closing the dialog.</param>
        /// <returns>Returns <c>true</c> if the result was set successfully.</returns>
        bool Dismiss(DialogResult? result);

        /// <summary>
        /// The dialog linked to this reference.
        /// </summary>
        object? Dialog { get; }

        /// <summary>
        /// Replaces the dialog content.
        /// </summary>
        /// <param name="rf">The new content to use.</param>
        void InjectRenderFragment(RenderFragment rf);

        /// <summary>
        /// Replaces the dialog with the specified reference.
        /// </summary>
        /// <param name="inst">The new dialog to use.</param>
        void InjectDialog(object inst);

        /// <summary>
        /// Replaces the dialog options.
        /// </summary>
        /// <param name="options">The new options to use</param>
        void InjectOptions(DialogOptions options);

        /// <summary>
        /// Gets the result of closing the dialog.
        /// </summary>
        /// <typeparam name="T">The type of value to return.</typeparam>
        /// <returns>The data the dialog was closed with, or the default value of <c>T</c> if there is none, such as after canceling, or if it can't be cast.</returns>
        Task<T?> GetReturnValueAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] T>();
    }
}
