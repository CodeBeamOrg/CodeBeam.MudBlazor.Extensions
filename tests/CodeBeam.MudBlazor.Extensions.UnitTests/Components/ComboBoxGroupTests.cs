#pragma warning disable BL0005 // Set parameter outside component

using AwesomeAssertions;
using Bunit;
using MudBlazor;
using MudExtensions.UnitTests.Extensions;
using MudExtensions.UnitTests.TestComponents;

namespace MudExtensions.UnitTests.Components
{
    [TestFixture]
    public class ComboBoxGroupTests : BunitTest
    {
        private static void OpenMenu(IRenderedComponent<ComboBoxGroupTest> comp)
        {
            comp.FindComponent<MudComboBox<string>>().Find("div.mud-input-control").Click();
            comp.WaitForAssertion(() => comp.FindAll("div.mud-combobox-item").Count.Should().Be(3));
        }

        private static List<string> VisibleHeaders(IRenderedComponent<ComboBoxGroupTest> comp) =>
            comp.FindAll("div.mud-list-subheader-extended")
                .Where(x => !x.ClassList.Contains("d-none"))
                .Select(x => x.TextContent.Trim())
                .ToList();

        [Test]
        public void ComboBoxGroup_ShouldRenderHeadersAndItems()
        {
            var comp = Context.Render<ComboBoxGroupTest>();

            OpenMenu(comp);

            VisibleHeaders(comp).Should().Equal("Fruits", "Vegetables");
        }

        [Test]
        public async Task ComboBoxGroup_ShouldHideHeaderWithoutEligibleItems()
        {
            var comp = Context.Render<ComboBoxGroupTest>();
            OpenMenu(comp);

            var combobox = comp.FindComponent<MudComboBox<string>>();
            await comp.InvokeAsync(() => combobox.Instance.HandleInternalValueChanged("carrot"));
            await comp.InvokeAsync(() => combobox.Instance.ForceRenderItems());

            comp.WaitForAssertion(() => VisibleHeaders(comp).Should().Equal("Vegetables"));

            await comp.InvokeAsync(() => combobox.Instance.HandleInternalValueChanged(string.Empty));
            await comp.InvokeAsync(() => combobox.Instance.ForceRenderItems());

            comp.WaitForAssertion(() => VisibleHeaders(comp).Should().Equal("Fruits", "Vegetables"));
        }

        private static AngleSharp.Dom.IElement HeaderCheckbox(IRenderedComponent<ComboBoxGroupMultiTest> comp, string header) =>
            comp.FindAll("div.mud-list-subheader-extended")
                .First(x => x.TextContent.Trim() == header)
                .QuerySelector("input[type=checkbox]")!;

        private IRenderedComponent<ComboBoxGroupMultiTest> RenderMulti(out MudComboBox<string> combobox)
        {
            var comp = Context.Render<ComboBoxGroupMultiTest>();
            combobox = comp.FindComponent<MudComboBox<string>>().Instance;
            comp.FindComponent<MudComboBox<string>>().Find("div.mud-input-control").Click();
            comp.WaitForAssertion(() => comp.FindAll("div.mud-combobox-item").Count.Should().Be(4));
            return comp;
        }

        /// <summary>Items of a declared group are indented under the header.</summary>
        [Test]
        public void ComboBoxGroup_ShouldIndentItems()
        {
            var comp = Context.Render<ComboBoxGroupTest>();

            OpenMenu(comp);

            comp.FindAll("div.mud-combobox-item").Should().OnlyContain(x => (x.GetAttribute("style") ?? "").Contains("padding-inline-start"));
        }

        /// <summary>The header with a checkbox is limited to the item height, which the list provides for the density.</summary>
        [Test]
        public void ComboBoxGroup_HeaderShouldNotBeTallerThanItem()
        {
            var comp = RenderMulti(out _);

            comp.Find("div.mud-combobox-list").ClassList.Should().Contain("mud-combobox-list-standard");
            foreach (var header in comp.FindAll("div.mud-list-subheader-extended"))
            {
                header.ClassList.Should().Contain("mud-combobox-item-group-header");
                var style = header.GetAttribute("style");
                style.Should().NotContain("48px");
                style.Should().Contain("padding-top:0");
                style.Should().Contain("padding-bottom:0");
            }
        }

