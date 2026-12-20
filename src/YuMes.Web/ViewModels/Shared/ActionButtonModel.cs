namespace YuMes.Web.ViewModels.Shared;

public sealed record ActionButtonModel(string Label, string Icon, string LoadingLabel, string Variant = "primary", string Type = "submit", bool Disabled = false, bool CredentialConfirm = false)
{
    public static ActionButtonModel Save() => new("Save", "save", "Saving…");
    public static ActionButtonModel Confirm(string label = "Confirm", string loadingLabel = "Confirming…") => new(label, "check", loadingLabel);
    public static ActionButtonModel Delete(string label = "Delete") => new(label, "trash", "Deleting…", "studio-danger");
    public static ActionButtonModel Test(string variant = "primary") => new("Test connection", "flask-conical", "Testing…", variant);
}
