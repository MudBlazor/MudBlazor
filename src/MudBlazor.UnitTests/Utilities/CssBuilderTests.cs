// Copyright (c) 2011 - 2019 Ed Charbeneau
// License: MIT
// See https://github.com/EdCharbeneau

using AwesomeAssertions;
using MudBlazor.Utilities;
using NUnit.Framework;

namespace UtilityTests
{
#nullable enable
    [TestFixture]
    public class CssBuilderTests
    {
        [Test]
        public void Default_Returns_Instance_With_Prop_And_Value()
        {
            // Arrange
            var prop = "color";
            var value = "red";

            // Act
            var styleBuilder = StyleBuilder.Default(prop, value).Build();

            // Assert
            styleBuilder.Should().Be("color:red;");
        }

        [Test]
        public void Default_Returns_Instance_With_Value()
        {
            // Arrange
            var value = "test-class";

            // Act
            var cssBuilder = CssBuilder.Default(value).Build();

            // Assert
            cssBuilder.Should().Be("test-class");
        }

        [Test]
        public void CssBuilder_And_StyleBuilder_Used_Together_Do_Not_Interfere()
        {
            // Arrange
            var cssValue = "test-class";
            var stylsProp = "color";
            var styleValue = "red";

            // Act
            var cssBuilder = new CssBuilder();
            var styleBuilder = new StyleBuilder();
            cssBuilder.AddClass(cssValue);
            styleBuilder.AddStyle(stylsProp, styleValue);
            var css = cssBuilder.Build();
            var style = styleBuilder.Build();

            // Assert
            style.Should().Be("color:red;");
            css.Should().Be("test-class");
        }

        [Test]
        public void Empty_Returns_Instance_With_Empty_Value()
        {
            // Act
            var cssBuilder = CssBuilder.Empty();

            // Assert
            cssBuilder.Build().Should().BeEmpty();
        }

        [Test]
        public void Empty_Returns_Instance_With_Null_Value()
        {
            // Act
            var classToRender = CssBuilder.Empty().NullIfEmpty();

            // Assert
            classToRender.Should().BeNull();
        }

        [Test]
        public void AddClass_Adds_Class_Correctly()
        {
            // Arrange
            var cssBuilder = new CssBuilder();

            // Act
            cssBuilder.AddClass("class1");
            cssBuilder.AddClass("class2");
            cssBuilder.AddClass("class3");

            // Assert
            cssBuilder.Build().Should().Be("class1 class2 class3");
        }

        [Test]
        public void AddClass_With_Condition_Adds_Class_Correctly()
        {
            // Arrange
            const bool HasTwo = false;
            const bool HasThree = true;
            static bool HasFive() => false;

            // Act
            var classToRender = new CssBuilder("item-one")
                            .AddClass("item-two", when: HasTwo)
                            .AddClass("item-three", when: HasThree)
                            .AddClass("item-four")
                            .AddClass("item-five", when: HasFive)
                            .Build();

            // Assert
            classToRender.Should().Be("item-one item-three item-four");
        }

        [Test]
        public void AddClass_With_Condition_Func_Adds_Class_Correctly()
        {
            // Arrange
            var cssBuilder = new CssBuilder();
            static bool Condition1() => true;
            static bool Condition2() => false;

            // Act
            cssBuilder.AddClass("class1", Condition1);
            cssBuilder.AddClass("class2", Condition2);
            cssBuilder.AddClass("class3", Condition1);

            // Assert
            cssBuilder.Build().Should().Be("class1 class3");
        }

        [Test]
        public void AddClass_With_Value_Function_And_Condition_Func_Adds_Class_Correctly()
        {
            // Arrange
            const bool ConditionResult = true;
            Func<string?> valueFunction = () => "class1";

            // Act
            var cssBuilder = new CssBuilder()
                .AddClass(valueFunction, () => ConditionResult)
                .AddClass(valueFunction, () => !ConditionResult);

            // Assert
            cssBuilder.Build().Should().Be("class1");
        }

        [Test]
        public void AddClass_With_CssBuilder_And_Condition_Func_Adds_Class_Correctly()
        {
            // Arrange
            const bool ConditionResult = true;
            var nestedBuilder = new CssBuilder().AddClass("nested-class");

            // Act
            var cssBuilder = new CssBuilder()
                .AddClass(nestedBuilder, () => ConditionResult)
                .AddClass(nestedBuilder, () => !ConditionResult);

            // Assert
            cssBuilder.Build().Should().Be("nested-class");
        }

