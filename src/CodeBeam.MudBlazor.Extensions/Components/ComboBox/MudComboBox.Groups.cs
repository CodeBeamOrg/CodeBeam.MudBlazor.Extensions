namespace MudExtensions
{
    // Selection of a whole group of values, used by the checkbox of the group headers.
    public partial class MudComboBox<T>
    {
        /// <summary>
        /// The tri-state of a group checkbox.
        /// </summary>
        /// <returns>True when all values are selected, false when none, otherwise null.</returns>
        internal bool? GetGroupSelectedState(IReadOnlyCollection<T?> values)
        {
            if (values.Count == 0)
                return false;

            var selected = SelectedValues;
            var count = 0;
            foreach (var value in values)
            {
                if (selected.Contains(value))
                    count++;
            }

            return count == 0 ? false : count == values.Count ? true : null;
        }

        /// <summary>
        /// Selects all values of a group, or unselects them when they are all selected. Other selected values are kept.
        /// </summary>
        internal async Task ToggleGroupAsync(IReadOnlyCollection<T?> values)
        {
            if (!MultiSelection || values.Count == 0)
                return;

            var selected = SelectedValues;
            if (GetGroupSelectedState(values) == true)
            {
                var lookup = CreateSelectionSet(values);
                SetSelectedValues(selected.Where(x => !lookup.Contains(x)).ToList());
            }
            else
            {
                SetSelectedValues(selected.Concat(values.Where(x => !selected.Contains(x))).ToList());
            }

            await SetValueAndUpdateTextAsync(SelectedValues.LastOrDefault(), false);
            _allSelected = GetAllSelectedState();
            await UpdateDataVisualiserTextAsync();
            StateHasChanged();
        }
    }
}
