namespace StockYard.Shared;

/// <summary>
/// 分页结果包装。
/// </summary>
/// <typeparam name="T">列表元素类型。</typeparam>
public class PagedResult<T>
{
    /// <summary>当前页数据。</summary>
    public List<T> Items { get; set; } = new();

    /// <summary>总记录数。</summary>
    public long Total { get; set; }

    /// <summary>当前页码（从 1 开始）。</summary>
    public int Page { get; set; } = 1;

    /// <summary>每页条数。</summary>
    public int PageSize { get; set; } = 20;

    /// <summary>总页数。</summary>
    public int TotalPages => PageSize <= 0 ? 0 : (int)((Total + PageSize - 1) / PageSize);

    /// <summary>创建一个分页结果。</summary>
    /// <param name="items">当前页数据。</param>
    /// <param name="total">总记录数。</param>
    /// <param name="page">当前页码。</param>
    /// <param name="pageSize">每页条数。</param>
    public static PagedResult<T> Create(List<T> items, long total, int page, int pageSize)
    {
        return new PagedResult<T>
        {
            Items = items ?? new List<T>(),
            Total = total,
            Page = page,
            PageSize = pageSize
        };
    }
}
