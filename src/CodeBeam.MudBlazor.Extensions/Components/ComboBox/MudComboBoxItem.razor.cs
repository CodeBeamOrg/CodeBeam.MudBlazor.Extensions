using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using MudBlazor.Extensions;
using MudBlazor.Utilities;

namespace MudExtensions
{
    /// <summary>
    /// An item of a <see cref="MudComboBox{T}"/>. Renders its child content or the value text, and reflects the selected, active and eligible state.
    /// </summary>
    /// <typeparam name="T">The type of the item value.</typeparam>
    public partial class MudComboBoxItem<T> : MudComponentBase, IDisposable
    {
        /// <summary>
        /// The CSS classes of the item, derived from its state and the parent combobox settings.
        /// </summary>
        protected string? Classname
        {
            get
            {
                var color = MudComboBox?.Color.ToDescriptionString();
                var bordered = MudComboBox?.Bordered == true;
                var disabled = IsDisabled;
                var selected = Selected;
                var active = Active;
                return new CssBuilder("mud-combobox-item")
                    .AddClass($"mud-combobox-item-{MudComboBox?.Dense.ToDescriptionString()}")
                    .AddClass("mud-ripple", !disabled && Ripple)
                    .AddClass("mud-combobox-item-gutters")
                    .AddClass("mud-combobox-item-clickable")
                    .AddClass("mud-combobox-item-hilight", active && !disabled)
                    .AddClass("mud-combobox-item-hilight-selected", active && !disabled && selected)
                    .AddClass($"mud-selected-item mud-{color}-text mud-{color}-hover", !disabled && selected)
                    .AddClass("mud-combobox-item-disabled", disabled)
                    .AddClass("mud-combobox-item-bordered", bordered && active)
                    .AddClass($"mud-combobox-item-bordered-{color}", bordered && selected)
                    .AddClass("d-none", !Eligible)
                    .AddClass(Class)
                    .Build();
            }
        }

        /// <summary>
        /// The inline style of the item. Items of a group are indented under the group header.
        /// </summary>
        protected string? ItemStyle
        {
            get
            {
                return new StyleBuilder()
                    .AddStyle("padding-inline-start", MudComboBoxItemGroup<T>.ItemIndent, Group is not null)
                    .AddStyle(Style)
                    .Build();
            }
        }

        /// <summary>
        /// Whether the item is hidden because its expandable group is collapsed.
        /// </summary>
        internal bool InCollapsedGroup { get { return Group?.IsCollapsed == true; } }

        // Expands the collapsed group of the item, if there is one.
        internal Task RevealAsync() => Group?.ExpandAsync() ?? Task.CompletedTask;

        /// <summary>
        /// The CSS classes of the text highlighter.
        /// </summary>
        protected string? HighlighterClassname
        {
            get
            {
                if (MudComboBox is null) return null;
                var highlight = MudComboBox.Highlight;
                var highlightClass = MudComboBox.HighlightClass;
                return new CssBuilder()
                    .AddClass("mud-combobox-highlighter", highlight && string.IsNullOrWhiteSpace(highlightClass))
                    .AddClass(highlightClass, highlight)
                    .Build();
            }
        }

        /// <summary>
        /// The element id used to scroll to the item.
        /// </summary>
        internal string ItemId { get; } = string.Concat("_", Guid.NewGuid().ToString().AsSpan(0, 8));

        /// <summary>
        /// The parent select component
        /// </summary>
        [CascadingParameter]
        MudComboBox<T>? MudComboBox { get; set; }

        [CascadingParameter]
        MudComboBoxItemGroup<T>? Group { get; set; }

        /// <summary>
        /// Prevents the user from interacting with this item.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.General.Behavior)]
        public bool Disabled { get; set; }

        /// <summary>
        /// Whether the item is disabled by <see cref="Disabled"/> or by the <see cref="MudComboBox{T}.ItemDisabledFunc"/> of the combobox.
        /// </summary>
        internal bool IsDisabled => Disabled || MudComboBox?.ItemDisabledFunc?.Invoke(Value) == true;

