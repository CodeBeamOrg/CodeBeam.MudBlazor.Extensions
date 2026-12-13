using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using MudBlazor.Utilities;
using System.Runtime.InteropServices;

namespace MudExtensions
{
    /// <summary>
    /// Groups the <see cref="MudComboBoxItem{T}"/> children under a header. To be used inside <see cref="MudComboBox{T}"/> declarative items.
    /// The header is hidden while the filter matches none of its items.
    /// </summary>
    /// <typeparam name="T">The type of the item values.</typeparam>
    public partial class MudComboBoxItemGroup<T> : MudComponentBase
    {
        // The indentation of the items under the header, like the children of a tree node.
        internal const string ItemIndent = "2rem";

        readonly List<MudComboBoxItem<T>> _items = [];

        /// <summary>
        /// The text of the group header.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public string? Text { get; set; }

        /// <summary>
        /// If true, the number of items of the group is shown after the text of the header, like <c>Europe (26)</c>.
        /// While the combobox filters, it shows the number of items that match out of all the items, like <c>Europe (3/26)</c>.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public bool ShowCount { get; set; }

        /// <summary>
        /// The number of all items of the group, shown while the combobox filters, like <c>Europe (3/26)</c>.
        /// By default it is the number of items declared in the group. Set it when the items are not declared inside the group, like the groups of an ItemCollection.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public int? TotalCount { get; set; }

        /// <summary>
        /// The items of the group.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// Disables the left and right spaces.
        /// </summary>
        /// <remarks>
        /// The default is <c>true</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public bool Gutters { get; set; } = true;

        /// <summary>
        /// If true, the header remains on top until the header of the next group comes to top.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public bool Sticky { get; set; }

        /// <summary>
        /// The values the header checkbox selects. By default these are the values of the items inside the group.
        /// Set it when the items are not declared inside the group, like the groups of an ItemCollection.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public IReadOnlyList<T?>? Values { get; set; }

        /// <summary>
        /// If true, the header collapses and expands the items of the group, like a tree node. Clicking the header toggles it; the header checkbox still selects the group.
        /// While the combobox filters, the groups are shown expanded so the matches are visible.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public bool Expandable { get; set; }

        /// <summary>
        /// The expanded state the group starts with. Works only if <see cref="Expandable"/> is true.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public bool InitiallyExpanded { get; set; }

        /// <summary>
        /// The expanded state, when the parent controls it. When null, the group keeps its own state, starting with <see cref="InitiallyExpanded"/>.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public bool? Expanded { get; set; }

        /// <summary>
        /// Occurs when the user collapses or expands the group.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public EventCallback<bool> ExpandedChanged { get; set; }

        [CascadingParameter]
        MudComboBox<T>? MudComboBox { get; set; }

        bool _expanded;

        // The text of the header, with the number of items when requested.
        string? HeaderText
        {
            get
            {
                if (!ShowCount)
                    return Text;

                var count = Values?.Count ?? _items.Count(x => x.Eligible);
                if (MudComboBox?.HasActiveFilter == true)
                    return $"{Text} ({count}/{TotalCount ?? _items.Count})";

                return $"{Text} ({count})";
            }
        }

        // In multi selection the header has a checkbox to select or unselect the whole group.
        bool ShowCheckbox
        {
            get
            {
                return MudComboBox?.MultiSelection == true;
            }
        }

        // Whether the header has something to click.
        bool HasHeaderAction
        {
            get
            {
                return ShowCheckbox || Expandable;
            }
        }

        // The header shows the items of a collapsed group while the combobox filters, otherwise the matches would be hidden.
        bool IsExpanded
        {
            get
            {
                return !Expandable || MudComboBox?.HasActiveFilter == true || (Expanded ?? _expanded);
            }
        }

        internal bool IsCollapsed
        {
            get
            {
                return !IsExpanded;
            }
        }

        Task ToggleExpandedAsync()
        {
            var expanded = !(Expanded ?? _expanded);
            if (Expanded is null)
                _expanded = expanded;

            return ExpandedChanged.InvokeAsync(expanded);
        }

