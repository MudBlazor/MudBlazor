using AwesomeAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Moq;
using MudBlazor.Interop;
using MudBlazor.Services;
using NUnit.Framework;
using static MudBlazor.Services.ResizeObserver;

namespace MudBlazor.UnitTests.Services
{
    [TestFixture]
    public class ResizeObserverTests
    {
        private class PseudoElementReferenceContext : ElementReferenceContext;

        // A fixed seed keeps the generated sizes the same on every run.
        private const int Seed = 42;

        private Mock<IJSRuntime> _runtimeMock;
        private ResizeObserver _service;

        [SetUp]
        public void SetUp()
        {
            _runtimeMock = new Mock<IJSRuntime>(MockBehavior.Strict);
            _service = new ResizeObserver(_runtimeMock.Object);
        }

        [Test]
        public async Task ObserveAndCache()
        {
            // Arrange
            var random = new Random(Seed);

            List<ElementReference> allReferences = new();
            List<ElementReference> notObservedReferences = new();
            Dictionary<ElementReference, BoundingClientRect> resolvedElements = new(ElementReferenceComparer.Default);

            var amount = 13;
            for (var i = 1; i <= amount; i++)
            {
                var reference = new ElementReference(Guid.NewGuid().ToString(), new PseudoElementReferenceContext());
                var rect = GetRandomRect(random);

                if (i % 4 == 0)
                {
                    reference = new ElementReference();
                    notObservedReferences.Add(reference);
                }
                else if (i % 5 == 0)
                {
                    reference = new ElementReference(Guid.NewGuid().ToString());
                    notObservedReferences.Add(reference);
                }
                else
                {
                    resolvedElements.Add(reference, rect);
                }

                allReferences.Add(reference);
            }

            _runtimeMock.Setup(x => x.InvokeAsync<BoundingClientRect[]>(
                "mudResizeObserver.connect",
                It.Is<object[]>(z =>
                    (Guid)z[0] != default &&
                    (z[1] is DotNetObjectReference<ResizeObserver>) &&
                    (z[2] is IEnumerable<ElementReference>) &&
                    (z[3] is IEnumerable<Guid>) &&
                    (z[4] is ResizeObserverOptions) && ((ResizeObserverOptions)z[4]).EnableLogging == false && ((ResizeObserverOptions)z[4]).ReportRate == 200
                )
            )).ReturnsAsync(resolvedElements.Values.ToArray).Verifiable();

            // Act
            var actual = await _service.Observe(allReferences);

            // Assert
            actual.Should().BeEquivalentTo(resolvedElements.Values);

            foreach (var item in resolvedElements.Keys)
            {
                _service.IsElementObserved(item).Should().BeTrue();

                var size = _service.GetSizeInfo(item);

                size.Should().BeEquivalentTo(resolvedElements[item]);

                size.Width.Should().Be(_service.GetWidth(item));
                size.Height.Should().Be(_service.GetHeight(item));
            }

            foreach (var item in notObservedReferences)
            {
                _service.IsElementObserved(item).Should().BeFalse();

                var size = _service.GetSizeInfo(item);

                size.Should().BeNull();

                _service.GetWidth(item).Should().Be(0.0);
                _service.GetHeight(item).Should().Be(0.0);
            }

            _runtimeMock.Verify();
        }

        [Test]
        public async Task NotValidElementsToObserve()
        {
            // Arrange
            List<ElementReference> notObservedReferences = new();

            var amount = 10;
            for (var i = 1; i <= amount; i++)
            {
                var reference = i % 2 == 0
                    ? new ElementReference()
                    : new ElementReference(Guid.NewGuid().ToString());
                notObservedReferences.Add(reference);
            }

            // Act
            var actual = await _service.Observe(notObservedReferences);

            // Assert
            actual.Should().BeEmpty();
        }

