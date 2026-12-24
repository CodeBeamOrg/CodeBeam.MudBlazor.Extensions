using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using MudBlazor;
using MudBlazor.Services;
using MudBlazor.Utilities;
using System.Runtime.InteropServices;

namespace MudExtensions
{
    /// <summary>
    /// Component that has select and autocomplete features.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public partial class MudComboBox<T> : MudBaseInputExtended<T>
    {
        #region Constructor, Injected Services, Parameters, Fields

        [Inject]
        IPopoverService PopoverService { get; set; } = null!;

        string? _searchStringField;
        bool _searchStringIsValueText;

        /// <summary>
        /// The text used to filter the items. Assigning it means the text was typed.
        /// </summary>
        internal string? SearchString
        {
            get
            {
                return _searchStringField;
            }
            set
            {
                // The bound input writes the text back after it was set from the value, which is not typing.
                if (_searchStringIsValueText && string.Equals(_searchStringField, value, StringComparison.Ordinal))
                    return;

                _searchStringField = value;
                _searchStringIsValueText = false;
            }
        }

        /// <summary>
        /// Sets the search string to the text of the selected value. That text is not a filter, so the items stay unfiltered until text is typed.
        /// </summary>
        void SetSearchStringFromValue(string? text)
        {
            // The search box of the popover starts empty, as the value is shown by the presenter and not in the box.
            _searchStringField = UsesPopoverSearch ? null : text;
            _searchStringIsValueText = true;
        }

        /// <summary>
        /// Whether typed text currently filters the items.
        /// </summary>
        internal bool HasActiveFilter
        {
            get
            {
                return Editable && EnableFilter && !_searchStringIsValueText && !string.IsNullOrWhiteSpace(_searchStringField);
            }
        }

        /// <summary>
        /// Item list of ComboBox.
        /// </summary>
        public List<MudComboBoxItem<T>> Items { get; set; } = [];

        /// <summary>
        /// The item that currently has the keyboard highlight.
        /// </summary>
        internal MudComboBoxItem<T>? _lastActivatedItem;

        MudInputExtended<string?> _inputReference = new();
        MudTextFieldExtended<string?> _searchbox = new();
        /// <summary>
        /// Whether the popover is open.
        /// </summary>
        internal bool _isOpen;

        /// <summary>
        /// Icon string.
        /// </summary>
        protected internal string? CurrentIcon { get; set; }

        /// <summary>
        /// Main CSS classes.
        /// </summary>
        protected string? Classname
        {
            get
            {
                return new CssBuilder("mud-select-extended")
                    .AddClass(Class)
                    .Build();
            }
        }

        /// <summary>
        /// Input CSS classes.
        /// </summary>
        protected string InputClassname
        {
            get
            {
                return new CssBuilder("mud-select-input-extended")
                    .AddClass("mud-no-start-adornment", AdornmentStart is null)
                    .AddClass(InputClass)
                    .Build();
            }
        }

        /// <summary>
        /// CSS classes for popover content.
        /// </summary>
        /// <remarks>
        /// A closed popover is only hidden, not display none. It keeps its size and its position set by MudBlazor, so it opens in place.
        /// Only classes are used for this, a style change would reset the position MudBlazor set on the element.
        /// </remarks>
        protected string PopoverClassname
        {
            get
            {
                return new CssBuilder()
                    .AddClass("mud-combobox-popover-closed invisible pe-none", _isOpen == false)
                    .AddClass(PopoverClass)
                    .Build();
            }
        }

        /// <summary>
        /// CSS styles for the clear button wrapper.
        /// A modal overlay covers the input, so while the menu is open the button is raised above the overlay to stay hoverable and clickable.
        /// </summary>
        protected string? ClearButtonStylename
        {
            get
            {
                var raised = _isOpen && GetModal();
                return new StyleBuilder()
                    .AddStyle("position", "relative", raised)
                    .AddStyle("z-index", "calc(var(--mud-zindex-popover, 1200) + 2)", raised)
                    .Build();
            }
        }

        readonly string _elementId = string.Concat("combobox_", Guid.NewGuid().ToString().AsSpan(0, 8));
        readonly string _popoverId = string.Concat("comboboxpopover_", Guid.NewGuid().ToString().AsSpan(0, 8));

        string StickyHeaderId
        {
            get
            {
                return $"{_popoverId}-header";
            }
        }

        // In multi selection the search and select all stay on top of the list, sticky group headers have to stack below them.
        internal bool HasStickyHeader
        {
            get
            {
                return (MultiSelection && SelectAll) || UsesPopoverSearch || BeforeItemsTemplate is not null;
            }
        }

        // A virtualized list removes the header row of a group when it is scrolled out of the rendered range. The script reports the group at the top, so its header can be pinned.
        internal bool UsesPinnedGroupHeader
        {
            get
            {
                return ItemCollection is not null && GroupBy is not null && Virtualize && GroupSticky;
            }
        }

        string? _pinnedGroup;
        DotNetObjectReference<MudComboBox<T>>? _dotNetRef;

        /// <summary>
        /// Called by the script with the group of the first visible row of a virtualized grouped list, null when it has none.
        /// </summary>
        [JSInvokable]
        public async Task SetPinnedGroupAsync(string? group)
        {
            group = string.IsNullOrEmpty(group) ? null : group;
            if (_disposed || group == _pinnedGroup)
                return;

            _pinnedGroup = group;
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// If true, combobox goes to autocomplete mode.
        /// </summary>
        [Category(CategoryTypes.FormComponent.Appearance)]
        [Parameter] public bool Editable { get; set; }

        /// <summary>
        /// If false, all items are eligible regarding what user search in textfield.
        /// </summary>
        [Category(CategoryTypes.FormComponent.Appearance)]
        [Parameter] public bool EnableFilter { get; set; } = true;

        /// <summary>
        /// If true, searched text has highlight.
        /// </summary>
        [Category(CategoryTypes.FormComponent.Appearance)]
        [Parameter] public bool Highlight { get; set; }

        /// <summary>
        /// Overrides the highlight class.
        /// </summary>
        [Category(CategoryTypes.FormComponent.Appearance)]
        [Parameter] public string? HighlightClass { get; set; }

        /// <summary>
        /// If true, selected or active items in popover has border.
        /// </summary>
        [Category(CategoryTypes.FormComponent.Appearance)]
        [Parameter] public bool Bordered { get; set; }

        /// <summary>
        /// User class names for the input, separated by space.
        /// </summary>
        [Category(CategoryTypes.FormComponent.Appearance)]
        [Parameter] public string? InputClass { get; set; }

        /// <summary>
        /// User style names for the input, separated by space.
        /// </summary>
        [Category(CategoryTypes.FormComponent.Appearance)]
        [Parameter] public string? InputStyle { get; set; }

        /// <summary>
        /// Fired when dropdown opens.
        /// </summary>
        [Category(CategoryTypes.FormComponent.Behavior)]
        [Parameter] public EventCallback OnOpen { get; set; }

        /// <summary>
        /// Fired when dropdown closes.
        /// </summary>
        [Category(CategoryTypes.FormComponent.Behavior)]
        [Parameter] public EventCallback OnClose { get; set; }

        /// <summary>
        /// Fired when an item is double clicked, with the mouse event and the value of the item. A disabled item does not fire it.
        /// </summary>
        /// <remarks>
        /// Without <see cref="MultiSelection"/> the first click selects the item and closes the popover, so the double click does not reach the item.
        /// With <see cref="MultiSelection"/> a click toggles the item after <see cref="DoubleClickDelay"/>, so a double click does not change the selection.
        /// </remarks>
        [Category(CategoryTypes.FormComponent.Behavior)]
        [Parameter] public EventCallback<ListItemClickEventArgs<T?>> OnDoubleClick { get; set; }

        /// <summary>
        /// The time in milliseconds a click waits for a second click before it toggles the item. Only used with <see cref="MultiSelection"/> and <see cref="OnDoubleClick"/>. Default is 250.
        /// </summary>
        [Category(CategoryTypes.FormComponent.Behavior)]
        [Parameter] public int DoubleClickDelay { get; set; } = 250;

        /// <summary>
        /// Add the MudComboBoxItems here. Ignored when <see cref="ItemCollection"/> is set, because the items are then generated from the collection.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// Content that placed on top in popover.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public RenderFragment? PopoverStartContent { get; set; }

        /// <summary>
        /// Content that placed on bottom in popover.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public RenderFragment? PopoverEndContent { get; set; }

        /// <summary>
        /// Template that shown when no items found.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public RenderFragment? NoItemsTemplate { get; set; }

        /// <summary>
        /// Template shown above the items, below the search box and select all row. Hidden while no item matches.
        /// It stays on top of the popover while the items scroll.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public RenderFragment? BeforeItemsTemplate { get; set; }

        /// <summary>
        /// Template shown below the items. Hidden while no item matches.
        /// It stays at the bottom of the popover while the items scroll.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public RenderFragment? AfterItemsTemplate { get; set; }

        /// <summary>
        /// Template shown below the items when more items match the search than <see cref="MaxItems"/> shows.
        /// </summary>
        /// <remarks>
        /// It only has an effect when <see cref="ItemCollection"/> is set and <see cref="MaxItems"/> is limited.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public RenderFragment? MoreItemsTemplate { get; set; }

        /// <summary>
        /// The maximum number of items of <see cref="ItemCollection"/> that are shown, or <c>null</c> for no limit.
        /// </summary>
        /// <remarks>
        /// The default is <c>null</c>. The limit is applied after the search, so typing narrows down to the items that are not shown yet.
        /// Selected values that are not shown stay selected, and select all selects all matching items. Use <see cref="MoreItemsTemplate"/> to tell the user that more items exist.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public int? MaxItems { get; set; }

        /// <summary>
        /// Optional presentation template for items
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public RenderFragment<MudComboBoxItem<T>>? ItemTemplate { get; set; }

        /// <summary>
        /// Optional presentation template for selected items in the list. It replaces the text of the item, the checkbox of a multi selection stays.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public RenderFragment<MudComboBoxItem<T>>? ItemSelectedTemplate { get; set; }

        /// <summary>
        /// Optional presentation template for disabled items in the list. It takes precedence over <see cref="ItemSelectedTemplate"/>.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public RenderFragment<MudComboBoxItem<T>>? ItemDisabledTemplate { get; set; }

        /// <summary>
        /// Function to be invoked when checking whether an item should be disabled or not. Works both with renderfragment and ItemCollection approach.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public Func<T?, bool>? ItemDisabledFunc { get; set; }

        /// <summary>
        /// Function to be invoked to get the icon of an item of the <see cref="ItemCollection"/>. Return null or an empty string for no icon.
        /// Items declared as <see cref="MudComboBoxItem{T}"/> use their own <see cref="MudComboBoxItem{T}.Icon"/>.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public Func<T?, string?>? ItemIconFunc { get; set; }

        /// <summary>
        /// Function to be invoked to get the secondary text of an item of the <see cref="ItemCollection"/>, shown below the text. Return null or an empty string for none.
        /// Items declared as <see cref="MudComboBoxItem{T}"/> use their own <see cref="MudComboBoxItem{T}.SecondaryText"/>.
        /// </summary>
        /// <remarks>An item with secondary text is taller. With <see cref="Virtualize"/>, set <see cref="ItemSize"/> to match.</remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public Func<T?, string?>? ItemSecondaryTextFunc { get; set; }

        /// <summary>
        /// The color of the icons of the <see cref="ItemCollection"/> items, see <see cref="ItemIconFunc"/>.
        /// </summary>
        /// <remarks>Defaults to <see cref="Color.Inherit"/>.</remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public Color ItemIconColor { get; set; } = Color.Inherit;

        /// <summary>
        /// Function to be invoked to get the icon color of an item of the <see cref="ItemCollection"/>. Return null to use <see cref="ItemIconColor"/>.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public Func<T?, Color?>? ItemIconColorFunc { get; set; }

        /// <summary>
        /// Function to be invoked to get the icon size of an item of the <see cref="ItemCollection"/>. Return null to use <see cref="ItemIconSize"/>.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public Func<T?, Size?>? ItemIconSizeFunc { get; set; }

        /// <summary>
        /// The size of the icons of the <see cref="ItemCollection"/> items, see <see cref="ItemIconFunc"/>.
        /// </summary>
        /// <remarks>Defaults to <see cref="Size.Medium"/>.</remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public Size ItemIconSize { get; set; } = Size.Medium;

        /// <summary>
        /// Function to be invoked to get the icon viewbox of an item of the <see cref="ItemCollection"/>. Return null to use <see cref="ItemIconViewBox"/>.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public Func<T?, string?>? ItemIconViewBoxFunc { get; set; }

        /// <summary>
        /// For SVG icons, the size of the SVG viewbox.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>"0 0 24 24"</c>.  Applies when using the <see cref="Icons"/> class to set the icon.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Icon.Behavior)]
        public string ItemIconViewBox { get; set; } = "0 0 24 24";

        /// <summary>
        /// Classname for item template or chips.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public string? TemplateClass { get; set; }

        /// <summary>
        /// If true the active (highlighted) item is selected when the Tab key is pressed in the open menu. With MultiSelection the item is added, never removed. Default is false.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Selecting)]
        public bool SelectValueOnTab { get; set; }

        /// <summary>
        /// If true, the cursor keys (and Page Up/Down) continue at the other end of the list after the first or last item: up from the first item goes to the last one, and down from the last item goes to the first. Default is false.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public bool WrapKeyboardNavigation { get; set; }

        /// <summary>
        /// If true, the mouse wheel continues at the other end after the start or end of the item list or of the height-limited selected values (see <see cref="LimitPresenterHeight"/>) is reached. Default is false.
        /// </summary>
        /// <remarks>
        /// A mouse wheel notch wraps at once. A trackpad gesture wraps only after a pause, so its momentum does not cycle through the list.
        /// When false, the item list lets the page scroll at its ends, and the selected values keep the page still.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public bool WrapMouseWheel { get; set; }

        /// <summary>
        /// If true, the first item is highlighted when the menu opens and nothing is selected. Default is true.
        /// It never applies when there is already a selection.
        /// If false, the first item is only the starting point for the keyboard, without a highlight.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Selecting)]
        public bool HighlightFirstItemOnOpen { get; set; } = true;

        /// <summary>
        /// If true, the menu opens at the last selected item. If false, it opens at the first selected item. Default is true.
        /// It only applies with <see cref="MultiSelection"/>, where there can be more than one selected item. The order is the order of selection.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Selecting)]
        public bool ScrollToLastSelectedOnOpen { get; set; } = true;

        /// <summary>
        /// User class names for the popover, separated by space
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public string? PopoverClass { get; set; }

        /// <summary>
        /// The text that shown on empty searchbox.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public string? SearchBoxPlaceholder { get; set; }

        /// <summary>
        /// The typography of the <see cref="MudBlazor.MudBaseInput{T}.Placeholder"/> text.
        /// </summary>
        /// <remarks>The default is <see cref="Typo.body1"/></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public Typo PlaceholderTypo { get; set; } = Typo.body1;

        /// <summary>
        /// If true, compact vertical padding will be applied to all Select items.
        /// </summary>
        /// <remarks>The default is <see cref="Dense.Standard"/></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public Dense Dense { get; set; } = Dense.Standard;

        /// <summary>
        /// The Open Select Icon
        /// </summary>
        /// <remarks>The default is <see cref="Icons.Material.Filled.ArrowDropDown"/></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public string? OpenIcon { get; set; } = Icons.Material.Filled.ArrowDropDown;

        /// <summary>
        /// The Close Select Icon
        /// </summary>
        /// <remarks>The default is <see cref="Icons.Material.Filled.ArrowDropUp"/></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public string? CloseIcon { get; set; } = Icons.Material.Filled.ArrowDropUp;

        /// <summary>
        /// Dropdown color of select. Supports theme colors.
        /// </summary>
        /// <remarks>The default is <see cref="Color.Primary"/></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public Color Color { get; set; } = Color.Primary;

        /// <summary>
        /// The color of the text. It supports the theme colors.
        /// </summary>
        /// <remarks>The default is <see cref="Color.Default"/></remarks>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public Color TextColor { get; set; } = Color.Default;

        /// <summary>
        /// The color of the checked checkbox. It supports the theme colors.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public Color? CheckBoxCheckedColor { get; set; } = null;

        /// <summary>
        /// The color of the unchecked checkbox. It supports the theme colors.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.Radio.Appearance)]
        public Color? CheckBoxUnCheckedColor { get; set; } = null;

        /// <summary>
        /// The size of the checkbox.
        /// </summary>
        /// <remarks>The default is <see cref="Size.Medium"/></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public Size CheckBoxSize { get; set; } = Size.Medium;

        /// <summary>
        /// The input's visual.
        /// </summary>
        /// <remarks>The default is <see cref="ValuePresenter.Text"/></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public ValuePresenter InputPresenter { get; set; } = ValuePresenter.Text;

        /// <summary>
        /// The maximum height in pixels of the selected values in the input, while <see cref="LimitPresenterHeight"/> is true. Taller content gets a scrollbar instead of growing the input.
        /// </summary>
        /// <remarks>
        /// It has no effect while <see cref="LimitPresenterHeight"/> is false, and without it (the default is <c>null</c>) the height is one line of values.
        /// Without <see cref="LimitPresenterHeight"/> the height is not limited, except for more than 500 selected values (chips or text) with <see cref="Virtualize"/>:
        /// rendering them all would freeze the page or make the input huge, so the height is then limited to a few rows of values.
        /// With <see cref="MultiSelection"/>, <see cref="ItemCollection"/> and <see cref="Virtualize"/> the selected values (chips or text) are virtualized as well:
        /// the values still flow one after another, but they are rendered in chunks and only the visible chunks are rendered.
        /// This does not apply when <see cref="MultiSelectionTextFunc"/> is set.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public int? PresenterMaxHeight { get; set; }

        /// <summary>
        /// If true, the selected values in the input stop growing the input beyond its default height: more values get a scrollbar instead.
        /// </summary>
        /// <remarks>
        /// The default is <c>false</c>. The height is one line of values, or <see cref="PresenterMaxHeight"/> when that is set,
        /// including the virtualization of the selected values.
        /// Chips are always <see cref="Size.Small"/> then, whatever <see cref="ChipSize"/> is, so they fit the line of the input.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public bool LimitPresenterHeight { get; set; }

        /// <summary>
        /// If true, the width of the combobox fits its longest item instead of the available width.
        /// </summary>
        /// <remarks>
        /// The default is <c>false</c>. It requires <c>FullWidth</c> to be <c>false</c>. The width follows the longest item (its text, or its content with <see cref="ValuePresenter.ItemContent"/>),
        /// the label or placeholder when that is longer, and the adornments. Selected values that do not fit in that width wrap or scroll, like with a fixed width.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public bool FitContent { get; set; }

        string OuterClassname
        {
            get
            {
                return new CssBuilder("mud-select-extended")
                    .AddClass("mud-width-content", FitContent && !FullWidth)
                    .AddClass("mud-combobox-inactive", Disabled || ReadOnly)
                    .AddClass("mud-combobox-disabled", Disabled)
                    .Build();
            }
        }

        // The widest item has the longest text. Without a custom width this is only an approximation, but it is the same one MudSelect uses.
        string? _longestText;
        ICollection<T?>? _longestSource;
        int _longestSourceCount;
        Func<T?, string?>? _longestToStringFunc;

        (string Text, MudComboBoxItem<T>? Item) GetLongestItem()
        {
            var source = ItemCollection;
            if (source is not null)
            {
                if (!ReferenceEquals(_longestSource, source) || _longestSourceCount != source.Count || _longestToStringFunc != ToStringFunc)
                {
                    _longestText = source.Select(x => ConvertSet(x) ?? string.Empty).MaxBy(x => x.Length) ?? string.Empty;
                    _longestSource = source;
                    _longestSourceCount = source.Count;
                    _longestToStringFunc = ToStringFunc;
                }
                return (_longestText ?? string.Empty, null);
            }

            MudComboBoxItem<T>? longest = null;
            var longestText = string.Empty;
            foreach (var item in CollectionsMarshal.AsSpan(Items))
            {
                var text = item.DisplayString ?? string.Empty;
                if (longest is null || text.Length > longestText.Length)
                {
                    longest = item;
                    longestText = text;
                }
            }
            return (longestText, longest);
        }

        // Without an explicit PresenterMaxHeight, the limit is one line of the input, so the input keeps its default height.
        // 1lh is the line height the value area inherits from MudBlazor's .mud-input, so it follows MudBlazor instead of a copied value.
        const string InputLineHeight = "1lh";

        // PresenterMaxHeight only counts while LimitPresenterHeight is true.
        int? ActiveMaxHeight
        {
            get
            {
                return LimitPresenterHeight && PresenterMaxHeight is > 0 ? PresenterMaxHeight : null;
            }
        }

        bool IsSingleLinePresenter
        {
            get
            {
                return LimitPresenterHeight && ActiveMaxHeight is null;
            }
        }

        // A single small chip fits in the default input height, larger chips make the input grow.
        bool IsSingleLineChips
        {
            get
            {
                return InputPresenter == ValuePresenter.Chip
             && (IsSingleLinePresenter || (!MultiSelection && EffectiveChipSize == Size.Small));
            }
        }

        // A limited presenter shows a single line, which only small chips fit in.
        Size EffectiveChipSize
        {
            get
            {
                return LimitPresenterHeight ? Size.Small : ChipSize;
            }
        }

        float ChipHeight
        {
            get
            {
                return EffectiveChipSize switch { Size.Small => 24f, Size.Large => 40f, _ => 32f };
            }
        }

        // The chips of one line have no vertical margin.
        string? LimitedChipStyle
        {
            get
            {
                return IsSingleLineChips ? "margin: 0 4px 0 0; vertical-align: top" : null;
            }
        }

        // A chip line is its size plus the 4px margin around it. In one line mode the margin is gone, and the text line is the line height of the input.
        float PresenterLineHeight
        {
            get
            {
                return IsSingleLineChips ? ChipHeight
             : InputPresenter == ValuePresenter.Text || IsSingleLinePresenter ? 19f : ChipHeight + 8f;
            }
        }

        // The number of selected values, without enumerating a collection that already knows its count.
        int SelectedCount => SelectedValues is null ? 0 : SelectedValues.TryGetNonEnumeratedCount(out var count) ? count : SelectedValues.Count();

        // Rendering every value of a huge selection freezes the page or grows the input without end, so past this many values an unlimited presenter gets a height limit as well.
        const int MaxUnlimitedChipCount = 500;

        bool UseImplicitPresenterLimit
        {
            get
            {
                return !LimitPresenterHeight && CanVirtualizePresenter && SelectedCount > MaxUnlimitedChipCount;
            }
        }

        string? EffectivePresenterMaxHeight
        {
            get
            {
                return ActiveMaxHeight is { } maxHeight ? $"{maxHeight}px"
             : IsSingleLineChips ? Px(ChipHeight) : LimitPresenterHeight ? InputLineHeight
                : UseImplicitPresenterLimit ? Px(PresenterChunkHeight) : null;
            }
        }

        // A chip line is higher than the line of the input. The negative margin lets the chips use the vertical padding of the input,
        // so the input keeps its default height whatever the chip size is. The chips sit a little lower than the exact center, which looks centered next to the label and adornments.
        // The offset moves margin from bottom to top, so the height does not change.
        const float LimitedChipOffset = 2f;

        // With a limited presenter or a single selection, Variant.Text has no outline and its chips look centered 1px above the exact center.
        float ChipOffset
        {
            get
            {
                return (LimitPresenterHeight || !MultiSelection) && Variant == Variant.Text ? -1f : LimitedChipOffset;
            }
        }

        string DataVisualiserStyle
        {
            get
            {
                return (EffectivePresenterMaxHeight is { } maxHeight
                    ? $"flex-basis: content; flex-grow: 0; max-height: {maxHeight}"
                        + (IsSingleLineChips ? $"; margin: calc(({InputLineHeight} - {Px(ChipHeight)}) / 2 + {Px(ChipOffset)}) 0 calc(({InputLineHeight} - {Px(ChipHeight)}) / 2 - {Px(ChipOffset)})" : "")
                    : "flex-basis: content; flex-grow: 0")
                    + RaisedAboveOverlayStyle;
            }
        }

        // A height-limited presenter scrolls.
        string? DataVisualiserClass => EffectivePresenterMaxHeight is null ? null : "overflow-y-auto";

        // A modal overlay covers the input while the menu is open, so the selected values are raised above it, like the clear button.
        // Otherwise a click on a chip would hit the overlay and close the menu instead of moving to that value.
        string RaisedAboveOverlayStyle
        {
            get
            {
                return _isOpen && GetModal() ? "; position: relative; z-index: calc(var(--mud-zindex-popover, 1200) + 2)" : string.Empty;
            }
        }

        static string Px(float value) => $"{value.ToString(System.Globalization.CultureInfo.InvariantCulture)}px";

        // A selection that fits in one chunk is rendered directly: there is nothing to virtualize, and the virtualizer's first render would flash a scrollbar.
        bool UseVirtualizedPresenter
        {
            get
            {
                return EffectivePresenterMaxHeight is not null && SelectedCount > PresenterChunkSize && CanVirtualizePresenter;
            }
        }

        bool CanVirtualizePresenter
        {
            get
            {
                return Virtualize && MultiSelection && ItemCollection is not null && MultiSelectionTextFunc is null && InputPresenter is ValuePresenter.Chip or ValuePresenter.Text;
            }
        }

        int PresenterChunkSize
        {
            get
            {
                return InputPresenter == ValuePresenter.Chip ? 20 : 50;
            }
        }

        // Estimated height of a chunk, only affecting the scrollbar length: the values themselves flow and wrap inline.
        float PresenterChunkHeight
        {
            get
            {
                return PresenterLineHeight * (InputPresenter == ValuePresenter.Chip ? 5 : 4);
            }
        }

        List<T?[]>? _presenterChunks;
        IEnumerable<T?>? _presenterValuesSelection;
        ICollection<T?>? _presenterValuesSource;
        int _presenterValuesSourceCount;

        /// <summary>
        /// The selected values in collection order, split in chunks, for the virtualized presenter. It is rebuilt when the selection or the collection changes.
        /// </summary>
        List<T?[]> GetPresenterChunks()
        {
            var source = ItemCollection;
            var selection = SelectedValues;
            if (_presenterChunks is null
                || !ReferenceEquals(_presenterValuesSelection, selection)
                || !ReferenceEquals(_presenterValuesSource, source)
                || _presenterValuesSourceCount != source?.Count
                || _presenterChunkSize != PresenterChunkSize)
            {
                _presenterChunkSize = PresenterChunkSize;
                _presenterChunks = [.. GetSelectedCollectionValues().Chunk(_presenterChunkSize)];
                _presenterValuesSelection = selection;
                _presenterValuesSource = source;
                _presenterValuesSourceCount = source?.Count ?? 0;
            }
            return _presenterChunks;
        }

        int _presenterChunkSize;

        bool IsLastPresenterChunk(T?[] chunk) => ReferenceEquals(chunk, _presenterChunks![^1]);

        // The text presenter renders every value in its own span, so that clicking a value scrolls to it like clicking a chip does.
        // A large selection is only split in values when it is virtualized, otherwise it stays one text.
        const int MaxClickableTextCount = 200;

        bool UseClickableText
        {
            get
            {
                return InputPresenter == ValuePresenter.Text
                    && MultiSelection
                    && MultiSelectionTextFunc is null
                    && SelectedValues is not null
                    && SelectedCount <= MaxClickableTextCount;
            }
        }

        // The values of the clickable text, in selection order, with the text of the item they are shown with.
        List<(T? Value, string? Text)> GetSelectedTextEntries()
        {
            if (ItemCollection is not null)
                return [.. GetSelectedTextValues().Select(x => (x, ConvertSet(x)))];

            var entries = new List<(T? Value, string? Text)>();
            if (Items.Count == 0)
                return entries;

            foreach (var value in SelectedValues)
            {
                var item = Items.FirstOrDefault(x => ValuesEqual(x.Value, value));
                if (item is not null)
                    entries.Add((value, !string.IsNullOrWhiteSpace(item.Text) ? item.Text : ConvertSet(item.Value)));
                else if (!Strict)
                    entries.Add((value, ConvertSet(value)));
            }
            return entries;
        }

        /// <summary>
        /// The items' visual in popover.
        /// </summary>
        /// <remarks>The default is <see cref="ValuePresenter.Text"/></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public ValuePresenter ItemPresenter { get; set; } = ValuePresenter.Text;

        /// <summary>
        /// If true, shows checkbox when multiselection is true.
        /// </summary>
        /// <remarks>The default is <c>true</c></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public bool ShowCheckbox { get; set; } = true;

        /// <summary>
        /// If set to true and the MultiSelection option is set to true, a "select all" checkbox is added at the top of the list of items.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public bool SelectAll { get; set; }

        /// <summary>
        /// If true prevent background interaction when open. Default is true.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Selecting)]
        public bool? Modal { get; set; } = true;

        /// <summary>
        /// If true, the popover is always open and mounted, and only hidden while the menu is closed. If false, the popover is open only while the menu is open.
        /// </summary>
        /// <remarks>
        /// The default is <c>true</c>, so the items exist while the menu is closed. Keyboard navigation, chips, scrolling to a value and select all rely on that.
        /// Set it to false when the combobox is inside another popover or overlay and the always open popover gets in its way, for example by raising the z-index of that overlay.
        /// Then the items exist only while the menu is open, so prefer <see cref="ItemCollection"/>, which works from values and not from rendered items.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public bool MountPopover { get; set; } = true;

        /// <summary>
        /// Whether the overlay behind the popover is modal. Falls back to the popover service option when <see cref="Modal"/> is not set.
        /// </summary>
        /// <returns>True when the overlay is modal.</returns>
        protected bool GetModal() => Modal ?? PopoverService.PopoverOptions.ModalOverlay;

        /// <summary>
        /// Sets position of the Select All checkbox relative to the search box in the popover.
        /// </summary>
        /// <remarks>
        /// The default is <see cref="SelectAllPosition.AfterSearchBox"/>. Without a search box in the popover, <see cref="SelectAllPosition.BeforeSearchBox"/> and
        /// <see cref="SelectAllPosition.AfterSearchBox"/> look the same, and <see cref="SelectAllPosition.NextToSearchBox"/> falls back to that row.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public SelectAllPosition SelectAllPosition { get; set; } = SelectAllPosition.AfterSearchBox;

        /// <summary>
        /// Define the text of the Select All option.
        /// </summary>
        /// <remarks>The default is <c>Select all</c></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public string SelectAllText { get; set; } = "Select all";

        /// <summary>
        /// Optional content of the Select All row, shown instead of the checkbox and <see cref="SelectAllText"/>. A click on the row still selects or clears all items.
        /// </summary>
        /// <remarks>It is not used with <see cref="SelectAllPosition.NextToSearchBox"/> next to a search box, where only the checkbox fits.</remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public RenderFragment? SelectAllTemplate { get; set; }

        /// <summary>
        /// Function to define a customized multiselection text.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public Func<List<T?>, string>? MultiSelectionTextFunc { get; set; }

        /// <summary>
        /// Custom search func for searchbox. If doesn't set, it search with "Contains" logic by default. Passed value and searchString values.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public Func<T?, string?, string?, bool>? SearchFunc { get; set; }

        /// <summary>
        /// The values to show as items. When set, the items are generated from the collection and <see cref="ChildContent"/> (the MudComboBoxItems) is ignored.
        /// Selection, filtering and keyboard navigation work on the collection, so they also work for items that are not rendered.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public ICollection<T?>? ItemCollection { get; set; }

        /// <summary>
        /// Returns the group name of a value, to show the <see cref="ItemCollection"/> items under group headers. Only works if ItemCollection parameter is not null.
        /// Items with the same name are shown together, in order of their first appearance in the collection. Items without a name (null or empty) have no header.
        /// Use <see cref="MudComboBoxItemGroup{T}"/> to group declared items.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public Func<T?, string?>? GroupBy { get; set; }

        /// <summary>
        /// Disables the left and right spaces.
        /// </summary>
        /// <remarks>
        /// The default is <c>true</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public bool GroupGutters { get; set; } = true;

        /// <summary>
        /// If true, the group headers produced by <see cref="GroupBy"/> remain on top until the next header comes to top.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public bool GroupSticky { get; set; }

        /// <summary>
        /// If true, the group headers produced by <see cref="GroupBy"/> show the number of their items, like <c>Europe (26)</c>. While the combobox filters, the number of items that match out of all the items of the group, like <c>Europe (3/26)</c>.
        /// Use <see cref="MudComboBoxItemGroup{T}.ShowCount"/> for declared groups.
        /// The Select All option of an <see cref="ItemCollection"/> shows the total number of items too, like <c>Select all (187)</c>, or <c>Select all (3/187)</c> while the combobox filters.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public bool GroupShowCount { get; set; }

        /// <summary>
        /// If true, the group headers produced by <see cref="GroupBy"/> collapse and expand their items, like a tree node. Use <see cref="MudComboBoxItemGroup{T}.Expandable"/> for declared groups.
        /// While the combobox filters, the groups are shown expanded so the matches are visible.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public bool GroupExpandable { get; set; }

        /// <summary>
        /// The expanded state the <see cref="GroupBy"/> groups start with. Works only if <see cref="GroupExpandable"/> is true.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public bool GroupInitiallyExpanded { get; set; }

        /// <summary>
        /// If true, only the items in view are rendered. Only works if ItemCollection parameter is not null.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public bool Virtualize { get; set; }

        /// <summary>
        /// The number of additional items rendered before and after the visible region of a virtualized list. The default is 3.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public int OverscanCount { get; set; } = 3;

        /// <summary>
        /// The height of an item in pixels. It is used to virtualize the list and to scroll to items that are not rendered.
        /// If not set, it is derived from the Dense parameter (48, 40, 32 or 24), and from the checkbox size when the checkboxes make the items taller.
        /// Set it when the items have a custom height.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public float? ItemSize { get; set; }

        /// <summary>
        /// If true, chips has close button and remove from SelectedValues when pressed the close button.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public bool ChipCloseable { get; set; }

        /// <summary>
        /// CSS classes for chips.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public string? ChipClass { get; set; }

        /// <remarks>The default is <see cref="Variant.Filled"/></remarks>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public Variant ChipVariant { get; set; } = Variant.Filled;

        /// <summary>
        /// Template for the tooltip of a selected value in the input, shown for chips and text values. It can contain any HTML or components. Without a template there is no tooltip.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public RenderFragment<T?>? SelectedValueTooltipTemplate { get; set; }

        /// <summary>
        /// The delay in milliseconds before the tooltip of a selected value is shown.
        /// </summary>
        /// <remarks>The default is <c>300</c></remarks>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public double SelectedValueTooltipDelay { get; set; } = 300;

        /// <summary>
        /// The placement of the tooltip of a selected value.
        /// </summary>
        /// <remarks>The default is <see cref="Placement.Top"/></remarks>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public Placement SelectedValueTooltipPlacement { get; set; } = Placement.Top;

        /// <remarks>The default is <see cref="Size.Small"/>. It is ignored while <see cref="LimitPresenterHeight"/> is true, chips are small then.</remarks>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public Size ChipSize { get; set; } = Size.Small;

        /// <summary>
        /// Parameter to define the delimited string separator.
        /// </summary>
        /// <remarks>The default is <c>, </c></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public string? Delimiter { get; set; } = ", ";

        /// <summary>
        /// If true popover width will be the same as the combobox component.
        /// </summary>
        /// <remarks>The default is <c>true</c></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public DropdownWidth RelativeWidth { get; set; } = DropdownWidth.Relative;

        /// <summary>
        /// Sets the maximum height, in pixels, of the popover.
        /// </summary>
        /// <remarks>The default is <c>300</c></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public int PopoverMaxHeight { get; set; } = 300;

        /// <summary>
        /// The location this popover will appear relative to its parent container.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Origin.BottomLeft"/>.  Use <see cref="TransformOrigin"/> to control the direction of the popover from this point.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public Origin AnchorOrigin { get; set; } = Origin.BottomLeft;

        /// <summary>
        /// Sets the transform origin point for the popover.
        /// </summary>
        /// <remarks>The default is <see cref="Origin.TopLeft"/></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public Origin TransformOrigin { get; set; } = Origin.TopLeft;

        /// <summary>
        /// Controls how a component behaves when the browser is scrolled.
        /// </summary>
        /// <remarks>The default is <see cref="OverflowBehavior.FlipNever"/></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public OverflowBehavior OverflowBehavior { get; set; }

        /// <summary>
        /// If false, combobox allows value from out of bound.
        /// </summary>
        /// <remarks>The default is <c>true</c></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool Strict { get; set; } = true;

        /// <summary>
        /// Show clear button.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool Clearable { get; set; }

        /// <summary>
        /// If <c>true</c> will open the menu when the clear button is clicked.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public bool OpenMenuAfterClear { get; set; }

        /// <summary>
        /// If true, shows a searchbox for filtering items. Only works with ItemCollection approach.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public bool SearchBox { get; set; }

        /// <summary>
        /// If true, the search-box will be focused when the dropdown is opened.
        /// </summary>
        /// <remarks>The default is <c>true</c></remarks>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public bool SearchBoxAutoFocus { get; set; } = true;

        /// <summary>
        /// If true, the search-box has a clear icon.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public bool SearchBoxClearable { get; set; } = true;

        /// <summary>
        /// Button click event for clear button. Called after text and value has been cleared.
        /// </summary>
        [Parameter] public EventCallback<MouseEventArgs> OnClearButtonClick { get; set; }

        /// <summary>
        /// Custom indeterminate icon.
        /// </summary>
        /// <remarks>The default is <see cref="Icons.Material.Filled.IndeterminateCheckBox"/></remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListAppearance)]
        public string IndeterminateIcon { get; set; } = Icons.Material.Filled.IndeterminateCheckBox;

        /// <summary>
        /// If true, multiple values can be selected via checkboxes which are automatically shown in the dropdown
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public bool MultiSelection { get; set; }

        /// <summary>
        /// If true, clicking on selected item can unselect the item.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public bool ToggleSelection { get; set; }

        /// <summary>
        /// Protected selectedvalues sync.
        /// </summary>
        /// <param name="singleToMultiselection"></param>
        /// <returns></returns>
        protected async Task SyncMultiselectionValues(bool singleToMultiselection)
        {
            if (singleToMultiselection == true)
            {
                // A selection that the parent assigned together with the switch (e.g. when it resets its state) wins over the single value.
                if (_selectedValuesAssignedByParent && CurrentSelectedValues.Count > 0)
                    return;
                var hasValue = ReadValue is not null && !(ReadValue is string && string.IsNullOrWhiteSpace(ConvertSet(ReadValue)));
                SetSelectedValues(hasValue ? [ReadValue] : []);
                await SelectedValuesChanged.InvokeAsync(_selectedValues);
            }
            else
            {
                await SetValueAndUpdateTextAsync(SelectedValues.LastOrDefault(), false);
                SetSearchStringFromValue(ConvertSet(SelectedValues.LastOrDefault()));
            }
        }

        IEqualityComparer<T?>? _comparer;
        /// <summary>
        /// The Comparer to use for comparing selected values internally.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public IEqualityComparer<T?>? Comparer
        {
            get => _comparer;
            set
            {
                if (_comparer == value)
                    return;
                _comparer = value;
                _selectedValues = CreateSelectionSet(_selectedValues);
                SelectedValues = _selectedValues;
            }
        }

        /// <summary>
        /// Defines how values are displayed in the drop-down list
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.ListBehavior)]
        public Func<T?, string?>? ToStringFunc { get; set; }

