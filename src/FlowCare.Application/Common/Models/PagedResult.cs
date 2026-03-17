using System.ComponentModel.DataAnnotations;

namespace FlowCare.Application.Common.Models;

public class PagedResult<T>
{
    public List<T> Results { get; set; } = [];
    public int Total { get; set; }
    public int Page { get; set; }
    public int Size { get; set; }
}

public class PaginationParams
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int Size { get; set; } = 20;

    public string? Term { get; set; }

    public int Skip => (Page - 1) * Size;
}
