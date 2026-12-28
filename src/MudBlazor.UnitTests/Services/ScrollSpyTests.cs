using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Moq;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Services;

[TestFixture]
public class ScrollSpyTests
{
    private Mock<IJSRuntime> _runtimeMock;
    private ScrollSpy _service;

    [SetUp]
    public void SetUp()
    {
        _runtimeMock = new Mock<IJSRuntime>(MockBehavior.Strict);
        _service = new ScrollSpy(_runtimeMock.Object);
    }

    [Test]
    public async Task StartSpying_CallsJsWithSelectors()
    {
        SetupVoidInvocation("mudScrollSpy.spying", args =>
            args.Length == 4 &&
            (args[1] as string) == "#container" &&
            (args[2] as string) == "section-class" &&
            args[3] is Guid listenerId &&
            listenerId != Guid.Empty);

        await _service.StartSpying("#container", "section-class");

        _runtimeMock.VerifyAll();
    }

    [Test]
    public async Task ScrollToSection_TrimsFragmentAndUpdatesCenteredSection()
    {
        SetupVoidInvocation("mudScrollSpy.scrollToSection", args =>
            args.Length == 1 &&
            (args[0] as string) == "details");

        await _service.ScrollToSection("#details");

        _service.CenteredSection.Should().Be("#details");
        _runtimeMock.VerifyAll();
    }

    [Test]
    public async Task ScrollToSection_WithUri_UsesFragment()
    {
        SetupVoidInvocation("mudScrollSpy.scrollToSection", args =>
            args.Length == 1 &&
            (args[0] as string) == "api");

        await _service.ScrollToSection(new Uri("https://mudblazor.test/docs#api"));

        _service.CenteredSection.Should().Be("#api");
        _runtimeMock.VerifyAll();
    }

    [Test]
    public async Task ScrollToSection_WithUriWithoutFragment_UsesEmptyId()
    {
        SetupVoidInvocation("mudScrollSpy.scrollToSection", args =>
            args.Length == 1 &&
            (args[0] as string) == string.Empty);

        await _service.ScrollToSection(new Uri("https://mudblazor.test/docs"));

        _service.CenteredSection.Should().Be(string.Empty);
        _runtimeMock.VerifyAll();
    }

    [Test]
    public async Task SetSectionAsActive_TrimsFragmentAndUpdatesCenteredSection()
    {
        SetupVoidInvocation("mudScrollSpy.activateSection", args =>
            args.Length == 2 &&
            (args[0] as string) == "examples" &&
            args[1] is Guid listenerId &&
            listenerId != Guid.Empty);

        await _service.SetSectionAsActive("#examples");

        _service.CenteredSection.Should().Be("#examples");
        _runtimeMock.VerifyAll();
    }

    [Test]
    public void SectionChangeOccured_UpdatesCenteredSectionAndRaisesEvent()
    {
        ScrollSectionCenteredEventArgs capturedEventArgs = null;
        _service.ScrollSectionSectionCentered += (_, args) => capturedEventArgs = args;

        _service.SectionChangeOccured("usage");

        _service.CenteredSection.Should().Be("usage");
        capturedEventArgs.Should().NotBeNull();
        capturedEventArgs.Id.Should().Be("usage");
    }

    [Test]
    public async Task DisposeAsync_UnspiesOnlyOnce()
    {
        SetupVoidInvocation("mudScrollSpy.unspy", args =>
            args.Length == 1 &&
            args[0] is Guid listenerId &&
            listenerId != Guid.Empty);

        await _service.DisposeAsync();
        await _service.DisposeAsync();

        _runtimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudScrollSpy.unspy", It.IsAny<object[]>()), Times.Once);
    }

    [Test]
    public void ScrollSpyFactory_Create_ReturnsScrollSpy()
    {
        var services = new ServiceCollection();
        services.AddSingleton(_runtimeMock.Object);
        var factory = new ScrollSpyFactory(services.BuildServiceProvider());

        var scrollSpy = factory.Create();

        scrollSpy.Should().BeOfType<ScrollSpy>();
    }

    /// <summary>
    /// Starting to spy after the circuit is gone completes without throwing.
    /// </summary>
    [Test]
    public async Task StartSpying_Disconnected_Swallowed()
    {
        _runtimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudScrollSpy.spying", It.IsAny<object[]>()))
            .Throws(new JSDisconnectedException("disconnected"));

        var act = async () => await _service.StartSpying("#container", "section-class");

        await act.Should().NotThrowAsync();
    }

    /// <summary>
    /// Starting to spy still surfaces JavaScript errors to the caller.
    /// </summary>
    [Test]
    public async Task StartSpying_JSException_Rethrown()
    {
        _runtimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudScrollSpy.spying", It.IsAny<object[]>()))
            .Throws(new JSException("failed"));

        var act = async () => await _service.StartSpying("#container", "section-class");

        await act.Should().ThrowAsync<JSException>();
    }