        #endregion


        #region Values, Texts & Items

        HashSet<T?>? _selectedValues;
        /// <summary>
        /// Set of selected values. If MultiSelection is false it will only ever contain a single value. This property is two-way bindable.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Data)]
        // The setter is also the way to set the selection from code, so it keeps its logic and the BL0007 advice (auto property) does not apply.
#pragma warning disable BL0007
        public IEnumerable<T?> SelectedValues
        {
            get
            {
                return CurrentSelectedValues;
            }
            set
            {
                if (!ReferenceEquals(value, _parentSelectedValues))
                {
                    _parentSelectedValues = value;
                    _selectedValuesAssignedByParent = true;
                }
                SetSelectedValues(value);
            }
        }

        // The collection last assigned to the parameter, and whether a different one was assigned in the current parameter update.
        IEnumerable<T?>? _parentSelectedValues;
        bool _selectedValuesAssignedByParent;
#pragma warning restore BL0007

        HashSet<T?> CurrentSelectedValues
        {
            get
            {
                return _selectedValues ??= CreateSelectionSet();
            }
        }

        /// <summary>
        /// A set with the combobox comparer, holding the given values.
        /// </summary>
        HashSet<T?> CreateSelectionSet(IEnumerable<T?>? values = null)
            => values is not null ? new HashSet<T?>(values, _comparer) : new HashSet<T?>(_comparer);

