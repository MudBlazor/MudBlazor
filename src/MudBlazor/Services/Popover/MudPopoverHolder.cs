// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.AspNetCore.Components;

namespace MudBlazor;

/// <summary>
/// Holds the state for a single popover instance managed by <see cref="PopoverService"/>.
/// </summary>
/// <remarks>
/// This is a mutable container used internally to track the render fragment, styling, and lifecycle metadata while a popover is active or queued for updates.
/// </remarks>
internal class MudPopoverHolder : IMudPopoverHolder
{
    private readonly TimeProvider _timeProvider;
    private DateTimeOffset? _activationTime;

    /// <inheritdoc />
    public Guid Id { get; }

    /// <inheritdoc />
    public RenderFragment? Fragment { get; internal set; }

    /// <inheritdoc />
    public bool IsConnected { get; internal set; }

    /// <inheritdoc />
    public bool IsDetached { get; internal set; }

    /// <inheritdoc />
    public string? Class { get; private set; }

    /// <inheritdoc />
    public string? Style { get; private set; }

    /// <inheritdoc />
    public object? Tag { get; private set; }

    /// <inheritdoc />
    public bool ShowContent { get; private set; }

    /// <inheritdoc />
    public DateTime? ActivationDate => _activationTime is { } time
        ? TimeZoneInfo.ConvertTime(time, _timeProvider.LocalTimeZone).DateTime
        : null;

    internal long ActivationTicks => _activationTime?.UtcTicks ?? 0;

    /// <inheritdoc />
    public Dictionary<string, object?> UserAttributes { get; set; } = new();

    /// <inheritdoc />
    public MudRender? ElementReference { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="MudPopoverHolder"/> class.
    /// </summary>
    /// <param name="id">The unique identifier of the popover.</param>
    /// <param name="timeProvider">The time provider for obtaining the current time.</param>
    public MudPopoverHolder(Guid id, TimeProvider timeProvider)
    {
        Id = id;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Sets the CSS class of the popover.
    /// </summary>
    /// <param name="class">The CSS class of the popover.</param>
    /// <returns>The updated <see cref="MudPopoverHolder"/> instance.</returns>
    public MudPopoverHolder SetClass(string @class)
    {
        Class = @class;

        return this;
    }

    /// <summary>
    /// Sets the inline styles of the popover.
    /// </summary>
    /// <param name="style">The inline styles of the popover.</param>
    /// <returns>The updated <see cref="MudPopoverHolder"/> instance.</returns>
    public MudPopoverHolder SetStyle(string style)
    {
        Style = style;

        return this;
    }

    /// <summary>
    /// Sets the visibility of the popover content.
    /// </summary>
    /// <param name="showContent">A value indicating whether the popover is visible.</param>
    /// <returns>The updated <see cref="MudPopoverHolder"/> instance.</returns>
    public MudPopoverHolder SetShowContent(bool showContent)
    {
        ShowContent = showContent;
        _activationTime = showContent ? _timeProvider.GetUtcNow() : null;

        return this;
    }

    /// <summary>
    /// Sets the user-defined data object attached to the component.
    /// </summary>
    /// <param name="tag">The user-defined data object.</param>
    /// <returns>The updated <see cref="MudPopoverHolder"/> instance.</returns>
    public MudPopoverHolder SetTag(object? tag)
    {
        Tag = tag;

        return this;
    }

    /// <summary>
    /// Sets the user-defined attributes added to the component.
    /// </summary>
    /// <param name="userAttributes">The user-defined attributes.</param>
    /// <returns>The updated <see cref="MudPopoverHolder"/> instance.</returns>
    public MudPopoverHolder SetUserAttributes(Dictionary<string, object?> userAttributes)
    {
        UserAttributes = userAttributes;

        return this;
    }

    /// <summary>
    /// Sets the content of the popover.
    /// </summary>
    /// <param name="renderFragment">The new content of the popover.</param>
    /// <returns>The updated <see cref="MudPopoverHolder"/> instance.</returns>
    public MudPopoverHolder SetFragment(RenderFragment? renderFragment)
    {
        Fragment = renderFragment;

        return this;
    }
}