        /// <summary>Only a multi selection combobox has checkboxes in the group headers.</summary>
        [Test]
        public void ComboBoxGroup_ShouldNotHaveHeaderCheckboxWithoutMultiSelection()
        {
            var comp = Context.Render<ComboBoxGroupTest>();

            OpenMenu(comp);

            comp.FindAll("div.mud-list-subheader-extended input[type=checkbox]").Should().BeEmpty();
        }

        /// <summary>Clicking the header itself, not only its checkbox, toggles the group.</summary>
        [Test]
        public void ComboBoxGroup_HeaderClickShouldToggleGroup()
        {
            var comp = RenderMulti(out var combobox);
            var header = () => comp.FindAll("div.mud-list-subheader-extended").First(x => x.TextContent.Trim() == "Fruits");

            header().Click();
            comp.WaitForAssertion(() => combobox.SelectedValues.Should().BeEquivalentTo(["apple", "banana"]));

            header().Click();
            comp.WaitForAssertion(() => combobox.SelectedValues.Should().BeEmpty());
        }

        /// <summary>The header checkbox selects the enabled items of its group only, a second click unselects them.</summary>
        [Test]
        public void ComboBoxGroup_HeaderCheckboxShouldToggleGroup()
        {
            var comp = RenderMulti(out var combobox);
            comp.FindAll("div.mud-list-subheader-extended input[type=checkbox]").Count.Should().Be(2);

            HeaderCheckbox(comp, "Fruits").Change(true);

            comp.WaitForAssertion(() => combobox.SelectedValues.Should().BeEquivalentTo(["apple", "banana"]));

            HeaderCheckbox(comp, "Fruits").Change(false);

            comp.WaitForAssertion(() => combobox.SelectedValues.Should().BeEmpty());
        }

        /// <summary>A group with some of its items selected shows the indeterminate state, and a click selects the rest.</summary>
        [Test]
        public void ComboBoxGroup_HeaderCheckboxShouldBeIndeterminateWhenPartiallySelected()
        {
            var comp = RenderMulti(out var combobox);

            comp.FindAll("div.mud-combobox-item").First(x => x.TextContent.Trim() == "apple").Click();
            comp.WaitForAssertion(() => combobox.SelectedValues.Should().BeEquivalentTo(["apple"]));

            comp.WaitForAssertion(() => comp.FindAll("div.mud-list-subheader-extended")
                .First(x => x.TextContent.Trim() == "Fruits")
                .InnerHtml.Should().Contain("mud-checkbox-null"));

            HeaderCheckbox(comp, "Fruits").Change(true);
            comp.WaitForAssertion(() => combobox.SelectedValues.Should().BeEquivalentTo(["apple", "banana"]));
        }

        /// <summary>The selection of other groups is kept.</summary>
        [Test]
        public void ComboBoxGroup_HeaderCheckboxShouldKeepOtherSelection()
        {
            var comp = RenderMulti(out var combobox);

            HeaderCheckbox(comp, "Vegetables").Change(true);
            comp.WaitForAssertion(() => combobox.SelectedValues.Should().BeEquivalentTo(["carrot"]));

            HeaderCheckbox(comp, "Fruits").Change(true);
            comp.WaitForAssertion(() => combobox.SelectedValues.Should().BeEquivalentTo(["carrot", "apple", "banana"]));

            HeaderCheckbox(comp, "Fruits").Change(false);
            comp.WaitForAssertion(() => combobox.SelectedValues.Should().BeEquivalentTo(["carrot"]));
        }

        /// <summary>Items hidden by the filter are not selected through the header.</summary>
        [Test]
        public async Task ComboBoxGroup_HeaderCheckboxShouldRespectFilter()
        {
            var comp = RenderMulti(out var combobox);

            await comp.InvokeAsync(() => combobox.HandleInternalValueChanged("apple"));
            await comp.InvokeAsync(() => combobox.ForceRenderItems());
            comp.WaitForAssertion(() => comp.FindAll("div.mud-list-subheader-extended").Count(x => !x.ClassList.Contains("d-none")).Should().Be(1));

            HeaderCheckbox(comp, "Fruits").Change(true);

            comp.WaitForAssertion(() => combobox.SelectedValues.Should().BeEquivalentTo(["apple"]));
        }

