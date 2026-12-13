using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using System.Runtime.InteropServices;

namespace MudExtensions
{
    // ItemCollection (and virtualization) support. In this mode the component is value driven: selection, text,
    // filtering, keyboard navigation and scrolling work on the collection, never on the rendered item components,
    // because a virtualized list only renders the items that are currently in view.
    public partial class MudComboBox<T>
    {
        [Inject]
        IJSRuntime JsRuntime { get; set; } = null!;

        // Collection mode counterpart of _lastActivatedItem: the last activated value and whether it is highlighted now.
        T? _anchorValue;
        bool _hasAnchor;
        bool _anchorActive;

        // Membership lookup of the collection, so checking selected values does not scan the collection on every selection change.
        HashSet<T?>? _collectionLookup;
        ICollection<T?>? _collectionLookupSource;
        int _collectionLookupSourceCount;
        IEqualityComparer<T?>? _collectionLookupComparer;

        ICollection<T?>? _eligibleCache;
        ICollection<T?>? _eligibleCacheSource;
        int _eligibleCacheSourceCount;
        string? _eligibleCacheSearch;
        Func<T?, string?, string?, bool>? _eligibleCacheSearchFunc;
        Func<T?, string?>? _eligibleCacheToStringFunc;

        List<CollectionRow>? _rowCache;
        ICollection<T?>? _rowCacheSource;
        int _rowCacheSourceCount;
        Func<T?, string?>? _rowCacheGroupBy;
        bool _rowCacheExpandable;
        bool _rowCacheInitiallyExpanded;
        bool _rowCacheFiltering;
        bool _rowCacheShowCount;

        // The groups the user collapsed or expanded, by group name. Other groups have the initial state.
        readonly Dictionary<string, bool> _groupExpandedState = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// A row of the grouped list: a group header, or the value of an item.
        /// </summary>
        sealed record CollectionRow(bool IsHeader, T? Value, string? Header, IReadOnlyList<T?>? Values = null, bool InGroup = false, bool Expanded = true, string? Group = null, int? TotalCount = null);

        /// <summary>
        /// Compares two values with the combobox comparer, or the default equality comparer when none is set.
        /// </summary>
        internal bool ValuesEqual(T? left, T? right) => (_comparer ?? EqualityComparer<T?>.Default).Equals(left, right);

        /// <summary>
        /// The height of an item in pixels, used by virtualization and to scroll to items that are not rendered.
        /// An item with a checkbox is as tall as the checkbox needs, which can exceed the height of the density.
        /// </summary>
        internal float GetEffectiveItemSize()
        {
            if (ItemSize is { } itemSize)
                return itemSize;

            var density = GetDensityItemSize();
            if (!MultiSelection || !ShowCheckbox)
                return density;

            // A dense checkbox is its icon plus 4px padding on each side.
            // The item adds its own vertical padding per density.
            var checkBox = CheckBoxSize switch
            {
                Size.Small => 28f,
                Size.Large => 44f,
                _ => 32f
            };
            var padding = Dense switch
            {
                Dense.Slim => 4f,
                Dense.Superslim => 0f,
                _ => 8f
            };
            return Math.Max(density, padding + checkBox);
        }

        /// <summary>
        /// The minimum height of an item for the density. Group headers use it.
        /// </summary>
        internal float GetDensityItemSize() => Dense switch
        {
            Dense.Comfort => 40f,
            Dense.Slim => 32f,
            Dense.Superslim => 24f,
            _ => 48f
        };

        /// <summary>
        /// Whether the value is selected: part of the selected values in multi selection, otherwise equal to the current value.
        /// </summary>
        internal bool IsValueSelected(T? value) => MultiSelection ? SelectedValues?.Contains(value) == true : ValuesEqual(ReadValue, value);

        bool CollectionContains(T? value) => ItemCollection is not null && ItemCollection.Contains(value, _comparer);

