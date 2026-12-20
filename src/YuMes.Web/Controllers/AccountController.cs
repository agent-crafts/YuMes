using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace YuMes.Web.Controllers;

[Route("account")]
public sealed class AccountController(IAuthenticationSchemeProvider schemes) : Controller
{
    [Route("http-status/{statusCode:int:range(400,599)}"), AllowAnonymous]
    public IActionResult HttpStatus(int statusCode)
    {
        if (statusCode != StatusCodes.Status403Forbidden) return StatusCode(statusCode);

        Response.StatusCode = statusCode;
        Response.Headers.CacheControl = "no-store";
        return View("AccessDenied");
    }

    [HttpGet("login"), AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl, bool failed = false) =>
        View(new LoginViewModel(await GoogleEnabled(), SafeDestination(returnUrl), failed));

    [HttpPost("google"), AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Google(string? returnUrl)
    {
        if (!await GoogleEnabled()) return RedirectToAction(nameof(Login));
        return Challenge(new AuthenticationProperties { RedirectUri = SafeDestination(returnUrl) }, GoogleDefaults.AuthenticationScheme);
    }

    [HttpPost("logout"), Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    private async Task<bool> GoogleEnabled() => await schemes.GetSchemeAsync(GoogleDefaults.AuthenticationScheme) is not null;
    private string SafeDestination(string? url) => Url.IsLocalUrl(url) ? url! : Url.Content("~/");
}