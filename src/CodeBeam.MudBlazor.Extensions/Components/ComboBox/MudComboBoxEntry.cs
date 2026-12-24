using MudBlazor;

namespace MudExtensions
{
    /// <summary>
    /// Represents an entry in a MudComboBox with optional icon, text, and disabled state.
    /// </summary>
    public record MudComboBoxEntry(
       string Name,
       string? Icon = null,
       Color? IconColor = null,
       Size? IconSize = null,
       bool? Disabled = null,
       string? Text = null);
}
