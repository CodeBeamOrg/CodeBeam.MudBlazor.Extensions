#pragma warning disable CS1998 // async without await
#pragma warning disable IDE1006 // leading underscore
#pragma warning disable BL0005 // Set parameter outside component

using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using MudBlazor;
using MudBlazor.Extensions;
using MudExtensions.UnitTests.Extensions;
using MudExtensions.UnitTests.TestComponents;
using Microsoft.AspNetCore.Components.Web;

namespace MudExtensions.UnitTests.Components
{
    /// <summary>
    /// Tests of MudComboBoxItem. They run with the items declared as child content and with the items supplied by ItemCollection,
    /// except the tests of item parameters (OnClick, Class, Ripple, child content), which only exist on declared items.
    /// </summary>
    [TestFixture]
    public class ComboBoxItemTests : BunitTest
    {
        private IRenderedComponent<ComboBoxItemTest> Render(ItemsMode mode, Action<ComponentParameterCollectionBuilder<ComboBoxItemTest>>? configure = null)
        {
            return Context.Render<ComboBoxItemTest>(parameters =>
            {
                parameters.Add(x => x.UseItemCollection, mode == ItemsMode.ItemCollection);
                configure?.Invoke(parameters);
            });
        }

        private static void OpenMenu(IRenderedComponent<ComboBoxItemTest> comp)
        {
            comp.FindComponent<MudComboBox<string>>().Find("div.mud-input-control").Click();
            comp.WaitForAssertion(() => comp.FindAll("div.mud-combobox-item").Count.Should().Be(4));
        }

        private static async Task FilterAsync(IRenderedComponent<ComboBoxItemTest> comp, string search)
        {
            var combobox = comp.FindComponent<MudComboBox<string>>();
            await comp.InvokeAsync(() => combobox.Instance.HandleInternalValueChanged(search));
            await comp.InvokeAsync(() => combobox.Instance.ForceRenderItems());
        }

        private static IRenderedComponent<MudComboBoxItem<string>> Item(IRenderedComponent<ComboBoxItemTest> comp, string value) =>
            comp.FindComponents<MudComboBoxItem<string>>().First(x => x.Instance.Value == value);

        private static IElement ItemElement(IRenderedComponent<ComboBoxItemTest> comp, string value) =>
            Item(comp, value).Find("div.mud-combobox-item");

        private static IEnumerable<string?> EligibleValues(IRenderedComponent<ComboBoxItemTest> comp) =>
            comp.FindComponents<MudComboBoxItem<string>>().Where(x => x.Instance.Eligible).Select(x => x.Instance.Value);

        // A not eligible item is hidden with d-none when it is declared as child content, and it is not rendered at all when it comes from ItemCollection.
        private static bool IsVisible(IRenderedComponent<ComboBoxItemTest> comp, string value) =>
            comp.FindComponents<MudComboBoxItem<string>>()
                .Any(x => x.Instance.Value == value && !x.Find("div.mud-combobox-item").ClassList.Contains("d-none"));

        private static MudComboBox<string> Combobox(IRenderedComponent<ComboBoxItemTest> comp) =>
            comp.FindComponent<MudComboBox<string>>().Instance;

        /// <summary>Every MudComboBoxItem registers itself with its parent combobox.</summary>
        [Test]
        public void ComboBoxItem_ShouldRegisterWithParent([Values] ItemsMode mode)
        {
            var comp = Render(mode);

            Combobox(comp).Items.Count.Should().Be(4);
        }

        /// <summary>The item Text is displayed when provided.</summary>
        [Test]
        public void ComboBoxItem_ShouldDisplayText([Values] ItemsMode mode)
        {
            var comp = Render(mode);

            OpenMenu(comp);

            ItemElement(comp, "apple").TextContent.Should().Contain("Apple");
        }

        /// <summary>The item Value is displayed when no Text is provided.</summary>
        [Test]
        public void ComboBoxItem_ShouldDisplayValueWhenTextIsMissing([Values] ItemsMode mode)
        {
            var comp = Render(mode);

            OpenMenu(comp);

            ItemElement(comp, "banana").TextContent.Should().Contain("banana");
        }

        /// <summary>Clicking an item invokes its OnClick callback.</summary>
        [Test]
        public void ComboBoxItem_ClickShouldInvokeOnClick()
        {
            var comp = Render(ItemsMode.ChildContent);
            OpenMenu(comp);

            comp.Find("div.item-apple").Click();

            comp.WaitForAssertion(() => comp.Instance.ClickCount.Should().Be(1));
        }

