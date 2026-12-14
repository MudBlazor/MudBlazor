using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class PickerTests : BunitTest
    {
        /// <summary>
        /// Renders a picker of any type, so one test can cover all of them.
        /// </summary>
        private IRenderedComponent<DynamicComponent> RenderPicker(Type type, PickerVariant variant, bool disabled) =>
            Context.Render<DynamicComponent>(parameters => parameters
                .Add(x => x.Type, type)
                .Add(x => x.Parameters, PickerParameters(variant, disabled)));

        private static Dictionary<string, object> PickerParameters(PickerVariant variant, bool disabled) =>
            new() { ["PickerVariant"] = variant, ["Disabled"] = disabled };

        /// <summary>
        /// A disabled static picker is inert, so the keyboard can't reach its content, and it follows changes of Disabled.
        /// </summary>
        [Test]
        [TestCase(typeof(MudColorPicker))]
        [TestCase(typeof(MudDatePicker))]
        [TestCase(typeof(MudDateRangePicker))]
        [TestCase(typeof(MudTimePicker))]
        public async Task StaticPicker_ShouldBeInertWhileDisabled(Type type)
        {
            var comp = RenderPicker(type, PickerVariant.Static, disabled: false);
            comp.Find(".mud-picker-paper").HasAttribute("inert").Should().BeFalse();

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Parameters, PickerParameters(PickerVariant.Static, disabled: true)));
            comp.Find(".mud-picker-paper").HasAttribute("inert").Should().BeTrue();

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Parameters, PickerParameters(PickerVariant.Static, disabled: false)));
            comp.Find(".mud-picker-paper").HasAttribute("inert").Should().BeFalse();
        }

        /// <summary>
        /// A static picker in a disabled form is inert as well.
        /// </summary>
        [Test]
        public void StaticPicker_InDisabledForm_ShouldBeInert()
        {
            var comp = Context.Render<MudForm>(parameters => parameters
                .Add(x => x.Disabled, true)
                .AddChildContent<MudDatePicker>(picker => picker.Add(x => x.PickerVariant, PickerVariant.Static)));

            comp.Find(".mud-picker-paper").HasAttribute("inert").Should().BeTrue();
        }

        /// <summary>
        /// A disabled picker with an input keeps the input readable, because the input itself is disabled.
        /// </summary>
        [Test]
        public void InputPicker_ShouldNotBeInertWhileDisabled()
        {
            var comp = RenderPicker(typeof(MudDatePicker), PickerVariant.Inline, disabled: true);

            comp.FindAll("[inert]").Should().BeEmpty();
            comp.Find("input").HasAttribute("disabled").Should().BeTrue();
        }
    }
}
