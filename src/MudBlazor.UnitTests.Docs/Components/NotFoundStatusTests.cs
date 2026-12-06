// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor.Docs.Components;
using MudBlazor.Docs.Pages.Api;
using MudBlazor.Docs.Pages.Mud.Announcements;
using MudBlazor.Docs.Services;
using MudBlazor.Docs.Services.Notifications;
using MudBlazor.UnitTests.Mocks;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Components;

[TestFixture]
public class NotFoundStatusTests : BunitTest
{
    [Test]
    public void NotFoundStatus_InvokesPageStatusService()
    {
        var pageStatusService = new Mock<IPageStatusService>();
        Context.Services.AddSingleton(pageStatusService.Object);

        Context.Render<NotFoundStatus>();

        pageStatusService.Verify(x => x.SetNotFound(), Times.Once);
    }

    [Test]
    public void NotFoundStatus_DoesNotThrowWhenPageStatusServiceIsNotRegistered()
    {
        var render = () => Context.Render<NotFoundStatus>();

        render.Should().NotThrow();
    }

    [Test]
    public void ApiPage_UnknownType_ReportsNotFound()
    {
        var pageStatusService = RegisterDocsPageServices();

        Context.Render<Api>(parameters => parameters.Add(x => x.TypeName, "DefinitelyNotARealMudType"));

        pageStatusService.Verify(x => x.SetNotFound(), Times.Once);
    }

    [Test]
    public void ApiPage_ValidType_DoesNotReportNotFound()
    {
        var pageStatusService = RegisterDocsPageServices();

        Context.Render<Api>(parameters => parameters.Add(x => x.TypeName, "MudAlert"));

        pageStatusService.Verify(x => x.SetNotFound(), Times.Never);
    }

    [Test]
    public void AnnouncementPage_UnknownId_ReportsNotFound()
    {
        var pageStatusService = RegisterDocsPageServices();
        var notificationService = new Mock<INotificationService>();
        notificationService.Setup(x => x.GetMessageById("does-not-exist")).ReturnsAsync((NotificationMessage)null);
        Context.Services.AddSingleton(notificationService.Object);

        Context.Render<AnnoucementPage>(parameters => parameters.Add(x => x.Id, "does-not-exist"));

        pageStatusService.Verify(x => x.SetNotFound(), Times.Once);
    }

    private Mock<IPageStatusService> RegisterDocsPageServices()
    {
        var pageStatusService = new Mock<IPageStatusService>();
        var menuService = new MenuService();

        Context.Services.AddSingleton(pageStatusService.Object);
        Context.Services.AddSingleton<IMenuService>(menuService);
        Context.Services.AddSingleton<IApiLinkService>(new ApiLinkService(menuService));
        Context.Services.AddSingleton<IRenderQueueService>(new RenderQueueService());
        Context.Services.AddSingleton<IDocsNavigationService>(new Mock<IDocsNavigationService>().Object);
        Context.Services.AddSingleton<IDocsJsApiService, MockDocsJsApiService>();
        Context.Services.AddSingleton<IAdBlockDetectionService, MockAdBlockDetectionService>();

        return pageStatusService;
    }
}
