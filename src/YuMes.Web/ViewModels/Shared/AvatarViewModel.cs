using System.Security.Claims;
using YuMes.Web.Authentication;

namespace YuMes.Web.ViewModels.Shared;

public sealed record AvatarViewModel(string? Name, string? PictureUrl)
{
    public static AvatarViewModel FromSession(ClaimsPrincipal user) =>
        new(user.Identity?.Name, user.FindFirstValue(YuMesAuthentication.PictureClaim));
}