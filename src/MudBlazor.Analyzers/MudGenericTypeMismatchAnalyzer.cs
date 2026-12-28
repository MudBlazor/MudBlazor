// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Concurrent;
using System.Collections.Immutable;

namespace MudBlazor.Analyzers;

/// <summary>
/// Reports <c>MUD0004</c> when a MudBlazor child component's generic type argument does not match
/// its enclosing parent container's generic type argument.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MudGenericTypeMismatchAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "MUD0004";
    public const string ClassNamePropertyKey = "ClassName";
    public const string ParentComponentPropertyKey = "ParentComponent";
    public const string ChildComponentPropertyKey = "ChildComponent";
    public const string ParentTypePropertyKey = "ParentType";
    public const string ChildTypePropertyKey = "ChildType";
    public const string ChildIsGenericPropertyKey = "ChildIsGeneric";

    private const string Category = "Usage";

    private static readonly LocalizableString _title = new LocalizableResourceString(nameof(Resources.MUD0004Title), Resources.ResourceManager, typeof(Resources));
    private static readonly LocalizableString _messageFormat = new LocalizableResourceString(nameof(Resources.MUD0004MessageFormat), Resources.ResourceManager, typeof(Resources));
    private static readonly LocalizableString _description = new LocalizableResourceString(nameof(Resources.MUD0004Description), Resources.ResourceManager, typeof(Resources));
    private static readonly LocalizableString _helpLinkUrl = new LocalizableResourceString(nameof(Resources.HelpLinkUrl), Resources.ResourceManager, typeof(Resources));

    public static readonly DiagnosticDescriptor Descriptor = new(
        id: DiagnosticId,
        title: _title,
        messageFormat: _messageFormat,
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: _description,
        helpLinkUri: _helpLinkUrl.ToString());

    private static readonly ImmutableArray<DiagnosticDescriptor> _supportedDiagnostics = ImmutableArray.Create(Descriptor);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => _supportedDiagnostics;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(ctx =>
        {
            var analyzerContext = new AnalyzerContext(ctx.Compilation);
            if (analyzerContext.IsValid)
            {
                ctx.RegisterOperationAction(analyzerContext.AnalyzeBlock, OperationKind.Block);
            }
        });
    }

    private enum ComponentFamily
    {
        None = 0,
        Select,
        Radio,
        Chip,
        List,
        Toggle,
        TreeView,
        DropZone,
        DataGrid
    }

    private readonly struct ComponentRole(ComponentFamily family, bool isParent, ITypeSymbol? typeArgument)
    {
        public ComponentFamily Family { get; } = family;
        public bool IsParent { get; } = isParent;
        public ITypeSymbol? TypeArgument { get; } = typeArgument;
    }

    private sealed class Parent(INamedTypeSymbol component, ComponentRole role, Parent? next)
    {
        public INamedTypeSymbol Component { get; } = component;
        public ComponentRole Role { get; } = role;
        private Parent? Next { get; } = next;

        public Parent? FindMismatch(Compilation compilation, ComponentRole child)
        {
            if (child.TypeArgument is null || RazorRenderTreeHelper.IsUnresolved(child.TypeArgument))
                return null;

            Parent? nearest = null;
            for (var parent = this; parent is not null; parent = parent.Next)
            {
                if (parent.Role.Family != child.Family)
                    continue;

                var type = parent.Role.TypeArgument;
                if (type is null || RazorRenderTreeHelper.IsUnresolved(type) || compilation.ClassifyCommonConversion(type, child.TypeArgument).IsIdentity)
                    return null;

                nearest ??= parent;
                // IMudSelect and IMudRadioGroup shadow outer parents. Generic cascades can match any ancestor.
                if (child.Family is ComponentFamily.Select or ComponentFamily.Radio)
                    break;
            }

            return nearest;
        }
    }

    private sealed class AnalyzerContext
    {
        private readonly IEqualityComparer<ISymbol?> _symbolComparer = new MetadataSymbolComparer();
        private readonly Compilation _compilation;
        private readonly HashSet<INamedTypeSymbol> _layouts = new(SymbolEqualityComparer.Default);
        private readonly INamedTypeSymbol? _componentBaseSymbol;
        private readonly INamedTypeSymbol? _renderTreeBuilderSymbol;
        private readonly (ComponentFamily Family, INamedTypeSymbol? Parent, INamedTypeSymbol? Child)[] _pairs;
        private readonly ConcurrentDictionary<INamedTypeSymbol, ComponentRole> _roleCache = new(SymbolEqualityComparer.Default);
        private readonly ConcurrentDictionary<IMethodSymbol, INamedTypeSymbol?> _typeInferenceCache = new(SymbolEqualityComparer.Default);

        public AnalyzerContext(Compilation compilation)
        {
            _compilation = compilation;
            string[] layouts =
            [
                "MudBlazor.MudStack", "MudBlazor.MudPaper", "MudBlazor.MudGrid", "MudBlazor.MudItem",
                "MudBlazor.MudContainer", "Microsoft.AspNetCore.Components.Authorization.AuthorizeView"
            ];
            foreach (var name in layouts)
            {
                if (compilation.GetBestTypeByMetadataName(name) is { } layout)
                    _layouts.Add(layout);
            }

            _componentBaseSymbol = compilation.GetBestTypeByMetadataName("Microsoft.AspNetCore.Components.ComponentBase");
            _renderTreeBuilderSymbol = compilation.GetBestTypeByMetadataName("Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder");

            _pairs =
            [
                (ComponentFamily.Select, compilation.GetBestTypeByMetadataName("MudBlazor.MudSelect`1"), compilation.GetBestTypeByMetadataName("MudBlazor.MudSelectItem`1")),
                (ComponentFamily.Radio, compilation.GetBestTypeByMetadataName("MudBlazor.MudRadioGroup`1"), compilation.GetBestTypeByMetadataName("MudBlazor.MudRadio`1")),
                (ComponentFamily.Chip, compilation.GetBestTypeByMetadataName("MudBlazor.MudChipSet`1"), compilation.GetBestTypeByMetadataName("MudBlazor.MudChip`1")),
                (ComponentFamily.List, compilation.GetBestTypeByMetadataName("MudBlazor.MudList`1"), compilation.GetBestTypeByMetadataName("MudBlazor.MudListItem`1")),
                (ComponentFamily.Toggle, compilation.GetBestTypeByMetadataName("MudBlazor.MudToggleGroup`1"), compilation.GetBestTypeByMetadataName("MudBlazor.MudToggleItem`1")),
                (ComponentFamily.TreeView, compilation.GetBestTypeByMetadataName("MudBlazor.MudTreeView`1"), compilation.GetBestTypeByMetadataName("MudBlazor.MudTreeViewItem`1")),
                (ComponentFamily.DropZone, compilation.GetBestTypeByMetadataName("MudBlazor.MudDropContainer`1"), compilation.GetBestTypeByMetadataName("MudBlazor.MudDropZone`1")),
                (ComponentFamily.DataGrid, compilation.GetBestTypeByMetadataName("MudBlazor.MudDataGrid`1"), compilation.GetBestTypeByMetadataName("MudBlazor.Column`1"))
            ];
        }

        public bool IsValid =>
            _componentBaseSymbol is not null
            && _renderTreeBuilderSymbol is not null
            && _pairs.Any(p => p.Parent is not null && p.Child is not null);

        public void AnalyzeBlock(OperationAnalysisContext context)
        {
            if (RazorRenderTreeHelper.HasAncestorBlock(context.Operation))
                return;

            var component = context.ContainingSymbol.ContainingType;
            if (component is not null && component.IsOrInheritFrom(_componentBaseSymbol, _symbolComparer))
                VisitBlock(context, (IBlockOperation)context.Operation, null);
        }

        private void VisitBlock(OperationAnalysisContext context, IBlockOperation block, Parent? parents)
        {
            Parent? contentParents = parents;
            IInvocationOperation? open = null;
            INamedTypeSymbol? component = null;
            Parent? mismatch = null;
            IOperation? attribute = null;

            foreach (var statement in block.Operations)
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                if (statement is not IExpressionStatementOperation { Operation: IInvocationOperation invocation })
                {
                    VisitNestedBlocks(context, statement, parents);
                    continue;
                }

                var method = invocation.TargetMethod;
                if (method.ContainingType.IsEqualTo(_renderTreeBuilderSymbol))
                {
                    if (method.Name == "OpenComponent")
                    {
                        open = invocation;
                        component = method.TypeArguments.FirstOrDefault() as INamedTypeSymbol;
                        attribute = null;
                        contentParents = GetContentParents(component, parents, out mismatch);
                    }
                    else if (method.Name == "CloseComponent")
                    {
                        if (mismatch is not null && component is not null && open is not null)
                            ReportMismatch(context, component, mismatch, open, attribute);

                        open = null;
                        contentParents = parents;
                    }
                    else
                    {
                        if (mismatch is not null && method.Name is ("AddAttribute" or "AddComponentParameter")
                            && invocation.Arguments.Length >= 3)
                            attribute ??= invocation.Arguments[2].Value;

                        VisitNestedBlocks(context, invocation, contentParents);
                    }
                }
                else if (RazorRenderTreeHelper.IsTypeInferenceMethod(method, _renderTreeBuilderSymbol))
                {
                    if (!_typeInferenceCache.TryGetValue(method, out var inferred))
                    {
                        inferred = RazorRenderTreeHelper.GetInferredComponent(context, method, _renderTreeBuilderSymbol);
                        _typeInferenceCache.TryAdd(method, inferred);
                    }

                    var inferredParents = GetContentParents(inferred, parents, out var inferredMismatch);
                    if (inferredMismatch is not null && inferred is not null)
                        ReportMismatch(context, inferred, inferredMismatch, invocation, null);

                    VisitNestedBlocks(context, invocation, inferredParents);
                }
                else
                {
                    VisitNestedBlocks(context, invocation, parents);
                }
            }
        }

        private void VisitNestedBlocks(OperationAnalysisContext context, IOperation operation, Parent? parents)
        {
            if (operation is IBlockOperation block)
            {
                VisitBlock(context, block, parents);
                return;
            }

            foreach (var child in operation.ChildOperations)
                VisitNestedBlocks(context, child, parents);
        }

        private Parent? GetContentParents(INamedTypeSymbol? component, Parent? parents, out Parent? mismatch)
        {
            mismatch = null;
            if (component is null)
                return null;

            var role = GetRole(component);

            // MudSelect renders the items inside a popover with its own MudList.
            if (role.IsParent)
                return new Parent(component, role, role.Family == ComponentFamily.Select ? null : parents);

            if (role.Family != ComponentFamily.None)
            {
                mismatch = parents?.FindMismatch(_compilation, role);
                return parents;
            }

            // Unknown wrappers can provide their own cascading parent.
            return _layouts.Contains(component) ? parents : null;
        }

        private ComponentRole GetRole(INamedTypeSymbol component)
        {
            if (_roleCache.TryGetValue(component, out var role))
                return role;

            for (var current = component; current is not null; current = current.BaseType)
            {
                if (current.TypeArguments.Length != 1)
                    continue;

                foreach (var (family, parent, child) in _pairs)
                {
                    var isParent = current.OriginalDefinition.IsEqualTo(parent);
                    if (isParent || current.OriginalDefinition.IsEqualTo(child))
                    {
                        role = new ComponentRole(family, isParent, current.TypeArguments[0]);
                        _roleCache.TryAdd(component, role);
                        return role;
                    }
                }
            }

            _roleCache.TryAdd(component, default);
            return default;
        }

        private void ReportMismatch(OperationAnalysisContext context, INamedTypeSymbol childComponent,
            Parent parent, IInvocationOperation open, IOperation? attribute)
        {
            var className = context.ContainingSymbol.ContainingType.ToDisplayString();
            var childType = GetRole(childComponent).TypeArgument!;
            var parentType = parent.Role.TypeArgument!;
            var parentComponentName = parent.Component.Name;
            var childTypeDisplay = childType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            var parentTypeDisplay = parentType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            if (childTypeDisplay == parentTypeDisplay)
            {
                childTypeDisplay = childType.ToDisplayString();
                parentTypeDisplay = parentType.ToDisplayString();
            }

            var location = RazorRenderTreeHelper.ResolveMappedLocation(open, attribute);

            var properties = ImmutableDictionary.CreateBuilder<string, string?>();
            properties.Add(ClassNamePropertyKey, className);
            properties.Add(ParentComponentPropertyKey, parentComponentName);
            properties.Add(ChildComponentPropertyKey, childComponent.Name);
            properties.Add(ParentTypePropertyKey, parentTypeDisplay);
            properties.Add(ChildTypePropertyKey, childTypeDisplay);
            properties.Add(ChildIsGenericPropertyKey, childComponent.OriginalDefinition.Arity > 0 ? "true" : "false");

            context.ReportDiagnostic(Diagnostic.Create(
                descriptor: Descriptor,
                location: location,
                properties: properties.ToImmutable(),
                messageArgs: [childComponent.Name, childTypeDisplay, parentComponentName, parentTypeDisplay]));
        }
    }
}
