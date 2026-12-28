namespace MudBlazor.Utilities;

/// <summary>
/// Contains the JavaScript modifier key names used by <see cref="MudHotkey"/>.
/// </summary>
/// <remarks>
/// Each modifier matches both the left and the right key.
/// </remarks>
public enum JsKeyModifier
{
    // The values are those of the removed ShiftLeft, ControlLeft, AltLeft and MetaLeft members.
    // A library compiled against the old enum then keeps matching the same modifier without a rebuild.
    // The removed Right members (1, 3, 5, 7) match nothing, as they did before.

    /// <summary>
    /// The Shift key.
    /// </summary>
    Shift = 0,

    /// <summary>
    /// The Control key.
    /// </summary>
    Control = 2,

    /// <summary>
    /// The Alt key, or Option on macOS.
    /// </summary>
    Alt = 4,

    /// <summary>
    /// The Meta key: Windows on Windows, Command on macOS.
    /// </summary>
    Meta = 6
}
