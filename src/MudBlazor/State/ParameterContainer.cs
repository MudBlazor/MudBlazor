// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using MudBlazor.State.Comparer;
using MudBlazor.State.Invocation;

namespace MudBlazor.State;

/// <summary>
/// Represents a collection of multiple <see cref="ParameterScopeContainer"/> instances combined into a union.
/// </summary>
/// <remarks>
/// This class allows combining multiple <see cref="ParameterScopeContainer"/> instances into a single union, enabling the management of parameters across different scope containers.
/// </remarks>
internal class ParameterContainer : IParameterContainer
{
    private IParameterScopeContainer? _singleScope;
    private List<IParameterScopeContainer>? _parameterScopeContainers;

    private bool _verified;

    // Flattened lookup for parameter access by name, built on first TryGetValue call.
    private Dictionary<string, IParameterComponentLifeCycle>? _flattenedParameters;

    // Cache handler count for fast path optimization
    private int _handlerCount = -1;  // -1 means not computed yet

    /// <summary>
    /// Gets or sets a value indicating whether the container should automatically verify for duplicates.
    /// </summary>
    public bool AutoVerify { get; init; } = true;

    /// <summary>
    /// Gets the number of <see cref="ParameterScopeContainer"/> instances in the union.
    /// </summary>
    public int Count => _parameterScopeContainers is not null ? _parameterScopeContainers.Count : (_singleScope is not null ? 1 : 0);

    private IParameterScopeContainer GetScope(int index) =>
        _parameterScopeContainers is not null ? _parameterScopeContainers[index] : _singleScope!;

    /// <summary>
    /// Adds a <see cref="ParameterScopeContainer"/> instance to the union container.
    /// </summary>
    /// <param name="parameterScopeContainer">The <see cref="ParameterScopeContainer"/> instance to add to the union.</param>
    public void Add(IParameterScopeContainer parameterScopeContainer)
    {
        if (_singleScope is null && _parameterScopeContainers is null)
        {
            _singleScope = parameterScopeContainer;
        }
        else
        {
            if (_parameterScopeContainers is null)
            {
                _parameterScopeContainers = new List<IParameterScopeContainer>(2) { _singleScope! };
                _singleScope = null;
            }

            _parameterScopeContainers.Add(parameterScopeContainer);
        }

        _verified = false;
        _flattenedParameters = null;
        _handlerCount = -1;
    }

    /// <summary>
    /// Executes <see cref="ParameterScopeContainer.OnInitialized"/> for all registered <see cref="ParameterScopeContainer"/>.
    /// </summary>
    public void OnInitialized()
    {
        VerifyOnAuto();

        var count = Count;
        for (var i = 0; i < count; i++)
        {
            GetScope(i).OnInitialized();
        }
    }

    /// <summary>
    /// Executes <see cref="ParameterScopeContainer.OnParametersSet"/> for all registered <see cref="ParameterScopeContainer"/>.
    /// </summary>
    public void OnParametersSet()
    {
        VerifyOnAuto();

        var count = Count;
        for (var i = 0; i < count; i++)
        {
            GetScope(i).OnParametersSet();
        }
    }

    /// <summary>
    /// Determines which <see cref="ParameterState{T}"/> have been changed and calls their respective change handler.
    /// </summary>
    /// <param name="baseSetParametersAsync">A func to call the base class' <see cref="ComponentBase.SetParametersAsync"/>.</param>
    /// <param name="parameters">The ParameterView coming from Blazor's  <see cref="ComponentBase.SetParametersAsync"/>.</param>
    public Task SetParametersAsync(Func<ParameterView, Task> baseSetParametersAsync, ParameterView parameters)
    {
        if (Count == 0)
        {
            return baseSetParametersAsync(parameters);
        }

        VerifyOnAuto();

        // Fast path: if no parameters have change handlers, skip handler detection entirely.
        if (GetHandlerCount() == 0)
        {
            return baseSetParametersAsync(parameters);
        }

        // IMPORTANT: Do not inline the async implementation here.
        // Keeping the async boundary preserves faulted-Task exception semantics while avoiding heap allocation when tasks complete synchronously.
        return SetParametersWithHandlersAsync(baseSetParametersAsync, parameters);
    }

