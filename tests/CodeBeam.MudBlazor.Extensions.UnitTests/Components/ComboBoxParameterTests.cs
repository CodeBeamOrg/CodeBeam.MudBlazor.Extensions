using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using MudBlazor.Extensions;

#pragma warning disable NUnit1032 // The rendered provider is disposed together with the bUnit context.

namespace MudExtensions.UnitTests.Components
{
    /// <summary>The parameters that change the MudComboBox look and behavior.</summary>
    [TestFixture]
    public class ComboBoxParameterTests : BunitTest
    {
        private static readonly string[] Words = ["Apple", "Banana", "Cherry"];

        private IRenderedComponent<MudPopoverProvider> _provider = null!;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            _provider = Context.Render<MudPopoverProvider>();
        }

        private IRenderedComponent<MudComboBox<string>> RenderCombo(
            ItemsMode mode,
            Action<ComponentParameterCollectionBuilder<MudComboBox<string>>>? configure = null)
        {
            return Context.Render<MudComboBox<string>>(parameters =>
            {
                if (mode == ItemsMode.ItemCollection)
                {
                    parameters.Add(x => x.ItemCollection, Words);
                }
                else
                {
                    foreach (var word in Words)
                    {
                        var value = word;
                        parameters.AddChildContent<MudComboBoxItem<string>>(item => item
                            .Add(x => x.Value, value)
                            .Add(x => x.Text, value));
                    }
                }
                configure?.Invoke(parameters);
            });
        }

