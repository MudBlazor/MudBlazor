// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections;
using AwesomeAssertions;
using Microsoft.AspNetCore.Components;
using MudBlazor.State;
using MudBlazor.State.Builder;
using NUnit.Framework;

namespace MudBlazor.UnitTests.State;

#nullable enable
[TestFixture]
public class ParameterContainerTests
{
    [Test]
    public void Verify_NotThrowOnUnique()
    {
        // Arrange
        const int Parameter1 = 1;
        const int Parameter2 = 2;
        const string Parameter1Name = nameof(Parameter1);
        const string Parameter2Name = nameof(Parameter2);
        var parameter1State = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata(Parameter1Name))
            .WithGetParameterValueFunc(() => Parameter1)
            .Attach();
        var parameter2State = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata(Parameter2Name))
            .WithGetParameterValueFunc(() => Parameter2)
            .Attach();
        var parameterContainer = new ParameterContainer
        {
            AutoVerify = false
        };
        parameterContainer.Add(new ParameterScopeContainer(parameter1State));
        parameterContainer.Add(new ParameterScopeContainer(parameter2State));

        // Act
        var actVerify = () => parameterContainer.Verify();

        // Assert
        actVerify.Should().NotThrow<InvalidOperationException>();
    }

    [Test]
    public void Verify_ThrowOnDuplicate()
    {
        // Arrange
        const int Parameter1 = 1;
        const string Parameter1Name = nameof(Parameter1);
        var parameter1State = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata(Parameter1Name))
            .WithGetParameterValueFunc(() => Parameter1)
            .Attach();
        var parameterContainer = new ParameterContainer
        {
            AutoVerify = false
        };
        parameterContainer.Add(new ParameterScopeContainer(parameter1State));
        parameterContainer.Add(new ParameterScopeContainer(parameter1State));

        // Act
        var actVerify = () => parameterContainer.Verify();

        // Assert
        actVerify.Should().Throw<InvalidOperationException>();
    }

    [Test]
    public void AutoVerify_ThrowOnDuplicate()
    {
        // Arrange
        const int Parameter1 = 1;
        const string Parameter1Name = nameof(Parameter1);
        var parameter1State = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata(Parameter1Name))
            .WithGetParameterValueFunc(() => Parameter1)
            .Attach();
        var parameterContainer = new ParameterContainer
        {
            AutoVerify = true
        };
        parameterContainer.Add(new ParameterScopeContainer(parameter1State));
        parameterContainer.Add(new ParameterScopeContainer(parameter1State));

        // Act
        var actOnInitialized = () => parameterContainer.OnInitialized();

        // Assert
        actOnInitialized.Should().Throw<InvalidOperationException>();
    }

    [Test]
    public async Task SetParametersAsync_ActionHandlerShouldFireOnce_ForSameParameterInDifferentScopes()
    {
        // Arrange
        var handler1FireCount = 0;
        const int Parameter1 = 1;
        const string Parameter1Name = nameof(Parameter1);
        const int Parameter1NewValue = 2;
        var parameter1State = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata(Parameter1Name))
            .WithGetParameterValueFunc(() => Parameter1)
            .WithParameterChangedHandler(OnParameter1Change)
            .Attach();
        void OnParameter1Change()
        {
            handler1FireCount++;
        }
        var parametersDictionary = new Dictionary<string, object?>
        {
            { Parameter1Name, Parameter1NewValue },
        };
        var parameterView = ParameterView.FromDictionary(parametersDictionary);
        var parameterContainer = new ParameterContainer
        {
            AutoVerify = false,
        };
        parameterContainer.Add(new ParameterScopeContainer(parameter1State));
        parameterContainer.Add(new ParameterScopeContainer(parameter1State));

        // Act
        await parameterContainer.SetParametersAsync(_ => Task.CompletedTask, parameterView);

        // Assert
        handler1FireCount.Should().Be(1);
    }

    [Test]
    public async Task SetParametersAsync_ActionHandlerShouldFire_WhenDefinedInDifferentSets()
    {
        // Arrange
        ParameterChangedEventArgs<int>? parameter2ChangedEventArgs = null;
        var handler1FireCount = 0;
        var handler2FireCount = 0;
        const int Parameter1 = 1;
        const int Parameter2 = 2;
        const int Parameter1NewValue = 2;
        const int Parameter2NewValue = 3;
        const string Parameter1Name = nameof(Parameter1);
        const string Parameter2Name = nameof(Parameter2);
        var parametersDictionary = new Dictionary<string, object?>
        {
            { Parameter1Name, Parameter1NewValue },
            { Parameter2Name, Parameter2NewValue }
        };
        var parameterView = ParameterView.FromDictionary(parametersDictionary);
        var parameter1State = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata(Parameter1Name))
            .WithGetParameterValueFunc(() => Parameter1)
            .WithParameterChangedHandler(OnParameter1Change)
            .Attach();
        var parameter2State = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata(Parameter2Name))
            .WithGetParameterValueFunc(() => Parameter2)
            .WithParameterChangedHandler(OnParameter2Change)
            .Attach();
        var parameterContainer = new ParameterContainer { new ParameterScopeContainer(parameter1State), new ParameterScopeContainer(parameter2State) };
        void OnParameter1Change()
        {
            handler1FireCount++;
        }
        void OnParameter2Change(ParameterChangedEventArgs<int> parameterChangedEventArgs)
        {
            parameter2ChangedEventArgs = parameterChangedEventArgs;
            handler2FireCount++;
        }

        // Act
        await parameterContainer.SetParametersAsync(_ => Task.CompletedTask, parameterView);

        // Assert
        handler1FireCount.Should().Be(1);
        handler2FireCount.Should().Be(1);
        parameter2ChangedEventArgs.Should().NotBeNull();
        parameter2ChangedEventArgs!.ParameterName.Should().Be(Parameter2Name);
        parameter2ChangedEventArgs!.LastValue.Should().Be(Parameter2);
        parameter2ChangedEventArgs!.Value.Should().Be(Parameter2NewValue);
    }

    [Test(Description = "https://github.com/MudBlazor/MudBlazor/pull/12023")]
    public async Task ParameterState_Snapshot()
    {
        var tcs1 = new TaskCompletionSource();
        var tcs2 = new TaskCompletionSource();
        var handlerFireCount = 0;
        var parameter = 1;
        const string ParameterName = nameof(parameter);
        var parameter1State = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata(ParameterName))
            .WithGetParameterValueFunc(() => parameter)
            .WithParameterChangedHandler(OnParameter1Change)
            .Attach();
        var parameterView1 = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            { ParameterName, 2 }
        });
        var parameterView2 = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            { ParameterName, 2 }
        });
        var parameterContainer = new ParameterContainer { new ParameterScopeContainer(parameter1State) };
        void OnParameter1Change()
        {
            handlerFireCount++;
        }

        // Act
        var task1 = parameterContainer.SetParametersAsync(async _ =>
        {
            // Update the parameter value so that the second SetParametersAsync sees that
            // and does not trigger the parameter handler by resetting _parameterChangedEventArgs to null.
            parameter = 2;
            await tcs1.Task;
        }, parameterView1);
        var task2 = parameterContainer.SetParametersAsync(_ => tcs2.Task, parameterView2);

        tcs2.SetResult();
        // Small delay to simulate scheduling
        await Task.Delay(100);
        tcs1.SetResult();

        await Task.WhenAll(task1, task2);

        handlerFireCount.Should().Be(1, because: "each SetParametersAsync should fire its handler independently; " +
                                                 "if 0, the second call overwrote the first call's ParameterChangedEventArgs; " +
                                                 "if 1, the snapshot mechanism works correctly; " +
                                                 "if more than 1, something is wrong with the test setup");
    }

    [Test]
    public void GetEnumeratorNonGeneric_ReturnsAllParameterSets()
    {
        // Arrange
        const int Parameter1 = 1;
        const int Parameter2 = 2;
        const int Parameter3 = 3;
        var parameterState1 = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata(nameof(Parameter1)))
            .WithGetParameterValueFunc(() => Parameter1)
            .Attach();
        var parameterState2 = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata(nameof(Parameter2)))
            .WithGetParameterValueFunc(() => Parameter2)
            .Attach();
        var parameterState3 = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata(nameof(Parameter3)))
            .WithGetParameterValueFunc(() => Parameter3)
            .Attach();
        var parameterContainer = new ParameterContainer();
        var expectedParameters = new List<ParameterScopeContainer> { new(parameterState1), new(parameterState2), new(parameterState3) };
        foreach (var expectedParameter in expectedParameters)
        {
            parameterContainer.Add(expectedParameter);
        }

        // Act
        var actualParameters = new List<IParameterComponentLifeCycle>();
        var enumerator = ((IEnumerable)parameterContainer).GetEnumerator();
        using (enumerator as IDisposable)
        {
            while (enumerator.MoveNext())
            {
                if (enumerator.Current is IParameterComponentLifeCycle parameter)
                {
                    actualParameters.Add(parameter);
                }
            }
        }

        // Assert
        parameterContainer.Count.Should().Be(3);
        actualParameters.Should().BeEquivalentTo(parameterContainer);
    }

    [Test]
    public void IEnumerable_GetEnumerator_ReturnsAllParameterSets()
    {
        // Arrange
        const int Parameter1 = 1;
        const int Parameter2 = 2;
        const int Parameter3 = 3;
        var parameterState1 = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata(nameof(Parameter1)))
            .WithGetParameterValueFunc(() => Parameter1)
            .Attach();
        var parameterState2 = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata(nameof(Parameter2)))
            .WithGetParameterValueFunc(() => Parameter2)
            .Attach();
        var parameterState3 = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata(nameof(Parameter3)))
            .WithGetParameterValueFunc(() => Parameter3)
            .Attach();
        var parameterContainer = new ParameterContainer();
        var expectedParameterScopeContainers = new List<ParameterScopeContainer> { new(parameterState1), new(parameterState2), new(parameterState3) };
        foreach (var expectedParameterScopeContainer in expectedParameterScopeContainers)
        {
            parameterContainer.Add(expectedParameterScopeContainer);
        }

        // Act
        var actualParameters = parameterContainer.Select(lifeCycle => lifeCycle).ToList();

        // Assert
        parameterContainer.Count.Should().Be(3);
        actualParameters.Should().BeEquivalentTo(parameterContainer);
    }

    /// <summary>
    /// Verifies that a synchronous exception from a single parameter change handler returns a faulted task instead of throwing synchronously.
    /// </summary>
    [Test]
    public async Task SetParameters_WhenSingleHandlerThrowsSynchronously_ReturnsFaultedTask()
    {
        var value = 0;
        var parameterState = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata("Value", "ThrowingHandler"))
            .WithGetParameterValueFunc(() => value)
            .WithParameterChangedHandler(new ParameterChangedLambdaArgsHandler<int>(_ => throw new InvalidOperationException("boom")))
            .Attach();
        var container = new ParameterContainer();
        container.Add(new ParameterScopeContainer(parameterState));
        container.OnInitialized();

        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?> { ["Value"] = 1 });

        Task? task = null;
        Action invoke = () => { task = container.SetParametersAsync(_ => Task.CompletedTask, parameters); };
        invoke.Should().NotThrow();
        task.Should().NotBeNull();
        task!.IsFaulted.Should().BeTrue();

        var awaitTask = async () => await task;
        await awaitTask.Should().ThrowAsync<InvalidOperationException>().WithMessage("boom");
    }

    /// <summary>
    /// Verifies that a synchronous exception from a shared change handler across multiple changed parameters returns a faulted task.
    /// </summary>
    [Test]
    public async Task SetParameters_WhenSharedHandlerThrowsSynchronously_ReturnsFaultedTask()
    {
        var value1 = 0;
        var value2 = 0;
        var handler = new ParameterChangedLambdaParameterViewHandler<int>(_ => throw new InvalidOperationException("shared boom"));
        var state1 = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata("Value1", "SharedHandler"))
            .WithGetParameterValueFunc(() => value1)
            .WithParameterChangedHandler(handler)
            .Attach();
        var state2 = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata("Value2", "SharedHandler"))
            .WithGetParameterValueFunc(() => value2)
            .WithParameterChangedHandler(handler)
            .Attach();
        var container = new ParameterContainer();
        container.Add(new ParameterScopeContainer(state1, state2));
        container.OnInitialized();

        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?> { ["Value1"] = 1, ["Value2"] = 2 });

        Task? task = null;
        Action invoke = () => { task = container.SetParametersAsync(_ => Task.CompletedTask, parameters); };
        invoke.Should().NotThrow();
        task.Should().NotBeNull();
        task!.IsFaulted.Should().BeTrue();

        var awaitTask = async () => await task;
        await awaitTask.Should().ThrowAsync<InvalidOperationException>().WithMessage("shared boom");
    }

    /// <summary>
    /// Verifies that a synchronous OperationCanceledException from a change handler returns a canceled task.
    /// </summary>
    [Test]
    public void SetParameters_WhenHandlerThrowsOperationCanceledException_ReturnsCanceledTask()
    {
        var value = 0;
        var parameterState = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata("Value", "CancelingHandler"))
            .WithGetParameterValueFunc(() => value)
            .WithParameterChangedHandler(new ParameterChangedLambdaArgsHandler<int>(_ => throw new OperationCanceledException()))
            .Attach();
        var container = new ParameterContainer();
        container.Add(new ParameterScopeContainer(parameterState));
        container.OnInitialized();

        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?> { ["Value"] = 1 });

        Task? task = null;
        Action invoke = () => { task = container.SetParametersAsync(_ => Task.CompletedTask, parameters); };
        invoke.Should().NotThrow();
        task.Should().NotBeNull();
        task!.IsCanceled.Should().BeTrue();
    }

    /// <summary>
    /// Verifies that adding another scope after verification invalidates cached state and detects duplicates.
    /// </summary>
    [Test]
    public void Add_AfterVerify_InvalidatesCacheAndDetectsDuplicates()
    {
        var value = 0;
        var state1 = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata("Value"))
            .WithGetParameterValueFunc(() => value)
            .Attach();
        var state2 = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata("Value"))
            .WithGetParameterValueFunc(() => value)
            .Attach();
        var container = new ParameterContainer();
        container.Add(new ParameterScopeContainer(state1));
        container.Verify();

        container.Add(new ParameterScopeContainer(state2));

        var verify = () => container.Verify();
        verify.Should().Throw<InvalidOperationException>();
    }

    /// <summary>
    /// Verifies that adding another scope after lookup and handler-count caching invalidates both caches.
    /// </summary>
    [Test]
    public async Task Add_AfterLookupAndHandlerDetection_InvalidatesCaches()
    {
        var value1 = 0;
        var value2 = 0;
        var handlerFired = false;

        var state1 = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata("Value1"))
            .WithGetParameterValueFunc(() => value1)
            .Attach();
        var state2 = ParameterAttachBuilder
            .Create<int>()
            .WithMetadata(new ParameterMetadata("Value2", "LateHandler"))
            .WithGetParameterValueFunc(() => value2)
            .WithParameterChangedHandler(new ParameterChangedLambdaArgsHandler<int>(_ => handlerFired = true))
            .Attach();

        var container = new ParameterContainer();
        container.Add(new ParameterScopeContainer(state1));
        container.OnInitialized();

        // Populate both _flattenedParameters and _handlerCount (0 handlers).
        container.TryGetValue("Value1", out _).Should().BeTrue();
        container.TryGetValue("Value2", out _).Should().BeFalse();
        await container.SetParametersAsync(_ => Task.CompletedTask, ParameterView.Empty);

        // Register a second scope with a handler after caches were populated.
        var scope2 = new ParameterScopeContainer(state2);
        container.Add(scope2);
        scope2.OnInitialized();

        container.TryGetValue("Value2", out _).Should().BeTrue();
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?> { ["Value2"] = 1 });
        await container.SetParametersAsync(_ => Task.CompletedTask, parameters);

        handlerFired.Should().BeTrue();
    }
}