        /// <summary>Clicking an item sets the parent combobox value.</summary>
        [Test]
        public void ComboBoxItem_ClickShouldSetParentValue([Values] ItemsMode mode)
        {
            var comp = Render(mode);
            OpenMenu(comp);

            ItemElement(comp, "banana").Click();

            comp.WaitForAssertion(() => Combobox(comp).GetState(x => x.Value).Should().Be("banana"));
        }

        /// <summary>Clicking a disabled item does not invoke its OnClick callback.</summary>
        [Test]
        public void ComboBoxItem_DisabledClickShouldNotInvokeOnClick()
        {
            var comp = Context.Render<ComboBoxItemTest>();
            OpenMenu(comp);

            comp.Find("div.item-cherry").Click();

            comp.Instance.ClickCount.Should().Be(0);
        }

        /// <summary>In multi selection, clicking a disabled item does not select it.</summary>
        [Test]
        public void ComboBoxItem_MultiSelectionDisabledClickShouldNotSelect()
        {
            var comp = Context.Render<ComboBoxItemTest>(p => p.Add(x => x.MultiSelection, true));
            OpenMenu(comp);

            comp.Find("div.item-cherry").Click();

            comp.FindComponent<MudComboBox<string>>().Instance.SelectedValues.Should().BeEmpty();
        }

        /// <summary>In strict mode, blurring with a disabled item's text does not select it and clears the text.</summary>
        [Test]
        public async Task ComboBoxItem_StrictBlurShouldNotSelectDisabledItem()
        {
            var comp = Context.Render<ComboBoxItemTest>(p =>
            {
                p.Add(x => x.Editable, true);
                p.Add(x => x.Strict, true);
            });
            var combobox = comp.FindComponent<MudComboBox<string>>();
            await FilterAsync(comp, "Cherry");

            await comp.InvokeAsync(() => combobox.Instance.HandleOnBlur(new FocusEventArgs()));

            combobox.Instance.Value.Should().BeNull();
            combobox.Instance.GetSearchString().Should().BeNullOrEmpty();
        }

        /// <summary>A disabled item gets the disabled CSS class.</summary>
        [Test]
        public void ComboBoxItem_DisabledShouldHaveDisabledClass([Values] ItemsMode mode)
        {
            var comp = Render(mode);

            OpenMenu(comp);

            ItemElement(comp, "cherry").ClassList.Should().Contain("mud-combobox-item-disabled");
        }

        /// <summary>A disabled item has no ripple class.</summary>
        [Test]
        public void ComboBoxItem_DisabledShouldNotHaveRippleClass([Values] ItemsMode mode)
        {
            var comp = Render(mode);

            OpenMenu(comp);

            ItemElement(comp, "cherry").ClassList.Should().NotContain("mud-ripple");
        }

        /// <summary>An enabled item has the ripple class by default.</summary>
        [Test]
        public void ComboBoxItem_ShouldHaveRippleClassByDefault([Values] ItemsMode mode)
        {
            var comp = Render(mode);

            OpenMenu(comp);

            ItemElement(comp, "apple").ClassList.Should().Contain("mud-ripple");
        }

        /// <summary>Setting Ripple to false removes the ripple class.</summary>
        [Test]
        public void ComboBoxItem_RippleFalseShouldNotHaveRippleClass()
        {
            var comp = Render(ItemsMode.ChildContent);

            OpenMenu(comp);

            comp.Find("div.item-banana").ClassList.Should().NotContain("mud-ripple");
        }

        /// <summary>A user supplied Class is merged into the item classes.</summary>
        [Test]
        public void ComboBoxItem_ShouldApplyUserClass()
        {
            var comp = Render(ItemsMode.ChildContent);

            OpenMenu(comp);

            comp.Find("div.mud-combobox-item.item-apple").Should().NotBeNull();
        }

        /// <summary>The selected item gets the selected CSS class.</summary>
        [Test]
        public void ComboBoxItem_SelectedShouldHaveSelectedClass([Values] ItemsMode mode)
        {
            var comp = Render(mode);
            OpenMenu(comp);
            ItemElement(comp, "banana").Click();
            comp.WaitForAssertion(() => Combobox(comp).GetState(x => x.Value).Should().Be("banana"));

            comp.FindComponent<MudComboBox<string>>().Find("div.mud-input-control").Click();

            comp.WaitForAssertion(() => ItemElement(comp, "banana").ClassList.Should().Contain("mud-selected-item"));
        }

