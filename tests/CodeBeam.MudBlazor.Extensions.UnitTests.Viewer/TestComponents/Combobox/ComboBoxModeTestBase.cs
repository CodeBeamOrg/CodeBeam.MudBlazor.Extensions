using Microsoft.AspNetCore.Components;

namespace MudExtensions.UnitTests.TestComponents
{
    /// <summary>
    /// Base of the combobox test components. The items are either declared as MudComboBoxItem child content,
    /// or supplied through ItemCollection when <see cref="UseItemCollection"/> is true.
    /// </summary>
    public abstract class ComboBoxModeTestBase : ComponentBase
    {
        [Parameter]
        public bool UseItemCollection { get; set; }
    }
}