        /// <summary>
        /// The values of the collection as a set. It is rebuilt when the collection instance, its size or the comparer changes.
        /// </summary>
        HashSet<T?> GetCollectionLookup()
        {
            var source = ItemCollection!;
            if (_collectionLookup is null
                || !ReferenceEquals(_collectionLookupSource, source)
                || _collectionLookupSourceCount != source.Count
                || !ReferenceEquals(_collectionLookupComparer, _comparer))
            {
                _collectionLookup = new HashSet<T?>(source, _comparer);
                _collectionLookupSource = source;
                _collectionLookupSourceCount = source.Count;
                _collectionLookupComparer = _comparer;
            }
            return _collectionLookup;
        }

        /// <summary>
        /// Shared filter logic of the item components and the collection. The text is the item text, if any.
        /// </summary>
        internal bool IsValueEligible(T? value, string? text)
        {
            if (!HasActiveFilter)
                return true;

            var search = GetSearchString() ?? string.Empty;
            if (SearchFunc is not null)
                return SearchFunc.Invoke(value, text, search);

            if (!string.IsNullOrWhiteSpace(text))
                return text.Contains(search, StringComparison.OrdinalIgnoreCase);

            return ConverterSetCore(value)?.Contains(search, StringComparison.OrdinalIgnoreCase) == true;
        }

        /// <summary>
        /// The items of the collection that match the current search, limited to <see cref="MaxItems"/>. This is the collection itself when no filter or limit applies.
        /// </summary>
        internal ICollection<T?>? GetEligibleCollection()
        {
            var filtered = GetFilteredCollection();
            if (filtered is null || MaxItems is not > 0 || filtered.Count <= MaxItems)
                return filtered;

            if (_limitedCache is null
                || !ReferenceEquals(_limitedCacheSource, filtered)
                || _limitedCacheSourceCount != filtered.Count
                || _limitedCacheMax != MaxItems)
            {
                _limitedCache = [.. filtered.Take(MaxItems.Value)];
                _limitedCacheSource = filtered;
                _limitedCacheSourceCount = filtered.Count;
                _limitedCacheMax = MaxItems;
            }
            return _limitedCache;
        }

        ICollection<T?>? _limitedCache;
        ICollection<T?>? _limitedCacheSource;
        int _limitedCacheSourceCount;
        int? _limitedCacheMax;

        /// <summary>
        /// The text of the Select All option. With <see cref="GroupShowCount"/> and an <see cref="ItemCollection"/> it shows the number of items, like <c>Select all (187)</c>.
        /// While the combobox filters, the number of items that match out of all the items, like <c>Select all (3/187)</c>, because only the matches are selected.
        /// </summary>
        string SelectAllDisplayText
        {
            get
            {
                if (!GroupShowCount || ItemCollection is null)
                    return SelectAllText;

                if (!HasActiveFilter)
                    return $"{SelectAllText} ({ItemCollection.Count})";

                return $"{SelectAllText} ({(GetFilteredCollection()?.Count ?? 0):N0}/{ItemCollection.Count:N0})";
            }
        }

        /// <summary>
        /// Whether more items match the search than <see cref="MaxItems"/> shows.
        /// </summary>
        internal bool HasMoreItems => MaxItems is > 0 && GetFilteredCollection()?.Count > MaxItems;

        /// <summary>
        /// The items of the collection that match the current search, without the <see cref="MaxItems"/> limit. This is the collection itself when no filter applies.
        /// </summary>
        internal ICollection<T?>? GetFilteredCollection()
        {
            var source = ItemCollection;
            if (source is null)
                return null;

            if (!HasActiveFilter)
                return source;

            if (_eligibleCache is not null
                && ReferenceEquals(_eligibleCacheSource, source)
                && _eligibleCacheSourceCount == source.Count
                && _eligibleCacheSearch == SearchString
                && _eligibleCacheSearchFunc == SearchFunc
                && _eligibleCacheToStringFunc == ToStringFunc)
            {
                return _eligibleCache;
            }

            // Text that contains the previous search only matches values that matched the previous search, so only those are checked again.
            var candidates = source;
            if (_eligibleCache is not null
                && SearchFunc is null
                && ReferenceEquals(_eligibleCacheSource, source)
                && _eligibleCacheSourceCount == source.Count
                && _eligibleCacheSearchFunc is null
                && _eligibleCacheToStringFunc == ToStringFunc
                && !string.IsNullOrWhiteSpace(_eligibleCacheSearch)
                && SearchString?.Contains(_eligibleCacheSearch, StringComparison.OrdinalIgnoreCase) == true)
            {
                candidates = _eligibleCache;
            }

            _eligibleCache = [.. candidates.Where(x => IsValueEligible(x, null))];
            _eligibleCacheSource = source;
            _eligibleCacheSourceCount = source.Count;
            _eligibleCacheSearch = SearchString;
            _eligibleCacheSearchFunc = SearchFunc;
            _eligibleCacheToStringFunc = ToStringFunc;
            return _eligibleCache;
        }