        [Test]
        public async Task Unobserve()
        {
            // Arrange
            var random = new Random(Seed);

            Dictionary<ElementReference, BoundingClientRect> resolvedElements = new(ElementReferenceComparer.Default);

            var amount = 13;
            for (var i = 1; i <= amount; i++)
            {
                var reference = new ElementReference(Guid.NewGuid().ToString(), new PseudoElementReferenceContext());
                var rect = GetRandomRect(random);

                resolvedElements.Add(reference, rect);
            }

            List<Guid> ids = new();
            var observerId = Guid.Empty;

            _runtimeMock.Setup(x => x.InvokeAsync<BoundingClientRect[]>(
                "mudResizeObserver.connect",
                It.Is<object[]>(z =>
                    (Guid)z[0] != default &&
                    (z[1] is DotNetObjectReference<ResizeObserver>) &&
                    (z[2] is IEnumerable<ElementReference>) &&
                    (z[3] is IEnumerable<Guid>) &&
                    (z[4] is ResizeObserverOptions) && ((ResizeObserverOptions)z[4]).EnableLogging == false && ((ResizeObserverOptions)z[4]).ReportRate == 200
                )
            )).ReturnsAsync(resolvedElements.Values.ToArray).Callback<string, object[]>((x, y) => { observerId = (Guid)y[0]; ids = new List<Guid>((IEnumerable<Guid>)y[3]); }).Verifiable();

            foreach (var item in resolvedElements)
            {
                _runtimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>(
                "mudResizeObserver.disconnect",
                It.Is<object[]>(z =>
                    (Guid)z[0] == observerId &&
                    ids.Contains((Guid)z[1])
                )
            )).ReturnsAsync(Mock.Of<IJSVoidResult>).Callback<string, object[]>((x, y) => { ids.Remove((Guid)y[1]); }).Verifiable();
            }

            await _service.Observe(resolvedElements.Keys);

            foreach (var item in resolvedElements.Keys)
            {
                _service.IsElementObserved(item).Should().BeTrue();

                //Act
                await _service.Unobserve(item);

                //Assert
                _service.IsElementObserved(item).Should().BeFalse();
            }

            _runtimeMock.Verify();
        }

        [Test]
        public async Task OnSizeChanged()
        {
            // Arrange
            var random = new Random(Seed);

            Dictionary<ElementReference, BoundingClientRect> resolvedElements = new(ElementReferenceComparer.Default);

            var amount = 13;
            for (var i = 1; i <= amount; i++)
            {
                var reference = new ElementReference(Guid.NewGuid().ToString(), new PseudoElementReferenceContext());
                var rect = GetRandomRect(random);

                resolvedElements.Add(reference, rect);
            }

            List<Guid> ids = new();

            _runtimeMock.Setup(x => x.InvokeAsync<BoundingClientRect[]>(
                "mudResizeObserver.connect",
                It.Is<object[]>(z =>
                    (Guid)z[0] != default &&
                    (z[1] is DotNetObjectReference<ResizeObserver>) &&
                    (z[2] is IEnumerable<ElementReference>) &&
                    (z[3] is IEnumerable<Guid>) &&
                    (z[4] is ResizeObserverOptions) && ((ResizeObserverOptions)z[4]).EnableLogging == false && ((ResizeObserverOptions)z[4]).ReportRate == 200
                )
            )).ReturnsAsync(resolvedElements.Values.ToArray).Callback<string, object[]>((x, y) => { ids = new List<Guid>((IEnumerable<Guid>)y[3]); }).Verifiable();

            await _service.Observe(resolvedElements.Keys);

            var changes = new List<ResizeObserver.SizeChangeUpdateInfo>();

            Dictionary<ElementReference, BoundingClientRect> expectedRects = new(ElementReferenceComparer.Default);

            for (var i = 0; i < resolvedElements.Count; i++)
            {
                var item = resolvedElements.ElementAt(i);
                var correspondingId = ids[i];

                // Alternate unknown ids with observed elements so both paths run and the expected set is never empty.
                if (i % 2 == 1)
                {
                    changes.Add(new ResizeObserver.SizeChangeUpdateInfo(Guid.NewGuid(), GetRandomRect(random)));
                }
                else
                {
                    var rect = GetRandomRect(random);
                    expectedRects.Add(item.Key, rect);
                    changes.Add(new ResizeObserver.SizeChangeUpdateInfo(correspondingId, rect));
                }
            }

            foreach (var item in expectedRects)
            {
                resolvedElements[item.Key] = item.Value;
            }

            var sizeChangesChecked = false;

            _service.OnResized += (sizeChanges) =>
            {
                //Assertion of event content
                sizeChanges.Should().NotBeEmpty().And.BeEquivalentTo(expectedRects);

                sizeChangesChecked = true;
            };

            //Act
            _service.OnSizeChanged(changes);

            //Assertion
            sizeChangesChecked.Should().BeTrue();

            foreach (var item in resolvedElements)
            {
                var sizeInfo = _service.GetSizeInfo(item.Key);

                sizeInfo.Should().BeEquivalentTo(item.Value);
            }

            _runtimeMock.Verify();
        }

