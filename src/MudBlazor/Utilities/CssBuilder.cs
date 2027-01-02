// Copyright (c) 2011 - 2019 Ed Charbeneau
// License: MIT
// See https://github.com/EdCharbeneau

using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;

namespace MudBlazor.Utilities
{
    /// <summary>
    /// Builds a space-separated CSS class string with conditionally added classes for a component's markup.
    /// </summary>
    public readonly struct CssBuilder
    {
        internal readonly StringBuilder _stringBuilder;

        /// <summary>
        /// Creates a new instance of CssBuilder with the specified initial value.
        /// </summary>
        /// <remarks>
        /// Call <see cref="Build"/> to return the completed CSS classes as a string. 
        /// </remarks>
        /// <param name="value">The initial CSS class value.</param>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        public static CssBuilder Default(string value) => new(value);

        /// <summary>
        /// Creates an empty instance of CssBuilder.
        /// </summary>
        /// <remarks>
        /// Call <see cref="Build"/> to return the completed CSS classes as a string. 
        /// </remarks>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        public static CssBuilder Empty() => new();

        /// <summary>
        /// Creates an empty instance of CssBuilder.
        /// </summary>
        /// <remarks>
        /// Call <see cref="Build"/> to return the completed CSS classes as a string. 
        /// </remarks>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        public CssBuilder()
        {
            _stringBuilder = StringBuilderCache.Acquire();
        }

        /// <summary>
        /// Initializes a new instance of the CssBuilder class with the specified initial value.
        /// </summary>
        /// <remarks>
        /// Call <see cref="Build"/> to return the completed CSS classes as a string. 
        /// </remarks>
        /// <param name="value">The initial CSS class value.</param>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        public CssBuilder(string? value) : this()
        {
            if (!string.IsNullOrEmpty(value))
            {
                _stringBuilder.Append(value);
            }
        }

        /// <summary>
        /// Adds a raw string to the builder that will be concatenated with the next class or value added to the builder.
        /// </summary>
        /// <param name="value">The string value to add.</param>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        public CssBuilder AddValue(string? value)
        {
            if (value is not null)
            {
                _stringBuilder.Append(value);
            }
            return this;
        }

        /// <summary>
        /// Adds a CSS class to the builder with a space separator.
        /// </summary>
        /// <param name="value">The CSS class to add.</param>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        public CssBuilder AddClass(string? value)
        {
            // AddValue appends raw text, so even an empty class needs to separate it from the previous class.
            if (_stringBuilder.Length > 0)
            {
                _stringBuilder.Append(' ');
            }

            _stringBuilder.Append(value);
            return this;
        }

        /// <summary>
        /// Adds an interpolated CSS class directly to the builder with a space separator, avoiding intermediate string allocations.
        /// </summary>
        /// <param name="value">The interpolated string handler that appends directly to this builder.</param>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        internal CssBuilder AddClass([InterpolatedStringHandlerArgument("")] ref CssClassInterpolatedStringHandler value) => this;

        /// <summary>
        /// Adds a conditional interpolated CSS class directly to the builder with a space separator.
        /// </summary>
        /// <remarks>
        /// When <paramref name="when"/> is <c>false</c>, the interpolated expression is not evaluated and nothing is allocated.
        /// </remarks>
        /// <param name="when">The condition in which the CSS class is added.</param>
        /// <param name="value">The interpolated string handler that appends directly to this builder.</param>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        internal CssBuilder AddClass(bool when, [InterpolatedStringHandlerArgument("", nameof(when))] ref CssClassInterpolatedStringHandler value) => this;

        /// <summary>
        /// Adds a conditional CSS class to the builder with a space separator.
        /// </summary>
        /// <param name="value">The CSS class to conditionally add.</param>
        /// <param name="when">The nullable condition in which the CSS class is added.</param>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        public CssBuilder AddClass(string? value, bool when) => when ? AddClass(value) : this;

        /// <summary>
        /// Adds a conditional CSS class to the builder with space separator.
        /// </summary>
        /// <param name="value">CSS class to conditionally add.</param>
        /// <param name="when">Nullable condition in which the CSS class is added.</param>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        public CssBuilder AddClass(string? value, bool? when) => when == true ? AddClass(value) : this;

        /// <summary>
        /// Adds a conditional CSS class to the builder with a space separator.
        /// </summary>
        /// <param name="value">The CSS class to conditionally add.</param>
        /// <param name="when">The condition in which the CSS class is added.</param>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        public CssBuilder AddClass(string? value, Func<bool>? when) => AddClass(value, when is not null && when());

        /// <summary>
        /// Adds a conditional CSS class to the builder with a space separator.
        /// </summary>
        /// <param name="value">The function that returns a CSS class to conditionally add.</param>
        /// <param name="when">The condition in which the CSS class is added.</param>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        public CssBuilder AddClass(Func<string?> value, bool when = true) => when ? AddClass(value()) : this;

        /// <summary>
        /// Adds a conditional CSS class to the builder with a space separator.
        /// </summary>
        /// <param name="value">The function that returns a CSS class to conditionally add.</param>
        /// <param name="when">The condition in which the CSS class is added.</param>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        public CssBuilder AddClass(Func<string?> value, Func<bool>? when = null) => AddClass(value, when is not null && when());

        /// <summary>
        /// Adds a conditional nested CssBuilder to the builder with a space separator.
        /// </summary>
        /// <param name="builder">The CssBuilder to conditionally add.</param>
        /// <param name="when">The condition in which the CssBuilder is added.</param>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        public CssBuilder AddClass(CssBuilder builder, bool when = true) => when ? AddClass(builder.Build()) : this;

        /// <summary>
        /// Adds a conditional CSS class to the builder with a space separator.
        /// </summary>
        /// <param name="builder">The CssBuilder to conditionally add.</param>
        /// <param name="when">The condition in which the CSS class is added.</param>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        public CssBuilder AddClass(CssBuilder builder, Func<bool>? when = null) => AddClass(builder, when is not null && when());

        /// <summary>
        /// Adds a conditional CSS class when it exists in a dictionary to the builder with a space separator.
        /// This is a null-safe operation.
        /// </summary>
        /// <param name="additionalAttributes">Additional attribute splat parameters.</param>
        /// <returns>The <see cref="CssBuilder"/> instance.</returns>
        public CssBuilder AddClassFromAttributes(IReadOnlyDictionary<string, object>? additionalAttributes)
        {
            if (additionalAttributes is null)
            {
                return this;
            }

            if (additionalAttributes.TryGetValue("class", out var result))
            {
                return AddClass(result.ToString());
            }

            return this;
        }

        /// <summary>
        /// Finalizes the completed CSS classes as a string.
        /// </summary>
        /// <returns>The string representation of the CSS classes.</returns>
        public string Build()
        {
            if (_stringBuilder.Length == 0)
            {
                StringBuilderCache.Release(_stringBuilder);
                return string.Empty;
            }

            return StringBuilderCache.GetStringAndRelease(_stringBuilder).Trim();
        }

        // ToString should only and always call Build to finalize the rendered string.
        /// <inheritdoc />
        public override string ToString() => Build();
    }