    /// <summary>
    /// Allocation-free overload for <see cref="ComponentBaseWithState"/> that avoids allocating a <see cref="Func{ParameterView, Task}"/> delegate on every render.
    /// </summary>
    internal Task SetParametersAsync(ComponentBaseWithState component, ParameterView parameters)
    {
        if (Count == 0)
        {
            return component.BaseSetParametersAsync(parameters);
        }

        VerifyOnAuto();

        // Fast path: if no parameters have change handlers, skip handler detection entirely.
        if (GetHandlerCount() == 0)
        {
            return component.BaseSetParametersAsync(parameters);
        }

        return SetParametersWithHandlersAsync(component, parameters);
    }

    private async Task SetParametersWithHandlersAsync(ComponentBaseWithState component, ParameterView parameters)
    {
        var changedCount = CollectChangedHandlers(
            parameters,
            out var singleSnapshot,
            out var singleStateValue,
            out var handlerCollection);

        await component.BaseSetParametersAsync(parameters).ConfigureAwait(false);

        if (changedCount == 1)
        {
            var states = singleStateValue.HasValue
                ? new ParameterStateCollection(singleStateValue.Value)
                : ParameterStateCollection.Empty;
            await singleSnapshot!.ParameterChangeHandleAsync(new ParameterChangedContext(parameters, states)).ConfigureAwait(false);
        }
        else if (changedCount > 1)
        {
            await ParameterChangeHandlerUtility.InvokeHandlersAsync(handlerCollection).ConfigureAwait(false);
        }
    }

    private async Task SetParametersWithHandlersAsync(Func<ParameterView, Task> baseSetParametersAsync, ParameterView parameters)
    {
        var changedCount = CollectChangedHandlers(
            parameters,
            out var singleSnapshot,
            out var singleStateValue,
            out var handlerCollection);

        await baseSetParametersAsync(parameters).ConfigureAwait(false);

        if (changedCount == 1)
        {
            var states = singleStateValue.HasValue
                ? new ParameterStateCollection(singleStateValue.Value)
                : ParameterStateCollection.Empty;
            await singleSnapshot!.ParameterChangeHandleAsync(new ParameterChangedContext(parameters, states)).ConfigureAwait(false);
        }
        else if (changedCount > 1)
        {
            await ParameterChangeHandlerUtility.InvokeHandlersAsync(handlerCollection).ConfigureAwait(false);
        }
    }

    private int CollectChangedHandlers(
        ParameterView parameters,
        out IParameterStateInvocationSnapshot? singleSnapshot,
        out ParameterStateValue? singleStateValue,
        out ParameterChangeHandlerUtility.HandlerCollection? handlerCollection)
    {
        singleSnapshot = null;
        singleStateValue = null;
        handlerCollection = null;

        List<IParameterStateInvocationSnapshot>? parametersHandlerShouldFire = null;
        List<ParameterStateValue>? parameterStateValues = null;
        var changedCount = 0;

        var scopeCount = Count;
        for (var scopeIndex = 0; scopeIndex < scopeCount; scopeIndex++)
        {
            var registered = GetScope(scopeIndex).Parameters;
            for (var i = 0; i < registered.Count; i++)
            {
                var parameter = registered[i];
                if (!parameter.HasHandler || !parameter.HasParameterChanged(parameters))
                {
                    continue;
                }

                var snapshot = parameter.CreateInvocationSnapshot();
                if (changedCount == 0)
                {
                    singleSnapshot = snapshot;
                    singleStateValue = snapshot.GetParameterStateValue();
                    changedCount = 1;
                }
                else
                {
                    if (changedCount == 1)
                    {
                        parametersHandlerShouldFire = new List<IParameterStateInvocationSnapshot>(2) { singleSnapshot! };
                        parameterStateValues = new List<ParameterStateValue>(2);
                        if (singleStateValue.HasValue)
                        {
                            parameterStateValues.Add(singleStateValue.Value);
                        }
                    }

                    ParameterChangeHandlerUtility.AddSnapshotIfUnique(parametersHandlerShouldFire!, snapshot, parameterStateValues!);
                    changedCount++;
                }
            }
        }

        if (changedCount > 1)
        {
            handlerCollection = ParameterChangeHandlerUtility.CreateHandlerCollection(parametersHandlerShouldFire, parameterStateValues, parameters);
        }

        return changedCount;
    }

