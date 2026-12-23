// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace MudBlazor.Analyzers.Internal;

/// <summary>
/// Shared helpers for analyzing generated Razor <c>RenderTreeBuilder</c> operations and <c>TypeInference</c> helpers.
/// </summary>
internal static class RazorRenderTreeHelper
{
    internal static bool HasAncestorBlock(IOperation operation)
    {
        var parent = operation.Parent;
        while (parent is not null)
        {
            if (parent is IBlockOperation)
            {
                return true;
            }

            parent = parent.Parent;
        }

        return false;
    }

    internal static bool IsTypeInferenceMethod(IMethodSymbol method, INamedTypeSymbol? renderTreeBuilderSymbol)
    {
        if (!method.IsStatic
            || !method.ContainingType.IsStatic
            || !string.Equals(method.ContainingType.MetadataName, "TypeInference", StringComparison.Ordinal))
        {
            return false;
        }

        if (renderTreeBuilderSymbol is not null
            && (method.Parameters.Length == 0 || !method.Parameters[0].Type.IsEqualTo(renderTreeBuilderSymbol)))
        {
            return false;
        }

        return true;
    }

    // Razor emits one OpenComponent<TComponent> per inference method. Read its type without
    // walking the helper recursively. Nested child content lives in the call site's arguments.
    internal static INamedTypeSymbol? GetInferredComponent(
        OperationAnalysisContext context, IMethodSymbol method, INamedTypeSymbol? builder)
    {
        foreach (var reference in method.OriginalDefinition.DeclaringSyntaxReferences)
        {
            if (reference.SyntaxTree != context.Operation.Syntax.SyntaxTree
                || reference.GetSyntax(context.CancellationToken) is not MethodDeclarationSyntax { Body: { } body })
                continue;

            var model = context.Compilation.GetSemanticModel(reference.SyntaxTree);
            if (model.GetOperation(body, context.CancellationToken) is not IBlockOperation block)
                continue;

            foreach (var statement in block.Operations)
            {
                if (statement is not IExpressionStatementOperation { Operation: IInvocationOperation invocation }
                    || invocation.TargetMethod.Name != "OpenComponent"
                    || !invocation.TargetMethod.ContainingType.IsEqualTo(builder)
                    || invocation.TargetMethod.TypeArguments.FirstOrDefault() is not INamedTypeSymbol component)
                    continue;

                var arguments = component.TypeArguments.ToArray();
                for (var i = 0; i < arguments.Length; i++)
                {
                    if (arguments[i] is ITypeParameterSymbol parameter
                        && parameter.ContainingSymbol.IsEqualTo(method.OriginalDefinition))
                        arguments[i] = method.TypeArguments[parameter.Ordinal];
                }

                return arguments.Length == 0 ? component : component.ConstructedFrom.Construct(arguments);
            }
        }

        return null;
    }

    internal static bool IsUnresolved(ITypeSymbol type) => type switch
    {
        IErrorTypeSymbol or ITypeParameterSymbol => true,
        IArrayTypeSymbol array => IsUnresolved(array.ElementType),
        INamedTypeSymbol named => named.TypeArguments.Any(IsUnresolved)
            || (named.ContainingType is not null && IsUnresolved(named.ContainingType)),
        _ => false
    };

    internal static Location ResolveMappedLocation(IInvocationOperation open, IOperation? attribute)
    {
        if (attribute is not null && TryFindMappedLocation(attribute.Syntax, out var mapped))
            return mapped;

        foreach (var argument in open.Arguments)
        {
            if (TryFindMappedLocation(argument.Syntax, out mapped))
                return mapped;
        }

        return TryFindMappedLocation(open.Syntax, out mapped) ? mapped : open.Syntax.GetLocation();
    }

    private static bool TryFindMappedLocation(SyntaxNode root, out Location location)
    {
        foreach (var node in root.DescendantNodesAndSelf())
        {
            var candidate = node.GetLocation();
            var mappedSpan = candidate.GetMappedLineSpan();
            if (mappedSpan.HasMappedPath && mappedSpan.IsValid && !string.IsNullOrEmpty(mappedSpan.Path))
            {
                location = candidate;
                return true;
            }
        }

        location = Location.None;
        return false;
    }
}
