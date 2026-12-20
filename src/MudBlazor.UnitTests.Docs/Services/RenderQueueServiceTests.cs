// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using MudBlazor.Docs.Services;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Services;

[TestFixture]
public sealed class RenderQueueServiceTests
{
    [Test]
    public void InitialHydration_TemporarilyExpandsCapacity_AndRestoresConfiguredDefault()
    {
        var queue = new RenderQueueService();
        queue.Capacity.Should().Be(RenderQueueService.DefaultCapacity);

        queue.BeginInitialHydration();
        queue.Capacity.Should().Be(int.MaxValue);

        queue.CompleteInitialHydration();
        queue.Capacity.Should().Be(RenderQueueService.DefaultCapacity);
    }

    [Test]
    public void ConfiguredCapacity_IsPreserved_AfterInitialHydrationCompletes()
    {
        var queue = new RenderQueueService { Capacity = int.MaxValue };
        queue.BeginInitialHydration();
        queue.CompleteInitialHydration();

        queue.Capacity.Should().Be(int.MaxValue);
    }
}