        [Test]
        public void AddClass_With_Value_Function_When_Null()
        {
            // Arrange
            string? ValueFunction() => "class1";

            // Act
            var cssBuilder = new CssBuilder()
                .AddClass(ValueFunction, null);

            // Assert
            cssBuilder.Build().Should().BeEmpty();
        }

        [Test]
        public void AddClass_With_CssBuilder_When_Null()
        {
            // Arrange
            var nestedBuilder = new CssBuilder().AddClass("nested-class");

            // Act
            var cssBuilder = new CssBuilder()
                .AddClass(nestedBuilder, null);

            // Assert
            cssBuilder.Build().Should().BeEmpty();
        }

        [Test]
        public void AddClassFromAttributes_With_Null_Dictionary()
        {
            // Act
            var cssBuilder = new CssBuilder().AddClassFromAttributes(null);

            // Assert
            cssBuilder.Build().Should().BeEmpty();
        }

        [Test]
        public void Should_Build_Conditional_CssBuilder_Classes()
        {
            // Arrange
            const bool HasTwo = false;
            const bool HasThree = true;
            static bool HasFive() => false;

            // Act
            var cssBuilder = new CssBuilder("item-one")
                            .AddClass("item-two", when: HasTwo)
                            .AddClass(new CssBuilder("item-three")
                                            .AddClass("item-foo", false)
                                            .AddClass("item-sub-three"),
                                            when: HasThree)
                            .AddClass("item-four")
                            .AddClass("item-five", when: HasFive)
                            .Build();

            // Assert
            cssBuilder.Should().Be("item-one item-three item-sub-three item-four");
        }

        [Test]
        public void Should_Build_Empty_Classes()
        {
            // Arrange
            const bool ShouldShow = false;

            // Act
            var cssBuilder = new CssBuilder()
                            .AddClass("some-class", ShouldShow)
                            .Build();

            // Assert
            cssBuilder.Should().Be(string.Empty);
        }

        [Test]
        public void Should_Build_Classes_WithFunc()
        {
            // Arrange
            // Simulates Razor Components attribute splatting feature
            IReadOnlyDictionary<string, object> attributes = new Dictionary<string, object> { { "class", "my-custom-class-1" } };

            // Act
            var cssBuilder = new CssBuilder("item-one")
                .AddClass(() => attributes["class"].ToString(), when: attributes.ContainsKey("class"))
                .Build();

            // Assert
            cssBuilder.Should().Be("item-one my-custom-class-1");
        }

        [Test]
        public void Should_Build_Classes_FromAttributes()
        {
            // Arrange
            // Simulates Razor Components attribute splatting feature
            IReadOnlyDictionary<string, object> attributes = new Dictionary<string, object> { { "class", "my-custom-class-1" } };

            // Act
            var cssBuilder = new CssBuilder("item-one")
                .AddClassFromAttributes(attributes)
                .Build();

            // Assert
            cssBuilder.Should().Be("item-one my-custom-class-1");
        }

        [Test]
        public void Should_NotThrow_WhenNull_For_BuildClasses_FromAttributes()
        {
            // Arrange
            // Simulates Razor Components attribute splatting feature
            IReadOnlyDictionary<string, object>? attributes = null;

            // Act
            var cssBuilder = new CssBuilder("item-one")
                .AddClassFromAttributes(attributes)
                .Build();

            // Assert
            cssBuilder.Should().Be("item-one");
        }

        [Test]
        public void ForceNullForWhitespace_BuildClassesFromAttributes()
        {
            // Arrange
            // Simulates Razor Components attribute splatting feature
            IReadOnlyDictionary<string, object>? attributes = null;

            // Act
            var cssBuilder = new CssBuilder()
                .AddClassFromAttributes(attributes)
                .NullIfEmpty();

            // Assert
            cssBuilder.Should().BeNull();
        }

        [Test]
        public void Should_NotThrowNoKeyException_WithDictionary()
        {
            // Arrange
            // Simulates Razor Components attribute splatting feature
            IReadOnlyDictionary<string, object> attributes = new Dictionary<string, object> { { "foo", "bar" } };

            // Act
            var classToRender = new CssBuilder("item-one")
                .AddClass(() => attributes["string"].ToString(), when: attributes.ContainsKey("class"))
                .Build();

            // Assert
            classToRender.Should().Be("item-one");
        }

