using Microsoft.AspNetCore.Mvc;
using NoteAgent.DTOs;
using NoteAgent.Services;
using NoteAgent.Services.Interfaces;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace NoteAgent.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController(IAccountService accountService,IConfiguration configuration): ControllerBase
    {
        
/// <summary>
/// Verifies the user's account by sending a verification code to the provided email.
/// </summary>
/// <param name="model">Contains the user's email address for verification.</param>
/// <returns>
/// Returns 200 OK with the verification result if the email is valid; otherwise, returns 400 Bad Request with model state errors.
/// </returns>
[HttpPost("AccountVerification")]
public async Task<IActionResult> Verify([FromBody] SendVerificationCodeDto model)
{
    if (ModelState.IsValid)
    {
        var result = await accountService.Verify(model);

        return Ok(result);

    }
    else
    {
        return BadRequest(ModelState);
    }
}

/// <summary>
/// Verifies the code sent to the user's email for account verification.
/// </summary>
/// <param name="code">The verification code sent to the user's email.</param>
/// <param name="email">The user's email address.</param>
/// <returns>
/// Returns 200 OK with the verification result if the code and email are valid; otherwise, returns 400 Bad Request.
/// </returns>
[HttpGet("VerifyCode")]
public async Task<IActionResult> VerifyCode(string code, string email)
{
    if (ModelState.IsValid)
    {
        var result = await accountService.VerifyCode(code, email);

        return Ok(result);
    }
    else
    {
        return BadRequest(ModelState);
    }
}

/// <summary>
/// Initiates the Google OAuth2 login flow by redirecting the user to Google's authentication page.
/// </summary>
/// <returns>
/// Redirects to the Google OAuth2 authorization URL.
/// </returns>
[HttpGet("redirect/google")]
public IActionResult LoginWithGoogle()
{
    var clientId = configuration["Google:ClientId"];
    var redirectUrl = configuration["Google:RedirectUrl"];
    var authUrl = $"https://accounts.google.com/o/oauth2/v2/auth"+
                  $"?response_type=code" +
                  $"&client_id={clientId}" +
                  $"&redirect_uri={redirectUrl}" +
                  $"&scope=openid%20email%20profile%20https://www.googleapis.com/auth/drive%20https://www.googleapis.com/auth/documents" +
                  $"&access_type=offline" +
                  $"&prompt=consent";

    return Redirect(authUrl);
}
        
/// <summary>
/// Handles the callback from Google OAuth2 authentication.
/// </summary>
/// <param name="code">The authorization code returned by Google after user authentication.</param>
/// <returns>
/// Redirects to the frontend login callback URL with the access token if successful.
/// Returns BadRequest if the code is missing or authentication fails.
/// </returns>
[HttpGet("google/callback")]
[ProducesDefaultResponseType]
[ProducesResponseType(StatusCodes.Status200OK)]
public async Task<IActionResult> GoogleCallback([FromQuery] string code,CancellationToken token)
{
    var appRedirectUrl = configuration["appRedirectUrl"];
    if (string.IsNullOrEmpty(code))
        return BadRequest("Missing code");

    var tokenResponse = await accountService.GoogleLogin(code,token);
    if (!tokenResponse.Success)
    {
        return BadRequest();
    }
    var finalUrl = $"{appRedirectUrl}?access_token={tokenResponse.Data.AccessToken}&&profile={tokenResponse.Data.UserProfile}";
    return Redirect(finalUrl);
}
        
        [AllowAnonymous]
        [HttpPost("validate-token")]
        public IActionResult ValidateToken([FromBody] string token)
        {
            return Ok(accountService.ValidateToken(token));
        }
        
        [Authorize]
        [HttpGet("user-info")]
        public async Task<IActionResult> GetUserProfileInfo()
        {
            var userId = Convert.ToInt32(HttpContext.Items["UserId"]);
            var userName = Convert.ToString(HttpContext.Items["Email"]);
            return Ok(await accountService.UserInfo(userId, userName));
        }


    }
}