        /// <summary>
        /// Shows a ripple effect when the user clicks the button.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.General.Appearance)]
        public bool Ripple { get; set; } = true;

        /// <summary>
        /// The text to display
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public string? Text { get; set; }

        /// <summary>
        /// A second, smaller line of text shown below the text. It is not part of the search.
        /// </summary>
        /// <remarks>An item with secondary text is taller. With <c>Virtualize</c>, set <see cref="MudComboBox{T}.ItemSize"/> to match.</remarks>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public string? SecondaryText { get; set; }

        /// <summary>
        /// A user-defined option that can be selected
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public T? Value { get; set; }

        /// <summary>
        /// The content within this item.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.General.Behavior)]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// The icon shown before the text of the item. Not shown when a disabled or selected item template is used.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public string? Icon { get; set; }

        /// <summary>
        /// The color of the <see cref="Icon"/>.
        /// </summary>
        /// <remarks>Defaults to <see cref="Color.Inherit"/>.</remarks>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public Color IconColor { get; set; } = Color.Inherit;

        /// <summary>
        /// The size of the <see cref="Icon"/>.
        /// </summary>
        /// <remarks>Defaults to <see cref="Size.Medium"/>.</remarks>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public Size IconSize { get; set; } = Size.Medium;

        /// <summary>
        /// For SVG icons, the size of the SVG viewbox.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>"0 0 24 24"</c>.  Applies when using the <see cref="Icons"/> class to set the icon.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Icon.Behavior)]
        public string IconViewBox { get; set; } = "0 0 24 24";

        /// <summary>
        /// The color of the text. It supports the theme colors.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public Color? TextColor { get; set; } = null;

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
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public Size? CheckBoxSize { get; set; } = null;

        /// <summary>
        /// OnClick event.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public EventCallback OnClick { get; set; }

        /// <summary>
        /// Whether the item is currently selected.
        /// </summary>
        protected internal bool Selected { get; set; }

        /// <summary>
        /// Whether the item is currently highlighted by keyboard navigation.
        /// </summary>
        protected internal bool Active { get; set; }

        /// <summary>
        /// Change the item's active status. The item is not re-rendered.
        /// </summary>
        /// <param name="isActive"></param>
        public void SetActive(bool isActive) => Active = isActive;

        /// <summary>
        /// Whether the item matches the current search and is therefore shown.
        /// </summary>
        [Parameter]
        public bool Eligible { get; set; } = true;

        /// <summary>
        /// The text shown for the item when no child content is used.
        /// </summary>
        protected internal string? DisplayString
        {
            get
            {
                var useText = !string.IsNullOrWhiteSpace(Text)
                    && MudComboBox?.ItemPresenter != ValuePresenter.None;

                if (useText)
                    return Text;

                return MudComboBox is null ? Value?.ToString() : MudComboBox.ConverterSetCore(Value);
            }
        }

        /// <summary>
        /// Re-evaluates the eligibility and re-renders the item.
        /// </summary>
        public void ForceRender()
        {
            CheckEligible();
            StateHasChanged();
        }

        /// <summary>
        /// Renders the item with its current state, without syncing it from the combobox.
        /// </summary>
        internal Task RenderAsync() => InvokeAsync(StateHasChanged);

        /// <summary>
        /// Syncs the selected state from the combobox and re-renders the item.
        /// </summary>
        /// <returns></returns>
        public Task ForceUpdate()
        {
            SyncSelected();
            return InvokeAsync(StateHasChanged);
        }

        /// <inheritdoc />
        protected override void OnInitialized()
        {
            base.OnInitialized();
            MudComboBox?.AddItem(this);
            Group?.AddItem(this);
            // A value set from code before the item exists must show as selected right away.
            SyncSelected();
        }

        /// <inheritdoc />
        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            if (MudComboBox?.ItemCollection is not null)
            {
                // Virtualization can reuse this instance for another value.
                SyncSelected();
                Active = MudComboBox.IsAnchorActive(Value);
            }
            CheckEligible();
        }

