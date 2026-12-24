#pragma warning disable NUnit1032 // The rendered provider is disposed together with the bUnit context.

using AwesomeAssertions;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using MudBlazor.Extensions;
using MudExtensions.UnitTests.Extensions;

namespace MudExtensions.UnitTests.Components
{
    /// <summary>Tests of GroupBy, the grouping of the ItemCollection items.</summary>
    [TestFixture]
    public class ComboBoxGroupCollectionTests : BunitTest
    {
        private IRenderedComponent<MudPopoverProvider> _provider = null!;

        // Not in group order on purpose: the items of a group are shown together.
        private static readonly string?[] Collection = ["apple", "carrot", "banana", "plain"];

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            _provider = Context.Render<MudPopoverProvider>();
        }

        private static string? GroupOf(string? value) => value switch
        {
            "apple" or "banana" => "Fruits",
            "carrot" => "Vegetables",
            _ => null
        };

        private IRenderedComponent<KeyboardComboBox> Render(bool virtualize, Action<ComponentParameterCollectionBuilder<KeyboardComboBox>>? configure = null)
        {
            return Context.Render<KeyboardComboBox>(parameters =>
            {
                parameters.Add(x => x.ItemCollection, Collection);
                parameters.Add(x => x.GroupBy, GroupOf);
                parameters.Add(x => x.Virtualize, virtualize);
                configure?.Invoke(parameters);
            });
        }

