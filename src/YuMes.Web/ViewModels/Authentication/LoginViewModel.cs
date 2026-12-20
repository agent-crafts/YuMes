namespace YuMes.Web.ViewModels.Authentication;

public sealed record LoginViewModel(bool GoogleEnabled, string ReturnUrl, bool Failed);