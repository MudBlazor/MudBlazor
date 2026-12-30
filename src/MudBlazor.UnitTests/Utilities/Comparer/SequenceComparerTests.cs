// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using MudBlazor.Utilities.Comparer;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Utilities.Comparer;

#nullable enable
public class SequenceComparerTests
{
    /// <summary>
    /// A lookup with equivalent keys uses the custom element comparer and preserves order and null positions.
    /// </summary>
    [Test]
    public void SequenceLookup_RespectsOrderAndElementComparer()
    {
        var comparer = new SequenceComparer<string>(StringComparer.OrdinalIgnoreCase);
        var keys = new HashSet<IEnumerable<string?>?>(comparer) { new string?[] { "Alpha", null, "Beta" } };
        keys.Contains(["ALPHA", null, "beta"]).Should().BeTrue();
        keys.Contains(["Alpha", "Beta", null]).Should().BeFalse();
        keys.Contains(["Alpha", "Beta"]).Should().BeFalse();
        comparer.Equals(null, []).Should().BeFalse();
        comparer.GetHashCode(null).Should().Be(0);
    }
}
