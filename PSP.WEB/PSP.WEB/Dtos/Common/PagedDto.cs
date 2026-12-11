namespace PSP.WEB.Dtos.Common;

public sealed record PagedDto<T>(IReadOnlyList<T> Items, int TotalCount, int Page,int PageSize);