        [TestCase(true, "base extra")]
        [TestCase(false, "base")]
        [TestCase(null, "base")]
        public void AddClass_With_Nullable_Bool_Condition(bool? when, string expected)
        {
            // when==true adds; both false and null skip.
            var cssBuilder = new CssBuilder("base")
                .AddClass("extra", when)
                .Build();

            cssBuilder.Should().Be(expected);
        }

        /// <summary>
        /// Verifies that interpolated classes append directly into the builder with proper spacing.
        /// </summary>
        [Test]
        public void AddClass_With_Interpolated_String_Appends_Correctly()
        {
            var color = "primary";
            var elevation = 4;

            var result = new CssBuilder("mud-root")
                .AddClass($"mud-{color}-text")
                .AddClass($"mud-elevation-{elevation}")
                .Build();

            result.Should().Be("mud-root mud-primary-text mud-elevation-4");
        }

        /// <summary>
        /// Verifies that conditional interpolated classes do not evaluate their expressions when the condition is false.
        /// </summary>
        [Test]
        public void AddClass_With_Conditional_Interpolated_String_ShortCircuits_When_False()
        {
            var evaluated = false;
            string GetSuffix()
            {
                evaluated = true;
                return "evaluated";
            }

            var result = new CssBuilder("mud-root")
                .AddClass(false, $"mud-{GetSuffix()}")
                .AddClass(true, $"mud-active-{1}")
                .Build();

            evaluated.Should().BeFalse();
            result.Should().Be("mud-root mud-active-1");
        }

        /// <summary>
        /// Verifies that null or empty class values do not introduce extra spaces between classes.
        /// </summary>
        [Test]
        public void AddClass_With_Null_Or_Empty_Does_Not_Add_Extra_Spaces()
        {
            var result = new CssBuilder("first")
                .AddClass((string?)null)
                .AddClass(string.Empty)
                .AddClass("second")
                .AddClass((string?)null)
                .Build();

            result.Should().Be("first second");
        }

        [Test]
        public void AddClass_With_Null_Before_AddValue_Does_Not_Insert_Separator()
        {
            var result = new CssBuilder("first")
                .AddClass((string?)null)
                .AddValue("second")
                .Build();

            result.Should().Be("firstsecond");
        }

        /// <summary>
        /// Verifies that an empty object formatted inside an interpolated class does not add a stray space.
        /// </summary>
        [Test]
        public void AddClass_With_Interpolated_Empty_Object_Does_Not_Add_Extra_Space()
        {
            object empty = string.Empty;

            var result = new CssBuilder("a")
                .AddClass($"{empty}")
                .AddClass("b")
                .Build();

            result.Should().Be("a b");
        }

        /// <summary>
        /// Verifies that interpolated classes support format specifiers and discarded return values.
        /// </summary>
        [Test]
        public void AddClass_With_Interpolated_Format_And_Discarded_Return_Appends_Correctly()
        {
            var builder = new CssBuilder("a");
            builder.AddClass($"val-{42:D4}");
            builder.AddClass(true, $"step-{3}");
            builder.AddClass(false, $"skip-{9}");

            builder.Build().Should().Be("a val-0042 step-3");
        }

        [Test]
        public void AddClass_InterpolatedSpans_SkipEmptyValues()
        {
            var result = new CssBuilder("first")
                .AddClass($"{ReadOnlySpan<char>.Empty}")
                .AddClass($"{"second".AsSpan()}")
                .Build();

            result.Should().Be("first second");
        }

        [Test]
        public void AddClass_InterpolatedValues_RespectNullAndLongFormats()
        {
            int? absent = null;
            long number = 42;
            long zero = 0;
            string? missing = null;
            var result = new CssBuilder("first")
                .AddClass($"{missing}")
                .AddClass($"{zero:##}")
                .AddClass($"{absent}")
                .AddClass($"{absent:D2}")
                .AddClass($"{number}")
                .AddClass($"{number:D80}")
                .Build();

            result.Should().Be("first 42 " + number.ToString("D80"));
        }

        private sealed class FormattedClass : IFormattable
        {
            public override string ToString() => "raw";
            public string ToString(string? format, IFormatProvider? provider) => format ?? "default";
        }

        [Test]
        public void AddClass_InterpolatedFormattable_MatchesStringInterpolation()
        {
            var value = new FormattedClass();
            var expected = $"{value} {value:custom}";
            var result = new CssBuilder().AddClass($"{value}").AddClass($"{value:custom}").Build();

            result.Should().Be(expected);
        }
    }
}