        private void Open(IRenderedComponent<MudComboBox<string>> cut)
        {
            cut.Find("div.mud-input-control").Click();
            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Count.Should().BeGreaterThan(0));
        }

        private static async Task PressAsync(IRenderedComponent<MudComboBox<string>> cut, string key)
        {
            await cut.InvokeAsync(() => cut.Instance.HandleKeyDownAsync(new KeyboardEventArgs { Key = key, Type = "keydown" }));
            cut.Render();
        }

        // Declared items re-evaluate their eligibility when the items are force rendered, which the key up of the browser does.
        private static async Task SearchAsync(IRenderedComponent<MudComboBox<string>> cut, string text)
        {
            await cut.InvokeAsync(() => cut.Instance.HandleInternalValueChanged(text));
            await cut.InvokeAsync(() => cut.Instance.ForceRenderItems());
        }

        private IReadOnlyList<string> ItemTexts() =>
            _provider.FindAll("div.mud-combobox-item").Where(x => !x.ClassList.Contains("d-none")).Select(x => x.TextContent.Trim()).ToList();

        private IReadOnlyList<string> SelectedItemTexts() =>
            _provider.FindAll("div.mud-combobox-item.mud-selected-item").Select(x => x.TextContent.Trim()).ToList();

        /// <summary>Custom open and close icons replace the default arrows.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void OpenAndCloseIconsCanBeCustomized(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.OpenIcon, Icons.Material.Filled.Add)
                .Add(x => x.CloseIcon, Icons.Material.Filled.Remove));

            cut.FindComponents<MudIcon>().Should().ContainSingle(x => x.Instance.Icon == Icons.Material.Filled.Add);

            cut.Find("div.mud-input-control").Click();

            cut.WaitForAssertion(() => cut.FindComponents<MudIcon>().Should().ContainSingle(x => x.Instance.Icon == Icons.Material.Filled.Remove));
            cut.FindComponents<MudIcon>().Should().NotContain(x => x.Instance.Icon == Icons.Material.Filled.Add);
        }

        /// <summary>A custom AdornmentIcon wins over the open and close icons.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void AdornmentIconWinsOverOpenAndCloseIcons(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.AdornmentIcon, Icons.Material.Filled.Search)
                .Add(x => x.OpenIcon, Icons.Material.Filled.Add)
                .Add(x => x.CloseIcon, Icons.Material.Filled.Remove));

            cut.Find("div.mud-input-control").Click();

            cut.WaitForAssertion(() => cut.FindComponents<MudIcon>().Should().ContainSingle(x => x.Instance.Icon == Icons.Material.Filled.Search));
            cut.FindComponents<MudIcon>().Should().NotContain(x => x.Instance.Icon == Icons.Material.Filled.Remove || x.Instance.Icon == Icons.Material.Filled.Add);
        }

        /// <summary>The popover is hidden while the menu is closed and the user popover class is always applied.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void PopoverClassIsAppliedAndPopoverIsHiddenWhenClosed(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p.Add(x => x.PopoverClass, "my-popover"));

            var popover = _provider.Find("div.mud-popover.my-popover");
            popover.ClassList.Should().Contain("mud-combobox-popover-closed");

            Open(cut);

            var openPopover = _provider.Find("div.mud-popover.my-popover");
            openPopover.ClassList.Should().NotContain("mud-combobox-popover-closed");
        }

        /// <summary>The start and end content are rendered around the items of the popover.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void PopoverStartAndEndContentAreRendered(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.PopoverStartContent, (RenderFragment)(b => b.AddMarkupContent(0, "<span id=\"start-content\">Start</span>")))
                .Add(x => x.PopoverEndContent, (RenderFragment)(b => b.AddMarkupContent(0, "<span id=\"end-content\">End</span>"))));

            Open(cut);

            var html = _provider.Find("div.mud-combobox-list").InnerHtml;
            html.Should().Contain("start-content").And.Contain("end-content");
            html.IndexOf("start-content", StringComparison.Ordinal).Should().BeLessThan(html.IndexOf("mud-combobox-item", StringComparison.Ordinal));
            html.IndexOf("end-content", StringComparison.Ordinal).Should().BeGreaterThan(html.LastIndexOf("mud-combobox-item", StringComparison.Ordinal));
        }

        /// <summary>The no items template is only shown while no item is eligible.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public async Task NoItemsTemplateIsShownOnlyWithoutEligibleItems(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.Editable, true)
                .Add(x => x.NoItemsTemplate, (RenderFragment)(b => b.AddMarkupContent(0, "<span id=\"no-items\">Nothing found</span>"))));

            Open(cut);
            _provider.FindAll("#no-items").Should().BeEmpty();

            await SearchAsync(cut, "zzz");

            _provider.WaitForAssertion(() => _provider.FindAll("#no-items").Should().ContainSingle());
            // The same 4px padding as the no items template of MudAutocomplete.
            _provider.Find("#no-items").ParentElement!.ClassList.Should().Contain("pa-1");
        }

        /// <summary>The before and after items templates surround the items and are hidden while no item matches.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public async Task BeforeAndAfterItemsTemplatesSurroundTheItems(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.Editable, true)
                .Add(x => x.BeforeItemsTemplate, (RenderFragment)(b => b.AddMarkupContent(0, "<span id=\"before-items\">Before</span>")))
                .Add(x => x.AfterItemsTemplate, (RenderFragment)(b => b.AddMarkupContent(0, "<span id=\"after-items\">After</span>"))));

            Open(cut);

            var html = _provider.Find("div.mud-combobox-list").InnerHtml;
            html.IndexOf("before-items", StringComparison.Ordinal).Should().BeLessThan(html.IndexOf("mud-combobox-item", StringComparison.Ordinal));
            html.IndexOf("after-items", StringComparison.Ordinal).Should().BeGreaterThan(html.LastIndexOf("mud-combobox-item", StringComparison.Ordinal));

            await SearchAsync(cut, "zzz");

            _provider.WaitForAssertion(() =>
            {
                _provider.FindAll("#before-items").Should().BeEmpty();
                _provider.FindAll("#after-items").Should().BeEmpty();
            });
        }

        /// <summary>The before items template stays on top in the header above the scrolling list, and the after items template sticks to the bottom of the list.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void BeforeAndAfterItemsTemplatesAreSticky(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.BeforeItemsTemplate, (RenderFragment)(b => b.AddMarkupContent(0, "<span id=\"before-items\">Before</span>")))
                .Add(x => x.AfterItemsTemplate, (RenderFragment)(b => b.AddMarkupContent(0, "<span id=\"after-items\">After</span>"))));

            Open(cut);

            var before = _provider.Find("#before-items").Closest("div.mud-combobox-before-items")!;
            before.Closest("div.mud-combobox-list").Should().BeNull();
            before.Closest("div.mud-combobox-popover-body").Should().NotBeNull();
            var after = _provider.Find("#after-items").Closest("div.mud-combobox-after-items")!;
            after.GetAttribute("style").Should().Contain("position: sticky").And.Contain("bottom: 0px");
            // The same 4px padding as the templates of MudAutocomplete.
            before.ClassList.Should().Contain("pa-1");
            after.ClassList.Should().Contain("pa-1");
        }

        /// <summary>By default the popover is open and mounted while the menu is closed, so the items exist.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void PopoverIsMountedWhileClosedByDefault(ItemsMode mode)
        {
            var cut = RenderCombo(mode);

            cut.Instance.MountClosedPopover.Should().BeTrue();
            _provider.FindAll("div.mud-popover-open").Should().ContainSingle();
            _provider.FindAll("div.mud-combobox-item").Should().NotBeEmpty();
        }

        /// <summary>With MountClosedPopover false the popover is open only while the menu is open, and selecting still works.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void PopoverIsOnlyOpenWhileTheMenuIsOpenWhenNotMounted(ItemsMode mode)
        {
            string? value = null;
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MountClosedPopover, false)
                .Add(x => x.ValueChanged, v => value = v));

            _provider.FindAll("div.mud-popover-open").Should().BeEmpty();

            Open(cut);

            _provider.FindAll("div.mud-popover-open").Should().ContainSingle();
            _provider.FindAll("div.mud-combobox-item")[1].Click();

            cut.WaitForAssertion(() => value.Should().Be("Banana"));
            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-popover-open").Should().BeEmpty());
        }

        /// <summary>The text of the value is available while the unmounted popover is closed when the items come from ItemCollection.</summary>
        [Test]
        public void ValueTextIsShownWithoutMountedPopoverForItemCollection()
        {
            var cut = RenderCombo(ItemsMode.ItemCollection, p => p
                .Add(x => x.MountClosedPopover, false)
                .Add(x => x.Value, "Banana"));

            cut.WaitForAssertion(() => cut.Instance.GetPresenterText().Should().Be("Banana"));
        }

        /// <summary>The placeholder and clear button of the popover search box follow SearchBoxPlaceholder and SearchBoxClearable.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void PopoverSearchBoxUsesPlaceholder(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.Editable, true)
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SearchBoxPlaceholder, "Find a fruit"));

            Open(cut);

            _provider.FindAll("input[placeholder='Find a fruit']").Should().ContainSingle();
        }

        /// <summary>Opening a menu with the search in the popover focuses the search box, unless SearchBoxAutoFocus is off.</summary>
        [TestCase(ItemsMode.ChildContent, true)]
        [TestCase(ItemsMode.ChildContent, false)]
        [TestCase(ItemsMode.ItemCollection, true)]
        [TestCase(ItemsMode.ItemCollection, false)]
        public void SearchBoxAutoFocusFocusesThePopoverSearchOnOpen(ItemsMode mode, bool autoFocus)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.Editable, true)
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SearchBoxAutoFocus, autoFocus));

            Open(cut);

            if (autoFocus)
                cut.WaitForAssertion(() => Context.JSInterop.Invocations.Should().ContainSingle(x => x.Identifier == "mudScrollManagerExtended.focusAndSelect"));
            else
                Context.JSInterop.Invocations.Should().NotContain(x => x.Identifier == "mudScrollManagerExtended.focusAndSelect");
        }

        /// <summary>The search box is focused by default.</summary>
        [Test]
        public void SearchBoxAutoFocusIsOnByDefault()
        {
            RenderCombo(ItemsMode.ItemCollection).Instance.SearchBoxAutoFocus.Should().BeTrue();
        }

        /// <summary>The select all checkbox shows the custom indeterminate icon while only some items are selected.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void IndeterminateIconIsShownOnPartialSelection(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectAll, true)
                .Add(x => x.IndeterminateIcon, Icons.Material.Filled.Add)
                .Add(x => x.SelectedValues, new HashSet<string?> { "Apple" }));

            Open(cut);

            _provider.WaitForAssertion(() => _provider.Markup.Should().Contain(Icons.Material.Filled.Add));
            _provider.Markup.Should().NotContain(Icons.Material.Filled.IndeterminateCheckBox);
        }

        /// <summary>InputClass and InputStyle are applied to the input of the combobox.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void InputClassAndInputStyleAreApplied(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.InputClass, "my-input")
                .Add(x => x.InputStyle, "color: red;"));

            cut.FindAll(".mud-select-input-extended.my-input").Should().NotBeEmpty();
            cut.FindAll("[style*='color: red']").Should().NotBeEmpty();
            cut.FindAll(".my-input").Should().OnlyContain(x => x.ClassList.Contains("mud-select-input-extended"));
        }

        /// <summary>MaxItems limits the shown items and the more items template appears only while more items match.</summary>
        [Test]
        public async Task MoreItemsTemplateIsShownOnlyWhenMaxItemsHidesMatches()
        {
            var cut = RenderCombo(ItemsMode.ItemCollection, p => p
                .Add(x => x.Editable, true)
                .Add(x => x.MaxItems, 2)
                .Add(x => x.MoreItemsTemplate, (RenderFragment)(b => b.AddMarkupContent(0, "<span id=\"more-items\">More</span>"))));

            Open(cut);

            ItemTexts().Should().Equal("Apple", "Banana");
            _provider.FindAll("#more-items").Should().ContainSingle();

            await SearchAsync(cut, "an");

            _provider.WaitForAssertion(() =>
            {
                ItemTexts().Should().Equal("Banana");
                _provider.FindAll("#more-items").Should().BeEmpty();
            });
        }

        /// <summary>The maximum height of the popover list follows MaxHeight.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void MaxHeightLimitsThePopoverList(ItemsMode mode)
        {
            var cut = RenderCombo(mode);
            Open(cut);
            _provider.Find("div.mud-combobox-list").GetAttribute("style").Should().Contain("max-height: 300px");

            cut.Render(p => p.Add(x => x.MaxHeight, 120));

            _provider.WaitForAssertion(() => _provider.Find("div.mud-combobox-list").GetAttribute("style").Should().Contain("max-height: 120px"));
        }

        /// <summary>The density is reflected by the classes of the list and the items.</summary>
        [TestCase(ItemsMode.ChildContent, Dense.Standard, "standard")]
        [TestCase(ItemsMode.ItemCollection, Dense.Standard, "standard")]
        [TestCase(ItemsMode.ChildContent, Dense.Slim, "slim")]
        [TestCase(ItemsMode.ItemCollection, Dense.Slim, "slim")]
        [TestCase(ItemsMode.ChildContent, Dense.Superslim, "superslim")]
        [TestCase(ItemsMode.ItemCollection, Dense.Superslim, "superslim")]
        public void DenseChangesTheListAndItemClasses(ItemsMode mode, Dense dense, string expected)
        {
            var cut = RenderCombo(mode, p => p.Add(x => x.Dense, dense));

            Open(cut);

            _provider.Find("div.mud-combobox-list").ClassList.Should().Contain($"mud-combobox-list-{expected}");
            _provider.FindAll("div.mud-combobox-item").Should().OnlyContain(x => x.ClassList.Contains($"mud-combobox-item-{expected}"));
        }

        /// <summary>The delimiter separates the values of a multi selection text.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void DelimiterSeparatesMultiSelectionValues(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.Delimiter, " | ")
                .Add(x => x.SelectedValues, new HashSet<string?> { "Apple", "Cherry" }));

            cut.WaitForAssertion(() => cut.Instance.GetPresenterText().Should().Be("Apple | Cherry"));
        }

        /// <summary>The default delimiter is a comma with a space.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void DefaultDelimiterIsCommaAndSpace(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectedValues, new HashSet<string?> { "Banana", "Cherry" }));

            cut.WaitForAssertion(() => cut.Instance.GetPresenterText().Should().Be("Banana, Cherry"));
        }

        /// <summary>MultiSelectionTextFunc builds the text of a multi selection and wins over the delimiter.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void MultiSelectionTextFuncBuildsTheText(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.Delimiter, " | ")
                .Add(x => x.MultiSelectionTextFunc, values => $"{values.Count} fruits selected")
                .Add(x => x.SelectedValues, new HashSet<string?> { "Apple", "Cherry" }));

            cut.WaitForAssertion(() => cut.Instance.GetPresenterText().Should().Be("2 fruits selected"));
        }

        /// <summary>ToStringFunc converts the selected value to the text of the input. Declared items keep their own text.</summary>
        [Test]
        public void ToStringFuncConvertsTheValueToText()
        {
            var cut = RenderCombo(ItemsMode.ItemCollection, p => p
                .Add(x => x.ToStringFunc, v => v?.ToUpperInvariant())
                .Add(x => x.Value, "Banana"));

            cut.WaitForAssertion(() => cut.Instance.GetPresenterText().Should().Be("BANANA"));
        }

        /// <summary>Select all uses the configured text, and it is rendered only for multi selection.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void SelectAllTextIsCustomizable(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectAll, true)
                .Add(x => x.SelectAllText, "Pick everything"));

            Open(cut);

            _provider.Find("div.mud-combobox-item-clickable.mud-ripple.d-flex").TextContent.Should().Contain("Pick everything");
            _provider.Markup.Should().NotContain("Select All");
        }

        /// <summary>Select all is not rendered without multi selection.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void SelectAllIsNotRenderedWithoutMultiSelection(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p.Add(x => x.SelectAll, true));

            Open(cut);

            _provider.Markup.Should().NotContain("Select All");
        }

        /// <summary>Select all sits above the search box with BeforeSearchBox and below it with AfterSearchBox, which is the default.</summary>
        [TestCase(ItemsMode.ChildContent, SelectAllPosition.BeforeSearchBox)]
        [TestCase(ItemsMode.ItemCollection, SelectAllPosition.BeforeSearchBox)]
        [TestCase(ItemsMode.ChildContent, SelectAllPosition.AfterSearchBox)]
        [TestCase(ItemsMode.ItemCollection, SelectAllPosition.AfterSearchBox)]
        public void SelectAllPositionPlacesTheRowAroundTheSearchBox(ItemsMode mode, SelectAllPosition position)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.Editable, true)
                .Add(x => x.SelectAll, true)
                .Add(x => x.SelectAllPosition, position)
                .Add(x => x.SelectAllText, "Pick everything"));

            Open(cut);

            var markup = _provider.Markup;
            var selectAll = markup.IndexOf("Pick everything", StringComparison.Ordinal);
            var search = markup.IndexOf("-autocomplete", StringComparison.Ordinal);
            selectAll.Should().BeGreaterThan(-1);
            search.Should().BeGreaterThan(-1);
            if (position == SelectAllPosition.BeforeSearchBox)
                selectAll.Should().BeLessThan(search);
            else
                selectAll.Should().BeGreaterThan(search);
        }

        /// <summary>The default position is after the search box, as it was before the parameter had an effect.</summary>
        [Test]
        public void SelectAllPositionIsAfterTheSearchBoxByDefault()
        {
            RenderCombo(ItemsMode.ItemCollection).Instance.SelectAllPosition.Should().Be(SelectAllPosition.AfterSearchBox);
        }

        /// <summary>NextToSearchBox puts the checkbox in the row of the search box instead of a row of its own, and it selects all items.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void SelectAllNextToSearchBoxIsInTheSearchRow(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.Editable, true)
                .Add(x => x.SelectAll, true)
                .Add(x => x.SelectAllPosition, SelectAllPosition.NextToSearchBox));

            Open(cut);

            _provider.FindAll("div.mud-combobox-item-clickable.mud-ripple.d-flex").Should().BeEmpty();
            var searchRow = _provider.Find("div.pa-2.d-flex");
            searchRow.QuerySelector("input[type=checkbox]").Should().NotBeNull();
            searchRow.InnerHtml.Should().Contain("-autocomplete");

            searchRow.QuerySelector("div.d-flex")!.Click();

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(Words));
        }

        /// <summary>Without a search box in the popover NextToSearchBox falls back to the select all row.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void SelectAllNextToSearchBoxFallsBackToTheRowWithoutSearchBox(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectAll, true)
                .Add(x => x.SelectAllPosition, SelectAllPosition.NextToSearchBox)
                .Add(x => x.SelectAllText, "Pick everything"));

            Open(cut);

            _provider.Find("div.mud-combobox-item-clickable.mud-ripple.d-flex").TextContent.Should().Contain("Pick everything");
        }

        /// <summary>SelectAllTemplate replaces the checkbox and the text of the select all row, and a click on the row still selects all items.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void SelectAllTemplateReplacesTheRowContentAndStillSelectsAll(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectAll, true)
                .Add(x => x.SelectAllTemplate, "<span class=\"all-template\">Everything</span>"));

            Open(cut);

            var row = _provider.Find("div.mud-combobox-item-clickable.mud-ripple.d-flex");
            row.QuerySelector("span.all-template")!.TextContent.Should().Be("Everything");
            row.QuerySelector("input[type=checkbox]").Should().BeNull();
            row.TextContent.Should().NotContain("Select all");

            row.Click();

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(Words));
        }

        /// <summary>Next to the search box only the checkbox fits, so SelectAllTemplate is not used there.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void SelectAllTemplateIsNotUsedNextToTheSearchBox(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.Editable, true)
                .Add(x => x.SelectAll, true)
                .Add(x => x.SelectAllPosition, SelectAllPosition.NextToSearchBox)
                .Add(x => x.SelectAllTemplate, "<span class=\"all-template\">Everything</span>"));

            Open(cut);

            _provider.FindAll("span.all-template").Should().BeEmpty();
            _provider.Find("div.pa-2.d-flex").QuerySelector("input[type=checkbox]").Should().NotBeNull();
        }

        /// <summary>A double click on an item raises OnDoubleClick with the mouse event and the value of the item.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void OnDoubleClickRaisesTheValueOfTheItem(ItemsMode mode)
        {
            var raised = new List<ListItemClickEventArgs<string?>>();
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.OnDoubleClick, (ListItemClickEventArgs<string?> args) => raised.Add(args)));

            Open(cut);
            _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Contains("Banana")).DoubleClick();

            cut.WaitForAssertion(() => raised.Should().ContainSingle());
            raised[0].ItemValue.Should().Be("Banana");
            raised[0].MouseEventArgs.Should().NotBeNull();
        }

        /// <summary>A double click does not change the selection, the toggle of the first click is cancelled.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public async Task DoubleClickDoesNotChangeTheSelection(ItemsMode mode)
        {
            var raised = new List<ListItemClickEventArgs<string?>>();
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.OnDoubleClick, (ListItemClickEventArgs<string?> args) => raised.Add(args)));

            Open(cut);
            var item = _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Contains("Banana"));
            item.Click(new MouseEventArgs { Detail = 1 });
            item.Click(new MouseEventArgs { Detail = 2 });
            item.DoubleClick();

            await Task.Delay(500);

            cut.WaitForAssertion(() => raised.Should().ContainSingle());
            cut.Instance.SelectedValues.Should().BeNullOrEmpty();
        }

        /// <summary>A single click still selects the item after the double click delay.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void SingleClickSelectsTheItemWhenOnDoubleClickIsSet(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.OnDoubleClick, (ListItemClickEventArgs<string?> _) => { }));

            Open(cut);
            _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Contains("Banana")).Click(new MouseEventArgs { Detail = 1 });

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(new[] { "Banana" }), TimeSpan.FromSeconds(3));
        }

        /// <summary>DoubleClickDelay sets how long a click waits before it toggles the item.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public async Task DoubleClickDelayControlsWhenTheClickToggles(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.DoubleClickDelay, 800)
                .Add(x => x.OnDoubleClick, (ListItemClickEventArgs<string?> _) => { }));

            Open(cut);
            _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Contains("Banana")).Click(new MouseEventArgs { Detail = 1 });

            await Task.Delay(300);
            cut.Instance.SelectedValues.Should().BeNullOrEmpty();
            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(new[] { "Banana" }), TimeSpan.FromSeconds(3));
        }

        /// <summary>A disabled item does not raise OnDoubleClick.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void OnDoubleClickIsNotRaisedForADisabledItem(ItemsMode mode)
        {
            var raised = new List<ListItemClickEventArgs<string?>>();
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.ItemDisabledFunc, v => v == "Cherry")
                .Add(x => x.OnDoubleClick, (ListItemClickEventArgs<string?> args) => raised.Add(args)));

            Open(cut);
            _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Contains("Cherry")).DoubleClick();
            _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Contains("Apple")).DoubleClick();

            cut.WaitForAssertion(() => raised.Should().ContainSingle().Which.ItemValue.Should().Be("Apple"));
        }

        /// <summary>ItemSelectedTemplate renders the selected items, and the other items keep their text.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ItemSelectedTemplateRendersOnlySelectedItems(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.Value, "Banana")
                .Add(x => x.ItemSelectedTemplate, item => $"<span class=\"selected-template\">Chosen {item.Value}</span>"));

            Open(cut);

            var templates = _provider.FindAll("span.selected-template");
            templates.Should().ContainSingle().Which.TextContent.Should().Be("Chosen Banana");
            ItemTexts().Should().BeEquivalentTo("Apple", "Chosen Banana", "Cherry");
        }

        /// <summary>ItemDisabledTemplate renders the disabled items, also when they are selected.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ItemDisabledTemplateRendersDisabledItemsBeforeTheSelectedTemplate(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.ItemDisabledFunc, v => v == "Cherry")
                .Add(x => x.Value, "Cherry")
                .Add(x => x.ItemDisabledTemplate, item => $"<span class=\"disabled-template\">Locked {item.Value}</span>")
                .Add(x => x.ItemSelectedTemplate, item => $"<span class=\"selected-template\">Chosen {item.Value}</span>"));

            Open(cut);

            _provider.FindAll("span.disabled-template").Should().ContainSingle().Which.TextContent.Should().Be("Locked Cherry");
            _provider.FindAll("span.selected-template").Should().BeEmpty();
        }

        /// <summary>Items show no checkbox when ShowCheckbox is false.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ShowCheckboxFalseHidesItemCheckboxes(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.ShowCheckbox, false));

            Open(cut);

            _provider.FindAll("div.mud-combobox-item .mud-checkbox").Should().BeEmpty();
        }

        /// <summary>Changing the checkbox size updates every item, not only the selected ones.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void CheckBoxSizeChangeUpdatesAllItems(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectedValues, new HashSet<string> { "Apple" }));
            Open(cut);

            cut.Render(p => p.Add(x => x.CheckBoxSize, Size.Large));

            cut.WaitForAssertion(() =>
            {
                var icons = _provider.FindAll(".mud-combobox-item .mud-checkbox svg");
                icons.Should().HaveCount(Words.Length);
                icons.Should().OnlyContain(x => x.ClassList.Contains("mud-icon-size-large"));
            });
        }

        /// <summary>The checkbox colors of the combobox are passed to the items.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void CheckBoxColorsFallBackToColorAndCanBeOverridden(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.Color, Color.Success));
            cut.Instance.EffectiveCheckBoxCheckedColor.Should().Be(Color.Success);
            cut.Instance.EffectiveCheckBoxUnCheckedColor.Should().Be(Color.Success);

            Open(cut);
            _provider.FindComponents<MudCheckBox<bool>>().Should().OnlyContain(x => x.Instance.Color == Color.Success && x.Instance.UncheckedColor == Color.Success);

            cut.Render(p => p
                .Add(x => x.CheckBoxCheckedColor, Color.Error)
                .Add(x => x.CheckBoxUnCheckedColor, Color.Warning));

            cut.Instance.EffectiveCheckBoxCheckedColor.Should().Be(Color.Error);
            cut.Instance.EffectiveCheckBoxUnCheckedColor.Should().Be(Color.Warning);
            _provider.WaitForAssertion(() => _provider.FindComponents<MudCheckBox<bool>>()
                .Should().OnlyContain(x => x.Instance.Color == Color.Error && x.Instance.UncheckedColor == Color.Warning));
        }

        /// <summary>The text color of the combobox is applied to the item text.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void TextColorIsAppliedToItems(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p.Add(x => x.TextColor, Color.Secondary));

            Open(cut);

            _provider.FindAll("div.mud-combobox-item p.mud-secondary-text").Should().HaveCount(Words.Length);
        }

        /// <summary>The chip parameters are applied to the chips of the selected values.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ChipParametersAreApplied(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.InputPresenter, ValuePresenter.Chip)
                .Add(x => x.ChipClass, "my-chip")
                .Add(x => x.ChipVariant, Variant.Outlined)
                .Add(x => x.ChipSize, Size.Medium)
                .Add(x => x.SelectedValues, new HashSet<string?> { "Apple", "Banana" }));

            cut.WaitForAssertion(() => cut.FindAll("button.mud-chip.my-chip").Should().HaveCount(2));
            var chips = cut.FindComponents<MudChip<string>>();
            chips.Should().OnlyContain(x => x.Instance.Variant == Variant.Outlined && x.Instance.Size == Size.Medium);
            cut.FindAll("button.mud-chip.mud-chip-outlined").Should().HaveCount(2);
        }

        /// <summary>The chips have a close button only when ChipCloseable is true.</summary>
        [TestCase(ItemsMode.ChildContent, true)]
        [TestCase(ItemsMode.ItemCollection, true)]
        [TestCase(ItemsMode.ChildContent, false)]
        [TestCase(ItemsMode.ItemCollection, false)]
        public void ChipCloseableControlsTheCloseButton(ItemsMode mode, bool closeable)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.InputPresenter, ValuePresenter.Chip)
                .Add(x => x.ChipCloseable, closeable)
                .Add(x => x.SelectedValues, new HashSet<string?> { "Apple", "Banana" }));

            cut.WaitForAssertion(() => cut.FindAll("button.mud-chip").Should().HaveCount(2));
            cut.FindAll("button.mud-chip-close-button").Count.Should().Be(closeable ? 2 : 0);
        }

        /// <summary>Closing a chip removes its value from the selection.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ClosingAChipRemovesTheValue(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.InputPresenter, ValuePresenter.Chip)
                .Add(x => x.ChipCloseable, true)
                .Add(x => x.SelectedValues, new HashSet<string?> { "Apple", "Banana" }));
            cut.WaitForAssertion(() => cut.FindAll("button.mud-chip-close-button").Should().HaveCount(2));

            cut.FindAll("button.mud-chip-close-button")[0].Click();

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(["Banana"]));
        }

        /// <summary>The template class is applied to the placeholder container.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void TemplateClassIsApplied(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.Editable, true)
                .Add(x => x.Placeholder, "Pick a fruit")
                .Add(x => x.TemplateClass, "my-template"));

            cut.FindAll("div.my-template").Should().NotBeEmpty();
        }

        /// <summary>The placeholder is shown without a value.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void PlaceholderIsShownWithoutValue(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p.Add(x => x.Placeholder, "Pick a fruit"));

            cut.FindAll(".mud-placeholder-extended").Should().ContainSingle().Which.TextContent.Should().Be("Pick a fruit");
        }

        /// <summary>The popover is as wide as the combobox by default, and not with DropdownWidth.Ignore.</summary>
        [TestCase(ItemsMode.ChildContent, DropdownWidth.Relative, true)]
        [TestCase(ItemsMode.ItemCollection, DropdownWidth.Relative, true)]
        [TestCase(ItemsMode.ChildContent, DropdownWidth.Ignore, false)]
        [TestCase(ItemsMode.ItemCollection, DropdownWidth.Ignore, false)]
        public void RelativeWidthControlsThePopoverWidth(ItemsMode mode, DropdownWidth width, bool relative)
        {
            var cut = RenderCombo(mode, p => p.Add(x => x.RelativeWidth, width));

            Open(cut);

            cut.FindComponent<MudPopover>().Instance.RelativeWidth.Should().Be(width);
            _provider.Find("div.mud-popover").ClassList.Contains("mud-popover-relative-width").Should().Be(relative);
        }

        /// <summary>The anchor and transform origin are passed to the popover.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void PopoverOriginsAreConfigurable(ItemsMode mode)
        {
            var cut = RenderCombo(mode);
            var popover = cut.FindComponent<MudPopover>().Instance;
            popover.AnchorOrigin.Should().Be(Origin.BottomLeft);
            popover.TransformOrigin.Should().Be(Origin.TopLeft);

            cut.Render(p => p
                .Add(x => x.AnchorOrigin, Origin.TopLeft)
                .Add(x => x.TransformOrigin, Origin.BottomRight));

            _provider.WaitForAssertion(() =>
            {
                var updated = cut.FindComponent<MudPopover>().Instance;
                updated.AnchorOrigin.Should().Be(Origin.TopLeft);
                updated.TransformOrigin.Should().Be(Origin.BottomRight);
            });
        }

        /// <summary>Tab selects the active item with SelectValueOnTab and closes the menu.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public async Task SelectValueOnTabSelectsTheActiveItem(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p.Add(x => x.SelectValueOnTab, true));
            Open(cut);
            await PressAsync(cut, "ArrowDown");

            await PressAsync(cut, "Tab");

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().Be("Banana"));
            _provider.WaitForAssertion(() => _provider.Find("div.mud-popover").ClassList.Should().Contain("mud-combobox-popover-closed"));
        }

        /// <summary>With multi selection Tab adds the item that the arrow keys highlighted, and keeps the items that are already selected.</summary>
        [TestCase(ItemsMode.ChildContent, false)]
        [TestCase(ItemsMode.ItemCollection, false)]
        [TestCase(ItemsMode.ChildContent, true)]
        [TestCase(ItemsMode.ItemCollection, true)]
        public async Task SelectValueOnTabAddsTheActiveItemInMultiSelection(ItemsMode mode, bool editable)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.SelectValueOnTab, true)
                .Add(x => x.MultiSelection, true)
                .Add(x => x.Editable, editable)
                .Add(x => x.SelectedValues, new HashSet<string?> { "Apple" }));
            Open(cut);
            await PressAsync(cut, "ArrowDown");

            // In an editable multi selection the keys come from the search box of the popover.
            // No extra render here: a key press from the browser does not render the combobox by itself.
            var tab = new KeyboardEventArgs { Key = "Tab", Type = "keydown" };
            if (editable)
                await cut.InvokeAsync(() => cut.Instance.SearchBoxHandleKeyDown(tab));
            else
                await cut.InvokeAsync(() => cut.Instance.HandleKeyDownAsync(tab));

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(new[] { "Apple", "Banana" }));
            _provider.WaitForAssertion(() => _provider.Find("div.mud-popover").ClassList.Should().Contain("mud-combobox-popover-closed"));
        }

        /// <summary>Tab only closes the menu without SelectValueOnTab.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public async Task TabDoesNotSelectWithoutSelectValueOnTab(ItemsMode mode)
        {
            var cut = RenderCombo(mode);
            Open(cut);
            await PressAsync(cut, "ArrowDown");

            await PressAsync(cut, "Tab");

            cut.Instance.GetState(x => x.Value).Should().BeNullOrEmpty();
            _provider.WaitForAssertion(() => _provider.Find("div.mud-popover").ClassList.Should().Contain("mud-combobox-popover-closed"));
        }

        /// <summary>The popover search box of an editable multi selection filters the items, and it can be cleared.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public async Task SearchBoxClearableAddsAClearButtonToThePopoverSearch(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.Editable, true)
                .Add(x => x.SearchBoxClearable, true));
            Open(cut);

            await SearchAsync(cut, "an");

            _provider.WaitForAssertion(() => ItemTexts().Should().Equal("Banana"));
            _provider.FindAll("div.mud-combobox-popover-body button").Should().NotBeEmpty();
        }

        /// <summary>The popover search box has a clear button by default, because SearchBoxClearable is true.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public async Task PopoverSearchHasAClearButtonByDefault(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.Editable, true));
            Open(cut);

            await SearchAsync(cut, "an");

            _provider.WaitForAssertion(() => ItemTexts().Should().Equal("Banana"));
            _provider.FindAll("div.mud-combobox-popover-body button").Should().NotBeEmpty();
        }

        /// <summary>With SearchBoxClearable false, the popover search box has no clear button.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public async Task DisablingSearchBoxClearableRemovesTheClearButton(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.Editable, true)
                .Add(x => x.SearchBoxClearable, false));
            Open(cut);

            await SearchAsync(cut, "an");

            _provider.WaitForAssertion(() => ItemTexts().Should().Equal("Banana"));
            _provider.FindAll("div.mud-combobox-popover-body button").Should().BeEmpty();
        }

        /// <summary>A non strict multi selection keeps and shows a value that is not an item.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void NonStrictMultiSelectionKeepsValuesWithoutItems(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.Strict, false)
                .Add(x => x.SelectedValues, new HashSet<string?> { "Apple", "Zebra" }));

            cut.WaitForAssertion(() => cut.Instance.GetPresenterText().Should().Be("Apple, Zebra"));
        }

        /// <summary>The overscan count is passed to the virtualized list.</summary>
        [Test]
        public void OverscanCountIsPassedToTheVirtualizedList()
        {
            var cut = RenderCombo(ItemsMode.ItemCollection, p => p
                .Add(x => x.Virtualize, true)
                .Add(x => x.OverscanCount, 7));

            Open(cut);

            _provider.FindComponents<MudVirtualize<string>>().Should().ContainSingle().Which.Instance.OverscanCount.Should().Be(7);
        }

        /// <summary>An explicit item size is passed to the virtualized list.</summary>
        [Test]
        public void ItemSizeIsPassedToTheVirtualizedList()
        {
            var cut = RenderCombo(ItemsMode.ItemCollection, p => p
                .Add(x => x.Virtualize, true)
                .Add(x => x.ItemSize, 64f));

            Open(cut);

            _provider.FindComponents<MudVirtualize<string>>().Should().ContainSingle().Which.Instance.ItemSize.Should().Be(64f);
        }

        /// <summary>With OpenMenuAfterClear, clearing opens the menu.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void OpenMenuAfterClearReopensTheMenu(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.Clearable, true)
                .Add(x => x.OpenMenuAfterClear, true)
                .Add(x => x.Value, "Apple"));

            cut.Find("button").MouseDown();

            _provider.WaitForAssertion(() => _provider.Find("div.mud-popover").ClassList.Should().NotContain("mud-combobox-popover-closed"));
        }

        /// <summary>Without OpenMenuAfterClear, clearing keeps the menu closed.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ClearKeepsTheMenuClosedByDefault(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.Clearable, true)
                .Add(x => x.Value, "Apple"));

            cut.Find("button").MouseDown();

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().BeNullOrEmpty());
            _provider.Find("div.mud-popover").ClassList.Should().Contain("mud-combobox-popover-closed");
        }

        /// <summary>The clear button click callback is invoked after clearing.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void OnClearButtonClickIsInvoked(ItemsMode mode)
        {
            var clicks = 0;
            var cut = RenderCombo(mode, p => p
                .Add(x => x.Clearable, true)
                .Add(x => x.Value, "Apple")
                .Add(x => x.OnClearButtonClick, EventCallback.Factory.Create<MouseEventArgs>(this, () => clicks++)));

            cut.Find("button").MouseDown();

            cut.WaitForAssertion(() => clicks.Should().Be(1));
            cut.Instance.GetState(x => x.Value).Should().BeNullOrEmpty();
        }

        /// <summary>The modal parameter decides whether the overlay is modal.</summary>
        [TestCase(ItemsMode.ChildContent, true)]
        [TestCase(ItemsMode.ItemCollection, true)]
        [TestCase(ItemsMode.ChildContent, false)]
        [TestCase(ItemsMode.ItemCollection, false)]
        public void ModalIsPassedToTheOverlay(ItemsMode mode, bool modal)
        {
            var cut = RenderCombo(mode, p => p.Add(x => x.Modal, modal));

            var overlay = cut.FindComponent<MudOverlay>().Instance;

            overlay.Modal.Should().Be(modal);
            overlay.AutoClose.Should().Be(!modal);
        }

        /// <summary>The items can be filtered with a custom SearchFunc.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public async Task SearchFuncFiltersTheItems(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.Editable, true)
                .Add(x => x.SearchFunc, (value, text, search) => value is not null && value.StartsWith(search ?? "", StringComparison.OrdinalIgnoreCase)));
            Open(cut);

            await SearchAsync(cut, "ch");

            _provider.WaitForAssertion(() => ItemTexts().Should().Equal("Cherry"));
        }

        /// <summary>Turning Strict on clears a free value that was allowed while Strict was off.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void TurningStrictOnClearsAFreeValue(ItemsMode mode)
        {
            string? value = "free";
            var cut = RenderCombo(mode, p => p
                .Add(x => x.Editable, true)
                .Add(x => x.Strict, false)
                .Add(x => x.Value, value)
                .Add(x => x.ValueChanged, v => value = v));
            cut.Find("input").GetAttribute("value").Should().Be("free");

            cut.Render(p => p.Add(x => x.Strict, true));

            cut.WaitForAssertion(() => value.Should().BeNull());
            cut.Find("input").GetAttribute("value").Should().BeNullOrEmpty();
        }

        /// <summary>Turning Strict on keeps a value that is an item.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void TurningStrictOnKeepsAnItemValue(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.Editable, true)
                .Add(x => x.Strict, false)
                .Add(x => x.Value, "Banana"));

            cut.Render(p => p.Add(x => x.Strict, true));

            cut.Instance.Value.Should().Be("Banana");
        }

        /// <summary>Turning Strict on removes the free values of a multi selection and keeps the items.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void TurningStrictOnRemovesFreeValuesOfAMultiSelection(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.Strict, false)
                .Add(x => x.SelectedValues, new HashSet<string> { "Apple", "free" }));
            cut.Instance.SelectedValues.Should().BeEquivalentTo("Apple", "free");

            cut.Render(p => p.Add(x => x.Strict, true));

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(["Apple"]));
        }

        /// <summary>The text of a selected value is not a search, so only typed text is highlighted in the items.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public async Task HighlightIgnoresTheTextOfTheSelectedValue(ItemsMode mode)
        {
            string? value = null;
            var cut = RenderCombo(mode, p => p
                .Add(x => x.Editable, true)
                .Add(x => x.Highlight, true)
                .Add(x => x.ValueChanged, v => value = v));
            Open(cut);

            await SearchAsync(cut, "an");
            _provider.WaitForAssertion(() => _provider.FindAll("mark").Count.Should().BeGreaterThan(0));

            await _provider.InvokeAsync(() => _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Contains("Banana")).Click());
            cut.WaitForAssertion(() => value.Should().Be("Banana"));
            await cut.InvokeAsync(() => cut.Instance.ForceRenderItems());

            _provider.FindAll("mark").Should().BeEmpty();
            Open(cut);
            _provider.FindAll("mark").Should().BeEmpty();
        }

        /// <summary>The chips of a disabled combobox are disabled, so they are grayed out.</summary>
        [TestCase(ItemsMode.ChildContent, false)]
        [TestCase(ItemsMode.ItemCollection, false)]
        [TestCase(ItemsMode.ItemCollection, true)]
        public void DisabledComboBoxGraysOutItsChips(ItemsMode mode, bool virtualize)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.InputPresenter, ValuePresenter.Chip)
                .Add(x => x.Virtualize, virtualize)
                .Add(x => x.Disabled, true)
                .Add(x => x.SelectedValues, new HashSet<string> { "Apple", "Banana" }));

            cut.Find("div.mud-select-extended").ClassList.Should().Contain("mud-combobox-disabled");
            var chips = cut.FindAll("div.mud-chip");
            chips.Should().HaveCount(2);
            chips.Should().OnlyContain(x => x.ClassList.Contains("mud-disabled"));
        }

        /// <summary>The disabled marker, which grays out the text, is set only while the combobox is disabled.</summary>
        [Test]
        public void OnlyADisabledComboBoxIsMarkedDisabled()
        {
            var cut = RenderCombo(ItemsMode.ItemCollection, p => p
                .Add(x => x.Value, "Apple"));
            cut.Find("div.mud-select-extended").ClassList.Should().NotContain("mud-combobox-disabled");
            cut.FindAll(".mud-chip").Should().BeEmpty();

            cut.Render(p => p.Add(x => x.Disabled, true));
            cut.Find("div.mud-select-extended").ClassList.Should().Contain("mud-combobox-disabled");

            cut.Render(p => p.Add(x => x.Disabled, false).Add(x => x.ReadOnly, true));
            cut.Find("div.mud-select-extended").ClassList.Should().NotContain("mud-combobox-disabled");
        }
    }
}