        [Test]
        public async Task Observe_AlreadyCachedElement_SkipsSecondJsConnect()
        {
            // Arrange
            var random = new Random(Seed);
            var reference = new ElementReference(Guid.NewGuid().ToString(), new PseudoElementReferenceContext());
            var rect = GetRandomRect(random);

            // Strict mock allows exactly one connect; a second call would throw.
            _runtimeMock.Setup(x => x.InvokeAsync<BoundingClientRect[]>(
                "mudResizeObserver.connect",
                It.IsAny<object[]>()
            )).ReturnsAsync([rect]).Verifiable();

            await _service.Observe(reference);

            // Act
            var actual = await _service.Observe(reference);

            // Assert
            // Already-cached elements are filtered out, so the second Observe connects to nothing and returns no rect.
            actual.Should().BeNull();
            _service.GetSizeInfo(reference).Should().BeEquivalentTo(rect);
            _runtimeMock.Verify(x => x.InvokeAsync<BoundingClientRect[]>("mudResizeObserver.connect", It.IsAny<object[]>()), Times.Once);
        }

        /// <summary>
        /// Observing duplicate element references in one call deduplicates them before calling JavaScript.
        /// </summary>
        [Test]
        public async Task Observe_DuplicateElementsInSingleCall_DeduplicatesAndCachesOnce()
        {
            var random = new Random(Seed);
            var reference = new ElementReference(Guid.NewGuid().ToString(), new PseudoElementReferenceContext());
            var rect = GetRandomRect(random);
            List<ElementReference> connectedElements = [];

            _runtimeMock.Setup(x => x.InvokeAsync<BoundingClientRect[]>(
                "mudResizeObserver.connect",
                It.IsAny<object[]>()
            )).ReturnsAsync((string _, object[] args) =>
            {
                connectedElements = ((IEnumerable<ElementReference>)args[2]).ToList();
                return connectedElements.Select(_ => rect).ToArray();
            }).Verifiable();

            var actual = (await _service.Observe([reference, reference])).ToList();

            connectedElements.Should().HaveCount(1);
            actual.Should().ContainSingle().Which.Should().BeEquivalentTo(rect);
            _service.IsElementObserved(reference).Should().BeTrue();
            _service.GetSizeInfo(reference).Should().BeEquivalentTo(rect);
            _runtimeMock.Verify();
        }

        /// <summary>
        /// Concurrent observe calls for the same element do not trigger duplicate JavaScript connections.
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task Observe_ConcurrentCallsForSameElement_SkipsSecondJsConnect()
        {
            var random = new Random(Seed);
            var reference = new ElementReference(Guid.NewGuid().ToString(), new PseudoElementReferenceContext());
            var rect = GetRandomRect(random);
            var connectTcs = new TaskCompletionSource<BoundingClientRect[]>(TaskCreationOptions.RunContinuationsAsynchronously);

            _runtimeMock.Setup(x => x.InvokeAsync<BoundingClientRect[]>(
                "mudResizeObserver.connect",
                It.IsAny<object[]>()
            )).Returns(new ValueTask<BoundingClientRect[]>(connectTcs.Task));

            var firstObserve = _service.Observe(reference);
            var secondObserve = _service.Observe(reference);

            connectTcs.SetResult([rect]);

            var firstResult = await firstObserve.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
            var secondResult = await secondObserve.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            firstResult.Should().BeEquivalentTo(rect);
            secondResult.Should().BeNull();
            _service.GetSizeInfo(reference).Should().BeEquivalentTo(rect);
            _runtimeMock.Verify(x => x.InvokeAsync<BoundingClientRect[]>("mudResizeObserver.connect", It.IsAny<object[]>()), Times.Once);
        }

