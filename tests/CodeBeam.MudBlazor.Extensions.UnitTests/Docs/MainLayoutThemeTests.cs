using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudExtensions.Docs.Shared;

namespace MudExtensions.UnitTests.Components;

[TestFixture]
public class MainLayoutThemeTests : BunitTest
{
    private const string IsDarkModeInterop = "mudThemeProvider.isDarkMode";
    private const string BodyMarkerSelector = "#body-marker";

    private IRenderedComponent<MainLayout> RenderLayout()
    {
        return Context.Render<MainLayout>(parameters => parameters
            .Add(layout => layout.Body, (RenderFragment)(builder => builder.AddMarkupContent(0, "<div id=\"body-marker\"></div>"))));
    }

    [Test]
    public void Should_Start_In_Dark_Mode_When_System_Is_Dark()
    {
        Context.JSInterop.Setup<bool>(IsDarkModeInterop).SetResult(true);

        var cut = RenderLayout();

        cut.WaitForAssertion(() => cut.Find(BodyMarkerSelector));
        cut.FindComponent<MudThemeProvider>().Instance.IsDarkMode.Should().BeTrue();
    }

    [Test]
    public void Should_Start_In_Light_Mode_When_System_Is_Light()
    {
        Context.JSInterop.Setup<bool>(IsDarkModeInterop).SetResult(false);

        var cut = RenderLayout();

        cut.WaitForAssertion(() => cut.Find(BodyMarkerSelector));
        cut.FindComponent<MudThemeProvider>().Instance.IsDarkMode.Should().BeFalse();
    }

    [Test]
    public void Should_Not_Render_Body_Until_System_Theme_Is_Known()
    {
        var systemTheme = Context.JSInterop.Setup<bool>(IsDarkModeInterop);

        var cut = RenderLayout();

        cut.FindAll(BodyMarkerSelector).Should().BeEmpty();

        systemTheme.SetResult(true);

        cut.WaitForAssertion(() => cut.Find(BodyMarkerSelector));
    }
}
