using AwesomeAssertions;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Utilities.Comparer;

#nullable enable
[TestFixture]
public class CollectionComparerTests
{
    [Test]
    public void Equals_TreatsCollectionsAsMultisets()
    {
        var comparer = new CollectionComparer<int>();

        // check equality
        comparer.Equals(null, null).Should().Be(true);
        comparer.Equals([], []).Should().Be(true);
        comparer.Equals([1], [1]).Should().Be(true);
        comparer.Equals([2, 1], [1, 2]).Should().Be(true);
        comparer.Equals([1, 2, 1], [1, 2]).Should().Be(true);
        comparer.Equals([1, 2, 1], [1, 2, 2, 2, 1]).Should().Be(true);
        comparer.Equals([1], [1, 1, 1]).Should().Be(true);

        // check inequality
        comparer.Equals(null, []).Should().Be(false);
        comparer.Equals([], null).Should().Be(false);
        comparer.Equals(null, [1]).Should().Be(false);
        comparer.Equals([2], null).Should().Be(false);
        comparer.Equals([1, 2], []).Should().Be(false);
        comparer.Equals([1, 2], [1]).Should().Be(false);
        comparer.Equals([1, 2], [1, 3]).Should().Be(false);
        comparer.Equals([1, 2], [1, 3, 5]).Should().Be(false);
    }

    /// <summary>
    /// Keys with the same distinct elements can be looked up regardless of order or repetition.
    /// </summary>
    [Test]
    public void HashCode_TreatsCollectionsAsSets()
    {
        var comparer = CollectionComparer<int>.Default;
        var keys = new HashSet<IReadOnlyCollection<int>?>(comparer) { new[] { 1, 2, 3 }, null };
        keys.Contains([3, 1, 2, 1]).Should().BeTrue();
        keys.Contains([1, 2]).Should().BeFalse();
        keys.Contains([1, 2, 4]).Should().BeFalse();
        keys.Add([]).Should().BeTrue();
        keys.Add([]).Should().BeFalse();
        comparer.GetHashCode(null).Should().Be(0);
    }

    [Test]
    public void Equals_UsesCustomComparer()
    {
        var comparer = new CollectionComparer<string>(new LowercaseEqualityComparer());

        // check equality
        comparer.Equals(null, null).Should().Be(true);
        comparer.Equals([], []).Should().Be(true);
        comparer.Equals(["a"], ["A"]).Should().Be(true);
        comparer.Equals(["xyz"], ["xyz"]).Should().Be(true);
        comparer.Equals(["XYZ"], ["xyz"]).Should().Be(true);
        comparer.Equals(["a", "B", "c"], ["c", "A", "b", "a", "C", "b", "b"]).Should().Be(true);
        comparer.Equals(["a", "b", "c"], ["a", "b", "c"]).Should().Be(true);

        // check inequality
        comparer.Equals(null, []).Should().Be(false);
        comparer.Equals([], null).Should().Be(false);
        comparer.Equals(null, ["A"]).Should().Be(false);
        comparer.Equals(["A"], null).Should().Be(false);
        comparer.Equals(["a", "B", "c"], ["c", "A", "x"]).Should().Be(false);
        comparer.Equals(["a", "b", "c"], ["a", "b"]).Should().Be(false);
    }

    /// <summary>
    /// A case-insensitive lookup respects the custom comparer even when equivalent keys contain duplicates.
    /// </summary>
    [Test]
    public void HashCode_UsesCustomComparer()
    {
        var comparer = new CollectionComparer<string>(StringComparer.OrdinalIgnoreCase);
        var keys = new HashSet<IReadOnlyCollection<string>>(comparer) { new[] { "a", "b", "c" } };
        keys.Contains(["C", "A", "b", "B"]).Should().BeTrue();
        keys.Contains(["A", "B", "X"]).Should().BeFalse();
        keys.Contains(["A", "B"]).Should().BeFalse();
    }

    [Test]
    public void Equals_NullElements_TreatedAsDistinctValue()
    {
        // MudChipSet uses CollectionComparer<T?>, so null entries are a real scenario.
        var comparer = new CollectionComparer<string?>();

        comparer.Equals([null], [null]).Should().Be(true);
        comparer.Equals([null, "a", null], ["a", null]).Should().Be(true);
        comparer.Equals([null, "a"], ["a"]).Should().Be(false);
        comparer.Equals(["a"], [null, "a"]).Should().Be(false);
        comparer.Equals([null], ["a"]).Should().Be(false);
    }

    private class LowercaseEqualityComparer : IEqualityComparer<string?>
    {
        public bool Equals(string? x, string? y) => EqualityComparer<string>.Default.Equals(x?.ToLowerInvariant(), y?.ToLowerInvariant());

        public int GetHashCode(string? obj)
        {
            if (obj is null)
            {
                return 0;
            }

            return EqualityComparer<string>.Default.GetHashCode(obj.ToLowerInvariant());
        }
    }
}
