namespace YuMes.Web.ViewModels;

public sealed record LoginViewModel(bool GoogleEnabled, string ReturnUrl, bool Failed);