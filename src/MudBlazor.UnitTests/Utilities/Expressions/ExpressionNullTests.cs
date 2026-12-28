// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Linq.Expressions;
using AwesomeAssertions;
using MudBlazor.Utilities.Expressions;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Utilities.Expressions;

#nullable enable
[TestFixture]
public class ExpressionNullTests
{
    [Test]
    public void AddNullChecks_ShouldAddNullChecksToMemberExpression()
    {
        // Arrange
        Expression<Func<TestClass, string?>> expression = x => x.Property;
        var instance = new TestClass { Property = "Test" };

        // Act
        var result = ExpressionNull.AddNullChecks(expression);
        var compiled = result.Compile();
        var value = compiled(instance);

        // Assert
        value.Should().Be("Test");
    }

    [Test]
    public void AddNullChecks_ShouldAddNullChecksToMethodCallExpression()
    {
        // Arrange
        Expression<Func<TestClass, string?>> expression = x => x.GetProperty();
        var instance = new TestClass { Property = "Test" };

        // Act
        var result = ExpressionNull.AddNullChecks(expression);
        var compiled = result.Compile();
        var value = compiled(instance);

        // Assert
        value.Should().Be("Test");
    }

    [Test]
    public void AddNullChecks_ShouldHandleNonNullableValueType()
    {
        // Arrange
        Expression<Func<TestClass, int>> expression = x => x.ValueTypeProperty;
        var instance = new TestClass { ValueTypeProperty = 42 };

        // Act
        var result = ExpressionNull.AddNullChecks(expression);
        var compiled = result.Compile();
        var value = compiled(instance);

        // Assert
        value.Should().Be(42);
    }

    [Test]
    public void AddNullChecks_ShouldHandleNullableValueType()
    {
        // Arrange
        Expression<Func<TestClass, int?>> expression = x => x.NullableValueTypeProperty;
        var instance = new TestClass { NullableValueTypeProperty = 42 };

        // Act
        var result = ExpressionNull.AddNullChecks(expression);
        var compiled = result.Compile();
        var value = compiled(instance);

        // Assert
        value.Should().Be(42);
    }

    [Test]
    public void AddNullChecks_ShouldHandleNestedMemberExpressions()
    {
        // Arrange
        Expression<Func<TestClass, string?>> expression = x => x.Nested!.Property;
        var instance = new TestClass { Nested = new NestedClass { Property = "NestedTest" } };

        // Act
        var result = ExpressionNull.AddNullChecks(expression);
        var compiled = result.Compile();
        var value = compiled(instance);

        // Assert
        value.Should().Be("NestedTest");
    }

    [Test]
    public void AddNullChecks_ShouldHandleNestedMethodCallExpressions()
    {
        // Arrange
        Expression<Func<TestClass, string?>> expression = x => x.Nested!.GetProperty();
        var instance = new TestClass { Nested = new NestedClass { Property = "NestedTest" } };

        // Act
        var result = ExpressionNull.AddNullChecks(expression);
        var compiled = result.Compile();
        var value = compiled(instance);

        // Assert
        value.Should().Be("NestedTest");
    }

    [Test]
    public void AddNullChecks_ShouldReturnDefaultForNullNestedMember()
    {
        // Arrange
        Expression<Func<TestClass, string?>> expression = x => x.Nested!.Property;
        var instance = new TestClass { Nested = null };

        // Act
        var result = ExpressionNull.AddNullChecks(expression);
        var compiled = result.Compile();
        var value = compiled(instance);

        // Assert
        value.Should().BeNull();
    }

    [Test]
    public void AddNullChecks_ShouldReturnDefaultForNullNestedMethodCall()
    {
        // Arrange
        Expression<Func<TestClass, string?>> expression = x => x.Nested!.GetProperty();
        var instance = new TestClass { Nested = null };

        // Act
        var result = ExpressionNull.AddNullChecks(expression);
        var compiled = result.Compile();
        var value = compiled(instance);

        // Assert
        value.Should().BeNull();
    }

    [Test]
    public void AddNullChecks_ShouldReturnDefaultWhenMidChainMemberIsNull()
    {
        // Deep chain where the intermediate (Nested.Deep) is null; every level must be guarded, not just the last.
        Expression<Func<TestClass, string?>> expression = x => x.Nested!.Deep!.Property;
        var instance = new TestClass { Nested = new NestedClass { Deep = null } };

        var result = ExpressionNull.AddNullChecks(expression);
        var compiled = result.Compile();
        var value = compiled(instance);

        value.Should().BeNull();
    }

    /// <summary>
    /// Guards every intermediate reference along a three-level member chain when an outer segment is null.
    /// </summary>
    [Test]
    public void AddNullChecks_ReturnsDefaultWhenOuterChainMemberIsNull()
    {
        Expression<Func<TestClass, string?>> expression = x => x.Nested!.Deep!.Property;
        var instance = new TestClass { Nested = null };

        var compiled = ExpressionNull.AddNullChecks(expression).Compile();

        compiled(instance).Should().BeNull();
    }

    /// <summary>
    /// Returns the default value instead of throwing when the root parameter itself is null.
    /// </summary>
    [Test]
    public void AddNullChecks_ReturnsDefaultWhenRootInstanceIsNull()
    {
        Expression<Func<TestClass?, string?>> expression = x => x!.Nested!.Property;

        var compiled = ExpressionNull.AddNullChecks(expression).Compile();

        compiled(null).Should().BeNull();
    }