        /// <summary>
        /// Sets the selected values. Nothing happens when they are the same as the current ones, otherwise the bound value is updated and the items are refreshed.
        /// </summary>
        void SetSelectedValues(IEnumerable<T?>? value)
        {
            // The parent hands back the set it got from the SelectedValuesChanged event on every render. Copying and comparing a huge selection again would change nothing.
            if (value is not null && ReferenceEquals(value, _selectedValues))
                return;

            var incoming = CreateSelectionSet(value);
            if (CurrentSelectedValues.SetEquals(incoming))
                return;

            CommitSelectedValues(incoming);
        }

        // The caller knows the new set differs from the current one.
        void CommitSelectedValues(HashSet<T?> next)
        {
            _selectedValues = next;
            SelectedValuesChanged.InvokeAsync(_selectedValues).CatchAndLog();
            ForceUpdateItems().CatchAndLog();
        }

        // Copying a set with the same comparer is much cheaper than building one from a sequence, which hashes every value again.
        HashSet<T?> CopySelectedValues() => new(CurrentSelectedValues, _comparer);

        // The comparer is a plain parameter: it is applied to the selected values here, after all parameters are set.
        void ApplyComparer()
        {
            if (ReferenceEquals(Comparer, _comparer))
                return;

            _comparer = Comparer;
            _selectedValues = CreateSelectionSet(_selectedValues);
        }

