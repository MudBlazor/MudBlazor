// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using Bunit;
using MudBlazor.UnitTests.Dummy;
using NUnit.Framework;

namespace MudBlazor.UnitTests
{
    [TestFixture]
    public class ComponentBaseTests : BunitTest
    {

        [Test]
        public void Should_have_consistent_field_id_when_user_id_is_not_provided()
        {
            var comp = Context.Render<DummyComponentBase>();

            comp.Instance.FieldId.Should().Be(comp.Instance.FieldId);
        }

        [Test]
        public void Should_prefer_user_id_over_internal_field_id()
        {
            var id = "this-is-an-id";
            var comp = Context.Render<DummyComponentBase>(parameters =>
            {
                parameters.Add(x => x.UserAttributes, new Dictionary<string, object>
                {
                    {
                        "id", id
                    }
                });
            });

            comp.Instance.FieldId.Should().Be(id);
        }

        [Test]
        public async Task Should_prefer_user_id_over_internal_field_id_when_set_after_initialization()
        {
            var id = "this-is-an-id";
            var comp = Context.Render<DummyComponentBase>();

            await comp.SetParametersAndRenderAsync(parameters =>
            {
                parameters.Add(x => x.UserAttributes, new Dictionary<string, object>
                {
                    {
                        "id", id
                    }
                });
            });

            comp.Instance.FieldId.Should().Be(id);
        }

        [Test]
        public async Task Should_fallback_to_internal_field_id_if_user_id_is_invalid()
        {
            var comp = Context.Render<DummyComponentBase>();
            var internalId = comp.Instance.FieldId;

            await comp.SetParametersAndRenderAsync(parameters =>
            {
                parameters.Add(x => x.UserAttributes, new Dictionary<string, object>
                {
                    {
                        "id", null
                    }
                });
            });

            comp.Instance.FieldId.Should().Be(internalId);
        }

        /// <summary>
        /// Blazor in .NET 12 assigns <c>null</c> to <see cref="MudComponentBase.UserAttributes"/> when no unmatched attributes are passed, so it must fall back to an empty dictionary.
        /// </summary>
        [Test]
        public void UserAttributes_should_be_empty_when_set_to_null()
        {
            var comp = Context.Render<DummyComponentBase>(parameters => parameters.Add(x => x.UserAttributes, null!));

            comp.Instance.UserAttributes.Should().NotBeNull().And.BeEmpty();
            comp.Instance.FieldId.Should().NotBeNullOrEmpty();
        }

        /// <summary>
        /// Components that read <see cref="MudComponentBase.UserAttributes"/> while initializing or rendering must not throw when it was set to <c>null</c>.
        /// </summary>
        [Test]
        public void Components_should_render_when_UserAttributes_is_set_to_null()
        {
            var icon = Context.Render<MudIcon>(parameters => parameters
                .Add(x => x.Icon, Icons.Material.Filled.Home)
                .Add(x => x.UserAttributes, null!));
            var chip = Context.Render<MudChip<string>>(parameters => parameters
                .Add(x => x.Text, "chip")
                .Add(x => x.UserAttributes, null!));
            var textField = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(x => x.Label, "Name")
                .Add(x => x.UserAttributes, null!));

            icon.Find("svg").GetAttribute("aria-hidden").Should().Be("true");
            chip.Find(".mud-chip").TextContent.Should().Contain("chip");
            textField.Find("input").Should().NotBeNull();
        }
    }
}
