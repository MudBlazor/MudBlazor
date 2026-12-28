// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Globalization;
using System.Linq.Expressions;
using AwesomeAssertions;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
#nullable enable
    [TestFixture]
    public class AggregateDefinitionTests
    {
        public record AccountingModel(long Id, int Position, decimal Salary);
        public record AccountingNullableModel(long? Id, int? Position, decimal? Salary);

        private readonly List<AccountingModel> _accountingModels = new()
        {
            new AccountingModel(47219479, 1, 50_000.00M),
            new AccountingModel(45376824, 3, 75_000.00M),
            new AccountingModel(72746864, 8, 102_000.00M),
            new AccountingModel(9434843, 20, 132_000.00M),
            new AccountingModel(44279196, 23, 245_100.00M),
            new AccountingModel(18223533, 28, 500_000.00M),
            new AccountingModel(67898330, 30, 1_000_000.00M),
        };

        private readonly List<AccountingNullableModel> _accountingNullableModels = new()
        {
            new AccountingNullableModel(null, null, null),
            new AccountingNullableModel(47219479, 1, 50_000.00M),
            new AccountingNullableModel(45376824, 3, 75_000.00M),
            new AccountingNullableModel(72746864, 8, 102_000.00M),
            new AccountingNullableModel(9434843, 20, 132_000.00M),
            new AccountingNullableModel(44279196, 23, 245_100.00M),
            new AccountingNullableModel(18223533, 28, 500_000.00M),
            new AccountingNullableModel(67898330, 30, 1_00_000.00M),
        };

        /// <summary>
        /// A definition shared by columns that convert the same member differently keeps each column's own conversion.
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public void AggregateDefinition_Shared_KeepsEachColumnsConversion(bool castColumnFirst)
        {
            // From .NET 11 on, the (decimal?) cast keeps the exact binary value of 0.1, while the plain column shows 0.1.
            var items = new[] { new MeasurementModel(0, 0, 0.1) };
            Expression<Func<MeasurementModel, double?>> plain = model => model.Width;
            Expression<Func<MeasurementModel, decimal?>> cast = model => (decimal?)model.Width;
            var cache = new AggregateDefinition<MeasurementModel>.AggregateDefinitionExpressionCache();
            var definition = new AggregateDefinition<MeasurementModel> { Type = AggregateType.Sum };
            var plainConverted = ((Expression)plain).ChangeExpressionReturnType<MeasurementModel, decimal?>();
            var castConverted = ((Expression)cast).ChangeExpressionReturnType<MeasurementModel, decimal?>();
            LambdaExpression first = castColumnFirst ? cast : plain;
            LambdaExpression second = castColumnFirst ? plain : cast;

            var firstCompiled = cache.CachedCompile(castColumnFirst ? castConverted : plainConverted);
            var secondCompiled = cache.CachedCompile(castColumnFirst ? plainConverted : castConverted);
            var firstValue = definition.GetValue(first, items);
            var secondValue = definition.GetValue(second, items);

            secondCompiled.Should().NotBeSameAs(firstCompiled);
            var expectedCast = ((decimal)items[0].Width!.Value).ToString((IFormatProvider?)null);
            var expectedPlain = 0.1m.ToString((IFormatProvider?)null);
            firstValue.Should().Be(castColumnFirst ? expectedCast : expectedPlain);
            secondValue.Should().Be(castColumnFirst ? expectedPlain : expectedCast);
        }

        /// <summary>
        /// A definition shared by columns that call the same method name with different type arguments keeps each column's own total.
        /// </summary>
        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void AggregateDefinition_Shared_KeepsEachColumnsTypeArguments(bool count, bool intColumnFirst)
        {
            var items = new[] { new MixedValuesModel([1, 5, 10L, 8L, 12L, 10L]) };
            Expression<Func<MixedValuesModel, int>> intSum = model => model.Values.OfType<int>().Sum();
            Expression<Func<MixedValuesModel, long>> longSum = model => model.Values.OfType<long>().Sum();
            Expression<Func<MixedValuesModel, int>> intCount = model => model.Values.OfType<int>().Count();
            Expression<Func<MixedValuesModel, int>> longCount = model => model.Values.OfType<long>().Count();
            LambdaExpression ints = count ? intCount : intSum;
            LambdaExpression longs = count ? longCount : longSum;
            var definition = new AggregateDefinition<MixedValuesModel> { Type = AggregateType.Sum };

            var firstValue = definition.GetValue(intColumnFirst ? ints : longs, items);
            var secondValue = definition.GetValue(intColumnFirst ? longs : ints, items);

            var expectedInts = count ? "2" : "6";
            var expectedLongs = count ? "4" : "40";
            firstValue.Should().Be(intColumnFirst ? expectedInts : expectedLongs);
            secondValue.Should().Be(intColumnFirst ? expectedLongs : expectedInts);
        }

        private sealed record MixedValuesModel(object[] Values);

        /// <summary>
        /// A definition shared by columns that differ only in which parameter they read keeps each column's own total.
        /// </summary>
        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void AggregateDefinition_Shared_KeepsEachColumnsParameters(bool cast, bool childColumnFirst)
        {
            var items = new[] { new LineModel(2, 100, [new LineModel(2, 10, []), new LineModel(3, 12, [])]) };
            Expression<Func<LineModel, decimal>> ownRate = r => r.Children.Sum(c => c.Quantity * c.Rate);
            Expression<Func<LineModel, decimal>> parentRate = r => r.Children.Sum(c => c.Quantity * r.Rate);
            Expression<Func<LineModel, decimal?>> parentRateCast = r => (decimal?)r.Children.Sum(c => c.Quantity * r.Rate);
            LambdaExpression child = ownRate;
            LambdaExpression parent = cast ? parentRateCast : parentRate;
            var definition = AggregateDefinition<LineModel>.SimpleSum(null, CultureInfo.InvariantCulture);

            var firstValue = definition.GetValue(childColumnFirst ? child : parent, items);
            var secondValue = definition.GetValue(childColumnFirst ? parent : child, items);

            firstValue.Should().Be(childColumnFirst ? "Sum 56" : "Sum 500");
            secondValue.Should().Be(childColumnFirst ? "Sum 500" : "Sum 56");
        }

        private sealed record LineModel(int Quantity, decimal Rate, LineModel[] Children);

        [Test]
        public void ChangeExpressionReturnType_SameType_KeepsTheBody()
        {
            Expression<Func<AccountingNullableModel, decimal?>> property = model => model.Salary;

            var changed = ((Expression)property).ChangeExpressionReturnType<AccountingNullableModel, decimal?>();

            changed.Body.NodeType.Should().Be(ExpressionType.MemberAccess);
        }

        [Test]
        public void AggregateDefinition_Cache_Returns_SameObject()
        {
            Expression<Func<AccountingModel, decimal?>> propertyExpression1 = model => model.Salary;
            Expression<Func<AccountingModel, decimal?>> propertyExpression2 = model => model.Salary;
            var cache = new AggregateDefinition<AccountingModel>.AggregateDefinitionExpressionCache();

            var expression1 = cache.CachedCompile(propertyExpression1);
            var expression2 = cache.CachedCompile(propertyExpression2);

            propertyExpression1.Equals(propertyExpression2).Should().BeFalse();
            expression1.Equals(expression2).Should().BeTrue();
        }

        [Test]
        public void AggregateDefinition_Cache_Returns_DifferentObject()
        {
            Expression<Func<AccountingModel, decimal?>> propertyExpression1 = model => model.Salary;
            Expression<Func<AccountingModel, decimal?>> propertyExpression2 = model => model.Id;
            var cache = new AggregateDefinition<AccountingModel>.AggregateDefinitionExpressionCache();

            var expression1 = cache.CachedCompile(propertyExpression1);
            var expression2 = cache.CachedCompile(propertyExpression2);

            propertyExpression1.Equals(propertyExpression2).Should().BeFalse();
            expression1.Equals(expression2).Should().BeFalse();
        }

        [Test]
        public void AggregateDefinition_Decimal_NullList()
        {
            Expression<Func<AccountingModel, decimal>> propertyExpression = model => model.Salary;

            var aggregateDefinitionAverage = new AggregateDefinition<AccountingModel>();
            var value = aggregateDefinitionAverage.GetValue(propertyExpression, null);

            value.Should().Be("0");
        }

        [Test]
        public void AggregateDefinition_Decimal_EmptyList()
        {
            Expression<Func<AccountingModel, decimal>> propertyExpression = model => model.Salary;

            var aggregateDefinitionAverage = new AggregateDefinition<AccountingModel>();
            var value = aggregateDefinitionAverage.GetValue(propertyExpression, Array.Empty<AccountingModel>());

            value.Should().Be("0");
        }

        [Test]
        public void AggregateDefinition_Decimal_NullExpression()
        {
            var aggregateDefinitionAverage = new AggregateDefinition<AccountingModel>();
            var value = aggregateDefinitionAverage.GetValue(null, _accountingModels);

            value.Should().Be("0");
        }

        [Test]
        public void AggregateDefinition_Decimal()
        {
            Expression<Func<AccountingModel, decimal>> propertyExpression = model => model.Salary;

            var aggregateDefinitionAverage = AggregateDefinition<AccountingModel>.SimpleAvg();
            var aggregateDefinitionMin = AggregateDefinition<AccountingModel>.SimpleMin();
            var aggregateDefinitionMax = AggregateDefinition<AccountingModel>.SimpleMax();
            var aggregateDefinitionCount = AggregateDefinition<AccountingModel>.SimpleCount();
            var aggregateDefinitionSum = AggregateDefinition<AccountingModel>.SimpleSum();

            var valueAverage = aggregateDefinitionAverage.GetValue(propertyExpression, _accountingModels);
            var valueMin = aggregateDefinitionMin.GetValue(propertyExpression, _accountingModels);
            var valueMax = aggregateDefinitionMax.GetValue(propertyExpression, _accountingModels);
            var valueCount = aggregateDefinitionCount.GetValue(propertyExpression, _accountingModels);
            var valueSum = aggregateDefinitionSum.GetValue(propertyExpression, _accountingModels);

            var expectedAverage = _accountingModels.Select(x => x.Salary).Average();
            var expectedMin = _accountingModels.Select(x => x.Salary).Min();
            var expectedMax = _accountingModels.Select(x => x.Salary).Max();
            var expectedCount = _accountingModels.Select(x => x.Salary).Count();
            var expectedSum = _accountingModels.Select(x => x.Salary).Sum();

            valueAverage.Should().Be($"Average {expectedAverage}");
            valueMin.Should().Be($"Min {expectedMin}");
            valueMax.Should().Be($"Max {expectedMax}");
            valueCount.Should().Be($"Total {expectedCount}");
            valueSum.Should().Be($"Sum {expectedSum}");
        }

        [Test]
        public void AggregateDefinition_NullableDecimal()
        {
            Expression<Func<AccountingNullableModel, decimal?>> propertyExpression = model => model.Salary;

            var aggregateDefinitionAverage = AggregateDefinition<AccountingNullableModel>.SimpleAvg();
            var aggregateDefinitionMin = AggregateDefinition<AccountingNullableModel>.SimpleMin();
            var aggregateDefinitionMax = AggregateDefinition<AccountingNullableModel>.SimpleMax();
            var aggregateDefinitionCount = AggregateDefinition<AccountingNullableModel>.SimpleCount();
            var aggregateDefinitionSum = AggregateDefinition<AccountingNullableModel>.SimpleSum();

            var valueAverage = aggregateDefinitionAverage.GetValue(propertyExpression, _accountingNullableModels);
            var valueMin = aggregateDefinitionMin.GetValue(propertyExpression, _accountingNullableModels);
            var valueMax = aggregateDefinitionMax.GetValue(propertyExpression, _accountingNullableModels);
            var valueCount = aggregateDefinitionCount.GetValue(propertyExpression, _accountingNullableModels);
            var valueSum = aggregateDefinitionSum.GetValue(propertyExpression, _accountingNullableModels);

            var expectedAverage = _accountingNullableModels.Select(x => x.Salary).Average();
            var expectedMin = _accountingNullableModels.Select(x => x.Salary).Min();
            var expectedMax = _accountingNullableModels.Select(x => x.Salary).Max();
            var expectedCount = _accountingNullableModels.Select(x => x.Salary).Count();
            var expectedSum = _accountingNullableModels.Select(x => x.Salary).Sum();

            valueAverage.Should().Be($"Average {expectedAverage}");
            valueMin.Should().Be($"Min {expectedMin}");
            valueMax.Should().Be($"Max {expectedMax}");
            valueCount.Should().Be($"Total {expectedCount}");
            valueSum.Should().Be($"Sum {expectedSum}");
        }

        [Test]
        public void AggregateDefinition_Integer()
        {
            Expression<Func<AccountingModel, int>> propertyExpression = model => model.Position;

            var aggregateDefinitionAverage = AggregateDefinition<AccountingModel>.SimpleAvg();
            var aggregateDefinitionMin = AggregateDefinition<AccountingModel>.SimpleMin();
            var aggregateDefinitionMax = AggregateDefinition<AccountingModel>.SimpleMax();
            var aggregateDefinitionCount = AggregateDefinition<AccountingModel>.SimpleCount();
            var aggregateDefinitionSum = AggregateDefinition<AccountingModel>.SimpleSum();

            var valueAverage = aggregateDefinitionAverage.GetValue(propertyExpression, _accountingModels);
            var valueMin = aggregateDefinitionMin.GetValue(propertyExpression, _accountingModels);
            var valueMax = aggregateDefinitionMax.GetValue(propertyExpression, _accountingModels);
            var valueCount = aggregateDefinitionCount.GetValue(propertyExpression, _accountingModels);
            var valueSum = aggregateDefinitionSum.GetValue(propertyExpression, _accountingModels);

            //Need to cast to get decimal precision, inside AggregateDefinition.GetValue casts to decimal 
            var expectedAverage = _accountingModels.Select(x => (decimal)x.Position).Average();
            var expectedMin = _accountingModels.Select(x => x.Position).Min();
            var expectedMax = _accountingModels.Select(x => x.Position).Max();
            var expectedCount = _accountingModels.Select(x => x.Position).Count();
            var expectedSum = _accountingModels.Select(x => x.Position).Sum();

            valueAverage.Should().Be($"Average {expectedAverage}");
            valueMin.Should().Be($"Min {expectedMin}");
            valueMax.Should().Be($"Max {expectedMax}");
            valueCount.Should().Be($"Total {expectedCount}");
            valueSum.Should().Be($"Sum {expectedSum}");
        }

        [Test]
        public void AggregateDefinition_NullableInteger()
        {
            Expression<Func<AccountingNullableModel, int?>> propertyExpression = model => model.Position;

            var aggregateDefinitionAverage = AggregateDefinition<AccountingNullableModel>.SimpleAvg();
            var aggregateDefinitionMin = AggregateDefinition<AccountingNullableModel>.SimpleMin();
            var aggregateDefinitionMax = AggregateDefinition<AccountingNullableModel>.SimpleMax();
            var aggregateDefinitionCount = AggregateDefinition<AccountingNullableModel>.SimpleCount();
            var aggregateDefinitionSum = AggregateDefinition<AccountingNullableModel>.SimpleSum();

            var valueAverage = aggregateDefinitionAverage.GetValue(propertyExpression, _accountingNullableModels);
            var valueMin = aggregateDefinitionMin.GetValue(propertyExpression, _accountingNullableModels);
            var valueMax = aggregateDefinitionMax.GetValue(propertyExpression, _accountingNullableModels);
            var valueCount = aggregateDefinitionCount.GetValue(propertyExpression, _accountingNullableModels);
            var valueSum = aggregateDefinitionSum.GetValue(propertyExpression, _accountingNullableModels);

            //Need to cast to get decimal precision, inside AggregateDefinition.GetValue casts to decimal 
            var expectedAverage = _accountingNullableModels.Select(x => (decimal?)x.Position).Average();
            var expectedMin = _accountingNullableModels.Select(x => x.Position).Min();
            var expectedMax = _accountingNullableModels.Select(x => x.Position).Max();
            var expectedCount = _accountingNullableModels.Select(x => x.Position).Count();
            var expectedSum = _accountingNullableModels.Select(x => x.Position).Sum();

            valueAverage.Should().Be($"Average {expectedAverage}");
            valueMin.Should().Be($"Min {expectedMin}");
            valueMax.Should().Be($"Max {expectedMax}");
            valueCount.Should().Be($"Total {expectedCount}");
            valueSum.Should().Be($"Sum {expectedSum}");
        }

        [Test]
        public void AggregateDefinition_Long()
        {
            Expression<Func<AccountingModel, long>> propertyExpression = model => model.Id;

            var aggregateDefinitionAverage = AggregateDefinition<AccountingModel>.SimpleAvg();
            var aggregateDefinitionMin = AggregateDefinition<AccountingModel>.SimpleMin();
            var aggregateDefinitionMax = AggregateDefinition<AccountingModel>.SimpleMax();
            var aggregateDefinitionCount = AggregateDefinition<AccountingModel>.SimpleCount();
            var aggregateDefinitionSum = AggregateDefinition<AccountingModel>.SimpleSum();

            var valueAverage = aggregateDefinitionAverage.GetValue(propertyExpression, _accountingModels);
            var valueMin = aggregateDefinitionMin.GetValue(propertyExpression, _accountingModels);
            var valueMax = aggregateDefinitionMax.GetValue(propertyExpression, _accountingModels);
            var valueCount = aggregateDefinitionCount.GetValue(propertyExpression, _accountingModels);
            var valueSum = aggregateDefinitionSum.GetValue(propertyExpression, _accountingModels);

            //Need to cast to get decimal precision, inside AggregateDefinition.GetValue casts to decimal 
            var expectedAverage = _accountingModels.Select(x => (decimal)x.Id).Average();
            var expectedMin = _accountingModels.Select(x => x.Id).Min();
            var expectedMax = _accountingModels.Select(x => x.Id).Max();
            var expectedCount = _accountingModels.Select(x => x.Id).Count();
            var expectedSum = _accountingModels.Select(x => x.Id).Sum();

            valueAverage.Should().Be($"Average {expectedAverage}");
            valueMin.Should().Be($"Min {expectedMin}");
            valueMax.Should().Be($"Max {expectedMax}");
            valueCount.Should().Be($"Total {expectedCount}");
            valueSum.Should().Be($"Sum {expectedSum}");
        }

        [Test]
        public void AggregateDefinition_NullableLong()
        {
            Expression<Func<AccountingNullableModel, long?>> propertyExpression = model => model.Id;

            var aggregateDefinitionAverage = AggregateDefinition<AccountingNullableModel>.SimpleAvg();
            var aggregateDefinitionMin = AggregateDefinition<AccountingNullableModel>.SimpleMin();
            var aggregateDefinitionMax = AggregateDefinition<AccountingNullableModel>.SimpleMax();
            var aggregateDefinitionCount = AggregateDefinition<AccountingNullableModel>.SimpleCount();
            var aggregateDefinitionSum = AggregateDefinition<AccountingNullableModel>.SimpleSum();

            var valueAverage = aggregateDefinitionAverage.GetValue(propertyExpression, _accountingNullableModels);
            var valueMin = aggregateDefinitionMin.GetValue(propertyExpression, _accountingNullableModels);
            var valueMax = aggregateDefinitionMax.GetValue(propertyExpression, _accountingNullableModels);
            var valueCount = aggregateDefinitionCount.GetValue(propertyExpression, _accountingNullableModels);
            var valueSum = aggregateDefinitionSum.GetValue(propertyExpression, _accountingNullableModels);

            //Need to cast to get decimal precision, inside AggregateDefinition.GetValue casts to decimal 
            var expectedAverage = _accountingNullableModels.Select(x => (decimal?)x.Id).Average();
            var expectedMin = _accountingNullableModels.Select(x => x.Id).Min();
            var expectedMax = _accountingNullableModels.Select(x => x.Id).Max();
            var expectedCount = _accountingNullableModels.Select(x => x.Id).Count();
            var expectedSum = _accountingNullableModels.Select(x => x.Id).Sum();

            valueAverage.Should().Be($"Average {expectedAverage}");
            valueMin.Should().Be($"Min {expectedMin}");
            valueMax.Should().Be($"Max {expectedMax}");
            valueCount.Should().Be($"Total {expectedCount}");
            valueSum.Should().Be($"Sum {expectedSum}");
        }

        [Test]
        public void AggregateDefinition_NumberFormat()
        {
            Expression<Func<AccountingNullableModel, decimal?>> propertyExpression = model => model.Salary;

            var aggregateDefinitionAverage = AggregateDefinition<AccountingNullableModel>.SimpleAvg("C", CultureInfo.CurrentUICulture);
            var aggregateDefinitionMin = AggregateDefinition<AccountingNullableModel>.SimpleMin("F", new CultureInfo("en-US"));
            var aggregateDefinitionMax = AggregateDefinition<AccountingNullableModel>.SimpleMax("P", new CultureInfo("zh-CN"));
            var aggregateDefinitionCount = AggregateDefinition<AccountingNullableModel>.SimpleCount("N", CultureInfo.InvariantCulture);
            var aggregateDefinitionSum = AggregateDefinition<AccountingNullableModel>.SimpleSum("000000:00.00", new CultureInfo("da-DK"));

            var valueAverage = aggregateDefinitionAverage.GetValue(propertyExpression, _accountingNullableModels);
            var valueMin = aggregateDefinitionMin.GetValue(propertyExpression, _accountingNullableModels);
            var valueMax = aggregateDefinitionMax.GetValue(propertyExpression, _accountingNullableModels);
            var valueCount = aggregateDefinitionCount.GetValue(propertyExpression, _accountingNullableModels);
            var valueSum = aggregateDefinitionSum.GetValue(propertyExpression, _accountingNullableModels);

            var expectedAverage = _accountingNullableModels.Select(x => x.Salary).Average();
            var expectedMin = _accountingNullableModels.Select(x => x.Salary).Min();
            var expectedMax = _accountingNullableModels.Select(x => x.Salary).Max();
            var expectedCount = _accountingNullableModels.Select(x => x.Salary).Count();
            var expectedSum = _accountingNullableModels.Select(x => x.Salary).Sum();

            valueAverage.Should().Be($"Average {expectedAverage!.Value.ToString("C", CultureInfo.CurrentUICulture)}");
            valueMin.Should().Be($"Min {expectedMin!.Value.ToString("F", new CultureInfo("en-US"))}");
            valueMax.Should().Be($"Max {expectedMax!.Value.ToString("P", new CultureInfo("zh-CN"))}");
            valueCount.Should().Be($"Total {expectedCount.ToString("N", CultureInfo.InvariantCulture)}");
            valueSum.Should().Be($"Sum {expectedSum!.Value.ToString("000000:00.00", new CultureInfo("da-DK"))}");
        }

        [Test]
        public void AggregateDefinition_Custom()
        {
            var aggregateDefinitionAverage = new AggregateDefinition<AccountingModel>
            {
                Type = AggregateType.Custom,
                CustomAggregate = model =>
                {
                    var accountingModels = model as AccountingModel[] ?? model.ToArray();
                    var highestSalary = accountingModels.Max(z => z.Salary);
                    var countOver100Grand = accountingModels.Count(z => z.Salary > 100_000);
                    return $"Highest: {highestSalary.ToString(NumberFormatInfo.InvariantInfo)} | {countOver100Grand.ToString(NumberFormatInfo.InvariantInfo)} Over {100000.ToString(NumberFormatInfo.InvariantInfo)}";
                }
            };

            var value = aggregateDefinitionAverage.GetValue(null, _accountingModels);

            value.Should().Be("Highest: 1000000.00 | 5 Over 100000");
        }

        [Test]
        public void AggregateDefinition_InvalidType()
        {
            Expression<Func<AccountingModel, decimal>> propertyExpression = model => model.Salary;

            var aggregateDefinitionAverage = new AggregateDefinition<AccountingModel>
            {
                Type = (AggregateType)(-1)
            };

            var value = aggregateDefinitionAverage.GetValue(propertyExpression, _accountingModels);

            value.Should().Be("0");
        }

        [Test(Description = "This is to ensure that we do not return same cached compiled expression and get same results after passing different expression")]
        public void AggregateDefinition_ReuseDefinition_With_Different_Expressions()
        {
            Expression<Func<AccountingModel, long>> propertyExpressionId = model => model.Id;
            Expression<Func<AccountingModel, decimal>> propertyExpressionSalary = model => model.Salary;

            var aggregateDefinitionAverage = AggregateDefinition<AccountingModel>.SimpleMin();

            var expectedIdMin = _accountingModels.Select(x => x.Id).Min();
            var expectedSalaryMin = _accountingModels.Select(x => x.Salary).Min();

            var valueIdMin = aggregateDefinitionAverage.GetValue(propertyExpressionId, _accountingModels);
            var valueSalaryMin = aggregateDefinitionAverage.GetValue(propertyExpressionSalary, _accountingModels);

            valueIdMin.Should().Be($"Min {expectedIdMin}");
            valueSalaryMin.Should().Be($"Min {expectedSalaryMin}");
        }

        public record MeasurementModel(double Weight, float Length, double? Width);

        /// <summary>
        /// Aggregates over double and float properties show the values as written, not their binary expansion.
        /// </summary>
        [Test]
        public void AggregateDefinition_FloatingPoint_KeepsShortValues()
        {
            var items = new List<MeasurementModel> { new(0.1, 0.1f, 0.1), new(0.2, 0.2f, null), new(0.7, 0.7f, 0.7) };
            Expression<Func<MeasurementModel, double>> weight = model => model.Weight;
            Expression<Func<MeasurementModel, float>> length = model => model.Length;
            Expression<Func<MeasurementModel, double?>> width = model => model.Width;
            var culture = CultureInfo.InvariantCulture;

            AggregateDefinition<MeasurementModel>.SimpleSum("0.############################", culture).GetValue(weight, items).Should().Be("Sum 1");
            AggregateDefinition<MeasurementModel>.SimpleMax("0.############################", culture).GetValue(weight, items).Should().Be("Max 0.7");
            AggregateDefinition<MeasurementModel>.SimpleMin("0.############################", culture).GetValue(weight, items).Should().Be("Min 0.1");
            AggregateDefinition<MeasurementModel>.SimpleSum("0.############################", culture).GetValue(length, items).Should().Be("Sum 1");
            AggregateDefinition<MeasurementModel>.SimpleMax("0.############################", culture).GetValue(length, items).Should().Be("Max 0.7");
            AggregateDefinition<MeasurementModel>.SimpleSum("0.############################", culture).GetValue(width, items).Should().Be("Sum 0.8");
        }

        /// <summary>
        /// Columns sharing one aggregate but converting the same property to different types each show their own total, in either column order.
        /// </summary>
        [Test]
        public void AggregateDefinition_SharedAcrossConversions_KeepsSeparateTotals([Values] bool reverseColumns)
        {
            var items = new List<AccountingModel> { new(1, 1, 1.5M), new(2, 2, 2.5M) };
            Expression<Func<AccountingModel, int>> whole = model => (int)model.Salary;
            Expression<Func<AccountingModel, decimal?>> exact = model => model.Salary;
            var columns = new List<(LambdaExpression Property, string Total)> { (whole, "Sum 3"), (exact, "Sum 4.0") };
            var sum = AggregateDefinition<AccountingModel>.SimpleSum(null, CultureInfo.InvariantCulture);
            if (reverseColumns)
            {
                columns.Reverse();
            }

            foreach (var (property, total) in columns)
            {
                sum.GetValue(property, items).Should().Be(total);
            }
        }
    }
}
