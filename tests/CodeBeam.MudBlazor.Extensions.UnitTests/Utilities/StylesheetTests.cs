using System.Text.RegularExpressions;
using AwesomeAssertions;

namespace MudExtensions.UnitTests.Utilities
{
    /// <summary>
    /// bUnit doesn't load any CSS, so these tests guard that the compiled stylesheet shipped in wwwroot is rebuilt from the SCSS.
    /// A stale MudExtensions.min.css silently drops effects like the hover of a selected value.
    /// </summary>
    [TestFixture]
    public partial class StylesheetTests
    {
        private static string StylesFolder => Path.Combine(LibraryFolder, "Styles");

        private static string CompiledCss => File.ReadAllText(Path.Combine(LibraryFolder, "wwwroot", "MudExtensions.min.css"));

        private static string LibraryFolder
        {
            get
            {
                var folder = new DirectoryInfo(AppContext.BaseDirectory);
                while (folder is not null)
                {
                    var candidate = Path.Combine(folder.FullName, "src", "CodeBeam.MudBlazor.Extensions");
                    if (File.Exists(Path.Combine(candidate, "Styles", "MudExtensions.scss")))
                    {
                        return candidate;
                    }
                    folder = folder.Parent;
                }
                throw new DirectoryNotFoundException("The CodeBeam.MudBlazor.Extensions source folder was not found.");
            }
        }

        private static IEnumerable<string> ComponentStyleFiles() =>
            Directory.GetFiles(Path.Combine(StylesFolder, "Components"), "*.scss")
                .Select(Path.GetFileName)
                .Select(x => x!);

        /// <summary>Every class a component stylesheet declares by name is in the compiled stylesheet.</summary>
        [TestCaseSource(nameof(ComponentStyleFiles))]
        public void CompiledCssContainsTheClassesOfTheScss(string fileName)
        {
            var scss = StripComments(File.ReadAllText(Path.Combine(StylesFolder, "Components", fileName)));
            var css = CompiledCss;

            var declared = ClassName().Matches(scss).Select(x => x.Value).Distinct();
            var missing = declared.Where(x => !Regex.IsMatch(css, Regex.Escape(x) + "(?![A-Za-z0-9_-])")).ToList();

            missing.Should().BeEmpty($"{fileName} was changed without recompiling wwwroot/MudExtensions.min.css (enable MudBlazor.SassCompiler in the library csproj and build)");
        }

        /// <summary>The hover rules of the combobox exist in the compiled stylesheet.</summary>
        [TestCase(".mud-combobox-item-clickable:hover")]
        [TestCase(".mud-combobox-item-clickable.mud-selected-item:hover")]
        [TestCase(".mud-combobox-presenter-value:hover")]
        public void CompiledCssContainsTheComboBoxHoverRules(string selector)
        {
            CompiledCss.Should().Contain(selector + "{");
        }

        private static string StripComments(string scss) => LineComment().Replace(scss, string.Empty);

        // Names that end in a dash or an interpolation are prefixes of generated classes.
        [GeneratedRegex(@"\.mud-[A-Za-z0-9_-]*[A-Za-z0-9_](?![A-Za-z0-9_#-])")]
        private static partial Regex ClassName();

        [GeneratedRegex(@"//[^\r\n]*")]
        private static partial Regex LineComment();
    }
}