        bool HasEligibleCollectionItems() => GetEligibleCollection()?.Count > 0;

        /// <summary>
        /// The rows to render when <see cref="GroupBy"/> is set: the eligible values, ordered by group, each group preceded by its header.
        /// A group without eligible values has no header.
        /// </summary>
        List<CollectionRow> GetDisplayRows()
        {
            var source = GetEligibleCollection();
            var groupBy = GroupBy;
            if (source is null || groupBy is null)
                return [];

            var expandable = GroupExpandable;
            var initiallyExpanded = GroupInitiallyExpanded;
            // A filter shows the groups expanded, otherwise the matches would be hidden.
            var filtering = HasActiveFilter;
            var showCount = GroupShowCount;

            if (_rowCache is not null
                && ReferenceEquals(_rowCacheSource, source)
                && _rowCacheSourceCount == source.Count
                && _rowCacheGroupBy == groupBy
                && _rowCacheExpandable == expandable
                && _rowCacheInitiallyExpanded == initiallyExpanded
                && _rowCacheFiltering == filtering
                && _rowCacheShowCount == showCount)
            {
                return _rowCache;
            }

            if (_rowCacheInitiallyExpanded != initiallyExpanded)
                _groupExpandedState.Clear();

            var groups = new Dictionary<string, List<T?>>(StringComparer.Ordinal);
            var order = new List<string>();
            foreach (var value in source)
            {
                // Items without a name share the empty key, which has no header.
                var key = groupBy(value) ?? string.Empty;
                if (!groups.TryGetValue(key, out var members))
                {
                    members = [];
                    groups[key] = members;
                    order.Add(key);
                }
                members.Add(value);
            }

            var rows = new List<CollectionRow>(source.Count + order.Count);

            // The header shows how many items of the group match the filter, out of all the items of the group.
            Dictionary<string, int>? totals = null;
            if (showCount && filtering && ItemCollection is not null)
            {
                totals = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (var value in ItemCollection)
                {
                    var key = groupBy(value) ?? string.Empty;
                    totals[key] = totals.GetValueOrDefault(key) + 1;
                }
            }
            foreach (var key in order)
            {
                var expanded = !expandable || filtering || (_groupExpandedState.TryGetValue(key, out var state) ? state : initiallyExpanded);
                if (key.Length > 0)
                    rows.Add(new CollectionRow(true, default, key, groups[key], Expanded: expanded, TotalCount: totals?.GetValueOrDefault(key)));

                // The values of a collapsed group stay available to its header checkbox, but have no rows.
                if (key.Length == 0 || expanded)
                {
                    foreach (var value in groups[key])
                        rows.Add(new CollectionRow(false, value, null, null, key.Length > 0, Group: key));
                }
            }

            _rowCache = rows;
            _rowCacheSource = source;
            _rowCacheSourceCount = source.Count;
            _rowCacheGroupBy = groupBy;
            _rowCacheExpandable = expandable;
            _rowCacheInitiallyExpanded = initiallyExpanded;
            _rowCacheFiltering = filtering;
            _rowCacheShowCount = showCount;
            return rows;
        }

