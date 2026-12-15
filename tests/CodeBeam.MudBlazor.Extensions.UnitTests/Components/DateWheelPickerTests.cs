using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace MudExtensions.UnitTests.Components;

[TestFixture]
public class DateWheelPickerTests : BunitTest
{
    private IRenderedComponent<MudDateWheelPicker> RenderEditable(DateTime? value, Action<DateTime?> onValueChanged) =>
        Context.Render<MudDateWheelPicker>(p => p
            .Add(x => x.Editable, true)
            .Add(x => x.DateFormat, "dd/MM/yyyy")
            .Add(x => x.Value, value)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create(this, onValueChanged)));

    [Test]
    public void Editable_TypedDate_Should_Be_Kept_On_Blur()
    {
        DateTime? value = new DateTime(2000, 1, 1);
        var comp = RenderEditable(value, v => value = v);

        var input = comp.Find("input");
        input.Change("15/03/1990");
        input.Blur();

        value.Should().Be(new DateTime(1990, 3, 15));
        comp.Instance.ConversionError.Should().BeFalse();
    }

    [Test]
    public void Editable_Blur_Without_Typing_Should_Keep_Value()
    {
        DateTime? value = new DateTime(2000, 1, 1);
        var comp = RenderEditable(value, v => value = v);

        comp.Find("input").Blur();

        value.Should().Be(new DateTime(2000, 1, 1));
    }

    [Test]
    public void Editable_ClearedText_Should_Clear_Value_On_Blur()
    {
        DateTime? value = new DateTime(2000, 1, 1);
        var comp = RenderEditable(value, v => value = v);

        var input = comp.Find("input");
        input.Change("");
        input.Blur();

        value.Should().BeNull();
        comp.Instance.ConversionError.Should().BeFalse();
    }

    [Test]
    public void Editable_InvalidDate_Should_Report_Conversion_Error()
    {
        DateTime? value = new DateTime(2000, 1, 1);
        var comp = RenderEditable(value, v => value = v);

        var input = comp.Find("input");
        input.Change("31/02/1990");
        input.Blur();

        comp.Instance.ConversionError.Should().BeTrue();
    }
}
