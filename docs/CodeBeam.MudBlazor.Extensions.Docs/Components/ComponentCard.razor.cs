using Microsoft.AspNetCore.Components;
using MudExtensions.Docs.Services;

namespace MudExtensions.Docs.Components
{
    public partial class ComponentCard
    {
        [Parameter]
        public string? Title { get; set; }

        [Parameter]
        public string? Description { get; set; }

        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        [Parameter]
        public EventCallback OnClick { get; set; }

        [Parameter]
        public MudExtensionComponentInfo? Component { get; set; }
    }
}
