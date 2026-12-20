namespace YuMes.Web.ViewModels;

public sealed class GridRequest
{
    public string? Search { get; init; }
    public string? Sort { get; init; }
    public string? Direction { get; init; }
    public int Page { get; init; } = 1;
    public bool Clear { get; init; }
}