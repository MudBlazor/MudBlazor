namespace MudBlazor
{
    /// <summary>
    /// The disabled and read-only state that a <see cref="MudForm"/>, a <see cref="MudRadioGroup{T}"/> or the custom content of a <see cref="MudFileUpload{T}"/> passes to the components inside it.
    /// </summary>
    /// <remarks>
    /// Read it with an unnamed <c>[CascadingParameter]</c>.
    /// It is cascaded with <c>IsFixed</c>, so a change doesn't re-render the components that read it.
    /// Subscribe to <see cref="Changed"/> to re-render, and unsubscribe when the component is disposed.
    /// </remarks>
    public sealed class FormStateContext
    {
        private List<IFormStateListener>? _listeners;

        internal FormStateContext()
        {
        }

        /// <summary>
        /// Whether the components inside are disabled.
        /// </summary>
        /// <remarks>
        /// Includes the state of any form, radio group or file upload around the one that supplies this context.
        /// </remarks>
        public bool Disabled { get; private set; }

        /// <summary>
        /// Whether the components inside are read-only.
        /// </summary>
        /// <remarks>
        /// Includes the state of any form, radio group or file upload around the one that supplies this context.
        /// </remarks>
        public bool ReadOnly { get; private set; }

        /// <summary>
        /// Occurs after <see cref="Disabled"/> or <see cref="ReadOnly"/> changes.
        /// </summary>
        /// <remarks>
        /// Raised on the renderer's synchronization context, so a handler can call <c>StateHasChanged</c> directly.
        /// </remarks>
        public event Action? Changed;

        internal void Subscribe(IFormStateListener listener) => (_listeners ??= []).Add(listener);

        internal void Unsubscribe(IFormStateListener listener) => _listeners?.Remove(listener);

        internal void Update(bool disabled, bool readOnly)
        {
            if (disabled == Disabled && readOnly == ReadOnly)
            {
                return;
            }

            Disabled = disabled;
            ReadOnly = readOnly;
            if (_listeners is not null)
            {
                // A listener can dispose others while it re-renders, so it iterates a copy.
                foreach (var listener in _listeners.ToArray())
                {
                    listener.OnFormStateChanged();
                }
            }

            Changed?.Invoke();
        }
    }

    /// <summary>
    /// A MudBlazor component that re-renders when the <see cref="FormStateContext"/> above it changes.
    /// </summary>
    /// <remarks>
    /// MudBlazor's own readers register here rather than through <see cref="FormStateContext.Changed"/>, which costs a list entry instead of a delegate per reader.
    /// </remarks>
    internal interface IFormStateListener
    {
        void OnFormStateChanged();
    }
}
