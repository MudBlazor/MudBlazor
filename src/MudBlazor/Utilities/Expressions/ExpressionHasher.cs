// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;

namespace MudBlazor.Utilities.Expressions;

internal static class ExpressionHasher
{
    private const int NullHashCode = 0x61E04917;

    public static int GetHashCode(Expression? expression)
    {
        if (expression is null)
            return NullHashCode;

        var visitor = new HashVisitor();

        visitor.Visit(expression);

        return visitor.ToHashCode();
    }

    private sealed class HashVisitor : ExpressionVisitor
    {
        // A running hash instead of a HashCode struct, and a list that is only created for nested parameters and variables,
        // so hashing a simple property doesn't allocate more than it has to.
        private int _hash;
        private bool _insideLambda;
        private List<ParameterExpression>? _parameters;

        public int ToHashCode() => _hash;

        private void Add<TValue>(TValue value) => _hash = HashCode.Combine(_hash, value);

        private void UpdateHash(int value) => Add(value);

        private void UpdateHash(object? component)
        {
            if (component is MemberInfo member)
            {
                Add(member.Name.GetHashCode());

                var declaringType = member.DeclaringType;
                if (declaringType?.AssemblyQualifiedName is not null)
                {
                    Add(declaringType.AssemblyQualifiedName.GetHashCode());
                }
            }
            else
            {
                Add(component);
            }
        }

        [return: NotNullIfNotNull(nameof(node))]
        public override Expression? Visit(Expression? node)
        {
            if (node is null)
                return base.Visit(node);

            UpdateHash((int)node.NodeType);
            return base.Visit(node);
        }

        protected override Expression VisitBlock(BlockExpression node)
        {
            (_parameters ??= []).AddRange(node.Variables);
            return base.VisitBlock(node);
        }

        protected override CatchBlock VisitCatchBlock(CatchBlock node)
        {
            if (node.Variable is not null)
            {
                (_parameters ??= []).Add(node.Variable);
            }

            return base.VisitCatchBlock(node);
        }

        protected override Expression VisitConstant(ConstantExpression node)
        {
            // Values of different types can share a hash code, such as 1 and 1L.
            UpdateHash(node.Type);
            UpdateHash(node.Value);
            return base.VisitConstant(node);
        }

        protected override Expression VisitDefault(DefaultExpression node)
        {
            UpdateHash(node.Type);
            return base.VisitDefault(node);
        }

        protected override Expression VisitLambda<T>(Expression<T> node)
        {
            // The outermost lambda's parameters aren't tracked: they all count as -1, which keeps them apart from nested ones.
            if (_insideLambda)
            {
                (_parameters ??= []).AddRange(node.Parameters);
            }

            _insideLambda = true;
            return base.VisitLambda(node);
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            UpdateHash(node.Member);
            return base.VisitMember(node);
        }

        protected override MemberAssignment VisitMemberAssignment(MemberAssignment node)
        {
            UpdateHash(node.Member);
            return base.VisitMemberAssignment(node);
        }

        protected override MemberBinding VisitMemberBinding(MemberBinding node)
        {
            UpdateHash((int)node.BindingType);
            UpdateHash(node.Member);
            return base.VisitMemberBinding(node);
        }

        protected override MemberListBinding VisitMemberListBinding(MemberListBinding node)
        {
            UpdateHash((int)node.BindingType);
            UpdateHash(node.Member);
            return base.VisitMemberListBinding(node);
        }

        protected override MemberMemberBinding VisitMemberMemberBinding(MemberMemberBinding node)
        {
            UpdateHash((int)node.BindingType);
            UpdateHash(node.Member);
            return base.VisitMemberMemberBinding(node);
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            // The method's name and declaring type don't tell OfType<int>() from OfType<long>().
            Add(node.Method);
            return base.VisitMethodCall(node);
        }

        protected override Expression VisitNew(NewExpression node)
        {
            UpdateHash(node.Constructor);
            return base.VisitNew(node);
        }

        protected override Expression VisitNewArray(NewArrayExpression node)
        {
            UpdateHash(node.Type);
            return base.VisitNewArray(node);
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            UpdateHash(node.Type);

            // Parameters of the same type differ only by which one is used, such as c.Rate and r.Rate. Names don't matter.
            UpdateHash(_parameters?.IndexOf(node) ?? -1);
            return base.VisitParameter(node);
        }

        protected override Expression VisitUnary(UnaryExpression node)
        {
            // Conversions of the same member can differ only by target type, such as (int)x.Price and (decimal?)x.Price.
            Add(node.Type);

            // The same conversion can also use different methods, such as Num.ToDecimal and the (decimal?) cast.
            Add(node.Method);

            return base.VisitUnary(node);
        }

        protected override Expression VisitTypeBinary(TypeBinaryExpression node)
        {
            UpdateHash(node.Type);
            UpdateHash(node.TypeOperand);
            return base.VisitTypeBinary(node);
        }
    }
}
