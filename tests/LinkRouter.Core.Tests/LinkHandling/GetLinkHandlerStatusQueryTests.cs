using LinkRouter.Core.Application.Dtos;
using LinkRouter.Core.Application.UseCases.LinkHandling;
using LinkRouter.Core.Tests.Fakes;
using Xunit;

namespace LinkRouter.Core.Tests.LinkHandling;

/// <summary>
/// Tests which copy of the app the link-handler registration is reported for.
/// </summary>
public class GetLinkHandlerStatusQueryTests
{
    private const string ThisCopy = @"C:\Apps\LinkRouter\LinkRouter.App.exe";

    [Fact]
    public void Status_IsNotRegistered_WhenNothingIsRegistered()
    {
        var registration = new FakeLinkHandlerRegistration { RegisteredExecutablePath = null };

        var status = new GetLinkHandlerStatusQuery(registration, ThisCopy).Handle();

        Assert.Equal(LinkHandlerState.NotRegistered, status.State);
        Assert.Null(status.RegisteredExecutablePath);
    }

    [Fact]
    public void Status_IsThisCopy_WhenTheRegisteredPathDiffersOnlyInCase()
    {
        var registration = new FakeLinkHandlerRegistration
        {
            RegisteredExecutablePath = @"c:\apps\linkrouter\LINKROUTER.APP.EXE"
        };

        var status = new GetLinkHandlerStatusQuery(registration, ThisCopy).Handle();

        Assert.Equal(LinkHandlerState.ThisCopy, status.State);
    }

    [Fact]
    public void Status_IsOtherCopy_WithItsPath_WhenAnotherExecutableIsRegistered()
    {
        const string otherCopy = @"C:\Users\me\Desktop\LinkRouter\LinkRouter.App.exe";
        var registration = new FakeLinkHandlerRegistration { RegisteredExecutablePath = otherCopy };

        var status = new GetLinkHandlerStatusQuery(registration, ThisCopy).Handle();

        Assert.Equal(LinkHandlerState.OtherCopy, status.State);
        Assert.Equal(otherCopy, status.RegisteredExecutablePath);
    }
}