    /// <inheritdoc/>
    public bool TryGetValue(string parameterName, [MaybeNullWhen(false)] out IParameterComponentLifeCycle parameterComponentLifeCycle)
    {
        VerifyOnAuto();

        return FlattenedParameters.TryGetValue(parameterName, out parameterComponentLifeCycle);
    }

    /// <summary>
    /// Verifies the container for any duplicate parameters.
    /// </summary>
    public void Verify()
    {
        if (_verified)
        {
            return;
        }

        ThrowOnDuplicates();
        _verified = true;
    }

    /// <summary>
    /// Throws an exception if <see cref="AutoVerify"/> is enabled and duplicates are found.
    /// </summary>
    private void VerifyOnAuto()
    {
        if (AutoVerify)
        {
            Verify();
        }
    }

    /// <summary>
    /// Throws an exception if duplicates are found among the parameter scope containers.
    /// </summary>
    private void ThrowOnDuplicates()
    {
        var scopeCount = Count;
        if (scopeCount == 0)
        {
            return;
        }

        // Fast path: count parameters first to avoid allocating a HashSet when fewer than two exist.
        var totalParameters = 0;
        for (var scopeIndex = 0; scopeIndex < scopeCount; scopeIndex++)
        {
            totalParameters += GetScope(scopeIndex).Parameters.Count;
        }

        if (totalParameters < 2)
        {
            return;
        }

        var hashSet = new HashSet<IParameterComponentLifeCycle>(totalParameters, ParameterNameUniquenessComparer.Default);

        for (var scopeIndex = 0; scopeIndex < scopeCount; scopeIndex++)
        {
            var registered = GetScope(scopeIndex).Parameters;
            for (var i = 0; i < registered.Count; i++)
            {
                if (!hashSet.Add(registered[i]))
                {
                    throw new InvalidOperationException($"Parameter {registered[i].Metadata.ParameterName} is already registered!");
                }
            }
        }
    }

    /// <summary>
    /// Gets a flattened lookup across all parameter scope containers, built on first use.
    /// </summary>
    private Dictionary<string, IParameterComponentLifeCycle> FlattenedParameters
    {
        get
        {
            if (_flattenedParameters is null)
            {
                var flattened = new Dictionary<string, IParameterComponentLifeCycle>(StringComparer.Ordinal); // Parameter names are case-sensitive
                var scopeCount = Count;
                for (var scopeIndex = 0; scopeIndex < scopeCount; scopeIndex++)
                {
                    var registered = GetScope(scopeIndex).Parameters;
                    for (var i = 0; i < registered.Count; i++)
                    {
                        flattened.Add(registered[i].Metadata.ParameterName, registered[i]);
                    }
                }

                _flattenedParameters = flattened;
            }

            return _flattenedParameters;
        }
    }

    /// <summary>
    /// Gets the total count of parameters with change handlers.
    /// This is computed once and cached for the fast path optimization.
    /// </summary>
    private int GetHandlerCount()
    {
        if (_handlerCount == -1)
        {
            _handlerCount = 0;
            var scopeCount = Count;
            for (var scopeIndex = 0; scopeIndex < scopeCount; scopeIndex++)
            {
                var registered = GetScope(scopeIndex).Parameters;
                for (var i = 0; i < registered.Count; i++)
                {
                    if (registered[i].HasHandler)
                    {
                        _handlerCount++;
                    }
                }
            }
        }

        return _handlerCount;
    }

    /// <inheritdoc/>
    public IEnumerator<IParameterComponentLifeCycle> GetEnumerator()
    {
        var scopeCount = Count;
        for (var scopeIndex = 0; scopeIndex < scopeCount; scopeIndex++)
        {
            var registered = GetScope(scopeIndex).Parameters;
            for (var i = 0; i < registered.Count; i++)
            {
                yield return registered[i];
            }
        }
    }

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