        // Expands a collapsed group, so an item that is scrolled to is visible.
        internal async Task ExpandAsync()
        {
            if (IsExpanded)
                return;

            if (Expanded is null)
                _expanded = true;

            await ExpandedChanged.InvokeAsync(true);
            await InvokeAsync(StateHasChanged);
        }

        /// <inheritdoc />
        protected override void OnInitialized()
        {
            base.OnInitialized();
            _expanded = InitiallyExpanded;
        }

        string? HeaderStyle
        {
            get
            {
                var hasHeaderAction = HasHeaderAction;
                var hasStickyHeader = Sticky && MudComboBox?.HasStickyHeader == true;
                return new StyleBuilder()
                    .AddStyle("display", "flex", hasHeaderAction)
                    .AddStyle("align-items", "center", hasHeaderAction)
                    .AddStyle("cursor", "pointer", hasHeaderAction)
                    // The checkbox or expand icon must not make the header taller than an item.
                    .AddStyle("padding-top", "0", hasHeaderAction)
                    .AddStyle("padding-bottom", "0", hasHeaderAction)
                    // The sticky class of the subheader has top -8px for a list with padding, but the combobox list has none, so the header would stick 8px above the top.
                    .AddStyle("top", "var(--mud-combobox-sticky-top, 0px)", hasStickyHeader)
                    .AddStyle("top", "0", hasStickyHeader)
                    .AddStyle(Style)
                    .Build();
            }
        }

        // A click on the header collapses or expands an expandable group; otherwise, in multi selection, it toggles the group. The click must not reach the combobox, like the clicks on items.
        Dictionary<string, object>? HeaderAttributes
        {
            get
            {
                // The group name tells the script which group is at the top of a virtualized list.
                var attributes = new Dictionary<string, object>();
                if (Text is not null)
                    attributes["data-mud-group"] = Text;

                if (HasHeaderAction)
                {
                    attributes["onclick"] = EventCallback.Factory.Create<MouseEventArgs>(this, () => Expandable ? ToggleExpandedAsync() : MudComboBox!.ToggleGroupAsync(GetSelectableValues()));
                    attributes["__internal_stopPropagation_onclick"] = true;
                }

                return attributes.Count > 0 ? attributes : null;
            }
        }

        string? HeaderClassname
        {
            get
            {
                return new CssBuilder()
                    .AddClass("d-none", !HasEligibleItems())
                    // Not taller than an item of the combobox, whatever the density.
                    .AddClass("mud-combobox-item-group-header", HasHeaderAction)
                    // The panels of an expandable list are separated by a horizontal divider.
                    .AddClass("mud-combobox-item-group-header-expandable", Expandable)
                    .AddClass(Class)
                    .Build();
            }
        }

        // The values that are enabled and match the current search. A value that is not shown can't be selected through the group.
        IReadOnlyList<T?> GetSelectableValues()
        {
            var disabledFunc = MudComboBox?.ItemDisabledFunc;
            if (Values is not null)
                return [.. Values.Where(x => disabledFunc?.Invoke(x) != true)];

            return [.. _items
                .Where(x => x.Eligible && !x.IsDisabled)
                .Select(x => x.Value)];
        }

        bool HasEligibleItems()
        {
            // The values of an ItemCollection group are already filtered.
            if (Values is not null || MudComboBox is null || !MudComboBox.HasActiveFilter)
                return true;

            foreach (var item in CollectionsMarshal.AsSpan(_items))
            {
                if (item.Eligible)
                    return true;
            }
            return false;
        }

        internal void AddItem(MudComboBoxItem<T> item)
        {
            if (!_items.Contains(item))
                _items.Add(item);
        }

        /// <inheritdoc />
        protected override void OnAfterRender(bool firstRender)
        {
            base.OnAfterRender(firstRender);
            // The items register while they render, after the header. The checkbox needs them.
            if (firstRender && (ShowCheckbox || ShowCount) && _items.Count > 0)
                StateHasChanged();
        }

        internal void RemoveItem(MudComboBoxItem<T> item) => _items.Remove(item);
    }
}