    /// <summary>
    /// Interpolated string handler for <see cref="CssBuilder"/> that appends directly into its underlying buffer.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    [InterpolatedStringHandler]
    internal ref struct CssClassInterpolatedStringHandler
    {
        private readonly StringBuilder? _stringBuilder;
        private bool _needsSpace;

        /// <summary>
        /// Initializes a new instance of <see cref="CssClassInterpolatedStringHandler"/>.
        /// </summary>
        public CssClassInterpolatedStringHandler(int literalLength, int formattedCount, CssBuilder builder)
        {
            _stringBuilder = builder._stringBuilder;
            _needsSpace = _stringBuilder.Length > 0;
        }

        /// <summary>
        /// Initializes a new instance of <see cref="CssClassInterpolatedStringHandler"/> that skips formatting when <paramref name="when"/> is <c>false</c>.
        /// </summary>
        public CssClassInterpolatedStringHandler(int literalLength, int formattedCount, CssBuilder builder, bool when, out bool shouldAppend)
        {
            if (!when)
            {
                _stringBuilder = null;
                _needsSpace = false;
                shouldAppend = false;
                return;
            }

            _stringBuilder = builder._stringBuilder;
            _needsSpace = _stringBuilder.Length > 0;
            shouldAppend = true;
        }

        private void WriteLeadingSpaceIfNeeded()
        {
            if (_needsSpace)
            {
                _stringBuilder!.Append(' ');
                _needsSpace = false;
            }
        }

        /// <summary>
        /// Appends a literal string segment.
        /// </summary>
        public void AppendLiteral(string value)
        {
            if (value.Length == 0)
            {
                return;
            }

            WriteLeadingSpaceIfNeeded();
            _stringBuilder!.Append(value);
        }

        /// <summary>
        /// Appends a formatted string value.
        /// </summary>
        public void AppendFormatted(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            WriteLeadingSpaceIfNeeded();
            _stringBuilder!.Append(value);
        }

        /// <summary>
        /// Appends a formatted character span.
        /// </summary>
        public void AppendFormatted(ReadOnlySpan<char> value)
        {
            if (value.IsEmpty)
            {
                return;
            }

            WriteLeadingSpaceIfNeeded();
            _stringBuilder!.Append(value);
        }

        /// <summary>
        /// Appends a formatted integer value without intermediate string allocation.
        /// </summary>
        public void AppendFormatted(int value)
        {
            WriteLeadingSpaceIfNeeded();
            _stringBuilder!.Append(value);
        }

        /// <summary>
        /// Appends a formatted value of type <typeparamref name="T"/>.
        /// </summary>
        public void AppendFormatted<T>(T value)
        {
            if (value is null)
            {
                return;
            }

            if (value is ISpanFormattable spanFormattable)
            {
                Span<char> buffer = stackalloc char[64];
                if (spanFormattable.TryFormat(buffer, out var charsWritten, default, null))
                {
                    if (charsWritten > 0)
                    {
                        WriteLeadingSpaceIfNeeded();
                        _stringBuilder!.Append(buffer[..charsWritten]);
                    }

                    return;
                }
            }

            var formatted = value is IFormattable formattable ? formattable.ToString(null, null) : value.ToString();
            if (!string.IsNullOrEmpty(formatted))
            {
                WriteLeadingSpaceIfNeeded();
                _stringBuilder!.Append(formatted);
            }
        }

        /// <summary>
        /// Appends a formatted value of type <typeparamref name="T"/> with a format string.
        /// </summary>
        public void AppendFormatted<T>(T value, string? format)
        {
            if (value is null)
            {
                return;
            }

            if (value is ISpanFormattable spanFormattable)
            {
                Span<char> buffer = stackalloc char[64];
                if (spanFormattable.TryFormat(buffer, out var charsWritten, format, null))
                {
                    if (charsWritten > 0)
                    {
                        WriteLeadingSpaceIfNeeded();
                        _stringBuilder!.Append(buffer[..charsWritten]);
                    }

                    return;
                }
            }

            var formatted = value is IFormattable formattable ? formattable.ToString(format, null) : value.ToString();
            if (!string.IsNullOrEmpty(formatted))
            {
                WriteLeadingSpaceIfNeeded();
                _stringBuilder!.Append(formatted);
            }
        }
    }
}