        /// <summary>An unselected item does not get the selected CSS class.</summary>
        [Test]
        public void ComboBoxItem_UnselectedShouldNotHaveSelectedClass([Values] ItemsMode mode)
        {
            var comp = Render(mode);

            OpenMenu(comp);

            ItemElement(comp, "apple").ClassList.Should().NotContain("mud-selected-item");
        }

        /// <summary>SetActive(true) adds the highlight class.</summary>
        [Test]
        public async Task ComboBoxItem_SetActiveShouldAddHighlightClass([Values] ItemsMode mode)
        {
            var comp = Render(mode);
            OpenMenu(comp);
            var item = Item(comp, "apple");

            await comp.InvokeAsync(() => item.Instance.SetActive(true));
            await comp.InvokeAsync(() => item.Instance.ForceUpdate());

            comp.WaitForAssertion(() => ItemElement(comp, "apple").ClassList.Should().Contain("mud-combobox-item-hilight"));
        }

        /// <summary>SetActive(false) removes the highlight class.</summary>
        [Test]
        public async Task ComboBoxItem_SetInactiveShouldRemoveHighlightClass([Values] ItemsMode mode)
        {
            var comp = Render(mode);
            OpenMenu(comp);
            var item = Item(comp, "apple");
            await comp.InvokeAsync(() => item.Instance.SetActive(true));
            await comp.InvokeAsync(() => item.Instance.ForceUpdate());

            await comp.InvokeAsync(() => item.Instance.SetActive(false));
            await comp.InvokeAsync(() => item.Instance.ForceUpdate());

            comp.WaitForAssertion(() => ItemElement(comp, "apple").ClassList.Should().NotContain("mud-combobox-item-hilight"));
        }

        /// <summary>A disabled item does not get the highlight class when active.</summary>
        [Test]
        public async Task ComboBoxItem_DisabledActiveShouldNotHaveHighlightClass([Values] ItemsMode mode)
        {
            var comp = Render(mode);
            OpenMenu(comp);
            var item = Item(comp, "cherry");

            await comp.InvokeAsync(() => item.Instance.SetActive(true));
            await comp.InvokeAsync(() => item.Instance.ForceUpdate());

            ItemElement(comp, "cherry").ClassList.Should().NotContain("mud-combobox-item-hilight");
        }

        /// <summary>With Bordered enabled, an active item gets the bordered class.</summary>
        [Test]
        public async Task ComboBoxItem_BorderedActiveShouldHaveBorderedClass([Values] ItemsMode mode)
        {
            var comp = Render(mode, p => p.Add(x => x.Bordered, true));
            OpenMenu(comp);
            var item = Item(comp, "apple");

            await comp.InvokeAsync(() => item.Instance.SetActive(true));
            await comp.InvokeAsync(() => item.Instance.ForceUpdate());

            comp.WaitForAssertion(() => ItemElement(comp, "apple").ClassList.Should().Contain("mud-combobox-item-bordered"));
        }

        /// <summary>Without Bordered, an active item has no bordered class.</summary>
        [Test]
        public async Task ComboBoxItem_NotBorderedActiveShouldNotHaveBorderedClass([Values] ItemsMode mode)
        {
            var comp = Render(mode);
            OpenMenu(comp);
            var item = Item(comp, "apple");

            await comp.InvokeAsync(() => item.Instance.SetActive(true));
            await comp.InvokeAsync(() => item.Instance.ForceUpdate());

            ItemElement(comp, "apple").ClassList.Should().NotContain("mud-combobox-item-bordered");
        }

        /// <summary>The item is eligible by default when the combobox is not editable.</summary>
        [Test]
        public async Task ComboBoxItem_ShouldBeEligibleWhenNotEditable([Values] ItemsMode mode)
        {
            var comp = Render(mode);
            OpenMenu(comp);

            await FilterAsync(comp, "zzz");

            comp.FindComponents<MudComboBoxItem<string>>().Should().HaveCount(4);
            comp.FindComponents<MudComboBoxItem<string>>().All(x => x.Instance.Eligible).Should().BeTrue();
        }

