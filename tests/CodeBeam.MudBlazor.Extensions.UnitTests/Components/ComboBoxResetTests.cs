using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudExtensions;

namespace MudExtensions.UnitTests.Components
{
    [TestFixture]
    public class ComboBoxResetTests : BunitTest
    {
        private static readonly string[] States = Enumerable.Range(1, 30).Select(x => $"State {x}").ToArray();

        private string? _value;
        private IEnumerable<string>? _values;
        private bool _multi;

        private void Apply(IRenderedComponent<MudComboBox<string>> cut)
        {
            cut.Render(p => p
                .Add(x => x.ItemCollection, States)
                .Add(x => x.MultiSelection, _multi)
                .Add(x => x.Value, _value)
                .Add(x => x.ValueChanged, EventCallback.Factory.Create<string?>(this, v => _value = v))
                .Add(x => x.SelectedValues, _values!)
                .Add(x => x.SelectedValuesChanged, EventCallback.Factory.Create<IEnumerable<string?>?>(this, v => _values = v!)));
        }

        private void Reset(IRenderedComponent<MudComboBox<string>> cut)
        {
            _multi = true;
            _value = null;
            _values = States.Take(15).ToList();
            Apply(cut);
            Apply(cut);
        }

        /// <summary>Turning multi-selection off and resetting the host to its defaults restores the selection, also the second time.</summary>
        [Test]
        public void ResettingAfterTurningMultiSelectionOffRestoresTheSelection()
        {
            Context.Render<MudPopoverProvider>();
            var cut = Context.Render<MudComboBox<string>>();
            Reset(cut);
            cut.Instance.SelectedValues.Should().HaveCount(15);

            _multi = false;
            Apply(cut);
            Apply(cut);

            Reset(cut);
            cut.Instance.SelectedValues.Should().HaveCount(15);
            _values.Should().HaveCount(15);

            _multi = false;
            Apply(cut);
            Apply(cut);

            Reset(cut);
            cut.Instance.SelectedValues.Should().HaveCount(15);
            _values.Should().HaveCount(15);
        }
    }
}
