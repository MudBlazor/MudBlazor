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

        [Test]
        public void UserAttributesOrNull_ReturnsNullWhenEmptyOrNull_AndDictionaryWhenPopulated()
        {
            var comp = Context.Render<DummyComponentBase>();

            comp.Instance.UserAttributes.Should().NotBeNull();
            comp.Instance.UserAttributes.Should().BeEmpty();
            comp.Instance.UserAttributesOrNull.Should().BeNull();

            comp.Instance.UserAttributes["data-test"] = "1";
            comp.Instance.UserAttributesOrNull.Should().BeSameAs(comp.Instance.UserAttributes);

            comp.Instance.UserAttributes.Clear();
            comp.Instance.UserAttributesOrNull.Should().BeNull();
        }

        [Test]
        public async Task UserAttributesOrNull_EmptyToPopulatedAndBack_UpdatesRenderedAttributes()
        {
            var paper = Context.Render<MudPaper>();
            paper.Find("div").HasAttribute("data-test").Should().BeFalse();

            await paper.SetParametersAndRenderAsync(parameters =>
            {
                parameters.Add(x => x.UserAttributes, new Dictionary<string, object>
                {
                    ["data-test"] = "enabled",
                    ["aria-label"] = "panel",
                });
            });

            paper.Find("div").GetAttribute("data-test").Should().Be("enabled");
            paper.Find("div").GetAttribute("aria-label").Should().Be("panel");

            await paper.SetParametersAndRenderAsync(parameters =>
            {
                parameters.Add(x => x.UserAttributes, new Dictionary<string, object>());
            });

            paper.Find("div").HasAttribute("data-test").Should().BeFalse();
            paper.Find("div").HasAttribute("aria-label").Should().BeFalse();

            var button = Context.Render<MudButton>(p => p.AddChildContent("Click"));
            button.Find("button").HasAttribute("data-btn").Should().BeFalse();

            await button.SetParametersAndRenderAsync(parameters =>
            {
                parameters.Add(x => x.UserAttributes, new Dictionary<string, object>
                {
                    ["data-btn"] = "yes",
                    ["CLASS"] = "custom-override",
                });
            });

            button.Find("button").GetAttribute("data-btn").Should().Be("yes");
            button.Find("button").GetAttribute("class").Should().Be("custom-override");

            await button.SetParametersAndRenderAsync(parameters =>
            {
                parameters.Add(x => x.UserAttributes, new Dictionary<string, object>());
            });

            button.Find("button").HasAttribute("data-btn").Should().BeFalse();
            button.Find("button").GetAttribute("class").Should().Contain("mud-button");
        }

        [Test]
        public void UserAttributesOrNull_InPlaceDictionaryMutation_UpdatesRenderedAttributes()
        {
            var paper = Context.Render<MudPaper>();
            paper.Find("div").HasAttribute("data-dynamic").Should().BeFalse();

            paper.Instance.UserAttributes["data-dynamic"] = "mutated";
            paper.Render();

            paper.Find("div").GetAttribute("data-dynamic").Should().Be("mutated");

            paper.Instance.UserAttributes.Clear();
            paper.Render();

            paper.Find("div").HasAttribute("data-dynamic").Should().BeFalse();
        }

        [Test]
        public async Task UserAttributesOrNull_NullUserAttributes_DoesNotThrow()
        {
            var paper = Context.Render<MudPaper>();

            await paper.SetParametersAndRenderAsync(parameters =>
            {
                parameters.Add(x => x.UserAttributes, null!);
            });

            paper.Instance.UserAttributesOrNull.Should().BeNull();
            paper.Instance.FieldId.Should().NotBeNullOrEmpty();
            paper.Find("div").Should().NotBeNull();
        }
    }
}
