using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Data.SqlClient;
using DBAQuest.Repositories;
using DBAQuest.Services;

namespace DBAQuest;

public class AuthenticationFunction
{
    private readonly GitHubAuthService _gitHubAuthService;
    private readonly AuthenticationRepository _authenticationRepository;
    private readonly UserRepository _userRepository;
    private readonly SessionService _sessionService;

    public AuthenticationFunction(
        GitHubAuthService gitHubAuthService,
        AuthenticationRepository authenticationRepository,
        UserRepository userRepository,
        SessionService sessionService)
    {
        _gitHubAuthService = gitHubAuthService;
        _authenticationRepository = authenticationRepository;
        _userRepository = userRepository;
        _sessionService = sessionService;
    }
    [Function("GitHubLogin")]
    public async Task<IActionResult> Login(
    [HttpTrigger(
        AuthorizationLevel.Anonymous,
        "get",
        Route = "auth/login")] HttpRequest req)
    {
        string state =
            GitHubAuthService.GenerateState();

        string codeVerifier =
            GitHubAuthService.GenerateCodeVerifier();

        string codeChallenge =
            GitHubAuthService.GenerateCodeChallenge(codeVerifier);

        string browserBinding =
            SessionService.GenerateSecureToken();

        await _authenticationRepository.CreateOAuthStateAsync(
            SessionService.HashToken(state),
            SessionService.HashToken(browserBinding),
            codeVerifier);

        req.HttpContext.Response.Cookies.Append(
            "dbaquest_oauth",
            browserBinding,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                MaxAge = TimeSpan.FromMinutes(10),
                Path = "/api/auth/callback",
                IsEssential = true
            });

        req.HttpContext.Response.Headers["Cache-Control"] =
            "no-store";

        string authorizationUrl =
            _gitHubAuthService.BuildAuthorizationUrl(
                state,
                codeChallenge);

        return new RedirectResult(authorizationUrl);
    }
    [Function("GitHubCallback")]
    public async Task<IActionResult> Callback(
    [HttpTrigger(
        AuthorizationLevel.Anonymous,
        "get",
        Route = "auth/callback")] HttpRequest req)
    {
        req.HttpContext.Response.Headers["Cache-Control"] =
            "no-store";

        req.HttpContext.Response.Headers["Referrer-Policy"] =
            "no-referrer";

        string code = req.Query["code"].ToString();
        string state = req.Query["state"].ToString();

        string? browserBinding =
            req.Cookies["dbaquest_oauth"];

        req.HttpContext.Response.Cookies.Delete(
            "dbaquest_oauth",
            new CookieOptions
            {
                Path = "/api/auth/callback",
                Secure = true,
                HttpOnly = true,
                SameSite = SameSiteMode.Lax
            });

        if (string.IsNullOrWhiteSpace(code)
            || state.Length != 64
            || !state.All(Uri.IsHexDigit)
            || string.IsNullOrWhiteSpace(browserBinding)
            || browserBinding.Length != 64
            || !browserBinding.All(Uri.IsHexDigit))
        {
            return new BadRequestObjectResult(
                "Invalid authentication response.");
        }

        string codeVerifier;

        try
        {
            codeVerifier =
                await _authenticationRepository
                    .ConsumeOAuthStateAsync(
                        SessionService.HashToken(state),
                        SessionService.HashToken(browserBinding));
        }
        catch (SqlException ex) when (ex.Number == 50021)
        {
            return new BadRequestObjectResult(
                "Invalid or expired authentication request.");
        }

        string accessToken =
            await _gitHubAuthService.ExchangeCodeAsync(
                code, codeVerifier);

        var gitHubUser =
            await _gitHubAuthService.GetUserAsync(accessToken);

        string externalIdentity =
            $"github:{gitHubUser.Id}";

        string displayName =
            string.IsNullOrWhiteSpace(gitHubUser.Name)
                ? gitHubUser.Login
                : gitHubUser.Name;

        if (displayName.Length > 100)
        {
            displayName = displayName[..100];
        }

        var user = await _userRepository.RegisterUserAsync(
            externalIdentity,
            displayName);

        if (!user.IsActive)
        {
            return new StatusCodeResult(
                StatusCodes.Status403Forbidden);
        }

        var result =
            await _sessionService.CreateSessionAsync(user.UserID);

        req.HttpContext.Response.Cookies.Append(
            "dbaquest_session",
            result.Token,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Expires = new DateTimeOffset(
                    result.Session.ExpiresUTC),
                Path = "/api",
                IsEssential = true
            });

        return new OkObjectResult(new
        {
            Message = "Authentication successful.",
            user.DisplayName
        });
    }

    [Function("GetCurrentUser")]
    public async Task<IActionResult> GetCurrentUser(
    [HttpTrigger(
        AuthorizationLevel.Anonymous,
        "get",
        Route = "auth/me")] HttpRequest req)
    {
        req.HttpContext.Response.Headers["Cache-Control"] =
            "no-store";

        string? token =
            req.Cookies["dbaquest_session"];

        var session =
            await _sessionService.ValidateSessionAsync(token);

        if (session == null)
        {
            return new UnauthorizedResult();
        }

        return new OkObjectResult(new
        {
            session.UserID,
            session.DisplayName,
            session.ExpiresUTC
        });
    }
    [Function("Logout")]
    public async Task<IActionResult> Logout(
    [HttpTrigger(
        AuthorizationLevel.Anonymous,
        "post",
        Route = "auth/logout")] HttpRequest req)
    {
        req.HttpContext.Response.Headers["Cache-Control"] =
            "no-store";

        string? token =
            req.Cookies["dbaquest_session"];

        await _sessionService.RevokeSessionAsync(token);

        req.HttpContext.Response.Cookies.Delete(
            "dbaquest_session",
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Path = "/api"
            });

        return new NoContentResult();
    }
}