    /// <summary>
    /// Evaluates each chained method receiver once and returns default when a receiver in the chain is null.
    /// </summary>
    [Test]
    public void AddNullChecks_EvaluatesMethodChainOnceAndHandlesNullReceiver()
    {
        Expression<Func<TestClass, string?>> expression = x => x.GetNested()!.GetDeep()!.Property;
        var compiled = ExpressionNull.AddNullChecks(expression).Compile();

        var nullNested = new TestClass { Nested = null };
        compiled(nullNested).Should().BeNull();
        nullNested.GetNestedCallCount.Should().Be(1);

        var deep = new DeepNestedClass { Property = "DeepValue" };
        var nested = new NestedClass { Deep = deep };
        var full = new TestClass { Nested = nested };
        compiled(full).Should().Be("DeepValue");
        full.GetNestedCallCount.Should().Be(1);
        nested.GetDeepCallCount.Should().Be(1);
    }

    /// <summary>
    /// Short-circuits the entire chain to the final expression's default type across non-nullable value-type members.
    /// </summary>
    [Test]
    public void AddNullChecks_ShortCircuitsAcrossValueTypeMembers()
    {
        Expression<Func<TestClass, string?>> countStringExpr = x => x.Nested!.Count.ToString();
        Expression<Func<TestClass, int>> dateYearExpr = x => x.Nested!.CreatedDate.Year;
        Expression<Func<TestClass, int>> nullableDateYearExpr = x => x.NullableDate!.Value.Year;

        var countStringCompiled = ExpressionNull.AddNullChecks(countStringExpr).Compile();
        var dateYearCompiled = ExpressionNull.AddNullChecks(dateYearExpr).Compile();
        var nullableDateYearCompiled = ExpressionNull.AddNullChecks(nullableDateYearExpr).Compile();

        var empty = new TestClass { Nested = null, NullableDate = null };
        countStringCompiled(empty).Should().BeNull();
        dateYearCompiled(empty).Should().Be(0);
        nullableDateYearCompiled(empty).Should().Be(0);

        var populated = new TestClass
        {
            Nested = new NestedClass { Count = 7, CreatedDate = new DateTime(2024, 6, 1) },
            NullableDate = new DateTime(2025, 5, 1)
        };
        countStringCompiled(populated).Should().Be("7");
        dateYearCompiled(populated).Should().Be(2024);
        nullableDateYearCompiled(populated).Should().Be(2025);
    }

    /// <summary>
    /// Leaves method call arguments untouched instead of rewriting them to default values when an argument dereferences null.
    /// </summary>
    [Test]
    public void AddNullChecks_DoesNotRewriteMethodArguments()
    {
        Expression<Func<TestClass, string>> expression = x => x.Property!.Substring(x.Nested!.Count);
        var compiled = ExpressionNull.AddNullChecks(expression).Compile();

        var nullArgumentReceiver = new TestClass { Property = "Hello", Nested = null };
        var act = () => compiled(nullArgumentReceiver);
        act.Should().Throw<NullReferenceException>();

        var nullMethodReceiver = new TestClass { Property = null, Nested = null };
        compiled(nullMethodReceiver).Should().BeNull();

        var populated = new TestClass { Property = "Hello", Nested = new NestedClass { Count = 2 } };
        compiled(populated).Should().Be("llo");
    }

    /// <summary>
    /// Evaluates a non-parameter root expression once when followed by a member chain and leaves non-chain bodies unchanged.
    /// </summary>
    [Test]
    public void AddNullChecks_EvaluatesNonParameterRootOnceAndPreservesNonChainBody()
    {
        Expression<Func<TestClass, string?>> chainedStaticExpr = x => GetNestedStatic(x)!.Property;
        var compiled = ExpressionNull.AddNullChecks(chainedStaticExpr).Compile();

        var nullNested = new TestClass { Nested = null };
        compiled(nullNested).Should().BeNull();
        nullNested.GetNestedCallCount.Should().Be(1);

        var populated = new TestClass { Nested = new NestedClass { Property = "FromStatic" } };
        compiled(populated).Should().Be("FromStatic");
        populated.GetNestedCallCount.Should().Be(1);

        Expression<Func<TestClass, NestedClass?>> nonChainExpr = x => GetNestedStatic(x);
        ExpressionNull.AddNullChecks(nonChainExpr).Body.Should().BeSameAs(nonChainExpr.Body);
    }

    private static NestedClass? GetNestedStatic(TestClass source) => source.GetNested();

    private class TestClass
    {
        public string? Property { get; set; }

        public int ValueTypeProperty { get; set; }

        public int? NullableValueTypeProperty { get; set; }

        public DateTime? NullableDate { get; set; }

        public NestedClass? Nested { get; set; }

        public int GetNestedCallCount { get; private set; }

        public string? GetProperty() => Property;

        public NestedClass? GetNested()
        {
            GetNestedCallCount++;
            return Nested;
        }
    }

    private class NestedClass
    {
        public string? Property { get; set; }

        public int Count { get; set; }

        public DateTime CreatedDate { get; set; }

        public DeepNestedClass? Deep { get; set; }

        public int GetDeepCallCount { get; private set; }

        public string? GetProperty() => Property;

        public DeepNestedClass? GetDeep()
        {
            GetDeepCallCount++;
            return Deep;
        }
    }

    private class DeepNestedClass
    {
        public string? Property { get; set; }
    }
}
