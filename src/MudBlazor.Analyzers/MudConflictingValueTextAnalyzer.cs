// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis.Text;

namespace MudBlazor.Analyzers;

/// <summary>
/// Reports <c>MUD0003</c> when a MudBlazor input or picker sets <c>Text</c> alongside its primary value parameter
/// (<c>Value</c>, <c>SelectedValues</c>, <c>Date</c>, <c>DateRange</c>, or <c>Time</c>).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MudConflictingValueTextAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "MUD0003";
    public const string ClassNamePropertyKey = "ClassName";
    public const string ConflictingParameterPropertyKey = "ConflictingParameter";
    public const string ComponentNamePropertyKey = "ComponentName";

    private const string Category = "Usage";

    private static readonly LocalizableString _title = new LocalizableResourceString(nameof(Resources.MUD0003Title), Resources.ResourceManager, typeof(Resources));
    private static readonly LocalizableString _messageFormat = new LocalizableResourceString(nameof(Resources.MUD0003MessageFormat), Resources.ResourceManager, typeof(Resources));
    private static readonly LocalizableString _description = new LocalizableResourceString(nameof(Resources.MUD0003Description), Resources.ResourceManager, typeof(Resources));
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

    private sealed class AnalyzerContext
    {
        private readonly IEqualityComparer<ISymbol?> _symbolComparer = new MetadataSymbolComparer();
        private readonly INamedTypeSymbol? _componentBaseSymbol;
        private readonly INamedTypeSymbol? _parameterSymbol;
        private readonly INamedTypeSymbol? _renderTreeBuilderSymbol;
        private readonly INamedTypeSymbol? _mudBaseInputType;
        private readonly INamedTypeSymbol? _mudSelectType;
        private readonly INamedTypeSymbol? _mudPickerType;
        private readonly INamedTypeSymbol? _mudDatePickerType;
        private readonly INamedTypeSymbol? _mudDateRangePickerType;
        private readonly INamedTypeSymbol? _mudTimePickerType;
        private readonly INamedTypeSymbol? _mudColorPickerType;

        public AnalyzerContext(Compilation compilation)
        {
            _componentBaseSymbol = compilation.GetBestTypeByMetadataName("Microsoft.AspNetCore.Components.ComponentBase");
            _parameterSymbol = compilation.GetBestTypeByMetadataName("Microsoft.AspNetCore.Components.ParameterAttribute");
            _renderTreeBuilderSymbol = compilation.GetBestTypeByMetadataName("Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder");
            _mudBaseInputType = compilation.GetBestTypeByMetadataName("MudBlazor.MudBaseInput`1");
            _mudSelectType = compilation.GetBestTypeByMetadataName("MudBlazor.MudSelect`1");
            _mudPickerType = compilation.GetBestTypeByMetadataName("MudBlazor.MudPicker`1");
            _mudDatePickerType = compilation.GetBestTypeByMetadataName("MudBlazor.MudDatePicker");
            _mudDateRangePickerType = compilation.GetBestTypeByMetadataName("MudBlazor.MudDateRangePicker");
            _mudTimePickerType = compilation.GetBestTypeByMetadataName("MudBlazor.MudTimePicker");
            _mudColorPickerType = compilation.GetBestTypeByMetadataName("MudBlazor.MudColorPicker");
        }

        public bool IsValid =>
            _componentBaseSymbol is not null
            && _renderTreeBuilderSymbol is not null
            && (_mudBaseInputType is not null || _mudPickerType is not null);

        public void AnalyzeBlock(OperationAnalysisContext context)
        {
            try
            {
                var classSymbol = context.Operation.GetClassSymbol(context);
                if (classSymbol is not null && classSymbol.IsOrInheritFrom(_componentBaseSymbol, _symbolComparer))
                {
                    TraverseBlock(context, (IBlockOperation)context.Operation, classSymbol.ToDisplayString(), reportLocationOverride: null);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }

        private sealed class OpenComponentState
        {
            public ITypeSymbol? Component { get; private set; }
            public IInvocationOperation? TextInvocation { get; set; }
            public IInvocationOperation? ValueInvocation { get; set; }
            public string? ConflictingValueParameter { get; set; }

            public void Reset(ITypeSymbol? component = null)
            {
                Component = component;
                TextInvocation = null;
                ValueInvocation = null;
                ConflictingValueParameter = null;
            }
        }

        private void TraverseBlock(OperationAnalysisContext context, IBlockOperation block, string className, IInvocationOperation? reportLocationOverride)
        {
            var state = new OpenComponentState();

            foreach (var operation in block.Operations)
            {
                if (operation is not IExpressionStatementOperation { Operation: IInvocationOperation invocation })
                {
                    continue;
                }

                var targetMethod = invocation.TargetMethod;

                if (targetMethod.ContainingType.IsEqualTo(_renderTreeBuilderSymbol))
                {
                    HandleRenderTreeBuilderInvocation(context, invocation, targetMethod, state, className, reportLocationOverride);
                }
                else if (string.Equals(targetMethod.ContainingType.MetadataName, "TypeInference", StringComparison.Ordinal))
                {
                    HandleTypeInferenceInvocation(context, invocation, targetMethod, className, reportLocationOverride);
                }
            }
        }

        private void HandleRenderTreeBuilderInvocation(
            OperationAnalysisContext context,
            IInvocationOperation invocation,
            IMethodSymbol targetMethod,
            OpenComponentState state,
            string className,
            IInvocationOperation? reportLocationOverride)
        {
            if (string.Equals(targetMethod.Name, "OpenComponent", StringComparison.Ordinal) && targetMethod.TypeArguments.Length == 1)
            {
                var componentType = targetMethod.TypeArguments[0];
                state.Reset(IsTrackedComponent(componentType) ? componentType : null);
            }
            else if (string.Equals(targetMethod.Name, "CloseComponent", StringComparison.Ordinal))
            {
                HandleCloseComponent(context, state, className, reportLocationOverride);
            }
            else if (state.Component is not null
                && targetMethod.Name is "AddAttribute" or "AddComponentParameter"
                && targetMethod.Parameters.Length >= 2
                && targetMethod.Parameters[1].Type.IsString())
            {
                HandleAttributeInvocation(invocation, state);
            }
        }

        private static void HandleCloseComponent(
            OperationAnalysisContext context,
            OpenComponentState state,
            string className,
            IInvocationOperation? reportLocationOverride)
        {
            if (state.Component is not null && state.TextInvocation is not null && state.ConflictingValueParameter is not null)
            {
                Report(
                    context,
                    reportLocationOverride ?? state.TextInvocation,
                    reportLocationOverride is null ? state.ValueInvocation : null,
                    state.Component.Name,
                    state.ConflictingValueParameter,
                    className);
            }

            state.Reset();
        }

        private void HandleAttributeInvocation(IInvocationOperation invocation, OpenComponentState state)
        {
            var nameConstant = invocation.Arguments[1].Value.ConstantValue;
            if (!nameConstant.HasValue || nameConstant.Value is not string attributeName)
            {
                return;
            }

            if (string.Equals(attributeName, "Text", StringComparison.OrdinalIgnoreCase))
            {
                state.TextInvocation = invocation;
            }
            else if (state.ConflictingValueParameter is null
                && state.Component is not null
                && TryGetPrimaryValueParameter(state.Component, attributeName, out var canonicalName))
            {
                state.ConflictingValueParameter = canonicalName;
                state.ValueInvocation = invocation;
            }
        }

        private void HandleTypeInferenceInvocation(
            OperationAnalysisContext context,
            IInvocationOperation invocation,
            IMethodSymbol targetMethod,
            string className,
            IInvocationOperation? reportLocationOverride)
        {
            var method = GetDeclarationInFilterTree(context, targetMethod);
            if (method is null)
            {
                return;
            }

            var op = context.Compilation.GetSemanticModel(method.SyntaxTree).GetOperation(method, context.CancellationToken);
            var helperBlock = op?.ChildOperations.OfType<IBlockOperation>().SingleOrDefault();
            if (helperBlock is not null)
            {
                TraverseBlock(context, helperBlock, className, reportLocationOverride ?? invocation);
            }
        }

        private bool IsTrackedComponent(ITypeSymbol componentType)
        {
            return IsOrInheritsFromDefinition(componentType, _mudBaseInputType)
                || IsOrInheritsFromDefinition(componentType, _mudPickerType);
        }

        private bool IsOrInheritsFromDefinition(ITypeSymbol? symbol, INamedTypeSymbol? targetDefinition)
        {
            if (symbol is null || targetDefinition is null)
            {
                return false;
            }

            var current = symbol;
            while (current is not null)
            {
                if (current.OriginalDefinition.IsEqualTo(targetDefinition, _symbolComparer))
                {
                    return true;
                }

                current = current.BaseType;
            }

            return false;
        }

        private bool TryGetPrimaryValueParameter(ITypeSymbol componentType, string attributeName, out string canonicalName)
        {
            if (IsOrInheritsFromDefinition(componentType, _mudBaseInputType))
            {
                if (attributeName.Equals("Value", StringComparison.OrdinalIgnoreCase))
                {
                    canonicalName = "Value";
                    return true;
                }

                if (IsOrInheritsFromDefinition(componentType, _mudSelectType)
                    && attributeName.Equals("SelectedValues", StringComparison.OrdinalIgnoreCase))
                {
                    canonicalName = "SelectedValues";
                    return true;
                }
            }

            if (IsOrInheritsFromDefinition(componentType, _mudDatePickerType)
                && attributeName.Equals("Date", StringComparison.OrdinalIgnoreCase))
            {
                canonicalName = "Date";
                return true;
            }

            if (IsOrInheritsFromDefinition(componentType, _mudDateRangePickerType)
                && attributeName.Equals("DateRange", StringComparison.OrdinalIgnoreCase))
            {
                canonicalName = "DateRange";
                return true;
            }

            if (IsOrInheritsFromDefinition(componentType, _mudTimePickerType)
                && attributeName.Equals("Time", StringComparison.OrdinalIgnoreCase))
            {
                canonicalName = "Time";
                return true;
            }

            if (IsOrInheritsFromDefinition(componentType, _mudPickerType)
                && attributeName.Equals("Value", StringComparison.OrdinalIgnoreCase)
                && (IsOrInheritsFromDefinition(componentType, _mudColorPickerType) || HasParameterProperty(componentType, "Value")))
            {
                canonicalName = "Value";
                return true;
            }

            canonicalName = string.Empty;
            return false;
        }

        private bool HasParameterProperty(ITypeSymbol componentType, string propertyName)
        {
            if (_parameterSymbol is null)
            {
                return false;
            }

            var current = componentType;
            while (current is not null)
            {
                foreach (var member in current.GetMembers(propertyName))
                {
                    if (member is IPropertySymbol property
                        && property.GetAttributes().Any(a => a.AttributeClass.IsEqualTo(_parameterSymbol, _symbolComparer)))
                    {
                        return true;
                    }
                }

                current = current.BaseType;
            }

            return false;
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

        private static void Report(OperationAnalysisContext context, IInvocationOperation primaryInvocation, IInvocationOperation? secondaryInvocation, string componentName, string valueParameter, string className)
        {
            var generatedLocation = primaryInvocation.Syntax.GetLocation();
            var location = GetBestRazorLocation(primaryInvocation, secondaryInvocation);

            var properties = ImmutableDictionary<string, string?>.Empty
                .Add(ClassNamePropertyKey, className)
                .Add(ComponentNamePropertyKey, componentName)
                .Add(ConflictingParameterPropertyKey, valueParameter);

            context.ReportDiagnostic(Diagnostic.Create(
                Descriptor,
                location,
                additionalLocations: new[] { generatedLocation },
                properties: properties,
                messageArgs: new object[] { valueParameter, componentName }));
        }

        private static Location GetBestRazorLocation(IInvocationOperation primaryInvocation, IInvocationOperation? secondaryInvocation)
        {
            if (TryGetMappedRazorLocation(primaryInvocation, out var mapped)
                || (secondaryInvocation is not null && TryGetMappedRazorLocation(secondaryInvocation, out mapped)))
            {
                return mapped;
            }

            var razorPath = primaryInvocation.GetRazorFilePath();
            if (razorPath is not null)
            {
                return Location.Create(razorPath, new TextSpan(0, 0), new LinePositionSpan(new LinePosition(), new LinePosition()));
            }

            return primaryInvocation.Syntax.GetLocation();
        }

        private static bool TryGetMappedRazorLocation(IInvocationOperation invocation, out Location mappedLocation)
        {
            foreach (var argument in invocation.Arguments)
            {
                foreach (var node in argument.Syntax.DescendantNodesAndSelf())
                {
                    var mappedSpan = node.GetLocation().GetMappedLineSpan();
                    if (mappedSpan.HasMappedPath && mappedSpan.IsValid && !string.IsNullOrEmpty(mappedSpan.Path))
                    {
                        mappedLocation = Location.Create(mappedSpan.Path, new TextSpan(0, 0), mappedSpan.Span);
                        return true;
                    }
                }
            }

            mappedLocation = Location.None;
            return false;
        }
    }
}
