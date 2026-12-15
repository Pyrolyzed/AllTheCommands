using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// A numbered pager written by tools/gen_ui.py's <c>pager(prefix, ...)</c>: <c>{prefix}_prev_button</c>,
/// <c>{prefix}_page_{i}_button</c> (with <c>_label</c> and <c>_highlight</c>) and <c>{prefix}_next_button</c>. Shows a
/// <see cref="PagerState"/> and raises <see cref="PageChosen"/> with the page a click asks for.
/// </summary>
public sealed class PagerView
{
    public const int Buttons = 7;

    private readonly IButton? _prev, _next;
    private readonly (IButton? Button, ILabel? Label, IUiControl? Highlight)[] _slots;
    private IReadOnlyList<PageSlot> _shown = [];
    private PagerState _state = new();

    public event Action<int>? PageChosen;

    public PagerView(IUiControl layout, string prefix)
    {
        _prev = layout.Find<IButton>($"{prefix}_prev_button");
        _next = layout.Find<IButton>($"{prefix}_next_button");
        if (_prev is not null) _prev.Clicked += () => { if (_state.Page > 1) PageChosen?.Invoke(_state.Page - 1); };
        if (_next is not null) _next.Clicked += () => { if (_state.Page < _state.Pages) PageChosen?.Invoke(_state.Page + 1); };
        _slots = new (IButton?, ILabel?, IUiControl?)[Buttons];
        for (int i = 0; i < Buttons; i++)
        {
            int slot = i;
            var button = layout.Find<IButton>($"{prefix}_page_{i}_button");
            if (button is not null)
                button.Clicked += () =>
                {
                    if (slot < _shown.Count && !_shown[slot].Gap && _shown[slot].Page != _state.Page) PageChosen?.Invoke(_shown[slot].Page);
                };
            _slots[i] = (button, layout.Find<ILabel>($"{prefix}_page_{i}_label"), layout.Find<IUiControl>($"{prefix}_page_{i}_highlight"));
        }
    }

    public void Show(PagerState state)
    {
        _state = state;
        _shown = PageStrip.Slots(state.Page, state.Pages, Buttons);
        for (int i = 0; i < Buttons; i++)
        {
            var (button, label, highlight) = _slots[i];
            bool used = i < _shown.Count;
            if (button is not null) button.Visible = used;
            if (!used) continue;
            PageSlot slot = _shown[i];
            bool current = !slot.Gap && slot.Page == state.Page;
            if (label is not null)
            {
                label.Text = slot.Gap ? "..." : slot.Page.ToString(System.Globalization.CultureInfo.InvariantCulture);
                label.ForegroundColor = current ? "rgb(255, 255, 255)" : slot.Gap ? Theme.TextFaint : Theme.Text;
            }
            if (highlight is not null) highlight.Visible = current;
        }
        if (_prev is not null) _prev.Visible = state.Pages > 1;
        if (_next is not null) _next.Visible = state.Pages > 1;
    }
}
