using HappyPaws.Application.Common.Pagination;

namespace HappyPaws.Infrastructure.Persistence.Repositories;

/// <summary>Cuts a newest-first read of one row past the page into a page and the cursor for the next.</summary>
internal static class NewestFirst
{
    public static CursorPage<T> Page<T>(
        IReadOnlyList<T> rows,
        CursorPageRequest page,
        Func<T, DateTimeOffset> sortKey,
        Func<T, string> id)
    {
        if (rows.Count <= page.SafeLimit)
        {
            return new CursorPage<T>(rows, null);
        }

        var data = rows.Take(page.SafeLimit).ToList();
        var last = data[^1];

        return new CursorPage<T>(data, Cursor.Encode(sortKey(last), id(last)));
    }
}
