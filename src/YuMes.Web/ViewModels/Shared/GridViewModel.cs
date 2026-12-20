using YuMes.Domain.Queries;

namespace YuMes.Web.ViewModels.Shared;

public sealed record GridColumn(string Label, string? SortKey = null);
public sealed record GridViewModel(string Url, string HeadingId, string Search, string SearchPlaceholder,
    string Sort, bool Descending, PageInfo Pagination, IReadOnlyList<GridColumn> Columns,
    string RowsPartial, object Rows)
{
    public int Page => Pagination.Page;
    public int Total => Pagination.Total;
    public int LastPage => Pagination.LastPage;
    public int FirstRow => Pagination.FirstRow;
    public int LastRow => Pagination.LastRow;

    public IEnumerable<int> VisiblePages()
    {
        if (LastPage <= 7) return Enumerable.Range(1, LastPage);
        return new[] { 1, Math.Max(2, Page - 1), Page, (int)Math.Min(LastPage, (long)Page + 1), LastPage }
            .Distinct().Order();
    }
}