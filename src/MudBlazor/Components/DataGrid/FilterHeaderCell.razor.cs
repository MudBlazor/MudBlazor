// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using MudBlazor.Interfaces;
using MudBlazor.State;
using MudBlazor.Utilities;

namespace MudBlazor
{
    /// <summary>
    /// The filter row cell shown for a <see cref="MudDataGrid{T}"/> column when <see cref="MudDataGrid{T}.FilterMode"/> is <see cref="DataGridFilterMode.ColumnFilterRow"/>.
    /// </summary>
    /// <typeparam name="T">The type of value managed by the <see cref="MudDataGrid{T}"/></typeparam>
    /// <seealso cref="MudDataGrid{T}"/>
    public partial class FilterHeaderCell<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T> : MudComponentBase
    {
        /// <summary>
        /// The <see cref="MudDataGrid{T}"/> containing this filter cell.
        /// </summary>
        [CascadingParameter]
        public MudDataGrid<T> DataGrid { get; set; } = null!;

        /// <summary>
        /// The column associated with this filter cell.
        /// </summary>
        [Parameter, EditorRequired]
        public required Column<T> Column { get; set; }

        /// <summary>
        /// The content within this filter cell.
        /// </summary>
        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        private string Classname =>
            new CssBuilder(Column?.HeaderClass)
                .AddClass(Column?.HeaderClassname)
                .AddClass(Class)
                .AddClass("filter-header-cell")
                .Build();

        private string Stylename =>
            new StyleBuilder()
                .AddStyle(Column?.HeaderStyle)
                .AddStyle(Style)
                .Build();

        #region Computed Properties and Functions

        private Type? dataType
        {
            get
            {
                return Column?.PropertyType;
            }
        }

        private FieldType fieldType => FieldType.Identify(dataType);

        private IReadOnlyCollection<string> operators
        {
            get
            {
                return Column.GetFilterOperators(FieldType.Identify(dataType));
            }
        }

        private string? valueString => fieldType.IsString && Column.FilterContext.FilterDefinition?.Value is not null ? (string)Column.FilterContext.FilterDefinition.Value : default;
        private double? valueNumber => fieldType.IsNumber ? (double?)Column.FilterContext.FilterDefinition?.Value : default;
        private bool? valueBool => fieldType.IsBoolean && Column.FilterContext.FilterDefinition?.Value is not null ? (bool?)Column.FilterContext.FilterDefinition.Value : default;
        private Enum? valueEnum => fieldType.IsEnum && Column.FilterContext.FilterDefinition?.Value is not null ? (Enum)Column.FilterContext.FilterDefinition.Value : default;
        private IReadOnlyCollection<Enum?>? valueEnums => Filter<T>.ToEnumValues(Column.FilterContext.FilterDefinition?.Value);
        private DateTime? valueDateTimeForPicker => fieldType.IsDateTime ? (DateTime?)Column.FilterContext.FilterDefinition?.Value : default;
        private DateTime? valueDateOnlyForPicker => fieldType.IsDateOnly && Column.FilterContext.FilterDefinition?.Value != null ? ((DateOnly)Column.FilterContext.FilterDefinition.Value).ToDateTime(TimeOnly.MinValue) : null;
        private TimeSpan? valueTime => fieldType.IsDateTime && Column.FilterContext.FilterDefinition?.Value is not null ? ((DateTime?)Column.FilterContext.FilterDefinition.Value).Value.TimeOfDay : null;

        // A null culture changes how the pickers convert values, so without a column culture each picker gets the default it sets for itself.
        private CultureInfo DatePickerCulture => Column.Culture ?? CultureInfo.CurrentCulture;
        private CultureInfo TimePickerCulture => Column.Culture ?? CultureInfo.CurrentUICulture;

        private string? @operator => Column.FilterContext.FilterDefinition?.Operator ?? operators.FirstOrDefault();

        private string chosenOperatorStyle(string o)
        {
            return o == @operator ? "color:var(--mud-palette-primary-text);background-color:var(--mud-palette-primary)" : "";
        }

        #endregion

        #region Events

        private async Task ChangeOperatorAsync(string o)
        {
            Debug.Assert(Column.FilterContext.FilterDefinition is not null);
            if (FilterOperator.ChangesValueShape(Column.FilterContext.FilterDefinition.Operator, o))
            {
                Column.FilterContext.FilterDefinition.Value = null;
            }

            Column.FilterContext.FilterDefinition.Operator = o;
            await ApplyFilterAsync(Column.FilterContext.FilterDefinition);
        }