        /// <summary>
        /// Expands or collapses the <see cref="GroupBy"/> group with the name, like a click on its header. Works only if <see cref="GroupExpandable"/> is true.
        /// While the combobox filters, the groups are shown expanded.
        /// </summary>
        /// <param name="group">The name of the group.</param>
        /// <param name="expanded">True to expand the group, false to collapse it.</param>
        public void SetGroupExpanded(string? group, bool expanded)
        {
            if (group is null)
                return;

            // An unchanged state must not rebuild the rows. The virtualized list renders again for a new row list, which makes the rows flash.
            if (_rowCache is not null
                && _rowCacheInitiallyExpanded == GroupInitiallyExpanded
                && (_groupExpandedState.TryGetValue(group, out var current) ? current : GroupInitiallyExpanded) == expanded)
                return;

            _groupExpandedState[group] = expanded;
            _rowCache = null;
            StateHasChanged();
        }

        /// <summary>
        /// Whether the <see cref="GroupBy"/> group with the name is expanded. False for a group that is not shown, for example without <see cref="ItemCollection"/>.
        /// </summary>
        /// <param name="group">The name of the group.</param>
        public bool IsGroupExpanded(string? group)
        {
            return group is not null && GetDisplayRows().Any(x => x.IsHeader && x.Header == group && x.Expanded);
        }

        /// <summary>
        /// The eligible values in the order they are shown, which is the group order when <see cref="GroupBy"/> is set.
        /// </summary>
        IEnumerable<T?> GetOrderedEligibleValues()
        {
            if (GroupBy is null)
                return GetEligibleCollection() ?? [];

            return GetDisplayRows().Where(x => !x.IsHeader).Select(x => x.Value);
        }

        // The navigable values are kept while the eligible values stay the same. Disabled items come from a function that can change without notice, so that case is not kept.
        List<T?>? _navigableCache;
        object? _navigableCacheSource;
        int _navigableCacheSourceCount;
        int _navigableIndexHint = -1;

        List<T?> GetNavigableValues()
        {
            var cacheable = ItemDisabledFunc is null;
            object? source = null;
            var sourceCount = 0;
            if (cacheable)
            {
                if (GroupBy is null)
                {
                    var eligible = GetEligibleCollection();
                    source = eligible;
                    sourceCount = eligible?.Count ?? 0;
                }
                else
                {
                    var rows = GetDisplayRows();
                    source = rows;
                    sourceCount = rows.Count;
                }

                if (_navigableCache is not null && ReferenceEquals(_navigableCacheSource, source) && _navigableCacheSourceCount == sourceCount)
                    return _navigableCache;
            }

            var result = new List<T?>(GetEligibleCollection()?.Count ?? 0);
            foreach (var value in GetOrderedEligibleValues())
            {
                if (ItemDisabledFunc?.Invoke(value) != true)
                    result.Add(value);
            }

            _navigableCache = cacheable ? result : null;
            _navigableCacheSource = source;
            _navigableCacheSourceCount = sourceCount;
            return result;
        }

        // Moving with the keyboard goes to a neighbour of the last position, so that position is tried before searching the list.
        int IndexOfAnchor(List<T?> items)
        {
            if (!_hasAnchor)
                return -1;

            if (_navigableIndexHint >= 0 && _navigableIndexHint < items.Count && ValuesEqual(items[_navigableIndexHint], _anchorValue))
                return _navigableIndexHint;

            return IndexOfValue(items, _anchorValue);
        }

        /// <summary>
        /// The selected values and the chip text of each, in collection (or item) order.
        /// </summary>
        List<(T? Value, string? Text)> GetChipEntries()
        {
            // Like the item itself and the text presenter, an item's own text wins over ToStringFunc.
            string? ChipText(T? value, string? itemText = null)
                => string.IsNullOrWhiteSpace(itemText) ? ConvertSet(value) : itemText;

            if (ItemCollection is not null)
                return [.. GetSelectedCollectionValues().Select(x => (x, ChipText(x)))];

            return [.. Items
                .Where(x => MultiSelection ? SelectedValues?.Contains(x.Value) == true : ReadValue is not null && ValuesEqual(ReadValue, x.Value))
                .Select(x => (x.Value, ChipText(x.Value, x.Text)))];
        }

