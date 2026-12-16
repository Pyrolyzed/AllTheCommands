namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>Pages of a list held whole on the client.</summary>
public static class PagedRows
{
    /// <summary>The rows of a 1-based page.</summary>
    public static IReadOnlyList<T> Slice<T>(IReadOnlyList<T> rows, int page, int pageSize)
    {
        int start = (Math.Max(1, page) - 1) * pageSize;
        return start >= rows.Count ? [] : [.. rows.Skip(start).Take(pageSize)];
    }

    /// <summary>The page to show after new rows: the same page when asked to keep it (a category opened or closed),
    /// else the selected row's page, else the first.</summary>
    public static int PageFor(int selectIndex, int currentPage, bool keepPage, int pageSize) =>
        keepPage ? currentPage : selectIndex >= 0 ? PageOf(selectIndex, pageSize) : 1;

    /// <summary>The 1-based page a row is on.</summary>
    public static int PageOf(int index, int pageSize) => Math.Max(0, index) / Math.Max(1, pageSize) + 1;
}

/// <summary>
/// A <see cref="ScrollingList"/> that shows one page of its rows at a time, with a numbered pager under it. The list's
/// host holds exactly a page, so it never scrolls. Indices it raises and takes are the whole list's.
/// </summary>
public sealed class PagedList : IDisposable
{
    private readonly ScrollingList _list;
    private readonly PagerView _pager;
    private readonly PagerState _state = new();
    private readonly int _pageSize;
    private IReadOnlyList<ListRow> _rows = [];
    private int _selected = -1;

    public event Action<int>? RowSelected;

    public PagedList(ScrollingList list, PagerView pager, int pageSize)
    {
        _list = list;
        _pager = pager;
        _pageSize = Math.Max(1, pageSize);
        _list.RowSelected += i =>
        {
            int index = _state.Offset + i;
            // Remembered, so the row is highlighted again when its page comes back.
            if (index < _rows.Count && _rows[index] is { Selectable: true, Header: false }) _selected = index;
            RowSelected?.Invoke(index);
        };
        _pager.PageChosen += page => { if (_state.Go(page)) ShowPage(); };
    }

    public int RowChars => _list.RowChars;
    /// <inheritdoc cref="ScrollingList.OnScreen"/>
    public bool OnScreen { set => _list.OnScreen = value; }
    public string Describe() => _list.Describe();
    public void OnFrame() => _list.OnFrame();

    /// <summary>Shows the rows: on the same page (kept within the new total) when <paramref name="keepPage"/>, else on
    /// the selected row's page, else on page 1.</summary>
    public void SetRows(IReadOnlyList<ListRow> rows, int selectIndex = -1, bool keepPage = false)
    {
        _rows = rows;
        _selected = selectIndex;
        _state.SetTotal(rows.Count, _pageSize);
        int page = Math.Clamp(PagedRows.PageFor(selectIndex, _state.Page, keepPage, _pageSize), 1, Math.Max(1, _state.Pages));
        if (!_state.Go(page) && _state.Page != page) _state.Go(1);
        ShowPage();
    }

    private void ShowPage()
    {
        int local = _selected - _state.Offset;
        _list.SetRows(PagedRows.Slice(_rows, _state.Page, _pageSize), local >= 0 && local < _pageSize ? local : -1);
        _pager.Show(_state);
    }

    public void Dispose() => _list.Dispose();
}