        /// <summary>
        /// Receiving an early resize callback while observe is still awaiting JavaScript does not throw and keeps the newer bounds.
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task Observe_WhenOnSizeChangedArrivesBeforeConnectCompletes_PreservesNewerSize()
        {
            var random = new Random(Seed);
            var reference = new ElementReference(Guid.NewGuid().ToString(), new PseudoElementReferenceContext());
            var initialRect = GetRandomRect(random);
            var updatedRect = GetRandomRect(random);
            var connectTcs = new TaskCompletionSource<BoundingClientRect[]>(TaskCreationOptions.RunContinuationsAsynchronously);
            var capturedElementId = Guid.Empty;

            _runtimeMock.Setup(x => x.InvokeAsync<BoundingClientRect[]>(
                "mudResizeObserver.connect",
                It.IsAny<object[]>()
            )).Returns((string _, object[] args) =>
            {
                capturedElementId = ((IEnumerable<Guid>)args[3]).Single();
                return new ValueTask<BoundingClientRect[]>(connectTcs.Task);
            });

            var observeTask = _service.Observe(reference);

            _service.OnSizeChanged([new SizeChangeUpdateInfo(capturedElementId, updatedRect)]);
            connectTcs.SetResult([initialRect]);

            await observeTask.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            _service.GetSizeInfo(reference).Should().BeEquivalentTo(updatedRect);
        }

        /// <summary>
        /// Duplicate resize entries for the same element in a single batch apply the latest bounds without throwing.
        /// </summary>
        [Test]
        public async Task OnSizeChanged_DuplicateElementInBatch_UsesLatestSize()
        {
            var random = new Random(Seed);
            var reference = new ElementReference(Guid.NewGuid().ToString(), new PseudoElementReferenceContext());
            var initialRect = GetRandomRect(random);
            var firstUpdate = GetRandomRect(random);
            var secondUpdate = GetRandomRect(random);
            var capturedElementId = Guid.Empty;

            _runtimeMock.Setup(x => x.InvokeAsync<BoundingClientRect[]>(
                "mudResizeObserver.connect",
                It.IsAny<object[]>()
            )).ReturnsAsync([initialRect]).Callback<string, object[]>((_, args) =>
            {
                capturedElementId = ((IEnumerable<Guid>)args[3]).Single();
            });

            await _service.Observe(reference);

            IDictionary<ElementReference, BoundingClientRect> reportedChanges = null;
            _service.OnResized += changes => reportedChanges = changes;

            _service.OnSizeChanged([
                new SizeChangeUpdateInfo(capturedElementId, firstUpdate),
                new SizeChangeUpdateInfo(capturedElementId, secondUpdate),
            ]);

            reportedChanges.Should().NotBeNull();
            reportedChanges.Should().ContainKey(reference);
            reportedChanges[reference].Should().BeEquivalentTo(secondUpdate);
            _service.GetSizeInfo(reference).Should().BeEquivalentTo(secondUpdate);
        }

        /// <summary>
        /// Failed JavaScript connections roll back pending element identifiers so a later observe call can succeed.
        /// </summary>
        [Test]
        public async Task Observe_WhenJsConnectFails_AllowsSubsequentObserve()
        {
            var random = new Random(Seed);
            var reference = new ElementReference(Guid.NewGuid().ToString(), new PseudoElementReferenceContext());
            var rect = GetRandomRect(random);
            var attempt = 0;

            _runtimeMock.Setup(x => x.InvokeAsync<BoundingClientRect[]>(
                "mudResizeObserver.connect",
                It.IsAny<object[]>()
            )).Returns(() =>
            {
                attempt++;
                if (attempt == 1)
                {
                    return ValueTask.FromException<BoundingClientRect[]>(new JSDisconnectedException("disconnected"));
                }

                return ValueTask.FromResult<BoundingClientRect[]>([rect]);
            });

            var firstResult = await _service.Observe(reference);
            // Strict mock has no disconnect setup, so Unobserve would throw if the failed id leaked.
            await _service.Unobserve(reference);
            var secondResult = await _service.Observe(reference);

            firstResult.Should().BeNull();
            secondResult.Should().BeEquivalentTo(rect);
            _service.IsElementObserved(reference).Should().BeTrue();
            _service.GetSizeInfo(reference).Should().BeEquivalentTo(rect);
        }

