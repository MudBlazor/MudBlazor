// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Immutable;

namespace MudBlazor.Analyzers;

/// <summary>
/// Reports <c>MUD0004</c> when a selectable <c>MudListItem&lt;T&gt;</c>, <c>MudChip&lt;T&gt;</c>, or
/// <c>MudTreeViewItem&lt;T&gt;</c> sets <c>Text</c> without <c>Value</c> for a non-<see cref="string"/> type argument,
/// or when any <c>MudToggleItem&lt;T&gt;</c> sets <c>Text</c> without <c>Value</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MudItemTextWithoutValueAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "MUD0004";
    public const string ClassNamePropertyKey = "ClassName";
    public const string ComponentNamePropertyKey = "ComponentName";
    public const string TypeArgumentPropertyKey = "TypeArgument";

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

    private enum TrackedItemKind
    {
        None,
        ListItem,
        Chip,
        ToggleItem,
        TreeViewItem
    }

    [Flags]
    private enum SelectableContainers
    {
        None = 0,
        List = 1 << 0,
        ChipSet = 1 << 1,
        TreeView = 1 << 2
    }

    private readonly struct SelectableContext
    {
        public static readonly SelectableContext None = default;

        public SelectableContext(
            SelectableContainers containers,
            ITypeSymbol? selectableListType,
            ITypeSymbol? selectableChipSetType,
            ITypeSymbol? selectableTreeViewType)
        {
            Containers = containers;
            SelectableListType = selectableListType;
            SelectableChipSetType = selectableChipSetType;
            SelectableTreeViewType = selectableTreeViewType;
        }

        public SelectableContainers Containers { get; }
        public ITypeSymbol? SelectableListType { get; }
        public ITypeSymbol? SelectableChipSetType { get; }
        public ITypeSymbol? SelectableTreeViewType { get; }
    }

    private sealed class OpenComponentState
    {
        public INamedTypeSymbol? Component { get; set; }
        public TrackedItemKind Kind { get; set; }
        public ITypeSymbol? TypeArg { get; set; }
        public SelectableContainers ContainerKind { get; set; }
        public ITypeSymbol? ContainerTypeArg { get; set; }
        public bool ContainerHasSelection { get; set; }
        public IInvocationOperation? TextInvocation { get; set; }
        public bool HasValue { get; set; }
        public bool IsExempt { get; set; }
        public List<IOperation>? DeferredArguments { get; set; }

        public SelectableContainers LastContainerKind { get; set; }
        public ITypeSymbol? LastContainerTypeArg { get; set; }
        public bool LastContainerHasSelection { get; set; }

        public void ResetCurrent()
        {
            Component = null;
            Kind = TrackedItemKind.None;
            TypeArg = null;
            ContainerKind = SelectableContainers.None;
            ContainerTypeArg = null;
            ContainerHasSelection = false;
            TextInvocation = null;
            HasValue = false;
            IsExempt = false;
            DeferredArguments = null;
        }
    }

    private sealed class AnalyzerContext
    {
        private readonly IEqualityComparer<ISymbol?> _symbolComparer = new MetadataSymbolComparer();
        private readonly INamedTypeSymbol? _componentBaseSymbol;
        private readonly INamedTypeSymbol? _renderTreeBuilderSymbol;
        private readonly INamedTypeSymbol? _mudListType;
        private readonly INamedTypeSymbol? _mudListItemType;
        private readonly INamedTypeSymbol? _mudChipSetType;
        private readonly INamedTypeSymbol? _mudChipType;
        private readonly INamedTypeSymbol? _mudToggleItemType;
        private readonly INamedTypeSymbol? _mudTreeViewType;
        private readonly INamedTypeSymbol? _mudTreeViewItemType;

        public AnalyzerContext(Compilation compilation)
        {
            _componentBaseSymbol = compilation.GetBestTypeByMetadataName("Microsoft.AspNetCore.Components.ComponentBase");
            _renderTreeBuilderSymbol = compilation.GetBestTypeByMetadataName("Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder");
            _mudListType = compilation.GetBestTypeByMetadataName("MudBlazor.MudList`1");
            _mudListItemType = compilation.GetBestTypeByMetadataName("MudBlazor.MudListItem`1");
            _mudChipSetType = compilation.GetBestTypeByMetadataName("MudBlazor.MudChipSet`1");
            _mudChipType = compilation.GetBestTypeByMetadataName("MudBlazor.MudChip`1");
            _mudToggleItemType = compilation.GetBestTypeByMetadataName("MudBlazor.MudToggleItem`1");
            _mudTreeViewType = compilation.GetBestTypeByMetadataName("MudBlazor.MudTreeView`1");
            _mudTreeViewItemType = compilation.GetBestTypeByMetadataName("MudBlazor.MudTreeViewItem`1");
        }

        public bool IsValid =>
            _componentBaseSymbol is not null
            && _renderTreeBuilderSymbol is not null
            && (_mudListItemType is not null
                || _mudChipType is not null
                || _mudToggleItemType is not null
                || _mudTreeViewItemType is not null);

        public void AnalyzeBlock(OperationAnalysisContext context)
        {
            try
            {
                // Traverse top-down from outermost blocks only so enclosing container selection state flows into nested fragments and loops.
                if (HasAncestorBlock(context.Operation))
                {
                    return;
                }

                var classSymbol = context.Operation.GetClassSymbol(context);
                if (classSymbol is not null && classSymbol.IsOrInheritFrom(_componentBaseSymbol, _symbolComparer))
                {
                    TraverseBlock(
                        context,
                        (IBlockOperation)context.Operation,
                        classSymbol.ToDisplayString(),
                        typeSubstitution: null,
                        enclosingSelectable: SelectableContext.None,
                        reportLocationOverride: null);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }

        private static bool HasAncestorBlock(IOperation operation)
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

        private void TraverseOperation(
            OperationAnalysisContext context,
            IOperation operation,
            string className,
            Dictionary<ITypeParameterSymbol, ITypeSymbol>? typeSubstitution,
            SelectableContext enclosingSelectable,
            IInvocationOperation? reportLocationOverride)
        {
            if (operation is IBlockOperation block)
            {
                TraverseBlock(context, block, className, typeSubstitution, enclosingSelectable, reportLocationOverride);
                return;
            }

            foreach (var child in operation.ChildOperations)
            {
                TraverseOperation(context, child, className, typeSubstitution, enclosingSelectable, reportLocationOverride);
            }
        }

        private (SelectableContainers ContainerKind, ITypeSymbol? ContainerTypeArg, bool HasSelectionParameter) TraverseBlock(
            OperationAnalysisContext context,
            IBlockOperation block,
            string className,
            Dictionary<ITypeParameterSymbol, ITypeSymbol>? typeSubstitution,
            SelectableContext enclosingSelectable,
            IInvocationOperation? reportLocationOverride)
        {
            var state = new OpenComponentState();

            foreach (var operation in block.Operations)
            {
                if (operation is not IExpressionStatementOperation { Operation: IInvocationOperation invocation })
                {
                    TraverseOperation(context, operation, className, typeSubstitution, enclosingSelectable, reportLocationOverride);
                    continue;
                }

                var targetMethod = invocation.TargetMethod;

                if (targetMethod.ContainingType.IsEqualTo(_renderTreeBuilderSymbol))
                {
                    HandleRenderTreeBuilderInvocation(context, invocation, targetMethod, state, className, typeSubstitution, enclosingSelectable, reportLocationOverride);
                }
                else if (string.Equals(targetMethod.ContainingType.MetadataName, "TypeInference", StringComparison.Ordinal))
                {
                    HandleTypeInferenceInvocation(context, invocation, targetMethod, className, typeSubstitution, enclosingSelectable, reportLocationOverride);
                }
                else
                {
                    TraverseOperation(context, operation, className, typeSubstitution, enclosingSelectable, reportLocationOverride);
                }
            }

            return (state.LastContainerKind, state.LastContainerTypeArg, state.LastContainerHasSelection);
        }

        private void HandleRenderTreeBuilderInvocation(
            OperationAnalysisContext context,
            IInvocationOperation invocation,
            IMethodSymbol targetMethod,
            OpenComponentState state,
            string className,
            Dictionary<ITypeParameterSymbol, ITypeSymbol>? typeSubstitution,
            SelectableContext enclosingSelectable,
            IInvocationOperation? reportLocationOverride)
        {
            if (string.Equals(targetMethod.Name, "OpenComponent", StringComparison.Ordinal) && targetMethod.TypeArguments.Length == 1)
            {
                HandleOpenComponent(targetMethod, state, typeSubstitution);
            }
            else if (string.Equals(targetMethod.Name, "CloseComponent", StringComparison.Ordinal))
            {
                HandleCloseComponent(context, state, className, typeSubstitution, enclosingSelectable, reportLocationOverride);
            }
            else if (targetMethod.Name is "AddAttribute" or "AddComponentParameter")
            {
                HandleAttributeInvocation(context, invocation, targetMethod, state, className, typeSubstitution, enclosingSelectable, reportLocationOverride);
            }
            else if (state.Kind != TrackedItemKind.None && string.Equals(targetMethod.Name, "AddMultipleAttributes", StringComparison.Ordinal))
            {
                // Value may be supplied dynamically through @attributes.
                state.HasValue = true;
            }
            else
            {
                TraverseArguments(context, invocation, className, typeSubstitution, enclosingSelectable, reportLocationOverride);
            }
        }

        private void HandleOpenComponent(
            IMethodSymbol targetMethod,
            OpenComponentState state,
            Dictionary<ITypeParameterSymbol, ITypeSymbol>? typeSubstitution)
        {
            state.ResetCurrent();

            if (targetMethod.TypeArguments[0] is not INamedTypeSymbol componentType)
            {
                return;
            }

            state.Component = componentType;
            var (containerKind, containerTypeArg) = GetContainer(componentType, typeSubstitution);
            state.ContainerKind = containerKind;
            state.ContainerTypeArg = containerTypeArg;
            if (TryGetTrackedItem(componentType, typeSubstitution, out var kind, out var typeArg))
            {
                state.Kind = kind;
                state.TypeArg = typeArg;
            }
        }

        private void HandleCloseComponent(
            OperationAnalysisContext context,
            OpenComponentState state,
            string className,
            Dictionary<ITypeParameterSymbol, ITypeSymbol>? typeSubstitution,
            SelectableContext enclosingSelectable,
            IInvocationOperation? reportLocationOverride)
        {
            if (state.Component is not null
                && state.Kind != TrackedItemKind.None
                && state.TypeArg is not null
                && state.TextInvocation is not null
                && !state.HasValue
                && !state.IsExempt
                && ShouldReport(state.Kind, state.TypeArg, enclosingSelectable))
            {
                var typeDisplay = state.TypeArg.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
                var reason = state.Kind == TrackedItemKind.ToggleItem
                    ? Resources.MUD0004ToggleItemReason
                    : Resources.MUD0004StringFallbackReason;
                Report(context, reportLocationOverride ?? state.TextInvocation, state.Component.Name, typeDisplay, reason, className);
            }

            if (state.ContainerKind != SelectableContainers.None)
            {
                state.LastContainerKind = state.ContainerKind;
                state.LastContainerTypeArg = state.ContainerTypeArg;
                state.LastContainerHasSelection = state.ContainerHasSelection;
            }

            var childSelectable = UpdateSelectableContext(enclosingSelectable, state.ContainerKind, state.ContainerTypeArg, state.ContainerHasSelection);
            if (state.DeferredArguments is not null)
            {
                foreach (var arg in state.DeferredArguments)
                {
                    TraverseOperation(context, arg, className, typeSubstitution, childSelectable, reportLocationOverride);
                }
            }

            state.ResetCurrent();
        }

        private void HandleAttributeInvocation(
            OperationAnalysisContext context,
            IInvocationOperation invocation,
            IMethodSymbol targetMethod,
            OpenComponentState state,
            string className,
            Dictionary<ITypeParameterSymbol, ITypeSymbol>? typeSubstitution,
            SelectableContext enclosingSelectable,
            IInvocationOperation? reportLocationOverride)
        {
            if (state.Component is null)
            {
                TraverseArguments(context, invocation, className, typeSubstitution, enclosingSelectable, reportLocationOverride);
                return;
            }

            if (targetMethod.Parameters.Length >= 2 && targetMethod.Parameters[1].Type.IsString())
            {
                var nameConstant = invocation.Arguments[1].Value.ConstantValue;
                if (nameConstant.HasValue && nameConstant.Value is string attributeName)
                {
                    RecordComponentAttribute(invocation, attributeName, state);
                }
            }

            state.DeferredArguments ??= new List<IOperation>();
            for (var i = 2; i < invocation.Arguments.Length; i++)
            {
                state.DeferredArguments.Add(invocation.Arguments[i]);
            }
        }

        private static void RecordComponentAttribute(IInvocationOperation invocation, string attributeName, OpenComponentState state)
        {
            if (state.ContainerKind != SelectableContainers.None && IsSelectionParameter(attributeName))
            {
                state.ContainerHasSelection = true;
            }

            if (state.Kind == TrackedItemKind.None)
            {
                return;
            }

            if (attributeName.Equals("Text", StringComparison.OrdinalIgnoreCase))
            {
                state.TextInvocation = invocation;
            }
            else if (attributeName.Equals("Value", StringComparison.OrdinalIgnoreCase))
            {
                state.HasValue = true;
            }
            else if (IsExemptionParameter(state.Kind, attributeName))
            {
                state.IsExempt = true;
            }
        }

        private void HandleTypeInferenceInvocation(
            OperationAnalysisContext context,
            IInvocationOperation invocation,
            IMethodSymbol targetMethod,
            string className,
            Dictionary<ITypeParameterSymbol, ITypeSymbol>? typeSubstitution,
            SelectableContext enclosingSelectable,
            IInvocationOperation? reportLocationOverride)
        {
            var childSelectable = enclosingSelectable;
            var method = GetDeclarationInFilterTree(context, targetMethod);
            if (method is not null)
            {
                var op = context.Compilation.GetSemanticModel(method.SyntaxTree).GetOperation(method, context.CancellationToken);
                var helperBlock = op?.ChildOperations.OfType<IBlockOperation>().SingleOrDefault();
                if (helperBlock is not null)
                {
                    var substitution = BuildTypeSubstitution(targetMethod, typeSubstitution);
                    var (helperContainerKind, helperContainerTypeArg, helperHasSelection) = TraverseBlock(
                        context,
                        helperBlock,
                        className,
                        substitution,
                        enclosingSelectable,
                        reportLocationOverride ?? invocation);
                    childSelectable = UpdateSelectableContext(enclosingSelectable, helperContainerKind, helperContainerTypeArg, helperHasSelection);
                }
            }

            // Traverse call-site arguments (such as ChildContent or ItemTemplate lambdas) with the inferred container's selection context.
            TraverseArguments(context, invocation, className, typeSubstitution, childSelectable, reportLocationOverride);
        }

        private void TraverseArguments(
            OperationAnalysisContext context,
            IInvocationOperation invocation,
            string className,
            Dictionary<ITypeParameterSymbol, ITypeSymbol>? typeSubstitution,
            SelectableContext enclosingSelectable,
            IInvocationOperation? reportLocationOverride)
        {
            foreach (var argument in invocation.Arguments)
            {
                TraverseOperation(context, argument, className, typeSubstitution, enclosingSelectable, reportLocationOverride);
            }
        }

        private static SelectableContext UpdateSelectableContext(
            SelectableContext enclosing,
            SelectableContainers containerKind,
            ITypeSymbol? containerTypeArg,
            bool hasSelection)
        {
            if (containerKind == SelectableContainers.None)
            {
                return enclosing;
            }

            if (containerKind == SelectableContainers.List)
            {
                return UpdateListContext(enclosing, containerTypeArg, hasSelection);
            }

            var updatedContainers = hasSelection
                ? enclosing.Containers | containerKind
                : enclosing.Containers & ~containerKind;
            var chipSetType = containerKind == SelectableContainers.ChipSet
                ? (hasSelection ? containerTypeArg : null)
                : enclosing.SelectableChipSetType;
            var treeViewType = containerKind == SelectableContainers.TreeView
                ? (hasSelection ? containerTypeArg : null)
                : enclosing.SelectableTreeViewType;

            return new SelectableContext(updatedContainers, enclosing.SelectableListType, chipSetType, treeViewType);
        }

        private static SelectableContext UpdateListContext(
            SelectableContext enclosing,
            ITypeSymbol? containerTypeArg,
            bool hasSelection)
        {
            if (hasSelection)
            {
                return new SelectableContext(
                    enclosing.Containers | SelectableContainers.List,
                    containerTypeArg,
                    enclosing.SelectableChipSetType,
                    enclosing.SelectableTreeViewType);
            }

            // Same-type nested MudList<T> inherits ParentList.TopLevelList and participates in root selection.
            var inheritsListSelection = (enclosing.Containers & SelectableContainers.List) != 0
                && enclosing.SelectableListType is not null
                && containerTypeArg is not null
                && SymbolEqualityComparer.Default.Equals(enclosing.SelectableListType, containerTypeArg);

            return inheritsListSelection
                ? enclosing
                : new SelectableContext(
                    enclosing.Containers & ~SelectableContainers.List,
                    null,
                    enclosing.SelectableChipSetType,
                    enclosing.SelectableTreeViewType);
        }

        private (SelectableContainers Kind, ITypeSymbol? TypeArg) GetContainer(
            INamedTypeSymbol componentType,
            Dictionary<ITypeParameterSymbol, ITypeSymbol>? typeSubstitution)
        {
            var current = componentType;
            while (current is not null)
            {
                var containerKind = GetContainerKind(current.OriginalDefinition);
                if (containerKind != SelectableContainers.None)
                {
                    var typeArg = current.TypeArguments.Length == 1
                        ? ResolveType(current.TypeArguments[0], typeSubstitution)
                        : null;
                    return (containerKind, typeArg);
                }

                current = current.BaseType;
            }

            return (SelectableContainers.None, null);
        }

        private SelectableContainers GetContainerKind(INamedTypeSymbol original)
        {
            if (_mudListType is not null && original.IsEqualTo(_mudListType, _symbolComparer))
            {
                return SelectableContainers.List;
            }

            if (_mudChipSetType is not null && original.IsEqualTo(_mudChipSetType, _symbolComparer))
            {
                return SelectableContainers.ChipSet;
            }

            if (_mudTreeViewType is not null && original.IsEqualTo(_mudTreeViewType, _symbolComparer))
            {
                return SelectableContainers.TreeView;
            }

            return SelectableContainers.None;
        }

        private static bool IsSelectionParameter(string attributeName)
        {
            return attributeName.Equals("SelectedValue", StringComparison.OrdinalIgnoreCase)
                || attributeName.Equals("SelectedValueChanged", StringComparison.OrdinalIgnoreCase)
                || attributeName.Equals("SelectedValues", StringComparison.OrdinalIgnoreCase)
                || attributeName.Equals("SelectedValuesChanged", StringComparison.OrdinalIgnoreCase)
                || attributeName.Equals("SelectionMode", StringComparison.OrdinalIgnoreCase);
        }

        private static bool ShouldReport(TrackedItemKind kind, ITypeSymbol typeArg, SelectableContext enclosingSelectable)
        {
            if (typeArg is IErrorTypeSymbol)
            {
                return false;
            }

            if (kind == TrackedItemKind.ToggleItem)
            {
                // MudToggleGroup never falls back to Text for Value, even when T is string.
                return true;
            }

            var matchingContainerType = kind switch
            {
                TrackedItemKind.ListItem when (enclosingSelectable.Containers & SelectableContainers.List) != 0 => enclosingSelectable.SelectableListType,
                TrackedItemKind.Chip when (enclosingSelectable.Containers & SelectableContainers.ChipSet) != 0 => enclosingSelectable.SelectableChipSetType,
                TrackedItemKind.TreeViewItem when (enclosingSelectable.Containers & SelectableContainers.TreeView) != 0 => enclosingSelectable.SelectableTreeViewType,
                _ => null
            };

            if (matchingContainerType is null || !SymbolEqualityComparer.Default.Equals(matchingContainerType, typeArg))
            {
                return false;
            }

            return typeArg.SpecialType != SpecialType.System_String;
        }

        private bool TryGetTrackedItem(
            INamedTypeSymbol componentType,
            Dictionary<ITypeParameterSymbol, ITypeSymbol>? typeSubstitution,
            out TrackedItemKind kind,
            out ITypeSymbol? typeArg)
        {
            var current = componentType;
            while (current is not null)
            {
                kind = GetKind(current.OriginalDefinition);
                if (kind != TrackedItemKind.None && current.TypeArguments.Length == 1)
                {
                    typeArg = ResolveType(current.TypeArguments[0], typeSubstitution);
                    return true;
                }

                current = current.BaseType;
            }

            kind = TrackedItemKind.None;
            typeArg = null;
            return false;
        }

        private TrackedItemKind GetKind(INamedTypeSymbol originalDefinition)
        {
            if (_mudListItemType is not null && originalDefinition.IsEqualTo(_mudListItemType, _symbolComparer))
            {
                return TrackedItemKind.ListItem;
            }

            if (_mudChipType is not null && originalDefinition.IsEqualTo(_mudChipType, _symbolComparer))
            {
                return TrackedItemKind.Chip;
            }

            if (_mudToggleItemType is not null && originalDefinition.IsEqualTo(_mudToggleItemType, _symbolComparer))
            {
                return TrackedItemKind.ToggleItem;
            }

            if (_mudTreeViewItemType is not null && originalDefinition.IsEqualTo(_mudTreeViewItemType, _symbolComparer))
            {
                return TrackedItemKind.TreeViewItem;
            }

            return TrackedItemKind.None;
        }

        private static bool IsExemptionParameter(TrackedItemKind kind, string attributeName)
        {
            return kind switch
            {
                TrackedItemKind.ListItem =>
                    attributeName.Equals("Href", StringComparison.OrdinalIgnoreCase)
                    || attributeName.Equals("NestedList", StringComparison.OrdinalIgnoreCase),
                TrackedItemKind.Chip =>
                    attributeName.Equals("Href", StringComparison.OrdinalIgnoreCase),
                TrackedItemKind.TreeViewItem =>
                    attributeName.Equals("ChildContent", StringComparison.OrdinalIgnoreCase)
                    || attributeName.Equals("Items", StringComparison.OrdinalIgnoreCase),
                _ => false
            };
        }

        private static Dictionary<ITypeParameterSymbol, ITypeSymbol>? BuildTypeSubstitution(
            IMethodSymbol targetMethod,
            Dictionary<ITypeParameterSymbol, ITypeSymbol>? outerSubstitution)
        {
            if (targetMethod.TypeParameters.Length == 0 || targetMethod.TypeArguments.Length != targetMethod.TypeParameters.Length)
            {
                return outerSubstitution;
            }

            var map = new Dictionary<ITypeParameterSymbol, ITypeSymbol>(SymbolEqualityComparer.Default);
            for (var i = 0; i < targetMethod.TypeParameters.Length; i++)
            {
                var param = targetMethod.OriginalDefinition.TypeParameters[i];
                var arg = ResolveType(targetMethod.TypeArguments[i], outerSubstitution);
                map[param] = arg;
            }

            return map;
        }

        private static ITypeSymbol ResolveType(ITypeSymbol type, Dictionary<ITypeParameterSymbol, ITypeSymbol>? substitution)
        {
            if (substitution is not null
                && type is ITypeParameterSymbol typeParam
                && substitution.TryGetValue(typeParam, out var resolved))
            {
                return resolved;
            }

            return type;
        }

        private static MethodDeclarationSyntax? GetDeclarationInFilterTree(OperationAnalysisContext context, IMethodSymbol method)
        {
            foreach (var reference in method.OriginalDefinition.DeclaringSyntaxReferences)
            {
                if (reference.SyntaxTree == context.FilterTree && reference.GetSyntax(context.CancellationToken) is MethodDeclarationSyntax declaration)
                {
                    return declaration;
                }
            }

            return null;
        }

        private static void Report(
            OperationAnalysisContext context,
            IInvocationOperation invocation,
            string componentName,
            string typeArgument,
            string reason,
            string className)
        {
            var generatedLocation = invocation.Syntax.GetLocation();
            var location = GetBestRazorLocation(invocation);

            var properties = ImmutableDictionary<string, string?>.Empty
                .Add(ClassNamePropertyKey, className)
                .Add(ComponentNamePropertyKey, componentName)
                .Add(TypeArgumentPropertyKey, typeArgument);

            context.ReportDiagnostic(Diagnostic.Create(
                Descriptor,
                location,
                additionalLocations: new[] { generatedLocation },
                properties: properties,
                messageArgs: new object[] { componentName, typeArgument, reason }));
        }

        private static Location GetBestRazorLocation(IInvocationOperation invocation)
        {
            foreach (var argument in invocation.Arguments)
            {
                foreach (var node in argument.Syntax.DescendantNodesAndSelf())
                {
                    var location = node.GetLocation();
                    var mappedSpan = location.GetMappedLineSpan();
                    if (mappedSpan.HasMappedPath && mappedSpan.IsValid && !string.IsNullOrEmpty(mappedSpan.Path))
                    {
                        return location;
                    }
                }
            }

            return invocation.Syntax.GetLocation();
        }
    }
}
