// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities.Expressions;

namespace MudBlazor
{
    /// <summary>
    /// Binds a <see cref="MudDataGrid{T}"/> column to an object property, with automatic sorting, filtering, and formatting of its values.
    /// </summary>
    /// <typeparam name="T">The type of object represented by each row in the data grid.</typeparam>
    /// <typeparam name="TProperty">The type of the property whose values are displayed in the column's cells.</typeparam>
    /// <seealso cref="Column{T}" />
    /// <seealso cref="MudDataGrid{T}" />
    /// <seealso cref="TemplateColumn{T}" />
    public partial class PropertyColumn<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T, TProperty> : Column<T>
    {
        private readonly Guid _id = Guid.NewGuid();

        private string? _propertyName;
        private Func<T, TProperty>? _compiledPropertyFunc;
        private Expression<Func<T, TProperty>>? _lastAssignedProperty;

        /// <summary>
        /// The property whose values are displayed in the column.
        /// </summary>
        [Parameter]
        [EditorRequired]
        public Expression<Func<T, TProperty>> Property { get; set; } = Expression.Lambda<Func<T, TProperty>>(Expression.Default(typeof(TProperty)), Expression.Parameter(typeof(T)));

        /// <summary>
        /// The format applied to property values.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.
        /// </remarks>
        [Parameter]
        public string? Format { get; set; }

        /// <inheritdoc />
        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            // We have to do a bit of pre-processing on the lambda expression. Only do that if it's new or changed.
            GetCompiledPropertyFunc();

            var property = PropertyPath.Visit(Property);
            if (property.IsBodyMemberExpression)
            {
                _propertyName = property.GetPath();
            }
            else
            {
                // Most likely this is a dynamic expression that people use as workaround https://try.mudblazor.com/snippet/cYGxuTmhyqAQeCVM
                // We can't assign any meaningful name at all, therefore we should assign an unique ID like we do for TemplateColumn
                _propertyName = _id.ToString();
            }
            Title ??= property.GetLastMemberName();

            CompileGroupBy();
        }

        protected internal override LambdaExpression? PropertyExpression
            => Property;

        /// <summary>
        /// The name of the property.
        /// </summary>
        public override string? PropertyName
            => _propertyName;

        protected internal override string? ContentFormat
            => Format;

        protected internal override object? CellContent(T item)
            => GetCompiledPropertyFunc()(item);

        protected internal override object? PropertyFunc(T item)
            => GetCompiledPropertyFunc()(item);

        private Func<T, TProperty> GetCompiledPropertyFunc()
        {
            if (_compiledPropertyFunc is null || _lastAssignedProperty != Property)
            {
                _compiledPropertyFunc = ExpressionNull.AddNullChecks(Property).Compile();
                _lastAssignedProperty = Property;
            }

            return _compiledPropertyFunc;
        }

        protected internal override Type PropertyType
            => typeof(TProperty);

        // The number editor works in double, so without these limits it accepts numbers an integer or decimal property can't store.
        internal override (double? Min, double? Max) numberLimits => Type.GetTypeCode(Nullable.GetUnderlyingType(dataType) ?? dataType) switch
        {
            TypeCode.SByte => (sbyte.MinValue, sbyte.MaxValue),
            TypeCode.Byte => (byte.MinValue, byte.MaxValue),
            TypeCode.Int16 => (short.MinValue, short.MaxValue),
            TypeCode.UInt16 => (ushort.MinValue, ushort.MaxValue),
            TypeCode.Int32 => (int.MinValue, int.MaxValue),
            TypeCode.UInt32 => (uint.MinValue, uint.MaxValue),
            TypeCode.Int64 => (long.MinValue, long.MaxValue),
            TypeCode.UInt64 => (ulong.MinValue, ulong.MaxValue),
            TypeCode.Decimal => ((double)decimal.MinValue, (double)decimal.MaxValue),
            _ => (null, null)
        };

        /// <summary>
        /// If the Property expression looks like 'x => x.y.z', to set the value of 'z' we need to find the value of 'y', we can dig recursively until we find it.
        /// </summary>
        /// <exception cref="NullReferenceException"></exception>
        private object? RecursiveGetSubProperties(MemberExpression memberExpression, object? item)
        {
            if (memberExpression.Expression is MemberExpression { Member: PropertyInfo propertyInfo } subMemberExpress)
            {
                var subObject = RecursiveGetSubProperties(subMemberExpress, item);

                return propertyInfo.GetValue(subObject) ?? throw new NullReferenceException($"Unable to get property value, value of '{propertyInfo.Name}' is null in '{Property}'");
            }

            return item;
        }

        protected internal override void SetProperty(object? item, object? value)
        {
            var expression = Property.Body;

            // Only MemberExpression is supported, MemberExpression access members like 'x.y' is accessing the member 'y'
            if (expression is MemberExpression memberExpression)
            {
                item = RecursiveGetSubProperties(memberExpression, item);

                if (memberExpression.Member is PropertyInfo propertyInfo)
                {
                    if (value == null) // We can't use the normal execution path for null values, because we can't use Convert.ChangeType with null for types such as int?, double?, etc
                        propertyInfo.SetValue(item, null);
                    else
                    {
                        var actualType = Nullable.GetUnderlyingType(propertyInfo.PropertyType) ?? PropertyType;
                        // The number editor works in double, which a decimal property has to take as typed.
                        // The largest long and ulong round up to a double their type can't hold.
                        var converted = value switch
                        {
                            _ when actualType == typeof(decimal) => Num.ToDecimal(value),
                            >= (double)long.MaxValue when actualType == typeof(long) => long.MaxValue,
                            >= (double)ulong.MaxValue when actualType == typeof(ulong) => ulong.MaxValue,
                            _ => Convert.ChangeType(value, actualType)
                        };
                        propertyInfo.SetValue(item, converted, null);
                    }
                }
            }
        }
    }
}