        Task NotifySelectedValuesChangedAsync() => SelectedValuesChanged.InvokeAsync(CreateSelectionSet(SelectedValues));

        /// <summary>
        /// Fires when SelectedValues changes.
        /// </summary>
        [Parameter] public EventCallback<IEnumerable<T?>?> SelectedValuesChanged { get; set; }

        /// <summary>
        /// Protected method.
        /// </summary>
        /// <returns></returns>
        protected Task UpdateDataVisualiserTextAsync()
        {
            // A virtualized presenter renders the values itself, so the text of a huge selection is only built when something asks for it.
            if (UseVirtualizedPresenter)
            {
                _dataVisualiserTextStale = true;
                return Task.CompletedTask;
            }

            BuildDataVisualiserText();
            return Task.CompletedTask;
        }

        bool _dataVisualiserTextStale;

        void BuildDataVisualiserText()
        {
            _dataVisualiserTextStale = false;
            var textList = new List<string?>();
            // Only the default multi selection text is built from this list, so the other cases must not pay for scanning the items.
            var needsTexts = MultiSelection && MultiSelectionTextFunc is null;
            if (needsTexts && ItemCollection is not null)
            {
                textList = GetSelectedCollectionTexts();
            }
            else if (needsTexts && Items?.Count > 0)
            {
                foreach (var val in SelectedValues)
                {
                    if (!Strict && !Items.Select(x => x.Value).Contains(val))
                    {
                        textList.Add(ConvertSet(val));
                        continue;
                    }
                    var item = Items.FirstOrDefault(x => x is not null && ValuesEqual(x.Value, val));
                    if (item is not null)
                    {
                        textList.Add(!string.IsNullOrWhiteSpace(item.Text) ? item.Text : ConvertSet(item.Value));
                    }
                }
            }

            // when multiselection is true, we return
            // a comma separated list of selected values
            if (MultiSelection)
            {
                if (MultiSelectionTextFunc is not null)
                {
                    _dataVisualiserText = SelectedValues.Any() ? MultiSelectionTextFunc.Invoke([.. SelectedValues]) : null;
                }
                else if (textList.Count > 0)
                {
                    _dataVisualiserText = string.Join(Delimiter, textList);
                }
            }
            else
            {
                var item = ItemCollection is not null ? null : Items?.FirstOrDefault(x => ValuesEqual(ReadValue, x.Value));
                _dataVisualiserText = item is null
                    ? ConvertSet(ReadValue)
                    : (!string.IsNullOrWhiteSpace(item.Text) ? item.Text : ConvertSet(item.Value));
            }
        }

        /// <summary>
        /// Sets the value, and optionally the input text and the search string to the text of the new value.
        /// </summary>
        /// <param name="value">The new value.</param>
        /// <param name="updateText">Whether the input text is updated.</param>
        /// <param name="updateSearchString">Whether the search string is set to the text of the value.</param>
        /// <param name="force">Whether the value is set even if it did not change.</param>
        /// <returns></returns>
        protected async Task UpdateComboBoxValueAsync(T? value, bool updateText = true, bool updateSearchString = false, bool force = false)
        {
            await SetValueAndUpdateTextAsync(value, updateText, force);
            if (updateSearchString)
            {
                SetSearchStringFromValue(ConvertSet(ReadValue));
                await _inputReference.SetText(SearchString);
            }
        }

        /// <summary>
        /// The text the data visualiser shows for the selected value(s).
        /// </summary>
        protected internal string? _dataVisualiserText;

        /// <summary>
        /// Gets DataVisualiserText.
        /// </summary>
        /// <returns></returns>
        protected internal string? GetPresenterText()
        {
            if (_dataVisualiserTextStale)
                BuildDataVisualiserText();

            return _dataVisualiserText;
        }

        #endregion


        #region Lifecycle Methods

        /// <inheritdoc />
        protected override void OnInitialized()
        {
            base.OnInitialized();
            ApplyComparer();
            UpdateIcon();
            if (!MultiSelection && ReadValue is not null)
            {
                _selectedValues = CreateSelectionSet([ReadValue]);
            }
            else if (MultiSelection && CurrentSelectedValues.Count > 0)
            {
                // Without selected values there is nothing to take over, so a bound value is left alone.
                SetValueCoreAsync(CurrentSelectedValues.First()).CatchAndLog();
            }

        }

