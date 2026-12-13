using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using MudBlazor.Extensions;

#pragma warning disable NUnit1032 // The rendered provider is disposed together with the bUnit context.

namespace MudExtensions.UnitTests.Components
{
    [TestFixture]
    public class ComboBoxVirtualizationTests : BunitTest
    {
        private IRenderedComponent<MudPopoverProvider> _provider = null!;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            _provider = Context.Render<MudPopoverProvider>();
        }

        private static List<int?> Range(int count) => Enumerable.Range(1, count).Select(value => (int?)value).ToList();

        private static List<string?> Words(params string?[] words) => [.. words];

        private static string? VisualiserText<T>(IRenderedComponent<MudComboBox<T>> cut) =>
            cut.Find("[style*='break-spaces']").TextContent;

        private void Open<T>(IRenderedComponent<T> cut) where T : Microsoft.AspNetCore.Components.IComponent
        {
            cut.Find("div.mud-input-control").Click();
            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Count.Should().BeGreaterThan(0));
        }

        /// <summary>Renders a combobox whose items come from ChildContent (MudComboBoxItem) or from ItemCollection.</summary>
        private IRenderedComponent<TCombo> RenderCombo<TCombo, T>(
            ItemsMode mode,
            ICollection<T?> values,
            Action<ComponentParameterCollectionBuilder<TCombo>>? configure = null,
            Func<T?, string?>? text = null,
            Func<T?, bool>? disabled = null)
            where TCombo : MudComboBox<T>
        {
            return Context.Render<TCombo>(parameters =>
            {
                if (mode == ItemsMode.ItemCollection)
                {
                    parameters.Add(x => x.ItemCollection, values);
                    if (text is not null)
                        parameters.Add(x => x.ToStringFunc, text);
                    if (disabled is not null)
                        parameters.Add(x => x.ItemDisabledFunc, disabled);
                }
                else
                {
                    foreach (var value in values)
                    {
                        var itemValue = value;
                        parameters.AddChildContent<MudComboBoxItem<T>>(item => item
                            .Add(x => x.Value, itemValue)
                            .Add(x => x.Text, text?.Invoke(itemValue) ?? itemValue?.ToString())
                            .Add(x => x.Disabled, disabled?.Invoke(itemValue) == true));
                    }
                }

                configure?.Invoke(parameters);
            });
        }

        private IReadOnlyList<string> RenderedItemTexts(string selector) =>
            _provider.FindAll(selector).Select(x => x.TextContent.Trim()).ToList();

        #region Both modes

        /// <summary>Clicking an item selects its value and updates the text.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ClickSelectsValue(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(mode, Range(30));

            Open(cut);
            _provider.FindAll("div.mud-combobox-item")[2].Click();

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().Be(3));
            cut.Instance.GetState(x => x.Text).Should().Be("3");
        }

        /// <summary>The single-selection text shows the selected value.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void SingleSelectionValueShowsText(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(mode, Range(10),
                p => p.Add(x => x.Value, 7));

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Text).Should().Be("7"));
            VisualiserText(cut).Should().Be("7");
        }

        /// <summary>The multi-selection text lists the selected values.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void MultiSelectionValuesShowText(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(mode, Range(10),
                p => p.Add(x => x.MultiSelection, true).Add(x => x.SelectedValues, new HashSet<int?> { 1, 10 }));

            cut.WaitForAssertion(() => VisualiserText(cut).Should().Be("1, 10"));
        }

        /// <summary>
        /// Without a modal overlay, the pointerdown on an open combobox closes the menu, and the click of the same press must not open it again.
        /// </summary>
        [Test]
        public async Task ClickingAnOpenComboBoxDoesNotReopenTheMenu([Values] ItemsMode mode)
        {
            var opened = 0;
            var cut = RenderCombo<MudComboBox<string>, string>(mode, ["Foo", "Bar"],
                p => p.Add(x => x.Modal, false)
                    .Add(x => x.Value, "Foo")
                    .Add(x => x.OnOpen, () => opened++));
            Open(cut);
            opened.Should().Be(1);

            var control = cut.Find("div.mud-input-control");
            await control.PointerDownAsync(new PointerEventArgs());
            await cut.InvokeAsync(() => cut.Instance.HandleOverlayCloseAsync());
            await control.ClickAsync(new MouseEventArgs());

            opened.Should().Be(1);
            _provider.WaitForAssertion(() => _provider.Find("div.mud-popover").ClassList.Should().Contain("mud-combobox-popover-closed"));

            // A later click opens the menu again.
            await Task.Delay(200);
            await control.ClickAsync(new MouseEventArgs());
            opened.Should().Be(2);
        }

        /// <summary>The select all item updates the text of the input, also when multi-selection was switched on after the first render.</summary>
        [Test]
        public void SelectAllUpdatesTheText([Values] ItemsMode mode, [Values] bool switchedOnLater)
        {
            var cut = RenderCombo<MudComboBox<string>, string>(mode, ["Foo", "Bar", "Fizz"],
                p => p.Add(x => x.MultiSelection, !switchedOnLater).Add(x => x.SelectAll, true));
            if (switchedOnLater)
            {
                cut.Render(p => p.Add(x => x.MultiSelection, false));
                cut.Render(p => p.Add(x => x.MultiSelection, true));
            }

            Open(cut);
            _provider.FindAll("div.mud-combobox-item")[0].Click();

            cut.WaitForAssertion(() => VisualiserText(cut).Should().Be("Foo, Bar, Fizz"));

            _provider.FindAll("div.mud-combobox-item")[0].Click();

            cut.WaitForAssertion(() => VisualiserText(cut).Should().BeEmpty());
        }

        /// <summary>The initially selected values are marked as selected items when the menu opens.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void MultiSelectionMarksSelectedItemsWhenOpened(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(mode, Range(20),
                p => p.Add(x => x.MultiSelection, true).Add(x => x.SelectedValues, new HashSet<int?> { 2, 5 }));

            Open(cut);

            RenderedItemTexts("div.mud-combobox-item.mud-selected-item").Should().Equal("2", "5");
        }

        /// <summary>The selected style stays when the menu is opened again, with or without highlighting the first item.</summary>
        [TestCase(ItemsMode.ChildContent, false, true)]
        [TestCase(ItemsMode.ChildContent, false, false)]
        [TestCase(ItemsMode.ChildContent, true, true)]
        [TestCase(ItemsMode.ChildContent, true, false)]
        [TestCase(ItemsMode.ItemCollection, false, true)]
        [TestCase(ItemsMode.ItemCollection, true, true)]
        public void SelectedStyleStaysWhenMenuIsOpenedAgain(ItemsMode mode, bool multiSelection, bool highlightFirst)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar", "Fizz"), parameters =>
            {
                parameters.Add(x => x.MultiSelection, multiSelection);
                parameters.Add(x => x.HighlightFirstItemOnOpen, highlightFirst);
            });

            Open(cut);
            _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Trim() == "Bar").Click();
            cut.InvokeAsync(() => cut.Instance.CloseMenu());

            for (var i = 0; i < 3; i++)
            {
                cut.InvokeAsync(() => cut.Instance.OpenMenu());
                _provider.WaitForAssertion(() =>
                    RenderedItemTexts("div.mud-combobox-item.mud-selected-item, div.mud-combobox-item.mud-combobox-item-hilight-selected")
                        .Should().Equal("Bar"));
                cut.InvokeAsync(() => cut.Instance.CloseMenu());
            }
        }

        /// <summary>The selected style stays when the combobox is clicked repeatedly, for a selection that was set from code.</summary>
        [TestCase(ItemsMode.ChildContent, false, false)]
        [TestCase(ItemsMode.ChildContent, false, true)]
        [TestCase(ItemsMode.ChildContent, true, false)]
        [TestCase(ItemsMode.ChildContent, true, true)]
        [TestCase(ItemsMode.ItemCollection, false, false)]
        [TestCase(ItemsMode.ItemCollection, true, true)]
        public void SelectedStyleStaysWhenComboBoxIsClickedRepeatedly(ItemsMode mode, bool multiSelection, bool editable)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar", "Fizz"), parameters =>
            {
                parameters.Add(x => x.MultiSelection, multiSelection);
                parameters.Add(x => x.Editable, editable);
                if (multiSelection)
                    parameters.Add(x => x.SelectedValues, new HashSet<string?> { "Bar" });
                else
                    parameters.Add(x => x.Value, "Bar");
            });

            for (var i = 0; i < 4; i++)
            {
                cut.Find("div.mud-input-control").Click();
                _provider.WaitForAssertion(() =>
                    RenderedItemTexts("div.mud-combobox-item.mud-selected-item, div.mud-combobox-item.mud-combobox-item-hilight-selected")
                        .Should().Equal("Bar"));
            }
        }

        /// <summary>After selecting an item, the first item is no longer highlighted: the menu opens with the selected item selected and highlighted.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void SelectingAnItemRemovesTheFirstItemHighlightOnNextOpen(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar", "Fizz", "Buzz"));

            cut.Find("div.mud-input-control").Click();
            _provider.WaitForAssertion(() =>
                RenderedItemTexts("div.mud-combobox-item.mud-combobox-item-hilight").Should().Equal("Foo"));
            _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Trim() == "Fizz").Click();

            for (var i = 0; i < 3; i++)
            {
                cut.Find("div.mud-input-control").Click();
                _provider.WaitForAssertion(() =>
                {
                    RenderedItemTexts("div.mud-combobox-item.mud-combobox-item-hilight").Should().Equal("Fizz");
                    RenderedItemTexts("div.mud-combobox-item.mud-selected-item").Should().Equal("Fizz");
                });
                cut.Find("div.mud-input-control").Click();
            }
        }

        /// <summary>The placeholder uses body1 by default and the PlaceholderTypo when set, in every layout that shows it.</summary>
        [TestCase(ItemsMode.ChildContent, null, false, false, "mud-typography-body1")]
        [TestCase(ItemsMode.ChildContent, Typo.caption, false, false, "mud-typography-caption")]
        [TestCase(ItemsMode.ChildContent, Typo.h6, false, false, "mud-typography-h6")]
        [TestCase(ItemsMode.ChildContent, null, true, false, "mud-typography-body1")]
        [TestCase(ItemsMode.ChildContent, Typo.h6, true, false, "mud-typography-h6")]
        [TestCase(ItemsMode.ChildContent, null, false, true, "mud-typography-body1")]
        [TestCase(ItemsMode.ChildContent, Typo.caption, false, true, "mud-typography-caption")]
        [TestCase(ItemsMode.ChildContent, Typo.caption, true, true, "mud-typography-caption")]
        [TestCase(ItemsMode.ItemCollection, null, false, false, "mud-typography-body1")]
        [TestCase(ItemsMode.ItemCollection, Typo.h6, false, false, "mud-typography-h6")]
        [TestCase(ItemsMode.ItemCollection, Typo.h6, true, false, "mud-typography-h6")]
        [TestCase(ItemsMode.ItemCollection, Typo.caption, false, true, "mud-typography-caption")]
        public void PlaceholderUsesPlaceholderTypo(ItemsMode mode, Typo? typo, bool editable, bool multiSelection, string expectedClass)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar"), parameters =>
            {
                parameters.Add(x => x.Placeholder, "Pick one");
                parameters.Add(x => x.Editable, editable);
                parameters.Add(x => x.MultiSelection, multiSelection);
                if (typo is not null)
                    parameters.Add(x => x.PlaceholderTypo, typo.Value);
            });

            var placeholder = cut.Find(".mud-placeholder-extended");
            placeholder.TextContent.Trim().Should().Be("Pick one");
            placeholder.ClassList.Should().Contain(expectedClass);
        }

        /// <summary>Changing PlaceholderTypo at runtime re-renders the placeholder.</summary>
        [Test]
        public void PlaceholderTypoCanChangeAtRuntime()
        {
            var cut = Context.Render<MudComboBox<string>>(parameters => parameters.Add(x => x.Placeholder, "Pick one"));
            cut.Find(".mud-placeholder-extended").ClassList.Should().Contain("mud-typography-body1");

            cut.Render(parameters => parameters.Add(x => x.PlaceholderTypo, Typo.h6));

            var classes = cut.Find(".mud-placeholder-extended").ClassList;
            classes.Should().Contain("mud-typography-h6");
            classes.Should().NotContain("mud-typography-body1");
        }

        /// <summary>The placeholder is not rendered once a value is selected, whatever PlaceholderTypo is.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void PlaceholderIsNotRenderedWhenValueIsSelected(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar"), parameters =>
            {
                parameters.Add(x => x.Placeholder, "Pick one");
                parameters.Add(x => x.PlaceholderTypo, Typo.h6);
                parameters.Add(x => x.Value, "Bar");
            });

            cut.FindAll(".mud-placeholder-extended").Should().BeEmpty();
        }

        /// <summary>A non-modal combobox closes from the overlay's pointer tracking; the selection must keep its style.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void SelectedStyleStaysAfterOverlayClose(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar", "Fizz", "Buzz"),
                parameters => parameters.Add(x => x.Modal, false));

            cut.Find("div.mud-input-control").Click();
            _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Trim() == "Fizz").Click();

            for (var i = 0; i < 3; i++)
            {
                cut.Find("div.mud-input-control").Click();
                _provider.WaitForAssertion(() =>
                    RenderedItemTexts("div.mud-combobox-item.mud-selected-item").Should().Equal("Fizz"));

                cut.InvokeAsync(() => cut.Instance.OpenMenu());
                cut.InvokeAsync(() => cut.Instance.HandleOverlayCloseAsync());
                cut.Instance.GetState(x => x.Value).Should().Be("Fizz");
                RenderedItemTexts("div.mud-combobox-item.mud-selected-item").Should().Equal("Fizz");
            }
        }

        /// <summary>Closing a large collection must not convert its values: this makes closing slow, noticeably so in WebAssembly.</summary>
        [TestCase(90_000)]
        [TestCase(null)]
        public void ClosingDoesNotScanTheCollection(int? selected)
        {
            var conversions = 0;
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(20_000),
                parameters => parameters
                    .Add(x => x.Modal, false)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.Editable, true)
                    .Add(x => x.PopoverMaxHeight, 300)
                    .Add(x => x.Value, selected.HasValue ? selected / 5 : null),
                text: value =>
                {
                    conversions++;
                    return value?.ToString();
                });

            cut.Find("div.mud-input-control").Click();
            conversions = 0;

            cut.InvokeAsync(() => cut.Instance.HandleOverlayCloseAsync());
            cut.InvokeAsync(() => cut.Instance.OpenMenu());
            cut.InvokeAsync(() => cut.Instance.HandleOverlayCloseAsync());

            conversions.Should().BeLessThan(100);
            cut.Instance.GetState(x => x.Value).Should().Be(selected.HasValue ? selected / 5 : null);
        }

        /// <summary>Text typed to match another value is still committed when the menu closes, without needing the exact casing.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ClosingCommitsTextThatMatchesAnotherValue(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar", "Fizz"),
                parameters => parameters.Add(x => x.Modal, false).Add(x => x.Editable, true).Add(x => x.Value, "Foo"));

            Open(cut);
            cut.InvokeAsync(() => cut.Instance.HandleInternalValueChanged("fizz"));
            cut.InvokeAsync(() => cut.Instance.HandleOverlayCloseAsync());

            cut.Instance.GetState(x => x.Value).Should().Be("Fizz");
        }

        /// <summary>The selected text is not a filter: reopening shows every item, and typing filters again.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ReopeningAfterSelectingShowsAllItems(ItemsMode mode)
        {
            var cut = RenderCombo<KeyboardTextComboBox, string?>(mode, Words("Foo", "Bar", "Fizz", "Buzz"),
                parameters => parameters.Add(x => x.Editable, true));

            Open(cut);
            _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Trim() == "Fizz").Click();
            Open(cut);

            VisibleItemTexts().Should().Equal("Foo", "Bar", "Fizz", "Buzz");

            cut.Find("input").Input("zz");
            cut.InvokeAsync(() => cut.Instance.ReleaseAsync("z"));

            _provider.WaitForAssertion(() => VisibleItemTexts().Should().Equal("Fizz", "Buzz"));
        }

        private List<string> VisibleItemTexts() => _provider.FindAll("div.mud-combobox-item")
            .Where(x => !x.ClassList.Contains("d-none"))
            .Select(x => x.TextContent.Trim())
            .ToList();

        /// <summary>The selected values scroll inside the given height instead of growing the input, and are unlimited by default.</summary>
        [TestCase(ValuePresenter.Text, 120)]
        [TestCase(ValuePresenter.Chip, 120)]
        [TestCase(ValuePresenter.Text, null)]
        [TestCase(ValuePresenter.Chip, null)]
        public void PresenterMaxHeightLimitsTheSelectedValues(ValuePresenter presenter, int? maxHeight)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(10),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.InputPresenter, presenter)
                    .Add(x => x.LimitPresenterHeight, maxHeight is not null)
                    .Add(x => x.PresenterMaxHeight, maxHeight)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 1, 2 }));

            var visualiser = cut.Find("div[style*='flex-basis: content']");

            if (maxHeight is null)
            {
                visualiser.GetAttribute("style").Should().NotContain("max-height").And.NotContain("overflow");
            }
            else
            {
                visualiser.GetAttribute("style").Should().Contain($"max-height: {maxHeight}px");
                visualiser.ClassList.Should().Contain("overflow-y-auto");
            }
        }

        /// <summary>With a max height, a huge selection renders only the visible rows of chips or text.</summary>
        [TestCase(ValuePresenter.Chip, "button.mud-chip", 5_000)]
        [TestCase(ValuePresenter.Text, "span.mud-combobox-presenter-chunk", 200)]
        public void PresenterMaxHeightVirtualizesTheSelectedValues(ValuePresenter presenter, string row, int limit)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(20_000),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.InputPresenter, presenter)
                    .Add(x => x.LimitPresenterHeight, true)
                    .Add(x => x.PresenterMaxHeight, 80)
                    .Add(x => x.SelectedValues, Enumerable.Range(1, 20_000).Select(x => (int?)x).ToHashSet()));

            var rendered = cut.FindAll(row).Count;

            rendered.Should().BeGreaterThan(0).And.BeLessThan(limit);
            cut.Instance.SelectedValues.Count().Should().Be(20_000);
        }

        /// <summary>The virtualized rows are only used with Virtualize, an ItemCollection and a max height.</summary>
        [TestCase(true, true, true, true)]
        [TestCase(false, true, true, false)]
        [TestCase(true, false, true, false)]
        [TestCase(true, true, false, false)]
        public void VirtualizedPresenterIsOnlyUsedWhenAllConditionsApply(bool virtualize, bool maxHeight, bool collection, bool expected)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(collection ? ItemsMode.ItemCollection : ItemsMode.ChildContent, Range(50),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, virtualize)
                    .Add(x => x.LimitPresenterHeight, maxHeight)
                    .Add(x => x.PresenterMaxHeight, maxHeight ? 80 : null)
                    .Add(x => x.SelectedValues, Enumerable.Range(1, 60).Select(x => (int?)x).ToHashSet()));

            cut.FindAll("span.mud-combobox-presenter-chunk").Any().Should().Be(expected);
        }

        /// <summary>A selection that fits in one chunk is rendered directly, but still with the height limit.</summary>
        [Test]
        public void SmallSelectionIsNotVirtualizedButStillLimited()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(50),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.LimitPresenterHeight, true)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 1 }));

            cut.Markup.Should().Contain("max-height: 1lh").And.NotContain("mud-combobox-presenter-chunk").And.NotContain("data-blazor-virtualize");
            VisualiserText(cut).Should().Be("1");
        }

        /// <summary>The item height for virtualization follows the density, and is taller when the checkbox of a multi-selection needs more room (heights measured in the browser).</summary>
        [TestCase(Dense.Standard, Size.Medium, true, 48f)]
        [TestCase(Dense.Comfort, Size.Medium, true, 40f)]
        [TestCase(Dense.Slim, Size.Medium, true, 36f)]
        [TestCase(Dense.Slim, Size.Small, true, 32f)]
        [TestCase(Dense.Superslim, Size.Medium, true, 32f)]
        [TestCase(Dense.Comfort, Size.Large, true, 52f)]
        [TestCase(Dense.Superslim, Size.Large, true, 44f)]
        [TestCase(Dense.Superslim, Size.Large, false, 24f)]
        public void ItemSizeFollowsDensityAndCheckBox(Dense dense, Size checkBoxSize, bool multiSelection, float expected)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(5),
                parameters => parameters
                    .Add(x => x.Dense, dense)
                    .Add(x => x.CheckBoxSize, checkBoxSize)
                    .Add(x => x.MultiSelection, multiSelection));

            cut.Instance.GetEffectiveItemSize().Should().Be(expected);
        }

        /// <summary>An explicit ItemSize wins, and without checkboxes the density decides.</summary>
        [Test]
        public void ItemSizeIsExplicitOrIgnoresHiddenCheckBoxes()
        {
            var explicitSize = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(5),
                parameters => parameters.Add(x => x.MultiSelection, true).Add(x => x.CheckBoxSize, Size.Large).Add(x => x.ItemSize, 60f));
            var noCheckBox = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(5),
                parameters => parameters.Add(x => x.MultiSelection, true).Add(x => x.ShowCheckbox, false).Add(x => x.CheckBoxSize, Size.Large).Add(x => x.Dense, Dense.Superslim));

            explicitSize.Instance.GetEffectiveItemSize().Should().Be(60f);
            noCheckBox.Instance.GetEffectiveItemSize().Should().Be(24f);
        }

        /// <summary>A limited presenter shows one line, so its chips are always small. Without the limit, ChipSize applies.</summary>
        [TestCase(true, Size.Large, "mud-chip-size-small")]
        [TestCase(true, Size.Medium, "mud-chip-size-small")]
        [TestCase(false, Size.Large, "mud-chip-size-large")]
        public void LimitPresenterHeightForcesSmallChips(bool limit, Size chipSize, string expectedClass)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(50),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.LimitPresenterHeight, limit)
                    .Add(x => x.ChipSize, chipSize)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 1, 2 }));

            cut.FindAll("button.mud-chip").Should().NotBeEmpty().And.OnlyContain(x => x.ClassList.Contains(expectedClass));
            if (limit)
                cut.Markup.Should().Contain("max-height: 24px");
        }

        /// <summary>LimitPresenterHeight caps the input at one line of values, and an explicit PresenterMaxHeight wins.</summary>
        [TestCase(ValuePresenter.Chip, null, "max-height: 24px")]
        [TestCase(ValuePresenter.Text, null, "max-height: 1lh")]
        [TestCase(ValuePresenter.Chip, 100, "max-height: 100px")]
        public void LimitPresenterHeightCapsTheInputAtOneLine(ValuePresenter presenter, int? maxHeight, string expectedStyle)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(20_000),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.InputPresenter, presenter)
                    .Add(x => x.LimitPresenterHeight, true)
                    .Add(x => x.PresenterMaxHeight, maxHeight)
                    .Add(x => x.SelectedValues, Enumerable.Range(1, 20_000).Select(x => (int?)x).ToHashSet()));

            cut.Markup.Should().Contain(expectedStyle).And.Contain("overflow-y-auto");
            cut.FindAll("span.mud-combobox-presenter-chunk").Count.Should().BeLessThan(200);
        }

        /// <summary>LimitPresenterHeight also applies to a single selection that is shown by the presenter.</summary>
        [TestCase(ValuePresenter.Chip, "max-height: 24px")]
        [TestCase(ValuePresenter.Text, "max-height: 1lh")]
        public void LimitPresenterHeightAppliesToSingleSelection(ValuePresenter presenter, string expectedStyle)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(20_000),
                parameters => parameters
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.InputPresenter, presenter)
                    .Add(x => x.LimitPresenterHeight, true)
                    .Add(x => x.Value, 15_000));

            cut.Markup.Should().Contain(expectedStyle).And.Contain("overflow-y-auto").And.Contain("data-mud-wheel-step");
            cut.Markup.Should().Contain("15000");
        }

        /// <summary>PresenterMaxHeight has no effect without LimitPresenterHeight.</summary>
        [Test]
        public void PresenterMaxHeightIsIgnoredWithoutLimitPresenterHeight()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(50),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.PresenterMaxHeight, 80)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 1, 2, 3 }));

            cut.Markup.Should().NotContain("max-height: 80px").And.NotContain("data-mud-wheel-step");
        }

        /// <summary>Without LimitPresenterHeight or PresenterMaxHeight, the input grows with its values.</summary>
        [Test]
        public void PresenterHeightIsNotLimitedByDefault()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(50),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 1, 2, 3 }));

            cut.Markup.Should().NotContain("max-height").And.NotContain("mud-combobox-presenter-chunk").And.NotContain("data-mud-wheel-step");
        }

        /// <summary>Selecting everything of a huge collection must not render every value when the height is not limited: that froze the page.</summary>
        [Test]
        public void HugeSelectionIsVirtualizedWithoutLimitPresenterHeight([Values(ValuePresenter.Chip, ValuePresenter.Text)] ValuePresenter presenter)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(50_000),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.InputPresenter, presenter)
                    .Add(x => x.SelectedValues, new HashSet<int?>(Enumerable.Range(0, 50_000).Select(x => (int?)x))));

            cut.Markup.Should().Contain("mud-combobox-presenter-chunk").And.Contain("overflow-y-auto");
            // bUnit has no layout, so the virtualizer renders about 100 chunks; a real browser renders far fewer.
            cut.FindAll(presenter == ValuePresenter.Chip ? ".mud-chip" : ".mud-combobox-presenter-value").Count.Should().BeLessThan(10_000);
        }

        /// <summary>A selection of up to 500 values keeps growing the input, for chips and text.</summary>
        [Test]
        public void SelectionOfUpTo500ValuesIsNotLimitedWithoutLimitPresenterHeight([Values(ValuePresenter.Chip, ValuePresenter.Text)] ValuePresenter presenter)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(2_000),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.InputPresenter, presenter)
                    .Add(x => x.SelectedValues, new HashSet<int?>(Enumerable.Range(0, 500).Select(x => (int?)x))));

            cut.Markup.Should().NotContain("max-height").And.NotContain("mud-combobox-presenter-chunk");
        }

        /// <summary>A height-limited presenter is marked, so that the mouse wheel scrolls it one line per notch instead of skipping lines.</summary>
        [Test]
        public void LimitedPresenterIsMarkedForLineWiseWheelScrolling()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(2_000),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.LimitPresenterHeight, true)
                    .Add(x => x.SelectedValues, new HashSet<int?>(Enumerable.Range(1, 500).Select(x => (int?)x))));

            cut.FindAll("[data-mud-wheel-step]").Should().ContainSingle();
        }

        /// <summary>Clicking a chip opens the menu at the value of that chip, instead of the last selected value.</summary>
        [Test]
        public void ClickingAChipOpensTheMenuAtItsValue()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(20_000),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 1, 15_000 }));

            cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "1").Click();

            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Count.Should().BeGreaterThan(0));
            // The first value is rendered when the menu opens, so it is scrolled to by element. The last selected value (15000) would be scrolled to by offset.
            Eventually(() => JsCalls("mudScrollManagerExtended.scrollToMiddle").Should().NotBeEmpty());
            JsCalls("mudScrollManagerExtended.scrollToOffset").Should().BeEmpty();
        }

        /// <summary>The menu opens at the last selected value by default, and at the first selected value when ScrollToLastSelectedOnOpen is false.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void ScrollToLastSelectedOnOpenChoosesTheValueTheMenuOpensAt(bool jumpToLast)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(20_000),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.ScrollToLastSelectedOnOpen, jumpToLast)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 1, 15_000 }));

            Open(cut);

            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Count.Should().BeGreaterThan(0));
            if (jumpToLast)
                Eventually(() => JsCalls("mudScrollManagerExtended.scrollToOffset").Should().NotBeEmpty());
            else
            {
                Eventually(() => JsCalls("mudScrollManagerExtended.scrollToMiddle").Should().NotBeEmpty());
                JsCalls("mudScrollManagerExtended.scrollToOffset").Should().BeEmpty();
            }
        }

        /// <summary>The item that is scrolled to by a chip click is selected and also gets the keyboard highlight.</summary>
        [TestCase(ItemsMode.ItemCollection, false)]
        [TestCase(ItemsMode.ItemCollection, true)]
        [TestCase(ItemsMode.ChildContent, false)]
        [TestCase(ItemsMode.ChildContent, true)]
        public void ClickingAChipHighlightsTheSelectedItem(ItemsMode mode, bool openFirst)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(mode, Range(50),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 3, 5 }));
            if (openFirst)
                Open(cut);

            cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "3").Click();

            _provider.WaitForAssertion(() =>
            {
                var item = _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Trim() == "3");
                item.ClassList.Should().Contain("mud-selected-item").And.Contain("mud-combobox-item-hilight");
            });
            var other = _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Trim() == "5");
            other.ClassList.Should().Contain("mud-selected-item").And.NotContain("mud-combobox-item-hilight");
        }

        /// <summary>Clicking a chip while the menu is open keeps it open and scrolls to the value of that chip.</summary>
        [Test]
        public void ClickingAChipWhileOpenScrollsToItsValue()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(20_000),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 1, 15_000 }));
            Open(cut);
            var before = ScrollOffsets().Count;

            cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "15000").Click();

            cut.WaitForAssertion(() => ScrollOffsets().Count.Should().BeGreaterThan(before));
            ScrollOffsets().Last().Should().BeGreaterThan(100_000);
            _provider.FindAll("div.mud-combobox-item").Count.Should().BeGreaterThan(0);
        }

        /// <summary>The sticky header (select all, search) covers the top of the list, so the scroll to an unrendered value is given its id to center the value below it.</summary>
        [Test]
        public void ScrollToAnUnrenderedValuePassesTheStickyHeaderId()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(20_000),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.SelectAll, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 1, 15_000 }));
            Open(cut);
            var before = ScrollOffsets().Count;

            cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "15000").Click();

            cut.WaitForAssertion(() => ScrollOffsets().Count.Should().BeGreaterThan(before));
            var headerId = StickyHeaderId();
            var call = Context.JSInterop.Invocations.Last(x => x.Identifier == "mudScrollManagerExtended.scrollToOffset");
            call.Arguments.Last().Should().Be(headerId);
        }

        /// <summary>The scroll to a rendered item is given the id of the sticky header too, so the item is centered in the part of the list that is visible.</summary>
        [Test]
        public void ScrollToARenderedItemPassesTheStickyHeaderId()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(50),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.SelectAll, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 3, 5 }));

            cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "3").Click();

            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Count.Should().BeGreaterThan(0));
            var headerId = StickyHeaderId();
            _provider.WaitForAssertion(() =>
            {
                var call = Context.JSInterop.Invocations.Last(x => x.Identifier == "mudScrollManagerExtended.scrollToMiddle");
                call.Arguments.Last().Should().Be(headerId);
            });
        }

        /// <summary>The offset to an unrendered value follows the real item size. Taller items, for example with secondary text, would otherwise land far from the value, further for every item.</summary>
        [TestCase(48f)]
        [TestCase(60f)]
        [TestCase(80f)]
        public void ScrollToAnUnrenderedValueUsesTheItemSize(float itemSize)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(20_000),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.ItemSize, itemSize)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 1, 15_000 }));
            Open(cut);
            var before = ScrollOffsets().Count;

            cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "15000").Click();

            cut.WaitForAssertion(() => ScrollOffsets().Count.Should().BeGreaterThan(before));
            // The value 15000 is the row with index 14999 and the list is centered on it: half of the item is below the middle of the popover.
            var expected = (int)(14_999 * itemSize - cut.Instance.PopoverMaxHeight / 2d + itemSize / 2d);
            ScrollOffsets().Last().Should().Be(expected);
        }

        /// <summary>A rendered item is centered again after the first scroll, until it stays centered, because the layout around it can still change.</summary>
        [Test]
        public void ScrollToARenderedItemCentersItAgainUntilItIsStable()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(50),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 3, 5 }));

            cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "3").Click();

            // Without a JS result an attempt counts as centered, so a few attempts end the fine tuning, which then refreshes the virtualized list.
            Eventually(() => JsCalls("mudScrollManagerExtended.refreshVirtualize").Should().NotBeEmpty());
            CenterCalls().Count.Should().BeInRange(3, 6);
            ScrollOffsets().Should().BeEmpty();
        }

        /// <summary>An item that keeps moving is centered again, beyond the attempts that end the scroll of an item that stays in the middle.</summary>
        [Test]
        public void ScrollToARenderedItemKeepsCenteringWhileItMoves()
        {
            Context.JSInterop.Setup<int>("mudScrollManagerExtended.centerChild", _ => true).SetResult(12);
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(50),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 3, 5 }));

            cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "3").Click();

            Eventually(() => CenterCalls().Count.Should().BeGreaterThan(6));
        }

        /// <summary>ScrollToItemAsync centers an item of a combobox filled with MudComboBoxItem components again until it stays centered.</summary>
        [Test]
        public async Task ScrollToItemCentersAChildItemAgainUntilItIsStable()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ChildContent, Range(50));
            Open(cut);
            var centerBaseline = CenterCalls().Count;
            var middleBaseline = JsCalls("mudScrollManagerExtended.scrollToMiddle").Count;
            var offsetBaseline = JsCalls("mudScrollManagerExtended.scrollToOffset").Count;

            await cut.InvokeAsync(() => cut.Instance.ScrollToItemAsync(30));

            Eventually(() => CenterCalls(centerBaseline).Count.Should().BeGreaterThanOrEqualTo(3));
            JsCalls("mudScrollManagerExtended.scrollToMiddle", middleBaseline).Should().NotBeEmpty();
            JsCalls("mudScrollManagerExtended.scrollToOffset", offsetBaseline).Should().BeEmpty();
        }

        /// <summary>A newer scroll stops the centering of the older one, so the list does not jump between two items.</summary>
        [Test]
        public async Task ANewerScrollStopsTheCenteringOfAnOlderScroll()
        {
            Context.JSInterop.Setup<int>("mudScrollManagerExtended.centerChild", _ => true).SetResult(12);
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(50), parameters => parameters.Add(x => x.Virtualize, true));
            Open(cut);
            await cut.InvokeAsync(() => cut.Instance.ScrollToItemAsync(10));
            await cut.InvokeAsync(() => cut.Instance.ScrollToItemAsync(20));

            // A call of the older scroll can still be on its way, so only the calls after a short pause count.
            Thread.Sleep(150);
            var later = CenterCalls().Count;
            Eventually(() => CenterCalls(later).Count.Should().BeGreaterThan(2));
            var item20 = _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Trim() == "20").Id;
            CenterCalls(later).Select(x => x.Arguments[1]).Distinct().Should().Equal(item20);
        }

        /// <summary>A modal overlay covers the input, so the selected values are raised above it while the menu is open. Then a click on another chip reaches the chip instead of closing the menu.</summary>
        [TestCase(ValuePresenter.Chip)]
        [TestCase(ValuePresenter.Text)]
        public void SelectedValuesAreRaisedAboveTheModalOverlayWhileOpen(ValuePresenter presenter)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(50),
                parameters => parameters
                    .Add(x => x.Modal, true)
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.InputPresenter, presenter)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 3, 5 }));
            Func<string?> presenterStyle = () => cut.Find("div[style*='flex-basis: content']").GetAttribute("style");
            presenterStyle().Should().NotContain("--mud-zindex-popover");

            Open(cut);

            cut.WaitForAssertion(() => presenterStyle().Should().Contain("z-index").And.Contain("--mud-zindex-popover"));
            _provider.Find("div.mud-overlay").MouseDown();
            cut.WaitForAssertion(() => presenterStyle().Should().NotContain("--mud-zindex-popover"));
        }

        /// <summary>Without a modal overlay nothing covers the input, so the selected values stay where they are.</summary>
        [Test]
        public void SelectedValuesAreNotRaisedWithoutModalOverlay()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(50),
                parameters => parameters
                    .Add(x => x.Modal, false)
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 3, 5 }));

            Open(cut);

            cut.Find("div[style*='flex-basis: content']").GetAttribute("style").Should().NotContain("--mud-zindex-popover");
        }

        /// <summary>
        /// Without a modal overlay, pressing a chip of an open combobox closes the menu (pointerdown) before the click arrives:
        /// the click opens the menu again at the value of that chip.
        /// </summary>
        [Test]
        public async Task ClickingAnotherChipWhileOpenKeepsTheMenuOpen()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(50),
                parameters => parameters
                    .Add(x => x.Modal, false)
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 3, 5 }));
            await cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "3").ClickAsync(new MouseEventArgs());
            _provider.WaitForAssertion(() => _provider.Find("div.mud-popover").ClassList.Should().NotContain("mud-combobox-popover-closed"));
            await Task.Delay(200);

            await cut.Find("div.mud-input-control").PointerDownAsync(new PointerEventArgs());
            await cut.InvokeAsync(() => cut.Instance.HandleOverlayCloseAsync());
            cut.Render();
            await cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "5").ClickAsync(new MouseEventArgs());

            _provider.WaitForAssertion(() =>
            {
                _provider.Find("div.mud-popover").ClassList.Should().NotContain("mud-combobox-popover-closed");
                _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Trim() == "5").ClassList.Should().Contain("mud-combobox-item-hilight");
            });
        }

        /// <summary>
        /// Without a modal overlay, the press on a chip of an open combobox makes the overlay report a close.
        /// The menu must not close in between, whether the pointerdown of the chip or the overlay close arrives first, or the page flashes.
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public async Task PressingAChipWhileOpenNeverClosesTheMenu(bool pointerDownFirst)
        {
            var closed = 0;
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(50),
                parameters => parameters
                    .Add(x => x.Modal, false)
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.OnClose, () => closed++)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 3, 5 }));
            await cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "3").ClickAsync(new MouseEventArgs());
            _provider.WaitForAssertion(() => _provider.Find("div.mud-popover").ClassList.Should().NotContain("mud-combobox-popover-closed"));
            await Task.Delay(200);

            var overlayClose = () => cut.InvokeAsync(() => cut.Instance.HandleOverlayCloseAsync());
            var pointerDown = () => cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "5").PointerDownAsync(new PointerEventArgs());
            if (pointerDownFirst)
            {
                await pointerDown();
                await overlayClose();
            }
            else
            {
                var closing = overlayClose();
                await pointerDown();
                await closing;
            }
            await cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "5").ClickAsync(new MouseEventArgs());

            closed.Should().Be(0);
            _provider.WaitForAssertion(() =>
            {
                _provider.Find("div.mud-popover").ClassList.Should().NotContain("mud-combobox-popover-closed");
                _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Trim() == "5").ClassList.Should().Contain("mud-combobox-item-hilight");
            });
        }

        /// <summary>
        /// Like a chip, pressing a value of the text presenter of an open combobox must not close the menu, for a small and for a virtualized selection.
        /// </summary>
        [TestCase(2, true)]
        [TestCase(2, false)]
        [TestCase(200, true)]
        [TestCase(200, false)]
        public async Task PressingATextValueWhileOpenNeverClosesTheMenu(int selectedCount, bool pointerDownFirst)
        {
            var closed = 0;
            var selected = new HashSet<int?>(Enumerable.Range(1, selectedCount).Select(x => (int?)x));
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(20_000),
                parameters => parameters
                    .Add(x => x.Modal, false)
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.LimitPresenterHeight, true)
                    .Add(x => x.OnClose, () => closed++)
                    .Add(x => x.SelectedValues, selected));
            AngleSharp.Dom.IElement Value(string text) => cut.FindAll("span.mud-combobox-presenter-value").First(x => x.TextContent == text);

            await Value("1").ClickAsync(new MouseEventArgs());
            _provider.WaitForAssertion(() => _provider.Find("div.mud-popover").ClassList.Should().NotContain("mud-combobox-popover-closed"));
            await Task.Delay(200);

            var overlayClose = () => cut.InvokeAsync(() => cut.Instance.HandleOverlayCloseAsync());
            var pointerDown = () => Value("2").PointerDownAsync(new PointerEventArgs());
            if (pointerDownFirst)
            {
                await pointerDown();
                await overlayClose();
            }
            else
            {
                var closing = overlayClose();
                await pointerDown();
                await closing;
            }
            await Value("2").ClickAsync(new MouseEventArgs());

            closed.Should().Be(0);
            _provider.Find("div.mud-popover").ClassList.Should().NotContain("mud-combobox-popover-closed");
        }

        /// <summary>Clicking a value of the text presenter opens the menu at that value, like clicking a chip, for a small and for a virtualized selection.</summary>
        [TestCase(2)]
        [TestCase(200)]
        public void ClickingATextValueOpensTheMenuAtItsValue(int selectedCount)
        {
            var selected = new HashSet<int?>(Enumerable.Range(1, selectedCount).Select(x => (int?)x)) { 15_000 };
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(20_000),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.LimitPresenterHeight, true)
                    .Add(x => x.SelectedValues, selected));

            VisualiserText(cut).Should().StartWith("1, 2");
            cut.FindAll("span.mud-combobox-presenter-value").First(x => x.TextContent == "1").Click();

            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Count.Should().BeGreaterThan(0));
            Eventually(() => JsCalls("mudScrollManagerExtended.scrollToMiddle").Should().NotBeEmpty());
            JsCalls("mudScrollManagerExtended.scrollToOffset").Should().BeEmpty();
        }

        /// <summary>The text values of a combobox filled with MudComboBoxItem components are clickable as well, and show the text of their item.</summary>
        [Test]
        public void ChildItemTextValuesAreClickable()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ChildContent, Range(10),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 3, 1 }));

            cut.FindAll("span.mud-combobox-presenter-value").Select(x => x.TextContent).Should().Equal("3", "1");
            VisualiserText(cut).Should().Be("3, 1");
        }

        /// <summary>Chips and text show the same for a child item: its own text wins over ToStringFunc, which is used when it has none.</summary>
        [TestCase(ValuePresenter.Chip, "button.mud-chip")]
        [TestCase(ValuePresenter.Text, "span.mud-combobox-presenter-value")]
        public void ChildItemTextWinsOverToStringFunc(ValuePresenter presenter, string selector)
        {
            var cut = Context.Render<MudComboBox<int?>>(parameters => parameters
                .Add(x => x.MultiSelection, true)
                .Add(x => x.InputPresenter, presenter)
                .Add(x => x.ToStringFunc, v => $"#{v}")
                .Add(x => x.SelectedValues, new HashSet<int?> { 1, 2 })
                .AddChildContent<MudComboBoxItem<int?>>(item => item.Add(x => x.Value, 1).Add(x => x.Text, "One"))
                .AddChildContent<MudComboBoxItem<int?>>(item => item.Add(x => x.Value, 2)));

            cut.FindAll(selector).Select(x => x.TextContent.Trim()).Should().Equal("One", "#2");
        }

        /// <summary>A large selection is not split in clickable values when it is not virtualized, while a selection of a few dozen values is.</summary>
        [Test]
        public void LargeTextSelectionIsNotSplitWithoutVirtualization()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(2_000),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.SelectedValues, new HashSet<int?>(Enumerable.Range(1, 500).Select(x => (int?)x))));

            cut.FindAll("span.mud-combobox-presenter-value").Should().BeEmpty();
        }

        /// <summary>Selecting all of a few dozen values keeps their texts clickable.</summary>
        [Test]
        public void TextSelectionOfAFewDozenValuesIsClickable()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(100),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.SelectedValues, new HashSet<int?>(Enumerable.Range(1, 51).Select(x => (int?)x))));

            cut.FindAll("span.mud-combobox-presenter-value").Should().HaveCount(51);
        }

        /// <summary>A disabled or read-only combobox is marked, so its values and chips don't react to the mouse (hover) while nothing happens on a click.</summary>
        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(false, false, false)]
        public void DisabledOrReadOnlyComboBoxIsMarkedInactive(bool disabled, bool readOnly, bool inactive)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(10),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Disabled, disabled)
                    .Add(x => x.ReadOnly, readOnly)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 1, 2 }));

            cut.FindAll("div.mud-combobox-inactive").Any().Should().Be(inactive);
        }

        /// <summary>A pointer press only stores a timestamp, so it must not render the combobox.</summary>
        [Test]
        public void PointerDownOnTheControlDoesNotRenderTheComboBox()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(10),
                parameters => parameters.Add(x => x.SelectedValues, new HashSet<int?> { 1 }));
            var renders = cut.RenderCount;

            cut.Find("div.mud-input-control").TriggerEvent("onpointerdown", new PointerEventArgs());

            cut.RenderCount.Should().Be(renders);
        }

        /// <summary>A disabled combobox can't be focused by a click, so the value display of the input isn't a tab stop.</summary>
        [TestCase(true, false)]
        [TestCase(false, true)]
        public void DisabledComboBoxIsNotFocusable(bool disabled, bool focusable)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(10),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Disabled, disabled)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 1, 2 }));

            cut.FindAll("[tabindex='0']").Any().Should().Be(focusable);
        }

        private string StickyHeaderId()
        {
            var id = (string)Context.JSInterop.Invocations.Last(x => x.Identifier == "mudScrollManagerExtended.observeStickyHeader").Arguments[1];
            _provider.FindAll($"div[id='{id}']").Should().ContainSingle();
            return id;
        }

        private List<int> ScrollOffsets() => JsCalls("mudScrollManagerExtended.scrollToOffset")
            .Select(x => Convert.ToInt32(x.Arguments[1]))
            .ToList();

        private List<JSRuntimeInvocation> CenterCalls(int skip = 0) => JsCalls("mudScrollManagerExtended.centerChild", skip);

        private sealed record Product(int Id, string Name);

        /// <summary>A complex object as value works with virtualization, selection, chips and closing a chip.</summary>
        [Test]
        public void ComplexObjectValuesWorkWithVirtualizedMultiSelection()
        {
            var products = Enumerable.Range(1, 20_000).Select(x => new Product(x, $"Product {x}")).ToList();
            var cut = RenderCombo<MudComboBox<Product>, Product>(ItemsMode.ItemCollection, products,
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.ChipCloseable, true)
                    .Add(x => x.ToStringFunc, x => x?.Name)
                    .Add(x => x.SelectedValues, new HashSet<Product> { products[0], products[14_999] }));

            cut.FindAll("button.mud-chip").Select(x => x.TextContent.Trim()).Should().Equal("Product 1", "Product 15000");

            cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "Product 1").Click();
            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Count.Should().BeGreaterThan(0));

            _provider.FindAll("div.mud-combobox-item")[1].Click();
            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().HaveCount(3));

            cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "Product 1").ParentElement!
                .QuerySelector("button.mud-chip-close-button")!.Click();
            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().NotContain(products[0]).And.HaveCount(2));
        }

        /// <summary>A chip that was selected by clicking it is unselected again when the combobox closes.</summary>
        [TestCase(ItemsMode.ChildContent, 3)]
        [TestCase(ItemsMode.ItemCollection, 3)]
        [TestCase(ItemsMode.ItemCollection, 60)]
        public void SelectedChipIsUnselectedWhenTheComboBoxCloses(ItemsMode mode, int selectedCount)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(mode, Range(100),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.LimitPresenterHeight, true)
                    .Add(x => x.SelectedValues, Enumerable.Range(1, selectedCount).Select(x => (int?)x).ToHashSet()));
            var pressed = () => cut.FindAll("button.mud-chip").Where(x => x.GetAttribute("aria-pressed") == "true").ToList();

            cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "2").Click();
            cut.WaitForAssertion(() => pressed().Should().HaveCount(1));

            cut.InvokeAsync(() => cut.Instance.HandleOverlayCloseAsync());

            cut.WaitForAssertion(() => pressed().Should().BeEmpty());
        }

        /// <summary>With LimitPresenterHeight the chips keep their size but lose their vertical margin and use the padding of the input, so the input keeps its default height.</summary>
        [TestCase(3)]
        [TestCase(60)]
        public void LimitPresenterHeightKeepsChipsInTheDefaultInputHeight(int selectedCount)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(100),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.LimitPresenterHeight, true)
                    .Add(x => x.SelectedValues, Enumerable.Range(1, selectedCount).Select(x => (int?)x).ToHashSet()));

            var chips = cut.FindAll("button.mud-chip");

            chips.Should().NotBeEmpty().And.OnlyContain(x => x.GetAttribute("style")!.Contains("margin: 0 4px 0 0") && !x.GetAttribute("style")!.Contains("height"));
            // Variant.Text is raised by 1px, the other variants are lowered by 2px: that much margin moves between the bottom and the top, so the input height is the same.
            cut.Markup.Should().Contain("margin: calc((1lh - 24px) / 2 + -1px) 0 calc((1lh - 24px) / 2 - -1px)");
        }

        /// <summary>With LimitPresenterHeight, the chips of the Filled and Outlined variants are lowered by 2px.</summary>
        [TestCase(Variant.Filled)]
        [TestCase(Variant.Outlined)]
        public void LimitPresenterHeightLowersTheChipsOfOutlinedVariants(Variant variant)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(100),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Variant, variant)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.LimitPresenterHeight, true)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 1, 2, 3 }));

            cut.Markup.Should().Contain("margin: calc((1lh - 24px) / 2 + 2px) 0 calc((1lh - 24px) / 2 - 2px)");
        }

        /// <summary>A single selection has one line of chips, so its chips are offset like a limited presenter, without LimitPresenterHeight.</summary>
        [TestCase(Variant.Text, "-1px", "- -1px")]
        [TestCase(Variant.Filled, "2px", "- 2px")]
        [TestCase(Variant.Outlined, "2px", "- 2px")]
        public void SingleSelectionChipsAreOffsetLikeALimitedPresenter(Variant variant, string top, string bottom)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(100),
                parameters => parameters
                    .Add(x => x.Variant, variant)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.Value, 2));

            cut.Markup.Should().Contain($"margin: calc((1lh - 24px) / 2 + {top}) 0 calc((1lh - 24px) / 2 {bottom})");
        }

        /// <summary>The virtualized text keeps the delimiter between values, also across chunks.</summary>
        [Test]
        public void VirtualizedPresenterTextKeepsTheDelimiter()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(200),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.LimitPresenterHeight, true)
                    .Add(x => x.PresenterMaxHeight, 80)
                    .Add(x => x.SelectedValues, Enumerable.Range(1, 120).Select(x => (int?)x).ToHashSet()));

            var text = string.Concat(cut.FindAll("span.mud-combobox-presenter-chunk").Select(x => x.TextContent));

            text.Should().StartWith("1, 2, 3, ").And.Contain("49, 50, 51, ");
        }

        /// <summary>Closing a chip of the virtualized presenter removes the value from the selection.</summary>
        [Test]
        public void VirtualizedPresenterChipCanBeClosed()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(50),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.ChipCloseable, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.LimitPresenterHeight, true)
                    .Add(x => x.PresenterMaxHeight, 80)
                    .Add(x => x.SelectedValues, Enumerable.Range(1, 60).Select(x => (int?)x).ToHashSet()));

            cut.FindAll("button.mud-chip").First(x => x.TextContent.Trim() == "2")
                .ParentElement!.QuerySelector("button.mud-chip-close-button")!.Click();

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().HaveCount(59).And.NotContain(2));
        }

        /// <summary>A custom multi selection text keeps the single text, even with a max height.</summary>
        [Test]
        public void PresenterMaxHeightKeepsCustomMultiSelectionText()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(50),
                parameters => parameters
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.LimitPresenterHeight, true)
                    .Add(x => x.PresenterMaxHeight, 80)
                    .Add(x => x.MultiSelectionTextFunc, values => $"{values.Count} selected")
                    .Add(x => x.SelectedValues, new HashSet<int?> { 1, 2, 3 }));

            VisualiserText(cut).Should().Be("3 selected");
        }

        /// <summary>A single selection that shows its value as a chip is still searchable, through the search box of the popover.</summary>
        [Test]
        public async Task EditableSingleSelectionWithChipPresenterSearchesInThePopover()
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(2_000),
                parameters => parameters
                    .Add(x => x.Editable, true)
                    .Add(x => x.Clearable, true)
                    .Add(x => x.EnableFilter, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.Value, 7)
                    .Add(x => x.PopoverMaxHeight, 300));

            cut.FindAll("button.mud-chip").Should().ContainSingle().Which.TextContent.Trim().Should().Be("7");
            cut.FindAll("input:not([type=hidden])").Should().BeEmpty("the input has no text to type in, the search box is in the popover");
            cut.FindAll("button:not(.mud-chip)").Should().ContainSingle("the clear button stays while the value is shown as a chip");

            Open(cut);
            var searchBox = _provider.Find("input[id$='-autocomplete']");
            searchBox.GetAttribute("value").Should().BeNullOrEmpty();

            await searchBox.InputAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "1999" });

            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Select(x => x.TextContent.Trim()).Should().Equal("1999"));

            await cut.InvokeAsync(() => cut.Instance.HandleOverlayCloseAsync());

            cut.Instance.GetState(x => x.Value).Should().Be(7);
            cut.FindAll("button.mud-chip").Should().ContainSingle().Which.TextContent.Trim().Should().Be("7");
        }

        /// <summary>Selecting an item in single mode does not filter or convert the whole collection.</summary>
        [Test]
        public void SelectingAnItemDoesNotScanTheCollection()
        {
            var conversions = 0;
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(20_000),
                parameters => parameters
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.Editable, true)
                    .Add(x => x.PopoverMaxHeight, 300),
                text: value =>
                {
                    conversions++;
                    return value?.ToString();
                });

            Open(cut);
            conversions = 0;

            _provider.FindAll("div.mud-combobox-item")[2].Click();

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().Be(3));
            conversions.Should().BeLessThan(100);
        }

        /// <summary>Closing after the typed text was erased restores the selected value without converting the whole collection.</summary>
        [Test]
        public void ClosingAfterErasingTextDoesNotScanTheCollection()
        {
            var conversions = 0;
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(20_000),
                parameters => parameters
                    .Add(x => x.Modal, false)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.Editable, true)
                    .Add(x => x.PopoverMaxHeight, 300)
                    .Add(x => x.Value, 3_000),
                text: value =>
                {
                    conversions++;
                    return value?.ToString();
                });

            cut.Find("div.mud-input-control").Click();
            cut.InvokeAsync(() => cut.Instance.HandleInternalValueChanged(string.Empty));
            conversions = 0;

            cut.InvokeAsync(() => cut.Instance.HandleOverlayCloseAsync());

            conversions.Should().BeLessThan(100);
            cut.Instance.GetState(x => x.Value).Should().Be(3_000);
        }

        /// <summary>Toggling a value in multi-selection does not compare against every value of the collection.</summary>
        [Test]
        public void MultiSelectionToggleDoesNotScanTheCollection()
        {
            var comparer = new CountingComparer();
            var cut = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(20_000),
                p => p
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.PopoverMaxHeight, 300)
                    .Add(x => x.Comparer, comparer));

            Open(cut);
            _provider.FindAll("div.mud-combobox-item")[1].Click();
            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(new int?[] { 2 }));

            // The first toggle may build the lookup of the collection, the next ones must not need it again.
            comparer.Calls = 0;
            _provider.FindAll("div.mud-combobox-item")[3].Click();

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(new int?[] { 2, 4 }));
            cut.WaitForAssertion(() => VisualiserText(cut).Should().Be("2, 4"));
            comparer.Calls.Should().BeLessThan(1_000);
        }

        private sealed class CountingComparer : IEqualityComparer<int?>
        {
            public int Calls;

            public bool Equals(int? x, int? y)
            {
                Calls++;
                return x == y;
            }

            public int GetHashCode(int? obj)
            {
                Calls++;
                return obj.GetHashCode();
            }
        }

        /// <summary>The comparer decides which item is selected, even for a different instance.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void RespectsComparer(ItemsMode mode)
        {
            ICollection<TestValue?> items = new List<TestValue?> { new(1, "One"), new(2, "Two"), new(3, "Three") };

            var cut = RenderCombo<MudComboBox<TestValue?>, TestValue?>(mode, items,
                p => p
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.SelectedValues, new HashSet<TestValue?> { new(2, "Different instance") })
                    .Add(x => x.Comparer, new TestValueComparer()),
                text: value => value?.Name);

            Open(cut);

            RenderedItemTexts("div.mud-combobox-item.mud-selected-item").Should().Equal("Two");
        }

        /// <summary>Typing in an editable combobox narrows the eligible items.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void EditableFilterNarrowsItems(ItemsMode mode)
        {
            var cut = RenderCombo<KeyboardTextComboBox, string?>(mode, Words("Apple", "Apricot", "Banana", "Cherry"),
                p => p.Add(x => x.Editable, true));

            Open(cut);
            _provider.FindAll("div.mud-combobox-item:not(.d-none)").Count.Should().Be(4);

            cut.Find("input").Input("ap");
            // ChildContent items are filtered on key up, which the browser reports through the key interceptor.
            cut.InvokeAsync(() => cut.Instance.ReleaseAsync("p"));

            _provider.WaitForAssertion(() => RenderedItemTexts("div.mud-combobox-item:not(.d-none)").Should().Equal("Apple", "Apricot"));
        }

        /// <summary>A longer search is filtered from the previous result, a shorter or different one from the whole collection. Either way the result has to be exact.</summary>
        [Test]
        public void ItemCollectionFilterStaysCorrectWhenTheSearchGrowsShrinksAndChanges()
        {
            var cut = RenderCombo<KeyboardTextComboBox, string?>(ItemsMode.ItemCollection, Words("Apple", "Apricot", "Banana", "Cherry"),
                p => p.Add(x => x.Editable, true));
            Open(cut);

            void Type(string text, params string[] expected)
            {
                cut.Find("input").Input(text);
                _provider.WaitForAssertion(() => RenderedItemTexts("div.mud-combobox-item:not(.d-none)").Should().Equal(expected));
            }

            Type("ap", "Apple", "Apricot");
            Type("app", "Apple");
            Type("ap", "Apple", "Apricot");
            Type("an", "Banana");
            Type("a", "Apple", "Apricot", "Banana");
            Type("zz");
            Type("", "Apple", "Apricot", "Banana", "Cherry");
        }

        /// <summary>The keyboard works on the filtered list, not on a list kept from before the filter changed.</summary>
        [Test]
        public void ArrowDownUsesTheFilteredListAfterTheSearchChanged()
        {
            var cut = RenderCombo<KeyboardTextComboBox, string?>(ItemsMode.ItemCollection, Words("Apple", "Apricot", "Banana", "Cherry"),
                p => p.Add(x => x.Editable, true));
            Open(cut);
            cut.InvokeAsync(() => cut.Instance.ActivateFirstItem());
            cut.InvokeAsync(() => cut.Instance.PressAsync("ArrowDown"));
            _provider.WaitForAssertion(() => RenderedItemTexts("div.mud-combobox-item.mud-combobox-item-hilight").Should().Equal("Apricot"));

            cut.Find("input").Input("ch");
            _provider.WaitForAssertion(() => RenderedItemTexts("div.mud-combobox-item:not(.d-none)").Should().Equal("Cherry"));
            cut.InvokeAsync(() => cut.Instance.PressAsync("ArrowDown"));

            _provider.WaitForAssertion(() => RenderedItemTexts("div.mud-combobox-item.mud-combobox-item-hilight").Should().Equal("Cherry"));
        }

        /// <summary>Moving up from the first item wraps to the last item, and moving down from the last wraps to the first, also when the position is remembered.</summary>
        [Test]
        public void ArrowKeysWrapAroundTheEnds()
        {
            var cut = RenderCombo<KeyboardComboBox, int?>(ItemsMode.ItemCollection, Range(5), parameters => parameters.Add(x => x.WrapKeyboardNavigation, true));
            Open(cut);
            cut.InvokeAsync(() => cut.Instance.ActivateFirstItem());
            _provider.WaitForAssertion(() => RenderedItemTexts("div.mud-combobox-item.mud-combobox-item-hilight").Should().Equal("1"));

            cut.InvokeAsync(() => cut.Instance.PressAsync("ArrowUp"));
            _provider.WaitForAssertion(() => RenderedItemTexts("div.mud-combobox-item.mud-combobox-item-hilight").Should().Equal("5"));

            cut.InvokeAsync(() => cut.Instance.PressAsync("ArrowDown"));
            _provider.WaitForAssertion(() => RenderedItemTexts("div.mud-combobox-item.mud-combobox-item-hilight").Should().Equal("1"));
        }

        /// <summary>The cursor keys stop at the first and the last item, because WrapKeyboardNavigation is off by default.</summary>
        [TestCase(ItemsMode.ChildContent, "ArrowUp", 1)]
        [TestCase(ItemsMode.ItemCollection, "ArrowUp", 1)]
        [TestCase(ItemsMode.ChildContent, "ArrowDown", 5)]
        [TestCase(ItemsMode.ItemCollection, "ArrowDown", 5)]
        public void ArrowKeysStopAtTheEndsWithoutWrap(ItemsMode mode, string key, int expected)
        {
            var cut = RenderCombo<KeyboardComboBox, int?>(mode, Range(5));
            Open(cut);

            cut.InvokeAsync(() => key == "ArrowUp" ? cut.Instance.ActivateFirstItem() : cut.Instance.ActivateLastItem());
            cut.InvokeAsync(() => cut.Instance.PressAsync(key));
            cut.InvokeAsync(() => cut.Instance.PressAsync("Enter"));

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().Be(expected));
        }

        /// <summary>WrapMouseWheel is off by default, and when it is on the list and the limited presenter tell the wheel script.</summary>
        [Test]
        public void WrapMouseWheelIsExposedToTheWheelScript()
        {
            var notWrapping = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(5),
                parameters => parameters.Add(x => x.LimitPresenterHeight, true).Add(x => x.Value, 1));
            notWrapping.Markup.Should().NotContain("data-mud-wheel-wrap");
            _provider.Markup.Should().NotContain("data-mud-wheel-wrap");

            var wrapping = RenderCombo<MudComboBox<int?>, int?>(ItemsMode.ItemCollection, Range(5),
                parameters => parameters.Add(x => x.WrapMouseWheel, true).Add(x => x.LimitPresenterHeight, true).Add(x => x.Value, 1));
            wrapping.FindAll("[data-mud-wheel-step][data-mud-wheel-wrap=true]").Should().ContainSingle();
            _provider.FindAll(".mud-combobox-list[data-mud-wheel-wrap=true]").Should().NotBeEmpty();
        }

        /// <summary>Disabled items get the disabled class.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void DisabledItemsAreDisabled(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(mode, Range(10), disabled: value => value == 2);

            Open(cut);

            RenderedItemTexts("div.mud-combobox-item-disabled").Should().Equal("2");
        }

        /// <summary>ArrowDown moves the active item to the next item.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ArrowDownMovesToNextItem(ItemsMode mode)
        {
            var cut = RenderCombo<KeyboardComboBox, int?>(mode, Range(30));

            Open(cut);

            cut.InvokeAsync(() => cut.Instance.ActivateFirstItem());
            cut.InvokeAsync(() => cut.Instance.PressAsync("ArrowDown"));
            cut.InvokeAsync(() => cut.Instance.PressAsync("Enter"));

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().Be(2));
        }

        /// <summary>Clicking the clear button removes the selected text in multi-selection.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ClearButtonRemovesMultiSelectionText(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar", "Fizz"),
                p => p
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Clearable, true));

            Open(cut);
            _provider.FindAll("div.mud-combobox-item")[0].Click();
            _provider.FindAll("div.mud-combobox-item")[1].Click();
            cut.WaitForAssertion(() => VisualiserText(cut).Should().Be("Foo, Bar"));

            cut.Find("button").MouseDown();

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEmpty());
            VisualiserText(cut).Should().BeNullOrEmpty();
        }

        /// <summary>The clear button is shown in multi-selection once values are selected.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void MultiSelectionClearButtonShownWhenValuesSelectedFromCode(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar", "Fizz"),
                p => p
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Clearable, true)
                    .Add(x => x.SelectedValues, new HashSet<string?> { "Foo", "Bar" }));

            cut.WaitForAssertion(() => cut.FindAll("button").Should().HaveCount(1));

            cut.Find("button").MouseDown();

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEmpty());
            cut.WaitForAssertion(() => cut.FindAll("button").Should().BeEmpty());
        }

        /// <summary>The clear button is hidden in multi-selection when nothing is selected.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void MultiSelectionClearButtonHiddenWhenNothingSelected(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar", "Fizz"),
                p => p
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Clearable, true));

            cut.FindAll("button").Should().BeEmpty();
        }

        /// <summary>The clear button is hidden when the combobox is disabled or read-only.</summary>
        [Test]
        public void ClearButtonIsHiddenWhenDisabledOrReadOnly(
            [Values(ItemsMode.ChildContent, ItemsMode.ItemCollection)] ItemsMode mode,
            [Values] bool multiSelection,
            [Values(nameof(MudComboBox<string>.Disabled), nameof(MudComboBox<string>.ReadOnly), "None")] string state)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar", "Fizz"),
                p => p
                    .Add(x => x.MultiSelection, multiSelection)
                    .Add(x => x.Clearable, true)
                    .Add(x => x.Disabled, state == nameof(MudComboBox<string>.Disabled))
                    .Add(x => x.ReadOnly, state == nameof(MudComboBox<string>.ReadOnly))
                    .Add(x => x.SelectedValues, new HashSet<string?> { "Foo" })
                    .Add(x => x.Value, "Foo"));

            // A value is selected, so the combobox without state shows the button.
            cut.FindAll("button").Any().Should().Be(state == "None");
        }

        /// <summary>After selecting an item in editable multi-selection, switching to single selection and clearing, all items are listed again.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void SwitchingToSingleSelectionAndClearingListsAllItems(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar", "Fizz"),
                p => p
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.Editable, true)
                    .Add(x => x.Clearable, true));

            Open(cut);
            _provider.FindAll("div.mud-combobox-item")[1].Click();
            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(new[] { "Bar" }));

            cut.Render(p => p.Add(x => x.MultiSelection, false));
            cut.Find("input").KeyUp(new KeyboardEventArgs { Key = "Tab" });

            cut.Find("button").MouseDown();
            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().BeNull());

            cut.Find("div.mud-input-control").Click();

            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item:not(.d-none)").Should().HaveCount(3));
        }

        /// <summary>The chips of the selected values show the item texts.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ChipPresenterShowsSelectedValues(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<int?>, int?>(mode, Range(5),
                p => p
                    .Add(x => x.MultiSelection, true)
                    .Add(x => x.InputPresenter, ValuePresenter.Chip)
                    .Add(x => x.SelectedValues, new HashSet<int?> { 4, 2 }),
                text: value => $"No. {value}");

            cut.WaitForAssertion(() => cut.FindAll(".mud-chip").Select(x => x.TextContent.Trim())
                .Should().BeEquivalentTo(["No. 2", "No. 4"]));
        }

        /// <summary>Opening with nothing selected highlights the first item by default.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void OpeningWithoutSelectionHighlightsFirstItem(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar"));

            Open(cut);

            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Should().HaveCount(2));
            _provider.WaitForAssertion(() =>
                RenderedItemTexts("div.mud-combobox-item.mud-combobox-item-hilight").Should().Equal("Foo"));
        }

        /// <summary>Opening with nothing selected highlights no item when HighlightFirstItemOnOpen is false.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void OpeningWithoutSelectionHighlightsNothingWhenDisabled(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar"),
                parameters => parameters.Add(x => x.HighlightFirstItemOnOpen, false));

            Open(cut);

            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Should().HaveCount(2));
            RenderedItemTexts("div.mud-combobox-item.mud-combobox-item-hilight").Should().BeEmpty();
        }

        /// <summary>The first item is highlighted on open in multi selection too, unless HighlightFirstItemOnOpen is false.</summary>
        [TestCase(ItemsMode.ChildContent, true)]
        [TestCase(ItemsMode.ChildContent, false)]
        [TestCase(ItemsMode.ItemCollection, true)]
        [TestCase(ItemsMode.ItemCollection, false)]
        public void HighlightFirstItemOnOpenAppliesToMultiSelection(ItemsMode mode, bool highlight)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar"), parameters =>
            {
                parameters.Add(x => x.MultiSelection, true);
                parameters.Add(x => x.HighlightFirstItemOnOpen, highlight);
            });

            Open(cut);

            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Should().HaveCount(2));
            _provider.WaitForAssertion(() =>
                RenderedItemTexts("div.mud-combobox-item.mud-combobox-item-hilight")
                    .Should().Equal(highlight ? ["Foo"] : []));
        }

        /// <summary>HighlightFirstItemOnOpen has no effect when there is already a selection, even one that is not in the list.</summary>
        [TestCase(ItemsMode.ChildContent, "Bar", false)]
        [TestCase(ItemsMode.ItemCollection, "Bar", false)]
        [TestCase(ItemsMode.ChildContent, "Baz", false)]
        [TestCase(ItemsMode.ItemCollection, "Baz", false)]
        [TestCase(ItemsMode.ChildContent, "Bar", true)]
        [TestCase(ItemsMode.ItemCollection, "Bar", true)]
        [TestCase(ItemsMode.ChildContent, "Baz", true)]
        [TestCase(ItemsMode.ItemCollection, "Baz", true)]
        public void HighlightFirstItemOnOpenIsIgnoredWhenValueIsSelected(ItemsMode mode, string selected, bool multiSelection)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar"), parameters =>
            {
                parameters.Add(x => x.MultiSelection, multiSelection);
                if (multiSelection)
                    parameters.Add(x => x.SelectedValues, new HashSet<string?> { selected });
                else
                    parameters.Add(x => x.Value, selected);
                parameters.Add(x => x.HighlightFirstItemOnOpen, true);
            });

            Open(cut);

            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Should().HaveCount(2));
            // The first item is not highlighted, only the selected item is (when it is in the list).
            RenderedItemTexts("div.mud-combobox-item.mud-combobox-item-hilight").Should().Equal(selected == "Bar" ? ["Bar"] : []);
        }

        /// <summary>Changing HighlightFirstItemOnOpen takes effect the next time the menu opens.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void HighlightFirstItemOnOpenCanBeChangedAtRuntime(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar"),
                parameters => parameters.Add(x => x.HighlightFirstItemOnOpen, false));
            Open(cut);
            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Should().HaveCount(2));
            RenderedItemTexts("div.mud-combobox-item.mud-combobox-item-hilight").Should().BeEmpty();
            cut.InvokeAsync(() => cut.Instance.CloseMenu());

            cut.Render(parameters => parameters.Add(x => x.HighlightFirstItemOnOpen, true));
            cut.InvokeAsync(() => cut.Instance.OpenMenu());

            _provider.WaitForAssertion(() =>
                RenderedItemTexts("div.mud-combobox-item.mud-combobox-item-hilight").Should().Equal("Foo"));
        }

        /// <summary>Selecting another item removes the selected style of the previous item.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void SelectingAnotherItemResetsPreviousSelectedStyle(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar", "Fizz"));

            Open(cut);
            _provider.FindAll("div.mud-combobox-item")[0].Click();
            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().Be("Foo"));
            Open(cut);
            _provider.FindAll("div.mud-combobox-item")[1].Click();

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().Be("Bar"));
            _provider.WaitForAssertion(() => RenderedItemTexts("div.mud-combobox-item.mud-selected-item").Should().Equal("Bar"));
        }

        /// <summary>Turning MultiSelection off keeps only the last selected item styled as selected.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void TurningMultiSelectionOffResetsSelectedStyles(ItemsMode mode)
        {
            var cut = RenderCombo<MudComboBox<string?>, string?>(mode, Words("Foo", "Bar", "Fizz"),
                p => p.Add(x => x.MultiSelection, true));

            Open(cut);
            _provider.FindAll("div.mud-combobox-item")[0].Click();
            _provider.FindAll("div.mud-combobox-item")[1].Click();
            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item.mud-selected-item").Count.Should().Be(2));

            cut.Render(parameters => parameters.Add(x => x.MultiSelection, false));

            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item.mud-selected-item").Count.Should().BeLessThanOrEqualTo(1));
        }

        #endregion

        #region ItemCollection only

        /// <summary>The multi-selection text is built from the collection values, without rendering the items.</summary>
        [TestCase(10)]
        [TestCase(4_000)]
        public void ItemCollection_MultiSelectionTextDoesNotRequireRenderedItems(int itemCount)
        {
            var selectedValues = new HashSet<int?> { 1, itemCount };

            var cut = Context.Render<MudComboBox<int?>>(parameters => parameters
                .Add(x => x.ItemCollection, Range(itemCount))
                .Add(x => x.Virtualize, true)
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectedValues, selectedValues));

            cut.Instance.Items.Count.Should().BeLessThanOrEqualTo(itemCount);
            cut.Instance.SelectedValues.Should().BeEquivalentTo(selectedValues);
            cut.WaitForAssertion(() => VisualiserText(cut).Should().Be($"1, {itemCount}"));
        }

        /// <summary>The single-selection text is built from the collection value, without rendering the items.</summary>
        [Test]
        public void ItemCollection_SingleSelectionTextDoesNotRequireRenderedItems()
        {
            var cut = Context.Render<MudComboBox<int?>>(parameters => parameters
                .Add(x => x.ItemCollection, Range(4_000))
                .Add(x => x.Virtualize, true)
                .Add(x => x.Value, 3_999));

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Text).Should().Be("3999"));
            cut.Instance.Items.Count.Should().BeLessThan(4_000);
        }

        /// <summary>Opening a virtualized combobox renders only a window of a large collection.</summary>
        [Test]
        public void VirtualizedItemCollection_RendersOnlyAWindowOfItems()
        {
            var cut = Context.Render<MudComboBox<int?>>(parameters => parameters
                .Add(x => x.ItemCollection, Range(4_000))
                .Add(x => x.Virtualize, true));

            Open(cut);

            cut.Instance.Items.Count.Should().BeLessThan(4_000);
            _provider.FindAll("div.mud-combobox-item").Count.Should().BeLessThan(4_000);
        }

        /// <summary>Without Virtualize, every item of the collection is rendered.</summary>
        [Test]
        public void NonVirtualizedItemCollection_RendersAllItems()
        {
            var cut = Context.Render<MudComboBox<int?>>(parameters => parameters
                .Add(x => x.ItemCollection, Range(50))
                .Add(x => x.Virtualize, false));

            Open(cut);

            cut.Instance.Items.Count.Should().Be(50);
        }

        /// <summary>Opening a collection combobox never calls the core page-level scroll, which would scroll the document to the top.</summary>
        [Test]
        public void ItemCollection_OpeningDoesNotScrollThePage()
        {
            var cut = Context.Render<MudComboBox<int?>>(parameters => parameters
                .Add(x => x.ItemCollection, Range(4_000))
                .Add(x => x.Virtualize, true));

            Open(cut);

            Context.JSInterop.Invocations.Select(x => x.Identifier).Should().NotContain("mudScrollManager.scrollTo");
        }

        /// <summary>Clicking a rendered item of a virtualized collection selects its value.</summary>
        [Test]
        public void VirtualizedItemCollection_ClickSelectsValue()
        {
            var cut = Context.Render<MudComboBox<int?>>(parameters => parameters
                .Add(x => x.ItemCollection, Range(4_000))
                .Add(x => x.Virtualize, true));

            Open(cut);
            _provider.FindAll("div.mud-combobox-item")[4].Click();

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().Be(5));
        }

        /// <summary>Changing SelectedValues from outside updates the text without rendering the items.</summary>
        [Test]
        public void ItemCollection_ChangedSelectedValuesUpdateText()
        {
            var items = Range(4_000);

            var cut = Context.Render<MudComboBox<int?>>(parameters => parameters
                .Add(x => x.ItemCollection, items)
                .Add(x => x.Virtualize, true)
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectedValues, new HashSet<int?> { 17 }));

            cut.WaitForAssertion(() => VisualiserText(cut).Should().Be("17"));

            cut.Render(parameters => parameters
                .Add(x => x.ItemCollection, items)
                .Add(x => x.Virtualize, true)
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectedValues, new HashSet<int?> { 3_999 }));

            cut.WaitForAssertion(() => VisualiserText(cut).Should().Be("3999"));
            cut.Instance.Items.Count.Should().BeLessThan(4_000);
        }

        /// <summary>Activating the last item and pressing Enter selects the last value, although it is not rendered.</summary>
        [Test]
        public void ItemCollection_KeyboardNavigationWorksWithoutAllItemsRendered()
        {
            var cut = Context.Render<KeyboardComboBox>(parameters => parameters
                .Add(x => x.ItemCollection, Range(4_000))
                .Add(x => x.Virtualize, true));

            Open(cut);

            cut.InvokeAsync(() => cut.Instance.ActivateLastItem());
            cut.InvokeAsync(() => cut.Instance.PressAsync("Enter"));

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().Be(4_000));
            cut.Instance.GetState(x => x.Text).Should().Be("4000");
        }

        /// <summary>ArrowDown moves the active item to the next value of a virtualized collection.</summary>
        [Test]
        public void VirtualizedItemCollection_ArrowDownMovesToNextValue()
        {
            var cut = Context.Render<KeyboardComboBox>(parameters => parameters
                .Add(x => x.ItemCollection, Range(4_000))
                .Add(x => x.Virtualize, true));

            Open(cut);

            cut.InvokeAsync(() => cut.Instance.ActivateFirstItem());
            cut.InvokeAsync(() => cut.Instance.PressAsync("ArrowDown"));
            cut.InvokeAsync(() => cut.Instance.PressAsync("Enter"));

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().Be(2));
        }

        /// <summary>With the search in the popover, the arrow keys only reach the combobox through the search box. Pressing select all or an item moves the focus away, so the search box takes it back. Otherwise the keys only scroll the list.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void PressingInThePopoverGivesTheFocusBackToTheSearchBox(bool selectAllRow)
        {
            var cut = Context.Render<KeyboardComboBox>(parameters => parameters
                .Add(x => x.ItemCollection, Range(4_000))
                .Add(x => x.Virtualize, true)
                .Add(x => x.Editable, true)
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectAll, true));
            Open(cut);
            // Opening focuses the search box (focusAndSelect), so that call gives us its element reference.
            Func<IEnumerable<Microsoft.AspNetCore.Components.ElementReference>> focusTargets = () => Context.JSInterop.Invocations
                .Where(x => x.Identifier.Contains("focus", StringComparison.OrdinalIgnoreCase))
                .SelectMany(x => x.Arguments.OfType<Microsoft.AspNetCore.Components.ElementReference>());
            cut.WaitForAssertion(() => focusTargets().Should().NotBeEmpty());
            var searchBoxId = focusTargets().Last().Id;
            Func<int> searchBoxFocusCalls = () => focusTargets().Count(r => r.Id == searchBoxId);
            var before = searchBoxFocusCalls();
            if (selectAllRow)
                _provider.Find($"#{StickyHeaderId()} .mud-typography").Click();
            else
                _provider.FindAll("div.mud-combobox-item")[0].Click();

            cut.WaitForAssertion(() => searchBoxFocusCalls().Should().BeGreaterThan(before));
        }


        #endregion

        public sealed class KeyboardComboBox : MudComboBox<int?>
        {
            public Task PressAsync(string key) => HandleKeyDownAsync(new KeyboardEventArgs { Key = key });
        }

        public sealed class KeyboardTextComboBox : MudComboBox<string?>
        {
            public Task PressAsync(string key) => HandleKeyDownAsync(new KeyboardEventArgs { Key = key });
            public Task ReleaseAsync(string key) => HandleKeyUpAsync(new KeyboardEventArgs { Key = key });
        }

        public sealed record TestValue(int Id, string Name);

        private sealed class TestValueComparer : IEqualityComparer<TestValue?>
        {
            public bool Equals(TestValue? x, TestValue? y) => x?.Id == y?.Id;

            public int GetHashCode(TestValue? obj) => obj?.Id.GetHashCode() ?? 0;
        }
    }
}
