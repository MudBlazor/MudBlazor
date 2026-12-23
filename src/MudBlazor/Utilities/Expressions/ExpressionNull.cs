// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Linq.Expressions;

namespace MudBlazor.Utilities.Expressions;

internal static class ExpressionNull
{
    /// <summary>
    /// Adds null checks to the property expression to handle null in expressions.
    /// </summary>
    /// <param name="expression">The original property expression.</param>
    /// <returns>A new expression with null checks added.</returns>
    public static Expression<Func<T, TProperty>> AddNullChecks<T, TProperty>(Expression<Func<T, TProperty>> expression)
    {
        var parameter = expression.Parameters[0];
        var body = AddNullChecks(expression.Body);

        return Expression.Lambda<Func<T, TProperty>>(body, parameter);
    }

    /// <summary>
    /// Recursively adds null checks to the expression body.
    /// </summary>
    /// <param name="expression">The expression body.</param>
    /// <param name="keepNullableResults">Keeps the result of a member that works on a nullable value type without a value, such as <c>ToString()</c>, instead of returning the default value.</param>
    /// <returns>A new expression with null checks added.</returns>
    public static Expression AddNullChecks(Expression expression, bool keepNullableResults = false)
    {
        var chain = new List<Expression>();
        var current = expression;

        while (true)
        {
            if (current is MemberExpression { Expression: not null } memberExpression)
            {
                chain.Add(memberExpression);
                current = memberExpression.Expression;
            }
            else if (current is MethodCallExpression { Object: not null } methodCallExpression)
            {
                chain.Add(methodCallExpression);
                current = methodCallExpression.Object;
            }
            else
            {
                break;
            }
        }

        if (chain.Count == 0)
        {
            return expression;
        }

        chain.Reverse();

        var resultType = expression.Type;
        var defaultValue = Expression.Default(resultType);
        var variables = new List<ParameterExpression>();

        Expression rootReceiver;
        Expression? rootAssignment = null;
        if (current is ParameterExpression)
        {
            rootReceiver = current;
        }
        else
        {
            var rootVariable = Expression.Variable(current.Type);
            variables.Add(rootVariable);
            rootAssignment = Expression.Assign(rootVariable, current);
            rootReceiver = rootVariable;
        }

        var stepVariables = new ParameterExpression[chain.Count - 1];
        for (var i = 0; i < stepVariables.Length; i++)
        {
            var stepVariable = Expression.Variable(chain[i].Type);
            stepVariables[i] = stepVariable;
            variables.Add(stepVariable);
        }

        // Build from the outermost step inward so any null receiver short-circuits to default(resultType) with single evaluation per segment.
        var continuation = BuildStep(chain[^1], chain.Count == 1 ? rootReceiver : stepVariables[^1]);
        for (var i = chain.Count - 1; i >= 0; i--)
        {
            var receiver = i == 0 ? rootReceiver : stepVariables[i - 1];
            if (CanBeNull(receiver.Type) && !(keepNullableResults && WorksWithoutValue(receiver.Type, chain[i])))
            {
                continuation = Expression.Condition(CreateNullCheck(receiver), defaultValue, continuation);
            }

            if (i > 0)
            {
                var stepExpression = BuildStep(chain[i - 1], i == 1 ? rootReceiver : stepVariables[i - 2]);
                continuation = Expression.Block(
                    resultType,
                    Expression.Assign(stepVariables[i - 1], stepExpression),
                    continuation);
            }
        }

        if (rootAssignment is not null)
        {
            return Expression.Block(resultType, variables, rootAssignment, continuation);
        }

        return chain.Count == 1
            ? continuation
            : Expression.Block(resultType, variables, continuation);
    }

    private static Expression BuildStep(Expression step, Expression receiver) =>
        step switch
        {
            MemberExpression memberExpression => Expression.MakeMemberAccess(receiver, memberExpression.Member),
            MethodCallExpression methodCallExpression => Expression.Call(
                receiver,
                methodCallExpression.Method,
                methodCallExpression.Arguments),
            _ => step
        };

    private static bool CanBeNull(Type type) =>
        !type.IsValueType || Nullable.GetUnderlyingType(type) is not null;

    private static bool WorksWithoutValue(Type receiverType, Expression step) =>
        Nullable.GetUnderlyingType(receiverType) is not null && step is not MemberExpression { Member.Name: nameof(Nullable<int>.Value) };

    /// <summary>
    /// Creates a null check expression for the given expression.
    /// </summary>
    /// <param name="expression">The expression to check for null.</param>
    /// <returns>A null check expression.</returns>
    private static Expression CreateNullCheck(Expression expression) =>
        Nullable.GetUnderlyingType(expression.Type) is not null
            ? Expression.Equal(expression, Expression.Constant(null, expression.Type))
            : Expression.ReferenceEqual(expression, Expression.Constant(null, expression.Type));
}