    /// <summary>
    /// Starting and disposing a scroll spy pass the same non-empty listener identifier, distinct across instances.
    /// </summary>
    [Test]
    public async Task StartSpyingAndDispose_PassSameUniqueListenerIdPerInstance()
    {
        var firstSpyId = Guid.Empty;
        var firstUnspyId = Guid.Empty;
        var secondSpyId = Guid.Empty;
        var secondUnspyId = Guid.Empty;

        var firstMock = new Mock<IJSRuntime>(MockBehavior.Strict);
        firstMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudScrollSpy.spying", It.IsAny<object[]>()))
            .Callback<string, object[]>((_, args) => firstSpyId = args.Length > 3 && args[3] is Guid id ? id : Guid.Empty)
            .ReturnsAsync(Mock.Of<IJSVoidResult>());
        firstMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudScrollSpy.unspy", It.IsAny<object[]>()))
            .Callback<string, object[]>((_, args) => firstUnspyId = args.Length > 0 && args[0] is Guid id ? id : Guid.Empty)
            .ReturnsAsync(Mock.Of<IJSVoidResult>());

        var secondMock = new Mock<IJSRuntime>(MockBehavior.Strict);
        secondMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudScrollSpy.spying", It.IsAny<object[]>()))
            .Callback<string, object[]>((_, args) => secondSpyId = args.Length > 3 && args[3] is Guid id ? id : Guid.Empty)
            .ReturnsAsync(Mock.Of<IJSVoidResult>());
        secondMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudScrollSpy.unspy", It.IsAny<object[]>()))
            .Callback<string, object[]>((_, args) => secondUnspyId = args.Length > 0 && args[0] is Guid id ? id : Guid.Empty)
            .ReturnsAsync(Mock.Of<IJSVoidResult>());

        await using var firstSpy = new ScrollSpy(firstMock.Object);
        await using var secondSpy = new ScrollSpy(secondMock.Object);

        await firstSpy.StartSpying("#container", "section-class");
        await secondSpy.StartSpying("#container", "section-class");
        await firstSpy.DisposeAsync();
        await secondSpy.DisposeAsync();

        firstSpyId.Should().NotBe(Guid.Empty);
        firstUnspyId.Should().Be(firstSpyId);
        secondSpyId.Should().NotBe(Guid.Empty);
        secondUnspyId.Should().Be(secondSpyId);
        secondSpyId.Should().NotBe(firstSpyId);
    }

    /// <summary>
    /// Starting to spy after disposal is ignored without invoking JavaScript.
    /// </summary>
    [Test]
    public async Task StartSpying_WhenDisposed_DoesNotCallJs()
    {
        SetupVoidInvocation("mudScrollSpy.unspy", args =>
            args.Length == 1 &&
            args[0] is Guid listenerId &&
            listenerId != Guid.Empty);

        await _service.DisposeAsync();
        await _service.StartSpying("#container", "section-class");

        _runtimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudScrollSpy.spying", It.IsAny<object[]>()), Times.Never);
        _runtimeMock.VerifyAll();
    }

    /// <summary>
    /// Disposing while start spying is in flight unspies after completion and ignores subsequent section callbacks.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task StartSpying_WhenDisposedWhileInFlight_UnspiesAndIgnoresCallbacks()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var spyingStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var spyingRelease = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var unspyIds = new List<Guid>();
        var spyListenerId = Guid.Empty;

        _runtimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudScrollSpy.spying", It.IsAny<object[]>()))
            .Returns((string _, object[] args) =>
            {
                spyListenerId = args.Length > 3 && args[3] is Guid id ? id : Guid.Empty;
                spyingStarted.TrySetResult();
                return new ValueTask<IJSVoidResult>(spyingRelease.Task);
            });
        _runtimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudScrollSpy.unspy", It.IsAny<object[]>()))
            .Returns((string _, object[] args) =>
            {
                if (args.Length > 0 && args[0] is Guid id)
                {
                    unspyIds.Add(id);
                }

                return ValueTask.FromResult(Mock.Of<IJSVoidResult>());
            });

        var callbackRaised = false;
        _service.ScrollSectionSectionCentered += (_, _) => callbackRaised = true;

        var startTask = _service.StartSpying("#container", "section-class");
        await spyingStarted.Task.WaitAsync(ct);

        await _service.DisposeAsync();
        _service.SectionChangeOccured("late-section");

        spyingRelease.SetResult(Mock.Of<IJSVoidResult>());
        await startTask.WaitAsync(ct);

        callbackRaised.Should().BeFalse();
        _service.CenteredSection.Should().BeNull();
        spyListenerId.Should().NotBe(Guid.Empty);
        unspyIds.Should().HaveCount(2);
        unspyIds.Should().OnlyContain(id => id == spyListenerId);
    }

    private void SetupVoidInvocation(string identifier, Func<object[], bool> argumentMatcher)
    {
        _runtimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>(identifier, It.Is<object[]>(args => argumentMatcher(args))))
            .ReturnsAsync(Mock.Of<IJSVoidResult>())
            .Verifiable();
    }
}
