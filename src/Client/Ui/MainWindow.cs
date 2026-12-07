using DualMod.AllTheCommands.Shared;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// The All The Commands window: loads the chrome (Panel.ui), creates the tab container inside <c>tabs_host</c>, builds
/// one <see cref="ITabPage"/> per tab and owns the footer status line. Lives from one open to the next close.
/// </summary>
public sealed class MainWindow : IDisposable
{
    private readonly IClientContext _context;
    private readonly IUiControl _host;
    private readonly IUiWindow _window;
    private readonly List<ITabPage> _pages = [];
    private readonly ITabContainer? _tabs;
    private readonly ILabel? _status;
    private readonly CutTextTips _statusTips;
    private bool _disposed;

    public event Action? Closed;

    /// <param name="host">The game's UI root (see <see cref="PanelHost"/>); the window is created inside it.</param>
    public MainWindow(IClientContext context, IUiControl host, IEnumerable<Func<MainWindow, ITabPage>> pageFactories)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(pageFactories);
        _context = context;
        _host = host;

        // A second Panel.ui under the same parent makes the game delete every sibling (the whole HUD); see PanelHost.
        int leftovers = PanelHost.RemoveLeftovers(host, AllTheCommandsProtocol.PanelWindowId);
        if (leftovers > 0)
            context.Logger.Warn($"Removed {leftovers} leftover '{AllTheCommandsProtocol.PanelWindowId}' control(s) before opening the window.");

        // No window id: an id would register the window globally and the next open would "replace" (touch) this one.
        _window = context.Game.Ui.CreateWindowInto(host, AllTheCommandsProtocol.PanelUiPath, null);
        if (_window.NativeHandle == nint.Zero)
        {
            _window.Dispose();
            throw new InvalidOperationException("The game did not create the window.");
        }
        _statusTips = new CutTextTips();
        try
        {
            _window.Closed += OnWindowClosed;
            _status = _window.Find<ILabel>("status_label");
            PanelTooltip.Bind(_window);

            if (_window.Find<IButton>("close_button") is { } close)
                close.Clicked += Close;

            IUiControl tabsHost = _window.Require<IUiControl>("tabs_host");
            _tabs = context.Game.Ui.CreateTabContainer(tabsHost, "atc_tabs");
            _tabs.SetPosition(6f, 6f);
            _tabs.SetSize(tabsHost.Rect.Width - 12f, tabsHost.Rect.Height - 12f);

            foreach (Func<MainWindow, ITabPage> factory in pageFactories)
            {
                ITabPage page = factory(this);
                _pages.Add(page);
                IUiControl content = _tabs.AddTab(page.Title);
                page.Build(content);
            }

            _tabs.ActiveTabChanged += OnActiveTabChanged;
            if (_pages.Count > 0)
            {
                _tabs.SelectTab(0);
                _pages[0].OnShown();
            }
        }
        catch
        {
            Dispose(); // a half-built window would stay on screen until the next open removed it
            throw;
        }
    }

    public IClientContext Context => _context;

    public bool IsOpen => !_disposed && _window.IsOpen;

    /// <summary>Shows a line in the footer.</summary>
    public void SetStatus(string text, string? colour = null)
    {
        if (_disposed || _status is null) return;
        _statusTips.Set(_status, text, 700f, TextFit.Small); // status_label in Panel.ui is 700 wide
        _status.ForegroundColor = colour ?? Theme.TextMuted;
    }

    public void OnFrame(float deltaSeconds)
    {
        if (!IsOpen) return;
        foreach (ITabPage page in _pages)
            page.OnFrame(deltaSeconds);
        PanelTooltip.OnFrame();
    }

    public void Close()
    {
        if (_disposed) return;
        if (_window.IsOpen && !IsAttached())
        {
            Abandon();
            return;
        }
        if (_window.IsOpen)
            _window.Close();
        else
            OnWindowClosed();
    }

    /// <summary>Where the window's root stands this frame; <see cref="PanelHost.Mount.Gone"/> out of the game.</summary>
    public PanelHost.Mount CheckMount()
    {
        if (!_context.Game.Screens.IsInGame) return PanelHost.Mount.Gone;
        try
        {
            return PanelHost.Check(PanelHost.FindRoot(_context.Game.Screens.GetPanelControl(GamePanel.Hud)), _host.NativeHandle);
        }
        catch (Exception ex)
        {
            _context.Logger.Warn($"Could not find the game's UI root: {ex.Message}");
            return PanelHost.Mount.Unknown;
        }
    }

    private bool IsAttached()
    {
        // Out of the game the root may already be freed: don't read it.
        if (!_context.Game.Screens.IsInGame) return false;
        try
        {
            IUiControl? root = PanelHost.FindRoot(_context.Game.Screens.GetPanelControl(GamePanel.Hud));
            return PanelHost.IsMounted(root, _host.NativeHandle, _window.NativeHandle);
        }
        catch (Exception ex)
        {
            _context.Logger.Warn($"Could not check the window's parent: {ex.Message}");
            return false;
        }
    }

    // The game already freed the window (its parent was rebuilt, or the game UI was torn down on leaving the game), so
    // destroying it would touch freed memory. The pages still let go of their events and tooltips.
    public void Abandon()
    {
        if (_disposed) return;
        _context.Logger.Info("The game freed the window's controls; dropping the window without destroying them.");
        _disposed = true;
        _window.Closed -= OnWindowClosed;
        if (_tabs is not null)
            _tabs.ActiveTabChanged -= OnActiveTabChanged;
        UiTeardown.WhileGameUiFreed(DisposePages);
        Closed?.Invoke();
    }

    private void DisposePages()
    {
        PanelTooltip.Unbind(); // first: a shown tooltip's Detach would hide the frame natively, freed when dropped
        foreach (ITabPage page in _pages)
        {
            try { page.Dispose(); }
            catch (Exception ex) { _context.Logger.Warn($"Tab '{page.Title}' failed to dispose: {ex.Message}"); }
        }
        _pages.Clear();
        _statusTips.Dispose();
    }

    private void OnActiveTabChanged(int index)
    {
        if (index >= 0 && index < _pages.Count)
            _pages[index].OnShown();
    }

    private void OnWindowClosed()
    {
        if (_disposed) return;
        Dispose();
        Closed?.Invoke();
    }

    public void Dispose()
    {
        if (_disposed) return;
        if (_window.IsOpen && !IsAttached())
        {
            Abandon();
            return;
        }
        _disposed = true;
        _window.Closed -= OnWindowClosed;
        if (_tabs is not null)
            _tabs.ActiveTabChanged -= OnActiveTabChanged;
        DisposePages();
        if (_window.IsOpen)
            _window.Close();
        _window.Dispose();
    }
}