        internal async Task StringValueChangedAsync(string value)
        {
            Debug.Assert(Column.FilterContext.FilterDefinition is not null);
            Column.FilterContext.FilterDefinition.Value = value;
            await ApplyFilterAsync(Column.FilterContext.FilterDefinition);
        }

        internal async Task NumberValueChangedAsync(double? value)
        {
            Debug.Assert(Column.FilterContext.FilterDefinition is not null);
            Column.FilterContext.FilterDefinition.Value = value;
            await ApplyFilterAsync(Column.FilterContext.FilterDefinition);
        }

        internal async Task EnumValueChangedAsync(Enum value)
        {
            Debug.Assert(Column.FilterContext.FilterDefinition is not null);
            Column.FilterContext.FilterDefinition.Value = value;
            await ApplyFilterAsync(Column.FilterContext.FilterDefinition);
        }

        internal async Task EnumValuesChangedAsync(IReadOnlyCollection<Enum?>? values)
        {
            Debug.Assert(Column.FilterContext.FilterDefinition is not null);
            Column.FilterContext.FilterDefinition.Value = values is { Count: > 0 } ? values : null;
            await ApplyFilterAsync(Column.FilterContext.FilterDefinition);
        }

        internal async Task BoolValueChangedAsync(bool? value)
        {
            Debug.Assert(Column.FilterContext.FilterDefinition is not null);
            Column.FilterContext.FilterDefinition.Value = value;
            await ApplyFilterAsync(Column.FilterContext.FilterDefinition);
        }

        internal async Task DateTimeValueChangedAsync(DateTime? value)
        {
            Debug.Assert(Column.FilterContext.FilterDefinition is not null);
            // For DateTime fields, handle both date and time components
            if (value != null)
            {
                var date = value.Value.Date;

                // get the time component and add it to the date.
                if (valueTime != null)
                {
                    date = date.Add(valueTime.Value);
                }

                Column.FilterContext.FilterDefinition.Value = date;
            }
            else
            {
                Column.FilterContext.FilterDefinition.Value = value;
            }

            await ApplyFilterAsync(Column.FilterContext.FilterDefinition);
        }

        internal async Task DateOnlyValueChangedAsync(DateTime? value)
        {
            Debug.Assert(Column.FilterContext.FilterDefinition is not null);
            // For DateOnly fields, convert DateTime to DateOnly
            if (value != null)
            {
                var dateOnly = DateOnly.FromDateTime(value.Value);
                Column.FilterContext.FilterDefinition.Value = dateOnly;
            }
            else
            {
                Column.FilterContext.FilterDefinition.Value = null;
            }
            await ApplyFilterAsync(Column.FilterContext.FilterDefinition);
        }

        internal async Task TimeValueChangedAsync(TimeSpan? value)
        {
            Debug.Assert(Column.FilterContext.FilterDefinition is not null);
            if (valueDateTimeForPicker != null)
            {
                var date = valueDateTimeForPicker.Value.Date;

                // get the time component and add it to the date.
                if (value != null)
                {
                    date = date.Add(value.Value);
                }

                Column.FilterContext.FilterDefinition.Value = date;
                await ApplyFilterAsync(Column.FilterContext.FilterDefinition);
            }
        }

        internal async Task ApplyFilterAsync(IFilterDefinition<T> filterDefinition)
        {
            Debug.Assert(DataGrid is not null);
            if (DataGrid.FilterDefinitions.All(x => x.Id != filterDefinition.Id))
                DataGrid.FilterDefinitions.Add(filterDefinition);
            if (DataGrid.HasServerData)
                await DataGrid.ReloadServerData();

            // Regroup without rendering, so a select or picker that applies the filter after an await renders the grid once instead of twice.
            DataGrid.GroupItems(noStateChange: true);
            DataGrid.DropContainerHasChanged();
            var filterChanged = DataGrid.NotifyFilterChangedAsync();
            if (!filterChanged.IsCompleted)
            {
                // Show the filtered rows while a FilterChanged handler is still running.
                ((IMudStateHasChanged)DataGrid).StateHasChanged();
            }
            await filterChanged;
            ((IMudStateHasChanged)DataGrid).StateHasChanged();
        }

        private async Task ClearFilterAsync()
        {
            if (Column.FilterContext.FilterDefinition is not null)
            {
                await ClearFilterAsync(Column.FilterContext.FilterDefinition);
            }
        }

        internal async Task ClearFilterAsync(IFilterDefinition<T> filterDefinition)
        {
            Debug.Assert(DataGrid is not null);
            await DataGrid.RemoveFilterAsync(filterDefinition.Id);
        }

        #endregion
    }
}
