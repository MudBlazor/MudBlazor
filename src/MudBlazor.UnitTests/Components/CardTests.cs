// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using Bunit;
using MudBlazor.UnitTests.TestComponents.Card;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class CardTests : BunitTest
    {
        /// <summary>
        /// Replacing the action slot leaves the avatar and title in their own header regions.
        /// </summary>
        [Test]
        public async Task CardHeader_UpdatesActionsIndependently()
        {
            var header = Context.Render<MudCardHeader>(p => p
                .Add(x => x.CardHeaderAvatar, "AM")
                .Add(x => x.CardHeaderContent, "Alex Morgan")
                .Add<MudButton>(x => x.CardHeaderActions, button => button.AddChildContent("Edit")));
            header.Find(".mud-card-header-actions button").TrimmedText().Should().Be("Edit");

            await header.SetParametersAndRenderAsync(p => p.Add(x => x.CardHeaderActions, "Saved"));
            header.Find(".mud-card-header-actions").TrimmedText().Should().Be("Saved");
            header.Find(".mud-card-header-avatar").TrimmedText().Should().Be("AM");
            header.Find(".mud-card-header-content").TrimmedText().Should().Be("Alex Morgan");
        }

        [Test]
        public async Task CardChildContent()
        {
            //Card header with child content should be render successfully
            var comp = Context.Render<CardChildContentTest>();
            var button = comp.FindComponent<MudButton>();
            var numeric = comp.FindComponent<MudNumericField<int>>();
            await comp.WaitForAssertionAsync(() => numeric.Instance.Value.Should().Be(0));
            await comp.InvokeAsync(() => button.Instance.OnClick.InvokeAsync());
            await comp.WaitForAssertionAsync(() => numeric.Instance.Value.Should().Be(1));
        }

        /// <summary>
        /// A caller-supplied title used to be erased by the trailing null literal.
        /// </summary>
        [Test]
        public void CardMedia_Should_KeepUserSuppliedTitle()
        {
            var comp = Context.Render<MudCardMedia>(parameters => parameters
                .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "title", "Cover art" } }));

            comp.Find("div").GetAttribute("title").Should().Be("Cover art");
        }
    }
}