        static void SetItemSelected(MudComboBoxItem<T>? item, bool selected)
        {
            if (item is null || item.Selected == selected)
                return;

            item.Selected = selected;
            // Not every caller is a click on the item, so nothing else would render the item with its new state.
            item.RenderAsync().CatchAndLog();
        }

        int IndexOfValue(IEnumerable<T?> values, T? value)
        {
            var index = 0;
            foreach (var candidate in values)
            {
                if (ValuesEqual(candidate, value))
                    return index;
                index++;
            }
            return -1;
        }

        /// <summary>
        /// The collection values to show as chips, in collection order.
        /// </summary>
        List<T?> GetSelectedCollectionValues()
        {
            if (ItemCollection is null)
                return [];

            return MultiSelection
                ? [.. ItemCollection.Where(x => SelectedValues?.Contains(x) == true)]
                : [.. ItemCollection.Where(x => ReadValue is not null && ValuesEqual(ReadValue, x))];
        }

        List<string?> GetSelectedCollectionTexts() => [.. GetSelectedTextValues().Select(ConvertSet)];

        // The selected values in selection order that the default multi selection text shows. The collection is not scanned, only looked up.
        List<T?> GetSelectedTextValues()
        {
            var values = new List<T?>();
            if (ItemCollection is null || !SelectedValues.Any())
                return values;

            if (Strict)
            {
                var lookup = GetCollectionLookup();
                foreach (var value in SelectedValues)
                {
                    if (lookup.Contains(value))
                        values.Add(value);
                }
            }
            else
            {
                values.AddRange(SelectedValues);
            }
            return values;
        }

#pragma warning disable BL0005 // Parameters are populated on an unrendered context object for ItemTemplate.
        /// <summary>
        /// Resolves the selected item for ItemContent presentation without requiring it to be rendered.
        /// </summary>
        MudComboBoxItem<T>? GetSelectedPresentationItem()
        {
            if (ItemCollection is null)
                return Items.FirstOrDefault(x => ReadValue is not null && ValuesEqual(x.Value, ReadValue));

            var rendered = ReadValue is null ? null : FindRenderedItem(ReadValue);
            if (rendered is not null)
                return rendered;

            if (ReadValue is null || !CollectionContains(ReadValue))
                return null;

            return new MudComboBoxItem<T> { Value = ReadValue, Text = ConverterSetCore(ReadValue) };
        }
#pragma warning restore BL0005

        MudComboBoxItem<T>? FindRenderedItem(T? value)
        {
            foreach (var item in CollectionsMarshal.AsSpan(Items))
            {
                if (ValuesEqual(item.Value, value))
                    return item;
            }
            return null;
        }

        #region Active (Hilight)

        /// <summary>
        /// Whether the value is the highlighted anchor item.
        /// </summary>
        internal bool IsAnchorActive(T? value) => _hasAnchor && _anchorActive && ValuesEqual(_anchorValue, value);

        void RefreshActiveState(MudComboBoxItem<T>? item)
        {
            if (item is null)
                return;

            item.SetActive(IsAnchorActive(item.Value));
            item.ForceUpdate().CatchAndLog();
        }

        void SetAnchor(T? value, bool active)
        {
            var previous = _hasAnchor ? FindRenderedItem(_anchorValue) : null;
            _anchorValue = value;
            _hasAnchor = true;
            _anchorActive = active;

            RefreshActiveState(previous);
            RefreshActiveState(FindRenderedItem(value));
        }

        void ClearAnchor()
        {
            var previous = _hasAnchor ? FindRenderedItem(_anchorValue) : null;
            _hasAnchor = false;
            _anchorActive = false;
            _anchorValue = default;
            RefreshActiveState(previous);
        }

        void SetAnchorActive(bool active)
        {
            if (!_hasAnchor)
                return;

            _anchorActive = active;
            RefreshActiveState(FindRenderedItem(_anchorValue));
        }

        Task ActivateValueAsync(T? value)
        {
            SetAnchor(value, true);
            return ScrollToValueAsync(value).AsTask();
        }