        private void Open(IRenderedComponent<KeyboardComboBox> cut)
        {
            cut.Find("div.mud-input-control").Click();
            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Count.Should().BeGreaterThan(0));
        }

        // The headers and items in the order they are rendered.
        private List<string> Rows() =>
            [.. _provider.FindAll("div.mud-list-subheader-extended, div.mud-combobox-item").Select(x => x.TextContent.Trim())];

        /// <summary>The items are shown by group, each group under its header. Items without a group have no header.</summary>
        [Test]
        public void ShouldRenderGroupHeadersAndOrderItemsByGroup([Values] bool virtualize)
        {
            var cut = Render(virtualize);

            Open(cut);

            Rows().Should().Equal("Fruits", "apple", "banana", "Vegetables", "carrot", "plain");
        }

        /// <summary>A group header is hidden while the filter matches none of its items.</summary>
        [Test]
        public async Task ShouldHideHeaderWithoutEligibleItems([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.Editable, true).Add(x => x.EnableFilter, true));
            Open(cut);

            await cut.InvokeAsync(() => cut.Instance.HandleInternalValueChanged("carrot"));
            await cut.InvokeAsync(() => cut.Instance.ForceRenderItems());

            _provider.WaitForAssertion(() => Rows().Should().Equal("Vegetables", "carrot"));

            await cut.InvokeAsync(() => cut.Instance.HandleInternalValueChanged(string.Empty));
            await cut.InvokeAsync(() => cut.Instance.ForceRenderItems());

            _provider.WaitForAssertion(() => Rows().Should().Equal("Fruits", "apple", "banana", "Vegetables", "carrot", "plain"));
        }

        /// <summary>Clicking an item of a group selects its value.</summary>
        [Test]
        public void ShouldSelectClickedItem([Values] bool virtualize)
        {
            var cut = Render(virtualize);
            Open(cut);

            _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Trim() == "carrot").Click();

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().Be("carrot"));
        }

        /// <summary>The keyboard navigates in the displayed order, not in the collection order.</summary>
        [Test]
        public void ArrowDownShouldFollowGroupOrder([Values] bool virtualize)
        {
            var cut = Render(virtualize);
            Open(cut);

            cut.InvokeAsync(() => cut.Instance.ActivateFirstItem());
            cut.InvokeAsync(() => cut.Instance.PressAsync("ArrowDown"));
            cut.InvokeAsync(() => cut.Instance.PressAsync("Enter"));

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().Be("banana"));
        }

        /// <summary>A header is only a row of the list, so it is not part of the selection.</summary>
        [Test]
        public void SelectAllShouldSelectItemsOnly()
        {
            var cut = Render(false, p => p.Add(x => x.MultiSelection, true));

            cut.InvokeAsync(() => cut.Instance.SelectAllAsync());

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(Collection));
        }

        private IElement HeaderCheckbox(string header) =>
            _provider.FindAll("div.mud-list-subheader-extended")
                .First(x => x.TextContent.Trim() == header)
                .QuerySelector("input[type=checkbox]")!;

        /// <summary>Items under a header are indented, items without a group are not.</summary>
        [Test]
        public void ShouldIndentGroupedItems([Values] bool virtualize)
        {
            var cut = Render(virtualize);

            Open(cut);

            string? Style(string text) => _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Trim() == text).GetAttribute("style");
            Style("apple").Should().Contain("padding-inline-start");
            Style("carrot").Should().Contain("padding-inline-start");
            Style("plain").Should().NotContain("padding-inline-start");
        }

        /// <summary>The sticky search and select all would cover sticky group headers, so the headers stick below them.</summary>
        [Test]
        public void StickyHeaderShouldStickBelowSelectAll([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.MultiSelection, true).Add(x => x.SelectAll, true).Add(x => x.GroupSticky, true));

            Open(cut);

            var style = _provider.Find("div.mud-list-subheader-extended").GetAttribute("style");
            if (virtualize)
            {
                // The rows of a virtualized list are not sticky, the pinned group header is.
                style.Should().NotContain("--mud-combobox-sticky-top");
            }
            else
            {
                style.Should().Contain("top:var(--mud-combobox-sticky-top");
            }
            Context.JSInterop.VerifyInvoke("mudScrollManagerExtended.observeStickyHeader");
        }

        /// <summary>Without a sticky search or select all, a sticky group header sticks at the very top, not 8px above it like the default sticky subheader.</summary>
        [Test]
        public void StickyHeaderShouldNotHaveOffsetWithoutSelectAll([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.MultiSelection, true).Add(x => x.GroupSticky, true));

            Open(cut);

            var style = _provider.Find("div.mud-list-subheader-extended").GetAttribute("style");
            style.Should().NotContain("--mud-combobox-sticky-top").And.Contain("top:0");
        }

        /// <summary>Only a multi selection combobox has checkboxes in the group headers.</summary>
        [Test]
        public void ShouldNotHaveHeaderCheckboxWithoutMultiSelection([Values] bool virtualize)
        {
            var cut = Render(virtualize);

            Open(cut);

            _provider.FindAll("div.mud-list-subheader-extended input[type=checkbox]").Should().BeEmpty();
        }

        /// <summary>With GroupShowCount the select all text shows the number of items, like the group headers.</summary>
        [Test]
        public void SelectAllShouldShowTotalWithGroupShowCount([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.MultiSelection, true).Add(x => x.SelectAll, true).Add(x => x.GroupShowCount, true));

            Open(cut);

            _provider.Markup.Should().Contain("Select all (4)");
        }

        /// <summary>Without GroupShowCount the select all text stays as it is.</summary>
        [Test]
        public void SelectAllShouldNotShowTotalWithoutGroupShowCount([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.MultiSelection, true).Add(x => x.SelectAll, true));

            Open(cut);

            _provider.Markup.Should().Contain("Select all").And.NotContain("Select all (");
        }

        /// <summary>While filtering only the matches are selected, so the select all text shows them out of all the items.</summary>
        [Test]
        public async Task SelectAllShouldShowMatchesOutOfTotalWhileFiltering([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.MultiSelection, true).Add(x => x.SelectAll, true).Add(x => x.GroupShowCount, true).Add(x => x.Editable, true).Add(x => x.EnableFilter, true));
            Open(cut);

            await cut.InvokeAsync(() => cut.Instance.HandleInternalValueChanged("carrot"));
            await cut.InvokeAsync(() => cut.Instance.ForceRenderItems());

            _provider.WaitForAssertion(() => _provider.Markup.Should().Contain("Select all (1/4)"));
        }

        /// <summary>Clicking the header itself, not only its checkbox, toggles the group.</summary>
        [Test]
        public void HeaderClickShouldToggleGroup([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.MultiSelection, true));
            Open(cut);
            var header = () => _provider.FindAll("div.mud-list-subheader-extended").First(x => x.TextContent.Trim() == "Fruits");

            header().Click();
            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(["apple", "banana"]));

            header().Click();
            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEmpty());
        }

        /// <summary>A header without multi selection is not clickable.</summary>
        [Test]
        public void HeaderShouldNotBeClickableWithoutMultiSelection([Values] bool virtualize)
        {
            var cut = Render(virtualize);
            Open(cut);

            var header = _provider.FindAll("div.mud-list-subheader-extended").First();

            header.GetAttribute("style").Should().NotContain("cursor");
            FluentActions.Invoking(() => header.Click()).Should().Throw<Exception>();
            cut.Instance.SelectedValues.Should().BeEmpty();
        }

        /// <summary>The header checkbox selects the items of its group only, a second click unselects them.</summary>
        [Test]
        public void HeaderCheckboxShouldToggleGroup([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.MultiSelection, true));
            Open(cut);
            _provider.FindAll("div.mud-list-subheader-extended input[type=checkbox]").Count.Should().Be(2);

            HeaderCheckbox("Fruits").Change(true);

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(["apple", "banana"]));

            HeaderCheckbox("Fruits").Change(false);

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEmpty());
        }

        /// <summary>A partially selected group shows the indeterminate state, and a click selects the rest. Other groups stay as they are.</summary>
        [Test]
        public void HeaderCheckboxShouldBeIndeterminateAndKeepOtherSelection([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.MultiSelection, true));
            Open(cut);

            HeaderCheckbox("Vegetables").Change(true);
            _provider.FindAll("div.mud-combobox-item").First(x => x.TextContent.Trim() == "apple").Click();
            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(["carrot", "apple"]));

            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-list-subheader-extended")
                .First(x => x.TextContent.Trim() == "Fruits")
                .InnerHtml.Should().Contain("mud-checkbox-null"));

            HeaderCheckbox("Fruits").Change(true);

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(["carrot", "apple", "banana"]));
        }

        /// <summary>Items hidden by the filter are not selected through the header.</summary>
        [Test]
        public async Task HeaderCheckboxShouldRespectFilter([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.MultiSelection, true).Add(x => x.Editable, true).Add(x => x.EnableFilter, true));
            Open(cut);

            await cut.InvokeAsync(() => cut.Instance.HandleInternalValueChanged("apple"));
            await cut.InvokeAsync(() => cut.Instance.ForceRenderItems());
            _provider.WaitForAssertion(() => Rows().Should().Equal("Fruits", "apple"));

            HeaderCheckbox("Fruits").Change(true);

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(["apple"]));
        }

        /// <summary>Disabled items are not selected through the header.</summary>
        [Test]
        public void HeaderCheckboxShouldSkipDisabledItems([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.MultiSelection, true).Add(x => x.ItemDisabledFunc, v => v == "banana"));
            Open(cut);

            HeaderCheckbox("Fruits").Change(true);

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(["apple"]));
        }

        /// <summary>Expandable groups start collapsed, unless they are initially expanded. Items without a group are always shown.</summary>
        [Test]
        public void ExpandableShouldStartWithInitiallyExpanded([Values] bool virtualize, [Values] bool initiallyExpanded)
        {
            var cut = Render(virtualize, p => p.Add(x => x.GroupExpandable, true).Add(x => x.GroupInitiallyExpanded, initiallyExpanded));

            Open(cut);

            if (initiallyExpanded)
                Rows().Should().Equal("Fruits", "apple", "banana", "Vegetables", "carrot", "plain");
            else
                Rows().Should().Equal("Fruits", "Vegetables", "plain");
        }

        /// <summary>Clicking an expandable header expands and collapses its group. The state of other groups is kept.</summary>
        [Test]
        public void ExpandableHeaderClickShouldToggleExpanded([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.GroupExpandable, true));
            Open(cut);
            var header = (string text) => _provider.FindAll("div.mud-list-subheader-extended").First(x => x.TextContent.Trim() == text);

            header("Fruits").Click();
            _provider.WaitForAssertion(() => Rows().Should().Equal("Fruits", "apple", "banana", "Vegetables", "plain"));

            header("Vegetables").Click();
            _provider.WaitForAssertion(() => Rows().Should().Equal("Fruits", "apple", "banana", "Vegetables", "carrot", "plain"));

            header("Fruits").Click();
            _provider.WaitForAssertion(() => Rows().Should().Equal("Fruits", "Vegetables", "carrot", "plain"));
            cut.Instance.SelectedValues.Should().BeEmpty();
        }

        /// <summary>SetGroupExpanded does the same as a click on the header, so a page can keep only one group open.</summary>
        [Test]
        public void SetGroupExpandedShouldExpandAndCollapseGroup([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.GroupExpandable, true).Add(x => x.GroupInitiallyExpanded, true));
            Open(cut);

            cut.InvokeAsync(() =>
            {
                cut.Instance.SetGroupExpanded("Fruits", false);
                cut.Instance.SetGroupExpanded(null, false);
            });
            _provider.WaitForAssertion(() => Rows().Should().Equal("Fruits", "Vegetables", "carrot", "plain"));

            cut.InvokeAsync(() => cut.Instance.SetGroupExpanded("Fruits", true));
            _provider.WaitForAssertion(() => Rows().Should().Equal("Fruits", "apple", "banana", "Vegetables", "carrot", "plain"));
        }

        /// <summary>IsGroupExpanded follows the expanded state of a group, whether it was set by the page or by a click on the header.</summary>
        [Test]
        public void IsGroupExpandedShouldFollowExpandedState([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.GroupExpandable, true));
            Open(cut);
            cut.Instance.IsGroupExpanded("Fruits").Should().BeFalse();
            cut.Instance.IsGroupExpanded("Unknown").Should().BeFalse();
            cut.Instance.IsGroupExpanded(null).Should().BeFalse();

            cut.InvokeAsync(() => cut.Instance.SetGroupExpanded("Fruits", true));
            _provider.WaitForAssertion(() => cut.Instance.IsGroupExpanded("Fruits").Should().BeTrue());
            cut.Instance.IsGroupExpanded("Vegetables").Should().BeFalse();

            cut.InvokeAsync(() => cut.Instance.SetGroupExpanded("Fruits", false));
            _provider.WaitForAssertion(() => cut.Instance.IsGroupExpanded("Fruits").Should().BeFalse());
        }

        /// <summary>Scrolling to an item in a collapsed group, like a click on its chip or text, expands that group and keeps the other groups as they are.</summary>
        [Test]
        public void ScrollToItemShouldExpandCollapsedGroup([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.GroupExpandable, true));
            Open(cut);
            Rows().Should().Equal("Fruits", "Vegetables", "plain");

            cut.InvokeAsync(() => cut.Instance.ScrollToItemAsync("carrot"));

            _provider.WaitForAssertion(() => Rows().Should().Equal("Fruits", "Vegetables", "carrot", "plain"));
        }

        /// <summary>A value in a collapsed group is located by its row index once the group is expanded, and centered from its real position when the row is rendered.</summary>
        [Test]
        public void ScrollToItemInCollapsedGroupScrollsToItsRowAndCentersIt([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.GroupExpandable, true).Add(x => x.ItemSize, 200f));
            Open(cut);
            var offsetBaseline = JsCalls("mudScrollManagerExtended.scrollToOffset").Count;

            cut.InvokeAsync(() => cut.Instance.ScrollToItemAsync("carrot"));

            _provider.WaitForAssertion(() => Rows().Should().Equal("Fruits", "Vegetables", "carrot", "plain"));
            Eventually(() => JsCalls("mudScrollManagerExtended.centerChild").Should().NotBeEmpty());
            // The rows are Fruits (0), Vegetables (1) and carrot (2), so the offset is the estimate for row 2 with the item size.
            var offset = JsCalls("mudScrollManagerExtended.scrollToOffset", offsetBaseline).First();
            Convert.ToInt32(offset.Arguments[1]).Should().Be((int)(2 * 200f - cut.Instance.PopoverMaxHeight / 2d + 200f / 2d));
        }

        /// <summary>A scroll to a value in an expanded group centers the rendered item, without the estimate of an offset.</summary>
        [Test]
        public void ScrollToItemInExpandedGroupCentersTheRenderedItem([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.GroupExpandable, true).Add(x => x.GroupInitiallyExpanded, true));
            Open(cut);
            var middleBaseline = JsCalls("mudScrollManagerExtended.scrollToMiddle").Count;
            var offsetBaseline = JsCalls("mudScrollManagerExtended.scrollToOffset").Count;

            cut.InvokeAsync(() => cut.Instance.ScrollToItemAsync("carrot"));

            Eventually(() => JsCalls("mudScrollManagerExtended.centerChild").Should().NotBeEmpty());
            JsCalls("mudScrollManagerExtended.scrollToMiddle", middleBaseline).Should().NotBeEmpty();
            JsCalls("mudScrollManagerExtended.scrollToOffset", offsetBaseline).Should().BeEmpty();
        }

        /// <summary>A filter shows the groups expanded, and collapses them again when it is removed.</summary>
        [Test]
        public async Task ExpandableShouldExpandWhileFiltering([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.GroupExpandable, true).Add(x => x.Editable, true).Add(x => x.EnableFilter, true));
            Open(cut);

            await cut.InvokeAsync(() => cut.Instance.HandleInternalValueChanged("apple"));
            await cut.InvokeAsync(() => cut.Instance.ForceRenderItems());
            _provider.WaitForAssertion(() => Rows().Should().Equal("Fruits", "apple"));

            await cut.InvokeAsync(() => cut.Instance.HandleInternalValueChanged(string.Empty));
            await cut.InvokeAsync(() => cut.Instance.ForceRenderItems());
            _provider.WaitForAssertion(() => Rows().Should().Equal("Fruits", "Vegetables", "plain"));
        }

        /// <summary>The checkbox of a collapsed group selects the values of the group.</summary>
        [Test]
        public void ExpandableHeaderCheckboxShouldSelectCollapsedGroup([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.GroupExpandable, true).Add(x => x.MultiSelection, true));
            Open(cut);

            HeaderCheckbox("Fruits").Change(true);

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().BeEquivalentTo(["apple", "banana"]));
            Rows().Should().Equal("Fruits", "Vegetables", "plain");
        }

        /// <summary>The keyboard skips the items of a collapsed group.</summary>
        [Test]
        public void ArrowDownShouldSkipCollapsedGroup([Values] bool virtualize)
        {
            var cut = Render(virtualize, p => p.Add(x => x.GroupExpandable, true));
            Open(cut);

            cut.InvokeAsync(() => cut.Instance.ActivateFirstItem());
            cut.InvokeAsync(() => cut.Instance.PressAsync("ArrowDown"));
            cut.InvokeAsync(() => cut.Instance.PressAsync("Enter"));

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().Be("plain"));
        }

        /// <summary>A virtualized list removes the header of a group that is scrolled out of the rendered range. The script reports the group at the top, and its header is pinned, even though its row is not rendered.</summary>
        [Test]
        public async Task StickyHeaderShouldBePinnedForGroupReportedByScript()
        {
            var cut = Render(true, p => p.Add(x => x.GroupSticky, true));
            Open(cut);
            _provider.FindAll("div.mud-combobox-pinned-group").Should().BeEmpty();
            Context.JSInterop.VerifyInvoke("mudScrollManagerExtended.observeGroupPin");

            await cut.InvokeAsync(() => cut.Instance.SetPinnedGroupAsync("Vegetables"));

            var pinned = _provider.WaitForElement("div.mud-combobox-pinned-group");
            pinned.TextContent.Trim().Should().Be("Vegetables");
            pinned.GetAttribute("style").Should().Contain("position: sticky").And.Contain("height: 0");

            await cut.InvokeAsync(() => cut.Instance.SetPinnedGroupAsync(null));

            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-pinned-group").Should().BeEmpty());
        }

        /// <summary>Without virtualization all headers are rendered, so nothing is pinned.</summary>
        [Test]
        public async Task StickyHeaderShouldNotBePinnedWithoutVirtualize()
        {
            var cut = Render(false, p => p.Add(x => x.GroupSticky, true));
            Open(cut);

            await cut.InvokeAsync(() => cut.Instance.SetPinnedGroupAsync("Vegetables"));

            _provider.FindAll("div.mud-combobox-pinned-group").Should().BeEmpty();
            Context.JSInterop.Invocations.Should().NotContain(x => x.Identifier == "mudScrollManagerExtended.observeGroupPin");
        }

        /// <summary>Headers and items tell their group, so the script can find the group at the top of the list.</summary>
        [Test]
        public void RowsShouldTellTheirGroup()
        {
            var cut = Render(true, p => p.Add(x => x.GroupSticky, true));

            Open(cut);

            var groups = _provider.FindAll("div.mud-list-subheader-extended, div.mud-combobox-item").Select(x => x.GetAttribute("data-mud-group"));
            groups.Should().Equal("Fruits", "Fruits", "Fruits", "Vegetables", "Vegetables", string.Empty);
        }

        public sealed class KeyboardComboBox : MudComboBox<string?>
        {
            public Task PressAsync(string key) => HandleKeyDownAsync(new KeyboardEventArgs { Key = key });

            public Task SelectAllAsync() => SelectAllItems();
        }
    }
}