        /// <summary>
        /// Re-evaluates whether the item matches the current search.
        /// </summary>
        protected internal void CheckEligible()
        {
            Eligible = IsEligible();
        }

        /// <summary>
        /// Whether the item matches the current search.
        /// </summary>
        /// <returns></returns>
        protected bool IsEligible()
        {
            if (MudComboBox is null)
                return true;

            if (MudComboBox.ItemCollection is not null)
                return MudComboBox.IsValueEligible(Value, Text);

            if (!MudComboBox.HasActiveFilter)
                return true;

            if (MudComboBox.SearchFunc is not null)
                return MudComboBox.SearchFunc.Invoke(Value, Text, MudComboBox.GetSearchString());

            var searchString = MudComboBox.SearchString ?? string.Empty;
            var itemText = !string.IsNullOrWhiteSpace(Text) ? Text : MudComboBox.ConverterSetCore(Value);
            return itemText?.Contains(searchString, StringComparison.OrdinalIgnoreCase) == true;
        }

        /// <summary>
        /// Syncs <see cref="Selected"/> from the combobox value(s).
        /// </summary>
        protected void SyncSelected()
        {
            if (MudComboBox is null)
                return;

            if (MudComboBox.ItemCollection is not null)
            {
                Selected = MudComboBox.IsValueSelected(Value);
                return;
            }

            if (MudComboBox.MultiSelection)
            {
                Selected = MudComboBox.SelectedValues?.Contains(Value) == true;
                return;
            }

            Selected = MudComboBox.ValuesEqual(MudComboBox.GetState(x => x.Value), Value);
        }

        /// <summary>
        /// Toggles the item in the combobox and raises <see cref="OnClick"/>.
        /// </summary>
        /// <returns></returns>
        protected async Task HandleOnClick(MouseEventArgs args)
        {
            if (MudComboBox is null || IsDisabled) return;

            var selected = !Selected;

            // With OnDoubleClick in a multi selection the toggle waits a moment, so a double click never changes the selection.
            // The target state is taken now, because the checkbox binding changes Selected while waiting.
            if (MudComboBox.MultiSelection && MudComboBox.OnDoubleClick.HasDelegate)
            {
                if (args.Detail >= 2)
                {
                    CancelPendingClick();
                    return;
                }
                if (_pendingClick is not null) return;

                var cts = _pendingClick = new CancellationTokenSource();
                try { await Task.Delay(Math.Max(0, MudComboBox.DoubleClickDelay), cts.Token); }
                catch (OperationCanceledException)
                {
                    return;
                }
                if (ReferenceEquals(_pendingClick, cts)) _pendingClick = null;
            }

            await ApplyClickAsync(selected);
        }

        private async Task ApplyClickAsync(bool selected)
        {
            if (MudComboBox is null || IsDisabled) return;
            await MudComboBox.ToggleOption(this, selected);
            await InvokeAsync(StateHasChanged);
            await MudComboBox.FocusKeyboardTargetAsync();
            await OnClick.InvokeAsync();
        }

        private CancellationTokenSource? _pendingClick;

        private void CancelPendingClick()
        {
            var pending = _pendingClick;
            _pendingClick = null;
            pending?.Cancel();
            pending?.Dispose();
        }

        /// <summary>
        /// Raises <see cref="MudComboBox{T}.OnDoubleClick"/> with the value of the item.
        /// </summary>
        protected async Task HandleOnDoubleClick(MouseEventArgs args)
        {
            CancelPendingClick();
            if (MudComboBox is null || IsDisabled) return;
            await MudComboBox.OnDoubleClick.InvokeAsync(new ListItemClickEventArgs<T?> { MouseEventArgs = args, ItemValue = Value });
        }

        /// <summary>
        /// Removes the item from the parent combobox.
        /// </summary>
        public void Dispose()
        {
            CancelPendingClick();
            MudComboBox?.RemoveItem(this);
            Group?.RemoveItem(this);
            GC.SuppressFinalize(this);
        }
    }
}