        bool IsActiveOptionSelected()
            => ItemCollection is null
                ? _lastActivatedItem?.Selected == true
                : _hasAnchor && IsValueSelected(_anchorValue);

        Task ToggleActiveOptionAsync(bool selected)
        {
            if (ItemCollection is null)
                return ToggleOption(_lastActivatedItem, selected);

            return _hasAnchor
                ? ToggleOptionCoreAsync(_anchorValue, selected, FindRenderedItem(_anchorValue))
                : Task.CompletedTask;
        }

        void ReactivateActiveOption()
        {
            if (ItemCollection is null)
                _lastActivatedItem?.SetActive(true);
            else
                SetAnchorActive(true);
        }

        Task ActivateFirstCollectionItemAsync(string? firstLetter)
        {
            DeactiveAllItems();

            if (string.IsNullOrWhiteSpace(firstLetter))
                return ActivateEdgeCollectionItemAsync(last: false);

            if (Editable)
                return Task.CompletedTask;

            var matches = (GroupBy is null ? ItemCollection! : GetOrderedEligibleValues())
                .Where(x => ConvertSet(x)?.StartsWith(firstLetter, StringComparison.OrdinalIgnoreCase) == true)
                .ToList();

            if (matches.Count == 0)
            {
                if (!_hasAnchor)
                    return Task.CompletedTask;

                SetAnchorActive(true);
                return ScrollToValueAsync(_anchorValue).AsTask();
            }

            // Pressing the same letter again goes to the next match and wraps around at the end.
            var index = _hasAnchor ? IndexOfValue(matches, _anchorValue) : -1;
            return ActivateValueAsync(matches[(index + 1) % matches.Count]);
        }

        Task ActivateAdjacentCollectionItemAsync(int changeCount)
        {
            DeactiveAllItems();

            var items = GetNavigableValues();
            if (items.Count == 0)
                return Task.CompletedTask;

            var indexUpperMax = items.Count - 1;
            var index = IndexOfAnchor(items);

            if (changeCount < 0)
            {
                if (index == 0)
                    index = WrapKeyboardNavigation ? indexUpperMax : 0;
                else if (index + changeCount < 0)
                    index = 0;
                else
                    index += changeCount;
            }
            else
            {
                if (index == indexUpperMax)
                    index = WrapKeyboardNavigation ? 0 : indexUpperMax;
                else if (index + changeCount > indexUpperMax)
                    index = indexUpperMax;
                else
                    index += changeCount;
            }

            _navigableIndexHint = index;
            return ActivateValueAsync(items[index]);
        }

        Task ActivateLastCollectionItemAsync()
        {
            DeactiveAllItems();
            return ActivateEdgeCollectionItemAsync(last: true);
        }

        Task ActivateEdgeCollectionItemAsync(bool last)
        {
            var items = GetNavigableValues();
            if (items.Count == 0)
            {
                ClearAnchor();
                return Task.CompletedTask;
            }

            return ActivateValueAsync(last ? items[^1] : items[0]);
        }

        /// <summary>
        /// Scrolls the value to the middle of the popover. A rendered item is located in the DOM,
        /// an item that is not rendered yet (virtualization) is located from its index and the item size.
        /// </summary>
        async ValueTask ScrollToValueAsync(T? value)
        {
            var request = ++_scrollRequest;

            // A value in a collapsed group has no row yet, so the group is expanded first.
            // The row is then found by its index.
            var revealed = false;
            if (GroupBy is not null && GroupExpandable && value is not null && !HasActiveFilter)
            {
                var group = GroupBy(value);
                if (!string.IsNullOrWhiteSpace(group) && GetDisplayRows().Exists(x => x.IsHeader && x.Header == group && !x.Expanded))
                {
                    SetGroupExpanded(group, true);
                    revealed = true;
                }
            }

            var item = revealed ? null : FindRenderedItem(value);
            if (item is not null)
                await ScrollToMiddleAsync(item);

            var values = GetEligibleCollection();
            if (values is null)
                return;

            // With groups the headers are rows too, so the index is the row index.
            var index = GroupBy is null
                ? IndexOfValue(values, value)
                : GetDisplayRows().FindIndex(x => !x.IsHeader && ValuesEqual(x.Value, value));
            if (index < 0)
                return;

            var itemSize = GetEffectiveItemSize();
            var top = Math.Max(0, (int)(index * itemSize - PopoverMaxHeight / 2d + itemSize / 2d));

            if (item is null)
                await ScrollToOffsetAsync(top);

            // The offset is only an estimate. The list renders the row after the scroll, so it is centered from its real position then.
            // A rendered row is centered again as well, because the list can change after it, for example when other groups collapse and the row is rendered anew.
            FineTuneScrollAsync(value, top, request).CatchAndLog();
        }

