using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using MudBlazor.Extensions;
using MudExtensions;

#pragma warning disable NUnit1032 // The rendered provider is disposed together with the bUnit context.

namespace MudExtensions.UnitTests.Components
{
    /// <summary>Regression tests for keyboard navigation without enabled items, comparer handling and selection updates.</summary>
    [TestFixture]
    public class ComboBoxRobustnessTests : BunitTest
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
            Action<ComponentParameterCollectionBuilder<MudComboBox<string>>>? configure = null,
            Func<string?, bool>? disabled = null)
        {
            return Context.Render<MudComboBox<string>>(parameters =>
            {
                if (mode == ItemsMode.ItemCollection)
                {
                    parameters.Add(x => x.ItemCollection, Words);
                    if (disabled is not null)
                        parameters.Add(x => x.ItemDisabledFunc, disabled);
                }
                else
                {
                    foreach (var word in Words)
                    {
                        var value = word;
                        parameters.AddChildContent<MudComboBoxItem<string>>(item => item
                            .Add(x => x.Value, value)
                            .Add(x => x.Text, value)
                            .Add(x => x.Disabled, disabled?.Invoke(value) == true));
                    }
                }
                configure?.Invoke(parameters);
            });
        }

        private void Open(IRenderedComponent<MudComboBox<string>> cut)
        {
            cut.Find("div.mud-input-control").Click();
            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Count.Should().Be(Words.Length));
        }

        private static Task PressAsync(IRenderedComponent<MudComboBox<string>> cut, string key, bool alt = false) =>
            cut.InvokeAsync(() => cut.Instance.HandleKeyDownAsync(new KeyboardEventArgs { Key = key, AltKey = alt, Type = "keydown" }));

        private IReadOnlyList<string> SelectedItemTexts() =>
            _provider.FindAll("div.mud-combobox-item.mud-selected-item").Select(x => x.TextContent.Trim()).ToList();

        /// <summary>Navigating with the keyboard while no item is enabled does nothing instead of throwing.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public async Task KeyboardNavigationWithoutEnabledItemsDoesNotThrow(ItemsMode mode)
        {
            var cut = RenderCombo(mode, disabled: _ => true);
            Open(cut);

            foreach (var key in new[] { "ArrowDown", "ArrowUp", "PageDown", "PageUp", "Home", "End" })
                await FluentActions.Awaiting(() => PressAsync(cut, key)).Should().NotThrowAsync(key);

            await FluentActions.Awaiting(() => cut.InvokeAsync(() => cut.Instance.ActivateAdjacentItem(1))).Should().NotThrowAsync();
            await FluentActions.Awaiting(() => cut.InvokeAsync(() => cut.Instance.ActivateAdjacentItem(-1))).Should().NotThrowAsync();
        }

        /// <summary>ArrowDown opens a closed menu, and the next ArrowDown activates an item.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public async Task ArrowDownOpensMenuAndActivatesAnItem(ItemsMode mode)
        {
            var cut = RenderCombo(mode);

            await PressAsync(cut, "ArrowDown");
            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item").Count.Should().Be(Words.Length));

            await PressAsync(cut, "ArrowDown");
            // Declared items show the highlight when the key is released, which the browser reports through the key interceptor.
            await cut.InvokeAsync(() => cut.Instance.HandleKeyUpAsync(new KeyboardEventArgs { Key = "ArrowDown", Type = "keyup" }));
            _provider.WaitForAssertion(() => _provider.FindAll("div.mud-combobox-item.mud-combobox-item-hilight").Should().ContainSingle());
        }

        /// <summary>A value supplied by the host is matched with the comparer, so the equal item shows as selected.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ValueIsMatchedWithTheComparer(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.Value, "banana")
                .Add(x => x.Comparer, StringComparer.OrdinalIgnoreCase));

            Open(cut);

            SelectedItemTexts().Should().Equal("Banana");
        }

        /// <summary>Changing the value later selects the item that the comparer considers equal.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ChangedValueIsMatchedWithTheComparer(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.Value, "apple")
                .Add(x => x.Comparer, StringComparer.OrdinalIgnoreCase));
            Open(cut);

            cut.Render(p => p.Add(x => x.Value, "CHERRY"));

            _provider.WaitForAssertion(() => SelectedItemTexts().Should().Equal("Cherry"));
        }

        /// <summary>Clicking the selected item unselects it when the selected value only equals the item through the comparer.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ToggleSelectionUnselectsWithTheComparer(ItemsMode mode)
        {
            var cut = RenderCombo(mode, p => p
                .Add(x => x.Value, "banana")
                .Add(x => x.ToggleSelection, true)
                .Add(x => x.Comparer, StringComparer.OrdinalIgnoreCase));
            Open(cut);

            _provider.FindAll("div.mud-combobox-item")[1].Click();

            cut.WaitForAssertion(() => cut.Instance.GetState(x => x.Value).Should().BeNull());
        }

        /// <summary>Closing a chip removes the value the comparer considers equal.</summary>
        [TestCase(ItemsMode.ChildContent)]
        [TestCase(ItemsMode.ItemCollection)]
        public void ClosingAChipUsesTheComparer(ItemsMode mode)
        {
            IEnumerable<string?>? selected = null;
            var cut = RenderCombo(mode, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.InputPresenter, ValuePresenter.Chip)
                .Add(x => x.ChipCloseable, true)
                .Add(x => x.Comparer, StringComparer.OrdinalIgnoreCase)
                .Add(x => x.SelectedValues, new HashSet<string?> { "banana", "apple" })
                .Add(x => x.SelectedValuesChanged, EventCallback.Factory.Create<IEnumerable<string?>?>(this, v => selected = v)));

            cut.FindAll(".mud-chip").Count.Should().Be(2);
            cut.FindAll("button.mud-chip-close-button").Count.Should().Be(2);
            cut.FindAll("button.mud-chip-close-button")[0].Click();

            cut.WaitForAssertion(() => cut.Instance.SelectedValues.Should().HaveCount(1));
            selected.Should().HaveCount(1);
        }

        /// <summary>Assigning the same values again, in another order and as another instance, is not a change.</summary>
        [Test]
        public void SameSelectedValuesInAnotherOrderDoNotRaiseSelectedValuesChanged()
        {
            var changes = 0;
            var cut = RenderCombo(ItemsMode.ChildContent, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectedValues, new List<string?> { "Apple", "Banana" })
                .Add(x => x.SelectedValuesChanged, EventCallback.Factory.Create<IEnumerable<string?>?>(this, _ => changes++)));
            var before = changes;

            cut.Render(p => p.Add(x => x.SelectedValues, new List<string?> { "Banana", "Apple", "Apple" }));

            changes.Should().Be(before);
            cut.Instance.SelectedValues.Should().BeEquivalentTo(["Apple", "Banana"]);
        }

        /// <summary>A different selection is a change and is reported.</summary>
        [Test]
        public void DifferentSelectedValuesRaiseSelectedValuesChanged()
        {
            IEnumerable<string?>? selected = null;
            var cut = RenderCombo(ItemsMode.ChildContent, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectedValues, new List<string?> { "Apple" })
                .Add(x => x.SelectedValuesChanged, EventCallback.Factory.Create<IEnumerable<string?>?>(this, v => selected = v)));

            cut.Render(p => p.Add(x => x.SelectedValues, new List<string?> { "Apple", "Cherry" }));

            cut.WaitForAssertion(() => selected.Should().BeEquivalentTo(["Apple", "Cherry"]));
        }

        /// <summary>A multi selection that starts with selected values takes over the first one as value.</summary>
        [Test]
        public void MultiSelectionStartsWithTheSelectedValues()
        {
            var cut = RenderCombo(ItemsMode.ChildContent, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.SelectedValues, new List<string?> { "Banana", "Cherry" }));

            cut.Instance.SelectedValues.Should().BeEquivalentTo(["Banana", "Cherry"]);
            cut.Instance.GetState(x => x.Value).Should().Be("Banana");
        }

        /// <summary>A multi selection without selected values does not touch a value it was given.</summary>
        [Test]
        public void MultiSelectionWithoutSelectedValuesKeepsTheValue()
        {
            var cut = RenderCombo(ItemsMode.ChildContent, p => p
                .Add(x => x.MultiSelection, true)
                .Add(x => x.Value, "Cherry"));

            cut.Instance.SelectedValues.Should().BeEmpty();
            cut.Instance.GetState(x => x.Value).Should().Be("Cherry");
        }

        /// <summary>Items are updated after the value changed, which awaits the updates of all items.</summary>
        [Test]
        public async Task ForceUpdateItemsUpdatesTheSelectedState()
        {
            var cut = RenderCombo(ItemsMode.ChildContent, p => p.Add(x => x.Value, "Apple"));
            Open(cut);
            SelectedItemTexts().Should().Equal("Apple");

            cut.Render(p => p.Add(x => x.Value, "Cherry"));
            await cut.InvokeAsync(() => cut.Instance.ForceUpdateItems());

            SelectedItemTexts().Should().Equal("Cherry");
        }

        // State of a host that binds Value and SelectedValues, like the docs playground.
        private static readonly string[] States = Enumerable.Range(1, 30).Select(x => $"State {x}").ToArray();
        private string? _hostValue;
        private IEnumerable<string>? _hostValues;
        private bool _hostMulti;

        private void ApplyHostState(IRenderedComponent<MudComboBox<string>> cut)
        {
            cut.Render(p => p
                .Add(x => x.ItemCollection, States)
                .Add(x => x.MultiSelection, _hostMulti)
                .Add(x => x.Value, _hostValue)
                .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => _hostValue = v))
                .Add(x => x.SelectedValues, _hostValues!)
                .Add(x => x.SelectedValuesChanged, EventCallback.Factory.Create<IEnumerable<string?>?>(this, v => _hostValues = v!)));
        }

        private void ResetHostState(IRenderedComponent<MudComboBox<string>> cut)
        {
            _hostMulti = true;
            _hostValue = null;
            _hostValues = States.Take(15).ToList();
            ApplyHostState(cut);
            ApplyHostState(cut);
        }

        /// <summary>Turning multi-selection off and resetting the host to its defaults restores the selection, also the second time.</summary>
        [Test]
        public void ResettingAfterTurningMultiSelectionOffRestoresTheSelection()
        {
            var cut = Context.Render<MudComboBox<string>>();
            ResetHostState(cut);
            cut.Instance.SelectedValues.Should().HaveCount(15);

            for (var round = 0; round < 2; round++)
            {
                _hostMulti = false;
                ApplyHostState(cut);
                ApplyHostState(cut);

                ResetHostState(cut);
                cut.Instance.SelectedValues.Should().HaveCount(15);
                _hostValues.Should().HaveCount(15);
            }
        }
    }
}