        /// <summary>When editable, items not matching the search text are not eligible.</summary>
        [Test]
        public async Task ComboBoxItem_ShouldNotBeEligibleWhenSearchDoesNotMatch([Values] ItemsMode mode)
        {
            var comp = Render(mode, p => p.Add(x => x.Editable, true));
            OpenMenu(comp);

            await FilterAsync(comp, "zzz");

            EligibleValues(comp).Should().BeEmpty();
        }

        /// <summary>When editable, only items whose Text contains the search text are eligible.</summary>
        [Test]
        public async Task ComboBoxItem_ShouldMatchSearchAgainstText([Values] ItemsMode mode)
        {
            var comp = Render(mode, p => p.Add(x => x.Editable, true));
            OpenMenu(comp);

            await FilterAsync(comp, "app");

            comp.WaitForAssertion(() => EligibleValues(comp).Should().BeEquivalentTo(new[] { "apple" }));
        }

        /// <summary>The search is case insensitive.</summary>
        [Test]
        public async Task ComboBoxItem_SearchShouldBeCaseInsensitive([Values] ItemsMode mode)
        {
            var comp = Render(mode, p => p.Add(x => x.Editable, true));
            OpenMenu(comp);

            await FilterAsync(comp, "APP");

            comp.WaitForAssertion(() => EligibleValues(comp).Should().BeEquivalentTo(new[] { "apple" }));
        }

        /// <summary>An item without Text is matched by its converted Value.</summary>
        [Test]
        public async Task ComboBoxItem_ShouldMatchSearchAgainstValueWhenTextIsMissing([Values] ItemsMode mode)
        {
            var comp = Render(mode, p => p.Add(x => x.Editable, true));
            OpenMenu(comp);

            await FilterAsync(comp, "nan");

            comp.WaitForAssertion(() => EligibleValues(comp).Should().BeEquivalentTo(new[] { "banana" }));
        }

        /// <summary>A not eligible item is hidden.</summary>
        [Test]
        public async Task ComboBoxItem_NotEligibleShouldBeHidden([Values] ItemsMode mode)
        {
            var comp = Render(mode, p => p.Add(x => x.Editable, true));
            OpenMenu(comp);

            await FilterAsync(comp, "app");

            comp.WaitForAssertion(() => IsVisible(comp, "banana").Should().BeFalse());
        }

        /// <summary>A declared item that is not eligible gets the d-none class.</summary>
        [Test]
        public async Task ComboBoxItem_NotEligibleShouldHaveDNoneClass()
        {
            var comp = Render(ItemsMode.ChildContent, p => p.Add(x => x.Editable, true));
            OpenMenu(comp);

            await FilterAsync(comp, "app");

            comp.WaitForAssertion(() => comp.Find("div.item-banana").ClassList.Should().Contain("d-none"));
        }

        /// <summary>An eligible item is visible and has no d-none class.</summary>
        [Test]
        public async Task ComboBoxItem_EligibleShouldNotHaveDNoneClass([Values] ItemsMode mode)
        {
            var comp = Render(mode, p => p.Add(x => x.Editable, true));
            OpenMenu(comp);

            await FilterAsync(comp, "app");

            comp.WaitForAssertion(() => ItemElement(comp, "apple").ClassList.Should().NotContain("d-none"));
        }

        /// <summary>A custom SearchFunc overrides the default matching.</summary>
        [Test]
        public async Task ComboBoxItem_SearchFuncShouldOverrideDefaultMatching([Values] ItemsMode mode)
        {
            Func<string?, string?, string?, bool> searchFunc = (value, text, search) => value == "date";
            var comp = Render(mode, p =>
            {
                p.Add(x => x.Editable, true);
                p.Add(x => x.SearchFunc, searchFunc);
            });
            OpenMenu(comp);

            await FilterAsync(comp, "anything");

            comp.WaitForAssertion(() => EligibleValues(comp).Should().BeEquivalentTo(new[] { "date" }));
        }

        /// <summary>An empty search text keeps every item eligible.</summary>
        [Test]
        public async Task ComboBoxItem_EmptySearchShouldKeepAllItemsEligible([Values] ItemsMode mode)
        {
            var comp = Render(mode, p => p.Add(x => x.Editable, true));
            OpenMenu(comp);
            await FilterAsync(comp, "app");

            await FilterAsync(comp, "");

            comp.WaitForAssertion(() => comp.FindComponents<MudComboBoxItem<string>>().Should().HaveCount(4));
            comp.FindComponents<MudComboBoxItem<string>>().All(x => x.Instance.Eligible).Should().BeTrue();
        }