        /// <summary>
        /// Disposing the observer while an observe call is in flight discards the late result and skips subsequent calls.
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task Observe_WhenDisposedWhileInFlight_DoesNotCacheAndSkipsSubsequentCalls()
        {
            var random = new Random(Seed);
            var reference = new ElementReference(Guid.NewGuid().ToString(), new PseudoElementReferenceContext());
            var rect = GetRandomRect(random);
            var connectTcs = new TaskCompletionSource<BoundingClientRect[]>(TaskCreationOptions.RunContinuationsAsynchronously);

            _runtimeMock.Setup(x => x.InvokeAsync<BoundingClientRect[]>(
                "mudResizeObserver.connect",
                It.IsAny<object[]>()
            )).Returns(new ValueTask<BoundingClientRect[]>(connectTcs.Task));
            _runtimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>(
                "mudResizeObserver.cancelListener",
                It.IsAny<object[]>()
            )).ReturnsAsync(Mock.Of<IJSVoidResult>()).Verifiable();

            var observeTask = _service.Observe(reference);

            await _service.DisposeAsync();
            connectTcs.SetResult([rect]);

            var result = await observeTask.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
            var afterDisposeResult = await _service.Observe(reference);
            await _service.Unobserve(reference);

            result.Should().BeNull();
            afterDisposeResult.Should().BeNull();
            _service.IsElementObserved(reference).Should().BeFalse();
            _runtimeMock.Verify(x => x.InvokeAsync<BoundingClientRect[]>("mudResizeObserver.connect", It.IsAny<object[]>()), Times.Once);
            _runtimeMock.Verify();
        }

        /// <summary>
        /// Unobserving an element while observe is still awaiting JavaScript prevents caching the late result.
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task Observe_WhenUnobservedWhileInFlight_DoesNotCacheElement()
        {
            var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
            var random = new Random(Seed);
            var reference = new ElementReference(Guid.NewGuid().ToString(), new PseudoElementReferenceContext());
            var rect = GetRandomRect(random);
            var connectTcs = new TaskCompletionSource<BoundingClientRect[]>(TaskCreationOptions.RunContinuationsAsynchronously);
            var capturedElementId = Guid.Empty;

            _runtimeMock.Setup(x => x.InvokeAsync<BoundingClientRect[]>(
                "mudResizeObserver.connect",
                It.IsAny<object[]>()
            )).Returns((string _, object[] args) =>
            {
                capturedElementId = ((IEnumerable<Guid>)args[3]).Single();
                return new ValueTask<BoundingClientRect[]>(connectTcs.Task);
            });
            _runtimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>(
                "mudResizeObserver.disconnect",
                It.Is<object[]>(z => (Guid)z[1] == capturedElementId)
            )).ReturnsAsync(Mock.Of<IJSVoidResult>()).Verifiable();

            var observeTask = _service.Observe(reference);

            await _service.Unobserve(reference);
            connectTcs.SetResult([rect]);

            await observeTask.WaitAsync(ct);

            _service.IsElementObserved(reference).Should().BeFalse();
            _service.GetSizeInfo(reference).Should().BeNull();
            _runtimeMock.Verify();
        }

        private static BoundingClientRect GetRandomRect(Random random)
        {
            return new BoundingClientRect
            {
                Height = random.Next(10, 200) + random.NextDouble(),
                Left = random.Next(10, 200) + random.NextDouble(),

                Top = random.Next(10, 200) + random.NextDouble(),
                Width = random.Next(10, 200) + random.NextDouble(),

            };
        }
    }
}