        // A newer scroll request stops the fine tuning of the older one.
        int _scrollRequest;

        async ValueTask ScrollToOffsetAsync(int top)
        {
            // The core scroll manager scrolls the whole page when the popover is not in the DOM yet.
            try { await JsRuntime.InvokeVoidAsync("mudScrollManagerExtended.scrollToOffset", _popoverId, top, 10, true, StickyHeaderId); }
            catch (Exception e) when (e is JSException or JSDisconnectedException or TaskCanceledException)
            {
                // The popover can be gone or the circuit disconnected while scrolling, which is harmless.
            }
        }

        // Centers an item that is already rendered again until it stays centered. The layout can still change after the first scroll,
        // for example when groups collapse or the selection renders, which would move the item away from the middle.
        async Task CenterUntilStableAsync(Func<MudComboBoxItem<T>?> findItem, int request)
        {
            const int maxAttempts = 25;
            var stable = 0;

            for (var attempt = 0; attempt < maxAttempts && stable < 3; attempt++)
            {
                await Task.Delay(40);
                if (request != _scrollRequest || !_isOpen)
                    return;

                var item = findItem();
                if (item is null)
                    return;

                // A group that was collapsed in the meantime hides the item.
                if (item.InCollapsedGroup)
                    await item.RevealAsync();

                try
                {
                    var result = await JsRuntime.InvokeAsync<int>("mudScrollManagerExtended.centerChild", _popoverId, item.ItemId, StickyHeaderId);
                    stable = result == 0 ? stable + 1 : 0;
                }
                catch (Exception e) when (e is JSException or JSDisconnectedException or TaskCanceledException)
                {
                    return;
                }
            }
        }

        // Keeps centering the row from its real position until it stays centered. A virtualized list that refreshes after a group was expanded
        // resets its scroll position to the top, which removes the row again, so the offset is then used again.
        async Task FineTuneScrollAsync(T? value, int top, int request)
        {
            const int maxAttempts = 25;
            const int maxMissingAttempts = 10;
            var stable = 0;
            var missing = 0;

            for (var attempt = 0; attempt < maxAttempts && stable < 3 && missing < maxMissingAttempts; attempt++)
            {
                await Task.Delay(40);
                if (request != _scrollRequest || !_isOpen)
                    return;

                var item = FindRenderedItem(value);
                var result = -1;
                if (item is not null)
                {
                    try { result = await JsRuntime.InvokeAsync<int>("mudScrollManagerExtended.centerChild", _popoverId, item.ItemId, StickyHeaderId); }
                    catch (Exception e) when (e is JSException or JSDisconnectedException or TaskCanceledException)
                    {
                        return;
                    }
                }

                if (result < 0)
                {
                    missing++;
                    stable = 0;
                    await ScrollToOffsetAsync(top);
                }
                else
                {
                    missing = 0;
                    stable = result == 0 ? stable + 1 : 0;
                }
            }

            // The scrolls above are programmatic, after which the list can keep a blank area until the next wheel scroll.
            await Task.Delay(40);
            if (request != _scrollRequest || !_isOpen)
                return;

            try { await JsRuntime.InvokeVoidAsync("mudScrollManagerExtended.refreshVirtualize", _popoverId); }
            catch (Exception e) when (e is JSException or JSDisconnectedException or TaskCanceledException)
            {
                // The popover can be gone or the circuit disconnected, which is harmless.
            }
        }

        #endregion
    }
}
