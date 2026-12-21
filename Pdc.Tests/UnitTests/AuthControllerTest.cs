using AutoMapper;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;
using Pdc.Application.Services.UserService;
using Pdc.WebAPI.Controllers;

namespace Pdc.Tests.UnitTests;

public class AuthControllerTest
{
    [TestCase("https://example.com/path?next=1", true)]
    [TestCase("https://EXAMPLE.COM/other", true)]
    [TestCase("https://example.com:443/path", true)]
    [TestCase("https://other.example.com:8443/path", true)]
    [TestCase("https://third.example.com/path", true)]
    [TestCase("http://example.com/path", false)]
    [TestCase("https://example.com:8443/path", false)]
    [TestCase("https://ample.com/path", false)]
    [TestCase("https://example.com.evil.test/path", false)]
    [TestCase("relative/path", false)]
    [TestCase(null, false)]
    public void Login_OnlyRedirectsToAllowedOrigins(string? requestedUri, bool isAllowed)
    {
        const string defaultRedirect = "https://default.example.com";
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cors:AllowedOrigins"] = " https://example.com:443 , HTTPS://OTHER.EXAMPLE.COM:8443 , https://third.example.com/configured/path , invalid ",
                ["DefaultRedirectUriAfterLogin"] = defaultRedirect
            })
            .Build();
        var controller = new AuthController(Mock.Of<IUserService>(), configuration, Mock.Of<IMapper>());
        var uri = requestedUri is null ? null : new Uri(requestedUri, UriKind.RelativeOrAbsolute);

        var result = controller.Login(uri);

        Assert.That(result, Is.InstanceOf<ChallengeResult>());
        var challenge = (ChallengeResult)result;
        Assert.That(challenge.AuthenticationSchemes, Does.Contain(OpenIdConnectDefaults.AuthenticationScheme));
        Assert.That(challenge.Properties!.RedirectUri, Is.EqualTo(isAllowed ? uri!.ToString() : defaultRedirect));
    }
}
