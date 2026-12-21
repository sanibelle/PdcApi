using AutoMapper;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Pdc.Application.Services.UserService;
using Pdc.Domain.DTOS.Common;
using Pdc.Domain.Models.Security;

namespace Pdc.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController(IUserService userService, IConfiguration configuration, IMapper mapper) : ControllerBase
    {
        private readonly IUserService _userService = userService;
        private readonly IConfiguration _configuration = configuration;
        private readonly IMapper _mapper = mapper;

        [HttpGet("signin-oidc")]
        [ApiExplorerSettings(IgnoreApi = true)] // Hide from Swagger
        public IActionResult SignInCallback()
        {
            // The OIDC middleware will intercept this request
            // This code won't actually run but the route needs to exist
            return Ok();
        }

        [HttpGet("login")]
        public IActionResult Login(Uri? uri)
        {
            // Load trusted redirect URIs and default from configuration
            var allowed = (_configuration["Cors:AllowedOrigins"] ?? "")
                                      .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var redirectUri = _configuration["DefaultRedirectUriAfterLogin"]
                                     ?? throw new InvalidOperationException("No default redirect URI configured.");

            if (uri is { IsAbsoluteUri: true }
                && allowed.Any(origin => Uri.TryCreate(origin, UriKind.Absolute, out var allowedUri)
                    && allowedUri.Scheme.Equals(uri.Scheme, StringComparison.OrdinalIgnoreCase)
                    && allowedUri.Host.Equals(uri.Host, StringComparison.OrdinalIgnoreCase)
                    && allowedUri.Port == uri.Port))
            {
                redirectUri = uri.ToString();
            }

            return Challenge(new AuthenticationProperties { RedirectUri = redirectUri },
                 OpenIdConnectDefaults.AuthenticationScheme);
        }

        [HttpGet("logout")]
        public async Task<IActionResult> Logout()
        {
            // TODO V2 quand on se connecte, on crée deux cookies. Je crois que le deuxième vient de l'appel au signIn dans la section Azure
            // Bref, sans le signInManager.SignInAsync, le user n'était pas connecté, mais je crois que c'est lui qui crée l'autre token.
            // Pour l'instant, ça crée de la confusion au dev, mais  aussi au pirate alors je crois qu'on va appeler ça un "feature"
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);

            var redirectUri = _configuration["DefaultRedirectUriAfterLogout"]
                         ?? throw new InvalidOperationException("No default redirect URI configured.");
            return Redirect(redirectUri);
        }

        [Authorize]
        [HttpGet("profile")]
        public async Task<IActionResult> Profile()
        {
            User userInfo = await _userService.GetCurrentUserInfoAsync();
            return Ok(_mapper.Map<UserDTO>(userInfo));
        }
    }
}