        private IRenderedComponent<ComboBoxGroupExpandableTest> RenderExpandable(bool initiallyExpanded, out MudComboBox<string> combobox)
        {
            var comp = Context.Render<ComboBoxGroupExpandableTest>(p => p.Add(x => x.InitiallyExpanded, initiallyExpanded));
            combobox = comp.FindComponent<MudComboBox<string>>().Instance;
            comp.FindComponent<MudComboBox<string>>().Find("div.mud-input-control").Click();
            comp.WaitForAssertion(() => comp.FindAll("div.mud-combobox-item").Count.Should().Be(3));
            return comp;
        }

        private static AngleSharp.Dom.IElement ExpandableHeader(IRenderedComponent<ComboBoxGroupExpandableTest> comp, string header) =>
            comp.FindAll("div.mud-list-subheader-extended").First(x => x.TextContent.Trim() == header);

        // The items of an expandable group are in the element after its header.
        private static bool IsCollapsed(IRenderedComponent<ComboBoxGroupExpandableTest> comp, string header) =>
            ExpandableHeader(comp, header).NextElementSibling!.ClassList.Contains("d-none");

        /// <summary>An expandable group starts collapsed, unless it is initially expanded.</summary>
        [Test]
        public void ComboBoxGroup_ExpandableShouldStartWithInitiallyExpanded([Values] bool initiallyExpanded)
        {
            var comp = RenderExpandable(initiallyExpanded, out _);

            IsCollapsed(comp, "Fruits").Should().Be(!initiallyExpanded);
            IsCollapsed(comp, "Vegetables").Should().BeFalse();
            ExpandableHeader(comp, "Fruits").ClassList.Should().Contain("mud-combobox-item-group-header-expandable");
        }

        /// <summary>Clicking the header of an expandable group collapses and expands it, without selecting the group.</summary>
        [Test]
        public void ComboBoxGroup_ExpandableHeaderClickShouldToggleExpanded()
        {
            var comp = RenderExpandable(false, out var combobox);

            ExpandableHeader(comp, "Fruits").Click();
            comp.WaitForAssertion(() => IsCollapsed(comp, "Fruits").Should().BeFalse());

            ExpandableHeader(comp, "Fruits").Click();
            comp.WaitForAssertion(() => IsCollapsed(comp, "Fruits").Should().BeTrue());
            combobox.SelectedValues.Should().BeEmpty();
        }

        /// <summary>The checkbox of a collapsed expandable group still selects the group.</summary>
        [Test]
        public void ComboBoxGroup_ExpandableHeaderCheckboxShouldSelectCollapsedGroup()
        {
            var comp = RenderExpandable(false, out var combobox);

            ExpandableHeader(comp, "Fruits").QuerySelector("input[type=checkbox]")!.Change(true);

            comp.WaitForAssertion(() => combobox.SelectedValues.Should().BeEquivalentTo(["apple", "banana"]));
            IsCollapsed(comp, "Fruits").Should().BeTrue();
        }

        /// <summary>A filter shows the groups expanded, so the matches are visible.</summary>
        [Test]
        public async Task ComboBoxGroup_ExpandableShouldExpandWhileFiltering()
        {
            var comp = RenderExpandable(false, out var combobox);

            await comp.InvokeAsync(() => combobox.HandleInternalValueChanged("apple"));
            await comp.InvokeAsync(() => combobox.ForceRenderItems());

            comp.WaitForAssertion(() => IsCollapsed(comp, "Fruits").Should().BeFalse());
        }

        /// <summary>The items of a collapsed group are skipped by the keyboard.</summary>
        [Test]
        public void ComboBoxGroup_ExpandableShouldSkipCollapsedItemsForNavigation()
        {
            var comp = RenderExpandable(false, out var combobox);

            combobox.GetEnabledAndEligibleItems().Select(x => x.Value).Should().Equal("carrot");
        }
    }
}
