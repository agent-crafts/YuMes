namespace YuMes.Domain.Catalogs;

public static class TeamMemberAvatars
{
    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new string[] { "avatar-01", "avatar-02", "avatar-03", "avatar-04", "avatar-05", "avatar-06", "avatar-07", "avatar-08", "avatar-09", "avatar-10", "avatar-11", "avatar-12", "avatar-13", "avatar-14", "avatar-15", "avatar-16", "avatar-17", "avatar-18", "avatar-19", "avatar-20", "avatar-21", "avatar-22", "avatar-23", "avatar-24" });
    public static bool IsValid(string? id) => id is not null && All.Contains(id, StringComparer.Ordinal);
}
