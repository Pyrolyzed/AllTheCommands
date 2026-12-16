using DualMod.AllTheCommands.Client.Ui;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Foulborn;

/// <summary>
/// The chosen item's inventory art beside its name card in the preview (gen_ui.py: preview_art_host), as large as its
/// inventory footprint or shrunk to the host. Hidden while the server sends no art path.
/// </summary>
public sealed class ItemArtView : IDisposable
{
    /// <summary>One inventory cell, in UI units.</summary>
    public const float Cell = 70f;

    private readonly IClientContext _context;
    private readonly IUiControl? _host;
    private readonly float _width, _height;
    private IPicture? _picture;
    private string? _shown;

    public ItemArtView(IClientContext context, IUiControl layout, float width, float height)
    {
        _context = context;
        _host = layout.Find<IUiControl>("preview_art_host");
        _width = width;
        _height = height;
    }

    public void Show(string? path, int cellsWide, int cellsHigh)
    {
        if (_host is null) return;
        _host.Visible = path is not null;
        if (path is null || path == _shown) return;
        _shown = path;
        _picture ??= _context.Game.Ui.CreatePicture(_host, null, "atc_fb_item_art");
        var (w, h) = Fit(cellsWide, cellsHigh, _width, _height);
        _picture.SetTexture(path, false);
        _picture.SetSize(w, h);
        // A control made in code sits centred in its parent; (0, 0) keeps it there.
        _picture.SetPosition(0f, 0f);
    }

    /// <summary>The art's size: <see cref="Cell"/> per inventory cell (at least one), shrunk to the box keeping its shape.</summary>
    public static (float Width, float Height) Fit(int cellsWide, int cellsHigh, float boxWidth, float boxHeight)
    {
        float w = Math.Max(1, cellsWide) * Cell, h = Math.Max(1, cellsHigh) * Cell;
        float scale = Math.Min(1f, Math.Min(boxWidth / w, boxHeight / h));
        return (w * scale, h * scale);
    }

    public void Dispose()
    {
        // The layout's own teardown frees the picture with its host; only drop the reference.
        _picture = null;
    }
}