        /// <summary>A checkbox is rendered for each item in multi selection mode.</summary>
        [Test]
        public void ComboBoxItem_MultiSelectionShouldRenderCheckbox([Values] ItemsMode mode)
        {
            var comp = Render(mode, p => p.Add(x => x.MultiSelection, true));

            OpenMenu(comp);

            comp.FindAll("div.mud-combobox-item").All(x => x.QuerySelector(".mud-checkbox") is not null).Should().BeTrue();
        }

        /// <summary>No checkbox is rendered in single selection mode.</summary>
        [Test]
        public void ComboBoxItem_SingleSelectionShouldNotRenderCheckbox([Values] ItemsMode mode)
        {
            var comp = Render(mode);

            OpenMenu(comp);

            comp.FindAll("div.mud-combobox-item").Any(x => x.QuerySelector(".mud-checkbox") is not null).Should().BeFalse();
        }

        /// <summary>No checkbox is rendered in multi selection mode when ShowCheckbox is false.</summary>
        [Test]
        public void ComboBoxItem_ShowCheckboxFalseShouldNotRenderCheckbox([Values] ItemsMode mode)
        {
            var comp = Render(mode, p =>
            {
                p.Add(x => x.MultiSelection, true);
                p.Add(x => x.ShowCheckbox, false);
            });

            OpenMenu(comp);

            comp.FindAll("div.mud-combobox-item").Any(x => x.QuerySelector(".mud-checkbox") is not null).Should().BeFalse();
        }

        /// <summary>In multi selection, clicking several items selects all of them.</summary>
        [Test]
        public void ComboBoxItem_MultiSelectionClickShouldSelectMultipleItems([Values] ItemsMode mode)
        {
            var comp = Render(mode, p => p.Add(x => x.MultiSelection, true));
            OpenMenu(comp);

            ItemElement(comp, "apple").Click();
            ItemElement(comp, "banana").Click();

            comp.WaitForAssertion(() => Combobox(comp).SelectedValues.Should().BeEquivalentTo(new[] { "apple", "banana" }));
        }

        /// <summary>In multi selection, clicking a selected item deselects it.</summary>
        [Test]
        public void ComboBoxItem_MultiSelectionClickShouldToggleItem([Values] ItemsMode mode)
        {
            var comp = Render(mode, p => p.Add(x => x.MultiSelection, true));
            OpenMenu(comp);
            ItemElement(comp, "apple").Click();
            comp.WaitForAssertion(() => Combobox(comp).SelectedValues.Should().Contain("apple"));

            ItemElement(comp, "apple").Click();

            comp.WaitForAssertion(() => Combobox(comp).SelectedValues.Should().NotContain("apple"));
        }

        /// <summary>Child content is rendered inside the item when the item presenter allows it.</summary>
        [Test]
        public void ComboBoxItem_ChildContentShouldBeRendered()
        {
            var comp = Render(ItemsMode.ChildContent, p => p.Add(x => x.ItemPresenter, ValuePresenter.ItemContent));

            OpenMenu(comp);

            comp.Find("div.item-date span.item-child-marker").TextContent.Should().Be("date content");
        }

        /// <summary>Disposing an item removes it from the parent combobox.</summary>
        [Test]
        public async Task ComboBoxItem_DisposeShouldRemoveItemFromParent([Values] ItemsMode mode)
        {
            var comp = Render(mode);
            OpenMenu(comp);
            var item = Item(comp, "apple");

            await comp.InvokeAsync(() => item.Instance.Dispose());

            Combobox(comp).Items.Should().NotContain(item.Instance);
        }

        /// <summary>ForceRender re-evaluates eligibility against the current search text.</summary>
        [Test]
        public async Task ComboBoxItem_ForceRenderShouldReevaluateEligibility([Values] ItemsMode mode)
        {
            var comp = Render(mode, p => p.Add(x => x.Editable, true));
            OpenMenu(comp);
            var combobox = comp.FindComponent<MudComboBox<string>>();
            var item = Item(comp, "banana");
            await comp.InvokeAsync(() => combobox.Instance.HandleInternalValueChanged("app"));

            await comp.InvokeAsync(() => item.Instance.ForceRender());

            item.Instance.Eligible.Should().BeFalse();
        }
    }
}