        bool _oldShowCheckbox = true;
        bool _oldBordered;
        Dense _oldDense = Dense.Standard;
        bool _oldReadonly;
        // The items only have primitive parameters, so Blazor skips them when the combobox re-renders. They read these settings from the combobox.
        (Size, Color?, Color?, Color, Color) _oldItemAppearance;
        /// <inheritdoc />
        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            ApplyComparer();
            var itemAppearance = (CheckBoxSize, CheckBoxCheckedColor, CheckBoxUnCheckedColor, Color, TextColor);
            if (_oldShowCheckbox != ShowCheckbox ||
                _oldBordered != Bordered ||
                _oldDense != Dense ||
                _oldReadonly != ReadOnly ||
                _oldItemAppearance != itemAppearance)
            {
                ForceRenderItems();
            }
            _oldItemAppearance = itemAppearance;
            _oldShowCheckbox = ShowCheckbox;
            _oldBordered = Bordered;
            _oldDense = Dense;
            _allSelected = GetAllSelectedState();
            _oldReadonly = ReadOnly;
        }

        bool _firstRendered = false;
        bool _disposed;
        T? _oldValue;
        bool _oldMultiselection = false;
        bool _oldUsesPopoverSearch;
        /// <inheritdoc />
        protected override async Task OnParametersSetAsync()
        {
            await base.OnParametersSetAsync();
            UpdateIcon();
            if (MultiSelection != _oldMultiselection)
            {
                if (_firstRendered == true)
                {
                    await SyncMultiselectionValues(MultiSelection);
                }
                ForceRenderItems();
                if (MultiSelection == true)
                {
                    SearchString = null;
                }
                else
                {
                    DeselectAllItems();
                    if (ReadValue is not null)
                    {
                        // With a virtualized collection the item might not be rendered.
                        var selectedItem = Items.FirstOrDefault(x => ValuesEqual(x.Value, ReadValue));
                        if (selectedItem is not null)
                            selectedItem.Selected = true;
                    }
                }
            }
            if (!ValuesEqual(ReadValue, _oldValue))
            {
                await ForceUpdateItems();
                if (MultiSelection == false)
                {
                    SetSearchStringFromValue(ConvertSet(ReadValue));
                    if (_inputReference is not null)
                    {
                        await SetTextCoreAsync(SearchString);
                    }
                }
            }
            // The text of the value moves between the input and the search box of the popover, when the presenter or Editable changes.
            if (!MultiSelection && UsesPopoverSearch != _oldUsesPopoverSearch)
            {
                SetSearchStringFromValue(ConvertSet(ReadValue));
                await SetTextCoreAsync(SearchString);
            }
            if (Strict != _oldStrict)
            {
                _oldStrict = Strict;
                if (Strict && _firstRendered)
                    await RemoveOutOfBoundValuesAsync();
            }
            await UpdateDataVisualiserTextAsync();
            _oldUsesPopoverSearch = UsesPopoverSearch;
            _oldMultiselection = MultiSelection;
            _oldValue = ReadValue;
            _selectedValuesAssignedByParent = false;
        }

        bool _oldStrict = true;

        // Turning Strict on removes the free values that were allowed while it was off.
        async Task RemoveOutOfBoundValuesAsync()
        {
            if (MultiSelection)
            {
                var kept = SelectedValues.Where(IsKnownValue).ToList();
                if (kept.Count != SelectedValues.Count())
                {
                    SetSelectedValues(kept);
                    await UpdateDataVisualiserTextAsync();
                }
            }
            else if (ReadValue is not null && !IsKnownValue(ReadValue))
            {
                await Clear();
            }
            else if (SearchString is not null && !string.Equals(SearchString, ConvertSet(ReadValue), StringComparison.Ordinal))
            {
                // Typed text that is not committed yet is free text as well.
                SetSearchStringFromValue(ConvertSet(ReadValue));
                await SetTextCoreAsync(SearchString);
            }
        }

        bool IsKnownValue(T? value)
            => ItemCollection is not null ? CollectionContains(value) : Items.Exists(x => ValuesEqual(x.Value, value));

        /// <inheritdoc />
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                var keyNone = "key+none";
                var keyCtrl = "key+ctrl";
                var options = new KeyInterceptorOptions("mud-input-control",
                [
                   new(" ", preventDown: keyNone),         // Prevent scrolling page, toggle open/close
               new("ArrowUp", preventDown: keyNone),   // Prevent scrolling page, instead highlight previous item
               new("ArrowDown", preventDown: keyNone), // Prevent scrolling page, instead highlight next item
               new("Home", preventDown: keyNone),
               new("End", preventDown: keyNone),

               // Only prevented while the menu is open (see SetPageKeysPreventedAsync), so a closed combobox still lets the page scroll
               new("PageUp"),
               new("PageDown"),
               new("Escape"),
               new("Enter", preventDown: keyNone),
               new("NumpadEnter", preventDown: keyNone),

               new("a", preventDown: keyCtrl), // Select all items instead of all page text
               new("A", preventDown: keyCtrl), // Select all items instead of all page text
               new("/./", subscribeDown: true, subscribeUp: true) // For our users
                ]);

                await KeyInterceptorService.SubscribeAsync(_elementId, options, keyDown: HandleKeyDownAsync, keyUp: HandleKeyUpAsync);

                // Disposed while subscribing: the disposal did not see the subscription yet.
                if (_disposed)
                {
                    await KeyInterceptorService.UnsubscribeAsync(_elementId);
                    return;
                }

                await UpdateDataVisualiserTextAsync();
                _firstRendered = true;
                StateHasChanged();
            }

            if (_isOpen && HasStickyHeader)
            {
                try { await JsRuntime.InvokeVoidAsync("mudScrollManagerExtended.observeStickyHeader", _popoverId, StickyHeaderId); }
                catch (Exception e) when (e is JSException or JSDisconnectedException or TaskCanceledException)
                {
                    // The popover can be gone or the circuit disconnected, which is harmless.
                }
            }
            if (_isOpen && UsesPinnedGroupHeader)
            {
                try
                {
                    _dotNetRef ??= DotNetObjectReference.Create(this);
                    await JsRuntime.InvokeVoidAsync("mudScrollManagerExtended.observeGroupPin", _popoverId, _dotNetRef, _pinnedGroup);
                }
                catch (Exception e) when (e is JSException or JSDisconnectedException or TaskCanceledException)
                {
                    // The popover can be gone or the circuit disconnected, which is harmless.
                }
            }
            await base.OnAfterRenderAsync(firstRender);
        }

        /// <inheritdoc />
        protected override async ValueTask DisposeAsyncCore()
        {
            _disposed = true;
            await base.DisposeAsyncCore();

            if (IsJSRuntimeAvailable)
            {
                await KeyInterceptorService.UnsubscribeAsync(_elementId);
                if (_dotNetRef is not null)
                {
                    try { await JsRuntime.InvokeVoidAsync("mudScrollManagerExtended.unobserveGroupPin", _popoverId); }
                    catch (Exception e) when (e is JSException or JSDisconnectedException or TaskCanceledException)
                    {
                        // The circuit can be gone already.
                    }
                }
            }

            _dotNetRef?.Dispose();
        }

        #endregion


        #region Events (Key, Focus)

        /// <summary>
        /// Protected keydown event.
        /// </summary>
        /// <param name="obj"></param>
        protected internal async Task HandleKeyDownAsync(KeyboardEventArgs obj)
        {
            if (Disabled || ReadOnly)
                return;

            // Select mode: Jump to item which starts with "key".
            if (!Editable && obj.Key.Length == 1 && obj.Key[0] != 32 && !(obj.CtrlKey || obj.ShiftKey || obj.AltKey || obj.MetaKey))
            {
                await ActivateFirstItem(obj.Key);
                await OnKeyDown.InvokeAsync(obj);
                return;
            }

            // Editable mode: typing into a closed menu (for example after clearing) opens it, without selecting the typed text.
            if (Editable && !MultiSelection && !_isOpen && obj.Key.Length == 1 && obj.Key[0] != 32 && !(obj.CtrlKey || obj.AltKey || obj.MetaKey))
                await OpenMenuCore(selectInputText: false);

            switch (obj.Key)
            {
                case " ":
                    // Only open the ComboBox menu when search string is empty.
                    if (!Editable || !(SearchString?.Length > 0))
                        await ToggleMenu();
                    else
                        // For example: "new jersey"
                        SearchString += " ";
                    break;

                case "Escape":
                    await CloseMenu();
                    break;

                case "Home":
                    if (!_isOpen)
                        await OpenMenu();
                    await ActivateFirstItem();
                    break;
                case "End":
                    if (!_isOpen)
                        await OpenMenu();
                    await ActivateLastItem();
                    break;
                case "PageUp":
                    if (_isOpen)
                        await ActivateAdjacentItem(-3);
                    break;
                case "PageDown":
                    if (_isOpen)
                        await ActivateAdjacentItem(3);
                    break;
                case "ArrowUp":
                    if (obj.AltKey)
                        await CloseMenu();
                    else
                    {
                        if (!_isOpen)
                            await OpenMenu();
                        await ActivateAdjacentItem(-1);
                    }
                    break;
                case "ArrowDown":
                    if (obj.AltKey)
                        await OpenMenu();
                    else
                    {
                        if (!_isOpen)
                            await OpenMenu();
                        await ActivateAdjacentItem(1);
                    }
                    break;

                case "Enter":
                case "NumpadEnter":
                    var doSelect = !IsActiveOptionSelected();

                    if (_isOpen)
                        await ToggleActiveOptionAsync(doSelect);
                    else
                        await OpenMenu();

                    if (MultiSelection)
                    {
                        if (_isOpen && !doSelect)
                            ReactivateActiveOption();
                    }
                    break;

                case "Tab":
                    // Multi selection only adds the active item here, it never removes it.
                    if (SelectValueOnTab && _isOpen)
                        await ToggleActiveOptionAsync(true);
                    await CloseMenu();
                    break;

                case "a":
                case "A":
                    if (obj.CtrlKey)
                    {
                        if (MultiSelection)
                            await SelectAllFromKeyboardAsync();
                    }
                    break;
            }

            await OnKeyDown.InvokeAsync(obj);
        }

        /// <summary>
        /// Protected searchbox keydown event.
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        protected internal async Task SearchBoxHandleKeyDown(KeyboardEventArgs obj)
        {
            if (Disabled || ReadOnly)
                return;

            switch (obj.Key)
            {
                case "Escape":
                case "Home":
                case "End":
                case "PageUp":
                case "PageDown":
                case "ArrowUp":
                case "ArrowDown":
                case "Enter":
                case "NumpadEnter":
                    await HandleKeyDownAsync(obj);
                    return;

                case "Tab":
                    // The search box has the focus, so the key does not reach the combobox. Tab leaves it like in the input.
                    if (SelectValueOnTab)
                    {
                        await HandleKeyDownAsync(obj);
                        return;
                    }

                    await ActivateFirstItem();
                    await FocusAsync();
                    break;
            }

            await OnKeyDown.InvokeAsync(obj);
        }

        /// <summary>
        /// Protected searchbox keyup event.
        /// </summary>
        /// <param name="obj"></param>
        protected internal Task SearchBoxHandleKeyUp(KeyboardEventArgs obj)
        {
            ForceRenderItems();
            return Task.CompletedTask;
        }

        /// <summary>
        /// Protected keyup event.
        /// </summary>
        /// <param name="obj"></param>
        protected internal Task HandleKeyUpAsync(KeyboardEventArgs obj)
        {
            ForceRenderItems();
            return OnKeyUp.InvokeAsync(obj);
        }

        /// <summary>
        /// Protected blur event.
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        protected internal async Task HandleOnBlur(FocusEventArgs obj)
        {
            // While the menu is open, the input loses focus when the user presses an item in the popover.
            // Committing the search string now would clear it and re-render the items before the click completes.
            if (!_isOpen)
            {
                ClearChipSelection();
                await CommitSearchStringAsync();
            }

            await OnBlurredAsync(obj);
        }

        /// <summary>
        /// Closes the menu from an overlay interaction and commits the typed search string.
        /// </summary>
        protected internal async Task HandleOverlayCloseAsync()
        {
            // Modal overlay: raised by @onmousedown. Non-modal overlay (AutoClose): it has pointer-events none, so
            // mousedown never reaches it and MudOverlay raises OnClosed from its global pointerdown tracking instead.
            // The guard just keeps a repeated call from closing and committing twice.
            if (!_isOpen)
                return;

            // A press on a selected value moves the open menu to that value, so it must not close and reopen (flash).
            if (!GetModal() && HasPressableValues && await IsPressOnValueAsync())
            {
                // The overlay already closed itself and stopped tracking presses. A new instance starts tracking again.
                _overlayKey++;
                StateHasChanged();
                return;
            }

            if (!_isOpen)
                return;

            _overlayClosedAt = Environment.TickCount64;
            await CloseMenu();
            await CommitSearchStringAsync();
        }

        // The overlay close and the pointerdown on the value come from the same press, in either order.
        // When the close comes first, it waits a moment so the pointerdown of the value can arrive.
        const int PressOrderMilliseconds = 40;
        long _valuePointerDownAt = NoPress;
        bool HasPressableValues
        {
            get
            {
                return UseClickableText || UseVirtualizedTextValues || (InputPresenter == ValuePresenter.Chip && MultiSelection && SelectedValues.Any());
            }
        }

        // A virtualized selection renders its text values clickable as well, whatever the number of values.
        bool UseVirtualizedTextValues
        {
            get
            {
                return InputPresenter == ValuePresenter.Text && UseVirtualizedPresenter;
            }
        }
        int _overlayKey;

        void ValuePointerDown() => _valuePointerDownAt = Environment.TickCount64;

        // Only a timestamp is stored, so these handlers must not cause a render.
        Action? _valuePointerDownCallback;
        Action ValuePointerDownCallback => _valuePointerDownCallback ??= this.AsNonRenderingEventHandler(ValuePointerDown);

        bool IsValuePressRecent() => Environment.TickCount64 - _valuePointerDownAt < SamePressMilliseconds;

        async Task<bool> IsPressOnValueAsync()
        {
            if (IsValuePressRecent())
                return true;

            await Task.Delay(PressOrderMilliseconds);
            return IsValuePressRecent();
        }

        // Without a modal overlay, the pointerdown on the combobox itself closes the menu, and the click that follows would open it again.
        // Both events belong to the same press when they are this close to each other.
        const int SamePressMilliseconds = 150;
        const int ClickAfterPressMilliseconds = 1000;
        const long NoPress = -1_000_000;
        long _overlayClosedAt = NoPress;
        long _controlPointerDownAt = NoPress;

        void ControlPointerDown() => _controlPointerDownAt = Environment.TickCount64;

        Action? _controlPointerDownCallback;
        Action ControlPointerDownCallback => _controlPointerDownCallback ??= this.AsNonRenderingEventHandler(ControlPointerDown);

        bool IsClickThatClosedTheMenu()
        {
            var now = Environment.TickCount64;
            var closedByThisPress = now - _overlayClosedAt < ClickAfterPressMilliseconds
                && Math.Abs(_controlPointerDownAt - _overlayClosedAt) < SamePressMilliseconds;
            if (closedByThisPress)
                _overlayClosedAt = NoPress;
            return closedByThisPress;
        }

        Task CommitSearchStringAsync()
        {
            // Text typed in the search box of the popover only filters. The value is only changed by selecting an item.
            if (MultiSelection || UsesPopoverSearch)
                return Task.CompletedTask;

            if (!Strict)
                return UpdateComboBoxValueAsync(base.ConvertGet(SearchString), updateText: true, updateSearchString: true);

            if (ItemCollection is not null)
                return CommitSearchStringToCollectionAsync();

            // Check if the user-provided search string is an exact (case-insensitive) match against an item in the collection.
            var item = Items.FirstOrDefault(x => !x.IsDisabled && ConvertSet(x.Value)?.Equals(SearchString, StringComparison.OrdinalIgnoreCase) == true);
            if (item is not null)
                return ToggleOption(item, true);

            // No item equals the user-provided search string. Restore the previous selected item, if any.
            if (ReadValue is not null)
            {
                item = Items.FirstOrDefault(x => x is not null && ValuesEqual(x.Value, ReadValue));
                if (item is not null)
                    return ToggleOption(item, true);
            }

            // There is no previous selected item. Remove non-matching search string.
            return Clear();
        }

        Task CommitSearchStringToCollectionAsync()
        {
            var collection = ItemCollection!;

            // The text still is the selected value, so there is nothing to commit.
            // Scanning and converting a large collection would only slow the close down.
            if (ReadValue is not null && CollectionContains(ReadValue))
            {
                var selectedText = ConvertSet(ReadValue);
                if (SearchString is null || string.Equals(selectedText, SearchString, StringComparison.Ordinal))
                {
                    SetSearchStringFromValue(selectedText);
                    return Task.CompletedTask;
                }
            }

            // Check if the user-provided search string is an exact (case-insensitive) match against a value in the collection.
            // Without typed text nothing can match, so the collection is not scanned. This keeps closing after erasing the text cheap.
            if (!string.IsNullOrEmpty(SearchString))
            {
                foreach (var value in collection)
                {
                    if (ConvertSet(value)?.Equals(SearchString, StringComparison.OrdinalIgnoreCase) == true)
                        return ToggleOptionCoreAsync(value, true, FindRenderedItem(value));
                }
            }

            // Restore the previous selected value, if any.
            if (ReadValue is not null && CollectionContains(ReadValue))
                return ToggleOptionCoreAsync(ReadValue, true, FindRenderedItem(ReadValue));

            // Remove non-matching search string.
            return Clear();
        }

        /// <summary>
        /// Sets the search string to the text typed in the input.
        /// </summary>
        /// <param name="val">The typed text.</param>
        protected internal void HandleInternalValueChanged(string val) => SearchString = val;

        /// <summary>
        /// Focuses the component.
        /// </summary>
        /// <returns></returns>
        public override ValueTask FocusAsync() => _inputReference.FocusAsync();

        /// <summary>
        /// Blur from the component.
        /// </summary>
        /// <returns></returns>
        public override ValueTask BlurAsync() => _inputReference.BlurAsync();

        /// <summary>
        /// Focus and select all text.
        /// </summary>
        /// <returns></returns>
        public override ValueTask SelectAsync() => _inputReference.SelectAsync();

        /// <summary>
        /// Focus and select partial text regard of given positions.
        /// </summary>
        /// <param name="pos1"></param>
        /// <param name="pos2"></param>
        /// <returns></returns>
        public override ValueTask SelectRangeAsync(int pos1, int pos2) => _inputReference.SelectRangeAsync(pos1, pos2);

        #endregion


        #region PopoverState

        /// <summary>
        /// Toggles the menu.
        /// </summary>
        /// <returns></returns>
        public Task ToggleMenu()
        {
            if (Disabled || ReadOnly)
            {
                _hasChipTarget = false;
                return Task.CompletedTask;
            }

            // A chip click bubbles up to here: an open menu stays open and scrolls to the value of the chip instead of closing.
            if (_hasChipTarget && _isOpen)
                return ScrollToChipTargetAsync();

            // Without a modal overlay, pressing the chip closed the menu already: it opens again at the value of the chip.
            if (_hasChipTarget && IsClickThatClosedTheMenu())
                return OpenMenu();

            return _isOpen ? CloseMenu() : IsClickThatClosedTheMenu() ? Task.CompletedTask : OpenMenuFromClickAsync();
        }

        // A click on the padding, label or adornments of the control leaves the focus on the page, so the keys (and Page Up/Down) would scroll it. The input takes the focus then.
        async Task OpenMenuFromClickAsync()
        {
            await OpenMenu();

            if (!_isOpen || UsesPopoverSearch)
                return;

            try { await FocusAsync(); }
            catch (Exception e) when (e is JSException or JSDisconnectedException or TaskCanceledException or NullReferenceException)
            {
                // The input can be gone or the circuit disconnected, which is harmless.
            }
        }

        T? _chipTarget;
        bool _hasChipTarget;
        T? _selectedChip;
        bool _hasSelectedChip;

        /// <summary>
        /// Keeps the value of the chip that the user selected by clicking it.
        /// </summary>
        /// <param name="value">The value of the selected chip.</param>
        /// <returns></returns>
        protected Task ChipSelectionChanged(T? value)
        {
            _selectedChip = value;
            _hasSelectedChip = value is not null;
            return Task.CompletedTask;
        }

        // A selected chip only lasts while the combobox has focus: the chipset is given an empty selection again.
        void ClearChipSelection()
        {
            if (!_hasSelectedChip)
                return;

            _selectedChip = default;
            _hasSelectedChip = false;
            StateHasChanged();
        }

        /// <summary>
        /// Remembers the value of the clicked chip. The click then reaches the input, which opens the menu at this value.
        /// </summary>
        /// <param name="value">The value of the chip.</param>
        /// <returns></returns>
        protected Task ChipClicked(T? value)
        {
            _chipTarget = value;
            _hasChipTarget = true;
            return Task.CompletedTask;
        }

        Task ScrollToChipTargetAsync()
        {
            var value = _chipTarget;
            _hasChipTarget = false;
            _chipTarget = default;

            if (ItemCollection is not null)
            {
                if (value is null || !CollectionContains(value))
                    return Task.CompletedTask;

                SetAnchor(value, true);
                return ScrollToValueAsync(value).AsTask();
            }

            var item = Items.FirstOrDefault(x => ValuesEqual(x.Value, value));
            if (item is null)
                return Task.CompletedTask;

            HighlightItem(item);
            return ScrollToMiddleAsync(item).AsTask();
        }

        /// <summary>
        /// Scrolls the item with the value to the middle of the open popover, for example after groups were collapsed with <see cref="SetGroupExpanded"/>.
        /// </summary>
        /// <param name="value">The value of the item.</param>
        public Task ScrollToItemAsync(T? value)
        {
            if (ItemCollection is not null)
                return ScrollToValueAsync(value).AsTask();

            return ScrollToRegisteredItemAsync(value);
        }

        async Task ScrollToRegisteredItemAsync(T? value)
        {
            var request = ++_scrollRequest;
            var item = Items.FirstOrDefault(x => ValuesEqual(x.Value, value));
            if (item is null)
                return;

            await ScrollToMiddleAsync(item);

            // Collapsing other groups or rendering the selection can still change the layout after this scroll.
            CenterUntilStableAsync(() => Items.FirstOrDefault(x => ValuesEqual(x.Value, value)), request).CatchAndLog();
        }

        // The item of a clicked chip gets the keyboard highlight, so it is easy to find and the keyboard continues from there.
        void HighlightItem(MudComboBoxItem<T> item)
        {
            DeactiveAllItems();
            _lastActivatedItem = item;
            if (item.IsDisabled)
                return;

            item.SetActive(true);
            item.RenderAsync().CatchAndLog();
        }

        /// <summary>
        /// Opens menu.
        /// </summary>
        /// <returns></returns>
        public Task OpenMenu() => OpenMenuCore(selectInputText: true);

        // Page Up/Down move the highlight in the open menu, so they must not scroll the page then. When the menu is closed they are left to the page.
        async Task SetPageKeysPreventedAsync(bool prevent)
        {
            var preventDown = prevent ? "key+none" : "none";
            await KeyInterceptorService.UpdateKeyAsync(_elementId, new KeyOptions("PageUp", preventDown: preventDown));
            await KeyInterceptorService.UpdateKeyAsync(_elementId, new KeyOptions("PageDown", preventDown: preventDown));
        }

        async Task OpenMenuCore(bool selectInputText)
        {
            if (Disabled || ReadOnly)
                return;

            _isOpen = true;
            UpdateIcon();

            // Disable escape propagation: if ComboBox menu is open, only the ComboBox popover should close and underlying components should not handle escape key.
            await KeyInterceptorService.UpdateKeyAsync(_elementId, new KeyOptions("Escape", stopDown: "key+none"));
            await SetPageKeysPreventedAsync(true);

            _allSelected = GetAllSelectedState();

            // A selection, even one that is not in the list, is never replaced by the highlight of the first item.
            var highlightFirst = HighlightFirstItemOnOpen && (MultiSelection ? SelectedValues.Any() == false : ReadValue is null);

            // The menu opens at the clicked chip, otherwise at the last (or first) selected value. That item gets the keyboard highlight, so the keyboard continues from there.
            var scrollTarget = _hasChipTarget ? _chipTarget : MultiSelection ? (ScrollToLastSelectedOnOpen ? SelectedValues.LastOrDefault() : SelectedValues.FirstOrDefault()) : ReadValue;
            var highlightTarget = _hasChipTarget || (MultiSelection ? SelectedValues.Any() : HasValue(ReadValue));
            _hasChipTarget = false;
            _chipTarget = default;

            if (ItemCollection is not null)
            {
                var target = scrollTarget;
                if (target is not null && CollectionContains(target))
                {
                    SetAnchor(target, highlightTarget);
                    await ScrollToValueAsync(target);
                }
                else
                {
                    // The anchor is set directly in its final state, because activating it later would flash the highlight when the menu opens.
                    DeactiveAllItems();
                    var first = GetNavigableValues();
                    if (first.Count > 0)
                    {
                        SetAnchor(first[0], highlightFirst);
                        await ScrollToValueAsync(first[0]);
                    }
                    else
                    {
                        ClearAnchor();
                    }
                }
            }
            else
            {
                var targetItem = Items.FirstOrDefault(x => ValuesEqual(x.Value, scrollTarget));
                if (targetItem is not null)
                {
                    if (highlightTarget)
                        HighlightItem(targetItem);
                    else
                        _lastActivatedItem = targetItem;

                    await ScrollToMiddleAsync(targetItem);
                }
                else if (highlightFirst)
                {
                    await ActivateFirstItem();
                    // SetActive does not render the item itself.
                    _lastActivatedItem?.RenderAsync().CatchAndLog();
                }
                else
                {
                    DeactiveAllItems();
                    _lastActivatedItem = GetEnabledAndEligibleItems().FirstOrDefault();
                }
            }

            if (Editable)
            {
                if (UsesPopoverSearch)
                {
                    if (SearchBoxAutoFocus)
                    {
                        // The popover only becomes visible after the next render, and a hidden input can't take focus. The script waits for that.
                        try { await JsRuntime.InvokeVoidAsync("mudScrollManagerExtended.focusAndSelect", _searchbox.InputReference.ElementReference); }
                        catch (Exception e) when (e is JSException or JSDisconnectedException or TaskCanceledException)
                        {
                            // The circuit can be disconnected or the component disposed, which is harmless.
                        }
                    }
                }
                else if (selectInputText)
                    await _inputReference.SelectAsync();
            }

            await OnOpen.InvokeAsync();
        }

        /// <summary>
        /// Closes menu.
        /// </summary>
        /// <returns></returns>
        public async Task CloseMenu()
        {
            _isOpen = false;
            _pinnedGroup = null;
            ClearChipSelection();
            UpdateIcon();
            DeactiveAllItems();

            if (UsesPopoverSearch)
                SearchString = null;

            // Enable escape propagation: The ComboBox popover was closed, no underlying components are allowed to handle escape key.
            await KeyInterceptorService.UpdateKeyAsync(_elementId, new KeyOptions("Escape", stopDown: "none"));
            await SetPageKeysPreventedAsync(false);

            // A key press is not a Blazor event, and selecting an item renders before the menu closes. Without this the popover stays open.
            StateHasChanged();

            await OnClose.InvokeAsync();
        }

        #endregion


        #region Item Registration & Selection

        /// <summary>
        /// Select or unselect the ComboBoxItem.
        /// </summary>
        /// <param name="item"></param>
        /// <param name="selected"></param>
        /// <returns></returns>
        protected internal Task ToggleOption(MudComboBoxItem<T>? item, bool selected) =>
           item is null ? Task.CompletedTask : ToggleOptionCoreAsync(item.Value, selected, item);

        /// <summary>
        /// Select or unselect a value. The item is the rendered component of the value, if there is one.
        /// </summary>
        async Task ToggleOptionCoreAsync(T? value, bool selected, MudComboBoxItem<T>? item)
        {
            if (item?.IsDisabled == true) return;
            if (selected == false)
            {
                if (MultiSelection == false && ReadValue is not null && ValuesEqual(ReadValue, value))
                {
                    if (ToggleSelection)
                    {
                        await UpdateComboBoxValueAsync(default, updateText: true, updateSearchString: true);
                        SetItemSelected(item, false);
                    }
                }
                else if (MultiSelection == true && SelectedValues?.Contains(value) == true)
                {
                    var remaining = CopySelectedValues();
                    remaining.Remove(value);
                    CommitSelectedValues(remaining);
                    await SetValueAndUpdateTextAsync(SelectedValues.LastOrDefault(), false);
                    SetItemSelected(item, false);
                    _allSelected = GetAllSelectedState();
                }
            }
            else
            {
                if (MultiSelection == false)
                {
                    DeselectAllItems();
                    await UpdateComboBoxValueAsync(value, updateText: true, updateSearchString: true);
                }
                else if (SelectedValues is not null && SelectedValues.Contains(value) != true)
                {
                    await SetValueAndUpdateTextAsync(value, false);
                    var extended = CopySelectedValues();
                    extended.Add(value);
                    CommitSelectedValues(extended);
                    _allSelected = GetAllSelectedState();
                }
                SetItemSelected(item, true);
            }
            DeactiveAllItems();
            if (ItemCollection is not null)
                SetAnchor(value, false);
            else
                _lastActivatedItem = item;
            await UpdateDataVisualiserTextAsync();
            // A click is handled by the item, so the combobox has to render the new text itself.
            StateHasChanged();
            if (MultiSelection == false)
            {
                await CloseMenu();
            }
        }

        /// <summary>
        /// Clears the selected state of all rendered items and renders them.
        /// </summary>
        protected void DeselectAllItems()
        {
            foreach (var item in CollectionsMarshal.AsSpan(Items))
            {
                if (item.Selected)
                {
                    item.Selected = false;
                    // The value is not always bound, so nothing else would render the item with its new state.
                    item.RenderAsync().CatchAndLog();
                }
            }
        }


        /// <summary>
        /// Registers a rendered item.
        /// </summary>
        /// <param name="item">The item to register.</param>
        /// <returns>True when the item was added.</returns>
        protected internal bool? AddItem(MudComboBoxItem<T> item)
        {
            if (item is null)
                return false;
            bool? result = null;
            if (ItemCollection is not null)
            {
                // Virtualization creates and disposes item components while scrolling. Values are not unique among them.
                if (!Items.Contains(item))
                {
                    Items.Add(item);
                    result = true;
                }
                return result;
            }

            if (Items.Select(x => x.Value).Contains(item.Value) == false)
            {
                Items.Add(item);
                if (MultiSelection == true && SelectedValues?.Contains(item.Value) == true)
                {
                    item.Selected = true;
                }
                result = true;
                // The items render after the combobox, so the filler that fits the content has not seen them yet.
                if (FitContent)
                    InvokeAsync(StateHasChanged).CatchAndLog();
            }
            return result;
        }

        /// <summary>
        /// Unregisters an item that is no longer rendered.
        /// </summary>
        /// <param name="item">The item to unregister.</param>
        protected internal void RemoveItem(MudComboBoxItem<T> item) => Items.Remove(item);

        #endregion


        #region Clear

        /// <summary>
        /// Extra handler for clearing selection.
        /// </summary>
        protected async Task ClearButtonClickHandlerAsync(MouseEventArgs e)
        {
            var wasFiltered = Items.Exists(x => !x.Eligible);
            await UpdateComboBoxValueAsync(default);
            SearchString = null;
            await SetTextAndUpdateValueAsync(default, false);
            _selectedValues?.Clear();
            DeselectAllItems();
            await BeginValidateAsync();
            await ForceUpdateItems();
            await RefreshAfterClearAsync(wasFiltered);
            await OnClearButtonClick.InvokeAsync(e);

            if (OpenMenuAfterClear)
                await OpenMenu();
            else if (_isOpen)
                await CloseMenu();
        }

        /// <summary>
        /// Clear the selection
        /// </summary>
        public async Task Clear()
        {
            var wasFiltered = Items.Exists(x => !x.Eligible);
            await SetValueAndUpdateTextAsync(default, false);
            SearchString = null;
            await SetTextAndUpdateValueAsync(default, false);
            _selectedValues?.Clear();
            await BeginValidateAsync();
            await RefreshAfterClearAsync(wasFiltered);
        }

        // The shared end of the clear methods: items hidden by a previous filter must show again, then the texts and the bound values are updated.
        async Task RefreshAfterClearAsync(bool wasFiltered)
        {
            if (wasFiltered)
                ForceRenderItems();
            await UpdateDataVisualiserTextAsync();
            StateHasChanged();
            await NotifySelectedValuesChangedAsync();
        }

        /// <inheritdoc />
        protected override async Task ResetValueAsync()
        {
            await base.ResetValueAsync();
            SetSelectedValues(null);
        }

        #endregion

        /// <summary>
        /// Picks the adornment icon: the custom adornment icon, otherwise the open or close icon depending on the popover state.
        /// </summary>
        protected void UpdateIcon()
        {
            CurrentIcon = !string.IsNullOrWhiteSpace(AdornmentIcon) ? AdornmentIcon : _isOpen ? CloseIcon : OpenIcon;
        }

        /// <summary>
        /// True when the clear button is shown while the inner input holds no text of the value: clearable, and a value is selected in multi selection or shown by a presenter next to the popover search.
        /// </summary>
        // The inner input only holds the search text then, so it can't tell by itself that values are selected.
        bool ShowMultiSelectionClearButton()
            => Clearable && !GetReadOnlyState() && !GetDisabledState()
                && (MultiSelection ? SelectedValues?.Any() == true : UsesPopoverSearch && HasValue(ReadValue));

        /// <summary>
        /// In multi selection a value exists when at least one value is selected, otherwise the base behaviour applies.
        /// </summary>
        /// <param name="value">The value to check.</param>
        /// <returns>True when there is a value.</returns>
        protected override bool HasValue(T? value) => MultiSelection ? SelectedValues?.Any() == true : base.HasValue(value);

        /// <summary>
        /// Removes the value of the closed chip from the selected values.
        /// </summary>
        /// <param name="chip">The chip that was closed.</param>
        /// <returns></returns>
        protected Task ChipClosed(MudChip<T> chip)
        {
            if (chip is null || SelectedValues is null || Disabled || ReadOnly)
                return Task.CompletedTask;

            //SelectedValues = SelectedValues.Where(x => Converter.Set(x)?.ToString() != chip.Value?.ToString());
            SetSelectedValues(SelectedValues.Where(x => !ValuesEqual(x, chip.Value)));
            return Task.CompletedTask;
        }

        bool? _allSelected;
        /// <summary>
        /// Toggles between selecting all items and clearing the selection (multi selection).
        /// </summary>
        /// <returns></returns>
        protected async Task SelectAllItems()
        {
            if (_allSelected != true)
            {
                if (ItemCollection is not null)
                {
                    SetSelectedValues(GetFilteredCollection());
                }
                else
                {
                    var eligibleItems = Items.Where(x => x.Eligible).ToList();
                    foreach (var item in eligibleItems) item.Selected = true;
                    SetSelectedValues([.. eligibleItems.Select(x => x.Value)]);
                }
                await SetValueAndUpdateTextAsync(SelectedValues.LastOrDefault(), false);
                _allSelected = true;
            }
            else
            {
                var selectedItems = Items.Where(x => x.Selected).ToList();
                foreach (var item in selectedItems) item.Selected = false;
                SetSelectedValues(null);
                _allSelected = false;
            }
            await UpdateDataVisualiserTextAsync();
        }

        // The press moves the focus to the checkbox. The keyboard has to stay with the combobox, so arrow keys keep moving the highlight.
        async Task SelectAllClickedAsync()
        {
            await SelectAllItems();
            await FocusKeyboardTargetAsync();
        }

        /// <summary>
        /// Gives the focus to the element that receives the keyboard. With the search in the popover that is the search box, because the main input is hidden and the popover is outside the key interceptor.
        /// </summary>
        internal async ValueTask FocusKeyboardTargetAsync()
        {
            if (UsesPopoverSearch && _isOpen)
            {
                try { await _searchbox.InputReference.ElementReference.FocusAsync(preventScroll: true); }
                catch (Exception e) when (e is JSException or JSDisconnectedException or TaskCanceledException or NullReferenceException)
                {
                    // The popover can be gone or the circuit disconnected, which is harmless.
                }
                return;
            }

            await FocusAsync();
        }

        // Pressed from the keyboard, where nothing renders the combobox after the handler.
        async Task SelectAllFromKeyboardAsync()
        {
            await SelectAllItems();
            StateHasChanged();
        }

        /// <summary>
        /// The tri-state of the select all checkbox.
        /// </summary>
        /// <returns>True when all items are selected, false when none, otherwise null.</returns>
        protected bool? GetAllSelectedState()
        {
            if (MultiSelection)
            {
                var count = SelectedValues is null ? (int?)null : SelectedCount;
                if (count == 0)
                    return false;

                if (count == (ItemCollection?.Count ?? Items.Count))
                    return true;

            }
            return null;
        }

        /// <summary>
        /// Forces all registered items to render, then renders the combobox.
        /// </summary>
        protected internal void ForceRenderItems()
        {
            Items.ForEach((x) => x.ForceRender());
            StateHasChanged();
        }

        /// <summary>
        /// Forces all registered items to update their state from the combobox.
        /// </summary>
        /// <returns></returns>
        protected internal async Task ForceUpdateItems()
        {
            await Task.WhenAll(Items.ToArray().Select(x => x.ForceUpdate()));
            await InvokeAsync(StateHasChanged);
        }

        #region Active (Hilight)

        /// <summary>
        /// Removes the highlight from the active item, or from the anchor in ItemCollection mode.
        /// </summary>
        protected void DeactiveAllItems()
        {
            if (ItemCollection is not null)
            {
                SetAnchorActive(false);
                return;
            }

            if (_lastActivatedItem is not null)
            {
                DeactivateItem(_lastActivatedItem);
                return;
            }

            foreach (var item in CollectionsMarshal.AsSpan(Items))
            {
                DeactivateItem(item);
            }
        }

        // SetActive does not render the item, so the item would keep its highlight on screen until something else renders it.
        static void DeactivateItem(MudComboBoxItem<T> item)
        {
            if (item.Active == false)
                return;

            item.SetActive(false);
            item.RenderAsync().CatchAndLog();
        }

        /// <summary>
        /// Highlights the first item.
        /// </summary>
        /// <param name="firstLetter"></param>
        /// <returns></returns>
        public async Task ActivateFirstItem(string? firstLetter = null)
        {
            if (ItemCollection is not null)
            {
                await ActivateFirstCollectionItemAsync(firstLetter);
                return;
            }

            var item = Items.FirstOrDefault();
            if (item is null || item.IsDisabled)
                return;

            DeactiveAllItems();

            if (string.IsNullOrWhiteSpace(firstLetter))
            {
                item = GetEnabledAndEligibleItems().FirstOrDefault();
                if (item is not null)
                {
                    item.SetActive(true);
                    await ScrollToMiddleAsync(item);
                }
                _lastActivatedItem = item;
                return;
            }

            if (Editable)
                return;


            // Get a collection of items that start with "firstLetter".
            var items = Items.Where(x => ConvertSet(x.Value)?.StartsWith(firstLetter, StringComparison.OrdinalIgnoreCase) == true).ToList();
            if (items.Count == 0)
            {
                if (_lastActivatedItem is not null)
                {
                    _lastActivatedItem.SetActive(true);
                    await ScrollToMiddleAsync(_lastActivatedItem);
                }
                return;
            }

            item = items.FirstOrDefault(x => x.Equals(_lastActivatedItem));
            if (item is null)
                item = items[0];
            else if (item.Equals(items.LastOrDefault()))
                item = items[0];
            else
            {
                var index = items.IndexOf(item) + 1;
                if (index >= 0 && index <= items.Count - 1)
                    item = items[index];
            }

            if (item is not null)
            {
                item.SetActive(true);
                await ScrollToMiddleAsync(item);
                _lastActivatedItem = item;
            }
        }

        /// <summary>
        /// Highlight previous or next items.
        /// </summary>
        /// <param name="changeCount"></param>
        /// <returns></returns>
        public async Task ActivateAdjacentItem(int changeCount)
        {
            if (ItemCollection is not null)
            {
                await ActivateAdjacentCollectionItemAsync(changeCount);
                return;
            }

            if (!(Items.Count > 0))
                return;

            DeactiveAllItems();

            var items = GetEnabledAndEligibleItems();
            if (items.Count == 0)
                return;

            var indexUpperMax = items.Count - 1;
            var index = _lastActivatedItem is null ? -1 : items.IndexOf(_lastActivatedItem);

            if (changeCount < 0)
            {
                // Going backward/up using Arrow Up/Page up keys.

                if (index == 0)
                    index = WrapKeyboardNavigation ? indexUpperMax : 0;
                else if (index + changeCount < 0)
                    index = 0;
                else
                    index += changeCount;
            }
            else
            {
                // Going forward/down using Arrow Down/Page Down keys.

                if (index == indexUpperMax)
                    index = WrapKeyboardNavigation ? 0 : indexUpperMax;
                else if (index + changeCount > indexUpperMax)
                    index = indexUpperMax;
                else
                    index += changeCount;
            }

            var item = items[index];
            item.SetActive(true);
            await ScrollToMiddleAsync(item);
            _lastActivatedItem = item;
        }

        /// <summary>
        /// Highlights the last item.
        /// </summary>
        /// <returns></returns>
        public async Task ActivateLastItem()
        {
            if (ItemCollection is not null)
            {
                await ActivateLastCollectionItemAsync();
                return;
            }

            if (!(Items.Count > 0))
                return;

            DeactiveAllItems();

            var item = GetEnabledAndEligibleItems().LastOrDefault();
            if (item is not null)
            {
                item.SetActive(true);
                await ScrollToMiddleAsync(item);
            }
            _lastActivatedItem = item;
        }

        #endregion

        /// <summary>
        /// The registered items that are enabled and match the current search.
        /// </summary>
        /// <returns>The enabled and eligible items.</returns>
        protected internal List<MudComboBoxItem<T>> GetEnabledAndEligibleItems() => [.. Items.Where(x => !x.IsDisabled && x.Eligible && !x.InCollapsedGroup)];

        /// <summary>
        /// Whether at least one item matches the current search.
        /// </summary>
        /// <returns>True when an eligible item exists.</returns>
        protected bool HasEligibleItems()
        {
            if (ItemCollection is not null)
                return HasEligibleCollectionItems();

            foreach (var item in CollectionsMarshal.AsSpan(Items))
            {
                if (item.Eligible)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// The text currently used to filter the items.
        /// </summary>
        /// <returns>The search string.</returns>
        protected internal string? GetSearchString() => SearchString;

        /// <summary>
        /// The text to highlight in the items. The text of the selected value is not a search, so it is not highlighted.
        /// </summary>
        internal string? GetHighlightedText() => Highlight && !_searchStringIsValueText ? SearchString : null;

        /// <summary>
        /// The typography of the items: body2 for slim densities, otherwise body1.
        /// </summary>
        /// <returns>The item typography.</returns>
        protected internal Typo GetTypo() => Dense == Dense.Slim || Dense == Dense.Superslim ? Typo.body2 : Typo.body1;

        /// <summary>
        /// True when the placeholder replaces the presented value.
        /// </summary>
        bool ShowPlaceholder
        {
            get
            {
                return !HasValue(ReadValue) && !string.IsNullOrWhiteSpace(Placeholder);
            }
        }

        /// <summary>
        /// True when the selected value is presented by the data visualiser instead of the text input.
        /// </summary>
        bool ShowDataVisualiser
        {
            get
            {
                return (MultiSelection ? SelectedValues?.Any() == true : UsesPopoverSearch && HasValue(ReadValue)) || !Editable;
            }
        }

        /// <summary>
        /// True when the search box is in the popover instead of the input: the input shows chips or the values of a multi selection, so it has no text to type in.
        /// </summary>
        bool UsesPopoverSearch
        {
            get
            {
                return Editable && (MultiSelection || InputPresenter == ValuePresenter.Chip);
            }
        }

        InputType InputTypeInternal
        {
            get
            {
                return Editable && !UsesPopoverSearch ? InputType.Text : InputType.Hidden;
            }
        }

        bool ShrinkInputLabel
        {
            get
            {
                return HasValue(ReadValue) || AdornmentStart is not null || _isOpen || ShrinkLabel;
            }
        }

        string PopoverContentStyle
        {
            get
            {
                return $"max-height: {PopoverMaxHeight}px";
            }
        }

        // Read by the wheel script. The attribute is left out when wrapping is off.
        string? WheelWrapAttribute
        {
            get
            {
                return WrapMouseWheel ? "true" : null;
            }
        }

        // Provides --mud-combobox-item-height for the density, the height of the items and the limit of the group headers.
        string PopoverListClassname
        {
            get
            {
                return $"overflow-y-auto mud-combobox-list mud-combobox-list-{Dense.ToDescriptionString()}";
            }
        }

        // Holds the header (search and select all) above the scrolling list, and provides the item height to the header too.
        string PopoverBodyClassname
        {
            get
            {
                return $"d-flex flex-column mud-combobox-popover-body mud-combobox-list-{Dense.ToDescriptionString()}";
            }
        }

        string SelectAllClassname
        {
            get
            {
                return $"mud-combobox-item mud-combobox-item-clickable mud-combobox-item-{Dense.ToDescriptionString()} mud-ripple d-flex mb-2";
            }
        }

        /// <summary>
        /// Scrolls the popover so the item is in the middle.
        /// </summary>
        /// <param name="item">The item to scroll to.</param>
        /// <returns></returns>
        // Instant, so that the combobox does not scroll smoothly when its list has a vertical scrollbar.
        protected internal async ValueTask ScrollToMiddleAsync(MudComboBoxItem<T> item)
        {
            if (item is null)
                return;

            // An item in a collapsed group is hidden, so its group is expanded first.
            if (item.InCollapsedGroup)
                await item.RevealAsync();

            try { await JsRuntime.InvokeVoidAsync("mudScrollManagerExtended.scrollToMiddle", _popoverId, item.ItemId, 10, null, true, StickyHeaderId); }
            catch (Exception e) when (e is JSException or JSDisconnectedException or TaskCanceledException)
            {
                // The popover can be gone or the circuit disconnected while scrolling, which is harmless.
            }
        }

        /// <summary>
        /// The color of a checked checkbox: <see cref="CheckBoxCheckedColor"/>, falling back to <see cref="Color"/>.
        /// </summary>
        protected internal Color EffectiveCheckBoxCheckedColor
        {
            get
            {
                return CheckBoxCheckedColor ?? Color;
            }
        }

        /// <summary>
        /// The color of an unchecked checkbox: <see cref="CheckBoxUnCheckedColor"/>, falling back to <see cref="Color"/>.
        /// </summary>
        protected internal Color EffectiveCheckBoxUnCheckedColor
        {
            get
            {
                return CheckBoxUnCheckedColor ?? Color;
            }
        }

        /// <inheritdoc />
        protected override string? ConvertSet(T? input) => ConverterSetCore(input);

        /// <summary>
        /// Converts a value to text using <see cref="ToStringFunc"/> when set, otherwise the converter.
        /// </summary>
        internal string? ConverterSetCore(T? input) => ToStringFunc is not null ? ToStringFunc(input) : base.ConvertSet(input);

        /// <summary>
        /// Extracts ARIA attributes from UserAttributes that should be applied to the visible control.
        /// These attributes belong on the visible MudInputControl, not the hidden MudInputExtended.
        /// </summary>
        /// <returns>A dictionary containing only ARIA attributes</returns>
        protected Dictionary<string, object?> GetAriaAttributes()
        {
            if (!(UserAttributes?.Count > 0)) return [];
            var aria = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            // Only include aria-* attributes that should be on the visible element
            var ariaKeys = new[] { "aria-label", "aria-labelledby" };
            foreach (var key in ariaKeys)
            {
                if (UserAttributes.TryGetValue(key, out var value))
                {
                    aria[key] = value;
                }
            }
            return aria;
        }
    }
}
