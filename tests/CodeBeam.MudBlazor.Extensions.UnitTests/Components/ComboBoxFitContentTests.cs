using AwesomeAssertions;
using Bunit;
using MudBlazor;

namespace MudExtensions.UnitTests.Components
{
    [TestFixture]
    public class ComboBoxFitContentTests : BunitTest
    {
        private static readonly string[] Words = ["Foo", "Fizz Buzz Longest", "Bar"];

        private IRenderedComponent<MudPopoverProvider> _provider = null!;

        private IRenderedComponent<MudComboBox<string>> RenderCombo(ItemsMode mode, Action<ComponentParameterCollectionBuilder<MudComboBox<string>>>? configure = null)
        {
            _provider = Context.Render<MudPopoverProvider>();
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
                        parameters.AddChildContent<MudComboBoxItem<string>>(item => item.Add(x => x.Value, value).Add(x => x.Text, value));
                    }
                }
                configure?.Invoke(parameters);
            });
        }

        /// <summary>The items of a child content render after the combobox, which must then fit them without any other render.</summary>
        [Test]
        public void FitContentFitsMudComboBoxItemsRightAfterTheFirstRender()
        {
            var cut = RenderCombo(ItemsMode.ChildContent, parameters => parameters.Add(x => x.FitContent, true));

            cut.Find(".mud-select-filler").TextContent.Should().Contain("Fizz Buzz Longest");
        }

        /// <summary>Switching FitContent on later fits the child items too.</summary>
        [TestCase(ItemsMode.ItemCollection)]
        [TestCase(ItemsMode.ChildContent)]
        public void FitContentCanBeSwitchedOnLater(ItemsMode mode)
        {
            var cut = RenderCombo(mode);
            cut.FindAll(".mud-select-filler").Should().BeEmpty();

            cut.Render(parameters => parameters.Add(x => x.FitContent, true));

            cut.Find(".mud-select-filler").TextContent.Should().Contain("Fizz Buzz Longest");
            cut.Find(".mud-select-extended").ClassList.Should().Contain("mud-width-content");
        }

        /// <summary>The filler measures the text an item displays, not its value.</summary>
        [Test]
        public void FitContentUsesTheDisplayedTextOfChildItems()
        {
            using var provider = Context.Render<MudPopoverProvider>();
            var cut = Context.Render<MudComboBox<string>>(parameters => parameters
                .Add(x => x.FitContent, true)
                .AddChildContent<MudComboBoxItem<string>>(item => item.Add(x => x.Value, "a").Add(x => x.Text, "A text that is displayed"))
                .AddChildContent<MudComboBoxItem<string>>(item => item.Add(x => x.Value, "a much longer value").Add(x => x.Text, "Short")));

            cut.Find(".mud-select-filler").TextContent.Should().Contain("A text that is displayed");
        }

        /// <summary>By default the width is not fitted to the items.</summary>
        [Test]
        public void FitContentIsOffByDefault()
        {
            var cut = RenderCombo(ItemsMode.ItemCollection);

            cut.FindAll(".mud-width-content").Should().BeEmpty();
            cut.FindAll(".mud-select-filler").Should().BeEmpty();
        }

        /// <summary>The combobox gets the content width and an invisible filler with the text of the longest item.</summary>
        [TestCase(ItemsMode.ItemCollection)]
        [TestCase(ItemsMode.ChildContent)]
        public void FitContentRendersTheLongestItemInAFiller(ItemsMode mode)
        {
            var cut = RenderCombo(mode, parameters => parameters.Add(x => x.FitContent, true));

            cut.WaitForAssertion(() => cut.Find(".mud-select-filler").TextContent.Should().Contain("Fizz Buzz Longest"));
            cut.Find(".mud-select-extended").ClassList.Should().Contain("mud-width-content");
            cut.Find(".mud-select-filler").ClassList.Should().Contain("invisible");
        }

        /// <summary>FullWidth wins over FitContent, so the width class is not applied.</summary>
        [Test]
        public void FitContentIsIgnoredWithFullWidth()
        {
            var cut = RenderCombo(ItemsMode.ItemCollection, parameters => parameters
                .Add(x => x.FitContent, true)
                .Add(x => x.FullWidth, true));

            cut.FindAll(".mud-width-content").Should().BeEmpty();
        }

        /// <summary>A longer label or placeholder than any item is what the width fits.</summary>
        [Test]
        public void FitContentUsesALongerPlaceholder()
        {
            var cut = RenderCombo(ItemsMode.ItemCollection, parameters => parameters
                .Add(x => x.FitContent, true)
                .Add(x => x.Placeholder, "A placeholder that is longer than every item"));

            cut.Find(".mud-select-filler").TextContent.Should().Contain("A placeholder that is longer than every item");
        }

        /// <summary>The filler is as wide as a chip of the longest item when the values are presented as chips.</summary>
        [Test]
        public void FitContentRendersAChipForTheChipPresenter()
        {
            var cut = RenderCombo(ItemsMode.ItemCollection, parameters => parameters
                .Add(x => x.FitContent, true)
                .Add(x => x.MultiSelection, true)
                .Add(x => x.InputPresenter, ValuePresenter.Chip)
                .Add(x => x.ChipCloseable, true));

            var chip = cut.Find(".mud-select-filler .mud-chip");
            chip.TextContent.Should().Contain("Fizz Buzz Longest");
            chip.ParentElement!.QuerySelector(".mud-chip-close-button").Should().NotBeNull();
        }

        /// <summary>Changing the collection updates the longest item.</summary>
        [Test]
        public void FitContentFollowsTheCollection()
        {
            var items = new List<string> { "Foo", "Bar" };
            Context.Render<MudPopoverProvider>();
            var cut = Context.Render<MudComboBox<string>>(parameters => parameters
                .Add(x => x.FitContent, true)
                .Add(x => x.ItemCollection, items));
            cut.Find(".mud-select-filler").TextContent.Should().Contain("Foo");

            items.Add("A much longer item");
            cut.Render(parameters => parameters.Add(x => x.ItemCollection, items));

            cut.Find(".mud-select-filler").TextContent.Should().Contain("A much longer item");
        }
    }
}
