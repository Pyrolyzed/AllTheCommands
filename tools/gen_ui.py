"""Writes the window's .ui files, one set per window width (src/Client/Ui/WindowLayout.cs has the same widths).

    python tools/gen_ui.py

Stock 3.29 controls only, unique sibling ids, no max_length on TextBox (3.29 rejects it), no margin on a Picture inside
a StackLayout. Lists and combo boxes are made at runtime inside the *_host frames. A caption that does not fit its
button wraps onto a second line: allow about 14 units a character plus 24.

The images (SKIN) are the mod's own, drawn by tools/gen_ui_art.py and added to the game's sprite list by mod.json. A
control has an image or a colour behind it, never both. Wells and text boxes stay flat, so text on them reads well.
"""
from pathlib import Path

DIR = Path(__file__).resolve().parent.parent / 'client/Metadata/UI/Mods/all-the-commands'
ROW = 36                      # Theme.RowHeight
TALL = 50                     # Theme.TallRowHeight
WINDOW_H, TABS_H, TAB_H = 1450, 1298, 1224

# window, source column, preview column, command list, suggestions: the rest of each tab goes to its middle column
LAYOUTS = {'': (2400, 560, 746, 560, 610), 'Compact': (1960, 440, 606, 480, 500)}

# The black-and-red palette (src/Client/Ui/Theme.cs has the runtime half with the same values).
WINDOW = 'argb( 255, 7, 5, 5 )'
WELL = WINDOW
EDGE, EDGE_STRONG = 'rgb( 90, 32, 35 )', 'rgb( 156, 45, 45 )'
ACCENT_BRIGHT = 'rgb( 255, 90, 69 )'
ACCENT_BRIGHT_BG = 'argb( 255, 255, 90, 69 )'
HEADING, CHANGED = 'rgb( 255, 122, 92 )', 'rgb( 255, 211, 107 )'
TEXT, MUTED, FAINT = 'rgb( 255, 246, 238 )', 'rgb( 224, 207, 198 )', 'rgb( 196, 174, 164 )'
BRIGHT = TEXT
# The game's item colours.
UNIQUE, FOULBORN = 'rgb( 230, 135, 60 )', 'rgb( 200, 162, 255 )'
# The names the layouts below use.
GOLD, CAPTION, CAPTION2 = HEADING, HEADING, MUTED
WELL_EDGE, BUTTON_EDGE = EDGE, EDGE
SMALL, SMALLSC, NORMAL, NORMALSC, LARGESC = ('Fonts.SmallNormal', 'Fonts.SmallNormalSC', 'Fonts.Normal',
                                             'Fonts.NormalSC', 'Fonts.LargeSC')

SKIN = 'Art/2DArt/UIImages/Mods/all-the-commands/'     # gen_ui_art.py: NAMES

out, ind = [], 0


def w(s=''):
    out.append('\t' * ind + s if s else '')


class block:
    """with block(...): a control with children; block(...).leaf() for one without."""

    def __init__(self, kind, id, x, y, wd, h, *extra, hidden=False):
        global ind
        w()
        w(f'begin {kind}')
        ind += 1
        for line in (f'id = {id};', f'location = {x}, {y};', f'size = {wd}, {h};'):
            w(line)
        if hidden:
            w('visible = false;')
        for line in extra:
            w(line)

    def __enter__(self):
        return self

    def __exit__(self, *_):
        global ind
        ind -= 1
        w('end')

    def leaf(self):
        self.__exit__()


def label(id, x, y, wd, h, text='', font=SMALLSC, colour=CAPTION2, align='MiddleLeft', outline=False, passive=False, hidden=False):
    extra = ['auto_size = false;', f'text_align = {align};', f'font = {font};', f'foreground_colour = {colour};']
    if outline:
        extra.append('outline_colour = rgb( 0, 0, 0 );')
    if passive:
        extra.append('mouse_enabled = false;')
    block('Label', id, x, y, wd, h, *extra, f'text = "{text}";', hidden=hidden).leaf()


def skin(name, how='stretch'):
    """The line that puts one of the mod's images behind a control; only Window and Panel are made to tile."""
    return f'background = "{SKIN}{name}", {how};'


def frame(id, x, y, wd, h, bg=None, edge=None, hidden=False, mouse=None, art=None):
    """bg is a flat colour, art a skin() instead of it."""
    extra = [art] if art else []
    if mouse is not None:
        extra.append(f'mouse_enabled = {mouse};')
    if bg:
        extra.append(f'background_colour = {bg};')
    if edge:
        extra.append(f'pixel_border_colour = {edge};')
    return block('Frame', id, x, y, wd, h, *extra, hidden=hidden)


def card(id, x, y, wd, h):
    return frame(id, x, y, wd, h, None, EDGE, art=skin('Panel', 'tile'))


def listbox(id, x, y, wd, rows):
    """A well with a list host of exactly that many rows (the code gives the list the same size)."""
    with frame(f'{id}_panel', x, y, wd, rows * ROW + 4, WELL, WELL_EDGE):
        frame(f'{id}_host', 0, 2, wd, rows * ROW).leaf()


def divider(id, x, y, wd):
    block('Frame', id, x, y + 2, wd, 4, skin('Rule')).leaf()


def push(id, x, y, wd, h, bg, edge, hidden=False):
    return block('BasicButton', id, x, y, wd, h, 'mouse_enabled = true;', f'background_colour = {bg};',
                 f'pixel_border_colour = {edge};', hidden=hidden)


def image_button(id, x, y, wd, h, art, hidden=False):
    """A Button drawn from three images, as in the stock HUD.ui: it lights up under the mouse and sinks when pressed."""
    return block('Button', id, x, y, wd, h, 'mouse_enabled = true;', 'draw_mode = DrawModeStretched;',
                 *(f'{state.lower()}_image = "{SKIN}{art}{state}";' for state in ('Normal', 'Hover', 'Pressed')), hidden=hidden)


def button(id, x, y, wd, h, text, primary=False, font=SMALLSC, gems=None):
    """gems: how far from the middle a tab's main action has its two gems; by default they are at its edges."""
    edge, colour = (ACCENT_BRIGHT, 'rgb( 255, 255, 255 )') if primary else (BUTTON_EDGE, TEXT)
    with image_button(id, x, y, wd, h, 'Primary' if primary else 'Button'):
        # The images stretch, so they have no border of their own: it would be thicker on a wider button.
        frame(f'{id}_edge', 0, 0, wd, h, None, edge, mouse='false').leaf()
        if font == NORMALSC:        # a tab's main action
            for side, gx in (('left', wd // 2 - gems - 20 if gems else 14), ('right', wd // 2 + gems if gems else wd - 34)):
                frame(f'{id}_gem_{side}', gx, (h - 20) // 2, 20, 20, mouse='false', art=skin('ButtonGem')).leaf()
        label(id.replace('_button', '_label'), 0, 0, wd, h, text, font, colour, 'MiddleCentre', passive=True)


def picker(id, prefix, x, y, wd, h, text):
    """A button that opens a list: its value and an arrow."""
    with push(id, x, y, wd, h, WELL, EDGE_STRONG):
        label(f'{prefix}_value', 10, 0, wd - 44, h, text, NORMAL, BRIGHT, passive=True)
        frame(f'{prefix}_arrow', wd - 30, (h - 20) // 2, 20, 20, mouse='false', art=skin('Arrow')).leaf()


def textbox(id, x, y, wd, h, hidden=False):
    # A TextBox (and a ComboBox) clips its own border away where its edge falls between two pixels, so the same border
    # is drawn on a frame behind it. Code that hides a box on its own hides its _edge too.
    frame(f'{id}_edge', x, y, wd, h, WELL, EDGE_STRONG, hidden=hidden, mouse='false').leaf()
    block('TextBox', id, x, y, wd, h, 'font = Fonts[ "TextBox" ].Normal;', 'caret_colour = Colours.White;',
          f'foreground_colour = {BRIGHT};', f'background_colour = {WELL};', f'pixel_border_colour = {EDGE_STRONG};',
          'text = "";', hidden=hidden).leaf()


def combo_host(id, x, y, wd, h=36, hidden=False):
    """Where the code makes a ComboBox of exactly this size; the border is the one the ComboBox draws (see textbox)."""
    frame(id, x, y, wd, h, None, EDGE_STRONG, hidden=hidden).leaf()


def popup(id, x, y, wd, h):
    return frame(id, x, y, wd, h, None, EDGE_STRONG, hidden=True, mouse='true', art=skin('Panel', 'tile'))


PAGER_BUTTONS = 7  # PagerView's buttons: PageStrip never needs more


def placeholder(id, x, y, wd, h, text):
    """What a text box is for, at its right end; the code hides it when the text gets there (Placeholder.Fits)."""
    label(id, x, y, wd, h, text, SMALLSC, FAINT, 'MiddleRight', passive=True)


def pager(prefix, x, y, wd, h, most=48):
    """A numbered pager over wd units: < and > side by side, then PAGER_BUTTONS page buttons, so a short list leaves no
    gap before the >. PagerView fills it, and centres it where it has a PagerPlace; a page button's _highlight marks the
    current page."""
    gap = 6
    each = min(most, (wd - gap * (PAGER_BUTTONS + 1)) // (PAGER_BUTTONS + 2))
    button(f'{prefix}_prev_button', x, y, each, h, '<')
    for i in range(PAGER_BUTTONS):
        bx = x + (i + 2) * (each + gap)
        with image_button(f'{prefix}_page_{i}_button', bx, y, each, h, 'Button', hidden=True):
            frame(f'{prefix}_page_{i}_edge', 0, 0, each, h, None, EDGE, mouse='false').leaf()
            frame(f'{prefix}_page_{i}_highlight', 0, 0, each, h, None, ACCENT_BRIGHT, hidden=True, mouse='false',
                  art=skin('PrimaryNormal')).leaf()
            label(f'{prefix}_page_{i}_label', 0, 0, each, h, '', SMALL, TEXT, 'MiddleCentre', passive=True)
    button(f'{prefix}_next_button', x + each + gap, y, each, h, '>')
    return (PAGER_BUTTONS + 2) * each + (PAGER_BUTTONS + 1) * gap


def switch(id, x, y, wd, h, options, hidden=False, font=SMALL):
    """2-3 options side by side, one on (SegmentedSwitch). Code spreads the options in use over wd and hides the rest."""
    with frame(id, x, y, wd, h, WELL, EDGE_STRONG, hidden=hidden):
        for i, text in enumerate(options):
            ox, ow = wd * i // len(options), wd * (i + 1) // len(options) - wd * i // len(options)
            with push(f'{id}_{i}_button', ox, 0, ow, h, 'argb( 0, 0, 0, 0 )', EDGE):
                frame(f'{id}_{i}_highlight', 0, 0, ow, h, None, ACCENT_BRIGHT, hidden=True, mouse='false',
                      art=skin('PrimaryNormal')).leaf()
                label(f'{id}_{i}_label', 0, 0, ow, h, text, font, MUTED, 'MiddleCentre', passive=True)


SUCCESS_BG, SUCCESS_EDGE, SUCCESS_TEXT = 'argb( 255, 18, 48, 21 )', 'rgb( 63, 138, 58 )', 'rgb( 182, 245, 168 )'
ERROR_BG, ERROR_EDGE, ERROR_TEXT = 'argb( 255, 46, 15, 13 )', 'rgb( 138, 58, 42 )', 'rgb( 255, 179, 163 )'
TITLE_ROOM = 80  # StepBadge.TitleRoom: what a numbered title's badge and ornament take from its text


def group_rule(id, x, y, h):
    """A 1-unit vertical line between groups of a toolbar."""
    frame(id, x, y, 1, h, 'argb( 255, 90, 32, 35 )', mouse='false').leaf()


def title(id, x, y, wd, text, number=None, h=32):
    """A panel title: an optional step badge ({id}_badge, its green twin {id}_badge_done), the text in HEADING, a red
    rule under it that fades out to the right, and a red gem at its right end."""
    tx = x
    if number is not None:
        for suffix, bg, art, edge, colour, hidden in (
                ('', None, skin('PrimaryNormal'), ACCENT_BRIGHT, 'rgb( 255, 255, 255 )', False),
                ('_done', SUCCESS_BG, None, SUCCESS_EDGE, SUCCESS_TEXT, True)):
            with frame(f'{id}_badge{suffix}', x, y + (h - 28) // 2, 28, 28, bg, edge, hidden=hidden, mouse='false', art=art):
                label(f'{id}_badge{suffix}_label', 0, 0, 28, 28, str(number), SMALL, colour, 'MiddleCentre', passive=True)
        tx = x + 36
    label(id, tx, y, wd - (tx - x) - 44, h, text, NORMALSC, HEADING, outline=True)
    frame(f'{id}_rule', x, y + h + 1, wd, 3, mouse='false', art=skin('Rule')).leaf()
    frame(f'{id}_ornament', x + wd - 20, y + h // 2 - 10, 20, 20, mouse='false', art=skin('Ornament')).leaf()


def heading(id, x, y, wd, text, note=None):
    """A title over a solid red line as wide as the column; note is the id of a small text at its right end."""
    label(id, x, y, 190 if note else wd, 34, text, NORMALSC, HEADING, outline=True)
    if note:
        label(note, x + 200, y, wd - 200, 34, '', SMALLSC, MUTED, 'MiddleRight')
    frame(f'{id}_rule', x, y + 38, wd, 2, 'argb( 255, 156, 45, 45 )', mouse='false').leaf()


def result_bar(id, x, y, wd, h=40, font=SMALL):
    """A green (done) and a red (failed) one-line bar in the same place, both hidden (ResultBar)."""
    for suffix, bg, edge, colour, sign in (('_ok', SUCCESS_BG, SUCCESS_EDGE, SUCCESS_TEXT, 'Tick'),
                                           ('_err', ERROR_BG, ERROR_EDGE, ERROR_TEXT, 'Cross')):
        with frame(f'{id}{suffix}', x, y, wd, h, bg, edge, hidden=True, mouse='false'):
            frame(f'{id}{suffix}_sign', 14, (h - 24) // 2, 24, 24, mouse='false', art=skin(sign)).leaf()
            label(f'{id}{suffix}_label', 48, 0, wd - 60, h, '', font, colour, passive=True)      # ResultBar.Inset


def row_of(x, wd, n, gap=8):
    """n equal columns over wd units: their (x, width)s."""
    each = (wd - gap * (n - 1)) // n
    return [(x + i * (each + gap), each) for i in range(n)]


def save(name, about):
    text = f'// All The Commands - {about}\n// Generated by tools/gen_ui.py: edit that, not this file.\n\n<DEFINITIONS>\n'
    (DIR / name).write_bytes((text + '\n'.join(out) + '\n').replace('\n', '\r\n').encode('ascii'))
    out.clear()


def panel(W, suffix):
    """The window: header, tab host, footer; sized by its contents, so the StackLayout's children take no location."""
    inner = W - 36

    def stacked(id, wd, h, *extra):
        global ind
        w()
        w('begin Frame')
        ind += 1
        for line in (f'id = {id};', f'size = {wd}, {h};', *extra):
            w(line)

    def end():
        global ind
        ind -= 1
        w('end')

    global ind
    w()
    w('begin Frame')
    ind += 1
    for line in ('id = all_the_commands_panel;', 'aspect_mode = scaley;', f'size = {W}, {WINDOW_H};',
                 f'min_size = {W}, {WINDOW_H};', 'auto_size = false, true;', 'float = centre;', 'y = 40;', 'visible = true;',
                 'mouse_enabled = true;', 'propagate_properties = false;', skin('Window', 'tile'), 'border = normal,',
                 *('\t' + ', '.join(f'"{SKIN}Border{piece}"' for piece in row) + end for row, end in (
                     (('TopLeft', 'Top', 'TopRight'), ','), (('Left', 'Right'), ','),
                     (('BottomLeft', 'Bottom', 'BottomRight'), ';'))),
                 'border_position = outside;'):      # inside would cover the tabs' edge
        w(line)
    w()
    w('begin StackLayout')
    ind += 1
    for line in ('id = body;', 'auto_size = true, true;', 'margin = 18, 12, 18, 12;', 'float = centre;'):
        w(line)
    stacked('header_bar', inner, 66)
    label('title_label', 4, 2, 760, 36, 'All The Commands', LARGESC, GOLD, outline=True)
    label('subtitle_label', 6, 38, 760, 22, 'LocalExile Extension  -  powered by LECE', colour=MUTED)
    image_button('close_button', inner - 42, 10, 40, 40, 'Close').leaf()
    end()
    stacked('header_divider', inner - 20, 4, 'float = centre;', skin('Rule'), 'margin = 0, 4, 0, 12;')
    end()
    # Our own tabs (TabStrip has the same sizes): the game's TabContainer draws them in bronze and cannot be recoloured.
    stacked('tabs_host', inner, TABS_H)
    for i in range(10):                         # TabStrip.Most; code sizes and places those in use
        with image_button(f'tab_{i}_button', 11 + i * (inner - 22) // 10, 0, 180, 46, 'Button', hidden=True):
            frame(f'tab_{i}_edge', 0, 0, 180, 46, None, EDGE, mouse='false').leaf()
            frame(f'tab_{i}_highlight', 0, 0, 180, 46, None, ACCENT_BRIGHT, hidden=True, mouse='false', art=skin('PrimaryNormal')).leaf()
            label(f'tab_{i}_label', 0, 0, 180, 46, '', NORMALSC, MUTED, 'MiddleCentre', passive=True)
    frame('tabs_line', 11, 50, inner - 22, 2, 'argb( 255, 156, 45, 45 )', mouse='false').leaf()
    for i in range(10):
        frame(f'tab_page_{i}', 11, 60, inner - 22, TABS_H - 60, hidden=True).leaf()
    end()
    stacked('footer_bar', inner, 34, 'margin = 0, 8, 0, 0;')
    status = inner - 600
    label('status_label', 4, 0, status, 34, 'Connecting to the server...', SMALL, MUTED)
    label('author_label', status + 10, 0, 276, 34, 'Author: epitqvist', colour=CAPTION2, align='MiddleCentre')
    label('hotkey_hint_label', inner - 304, 0, 300, 34, 'F8 - show or hide', colour=MUTED, align='MiddleRight')
    end()
    end()
    w()
    w("// The window's own hover tooltip (PanelTooltip.cs), last so it draws over the tabs. Code sizes, moves and fills it;")
    w('// it never takes the mouse, or hovering it would hide it.')
    with frame('atc_tooltip', 0, 0, 720, 60, None, EDGE_STRONG, hidden=True, mouse='false', art=skin('Panel', 'tile')):
        label('tooltip_title', 12, 12, 696, 34, '', NORMALSC, GOLD, passive=True)
        for i in range(24):
            label(f'tooltip_line_{i}', 12, 46 + 26 * i, 696, 26, '', SMALL, TEXT, passive=True, hidden=True)
    end()
    save(f'Panel{suffix}.ui', 'main window chrome (header, tab host, status bar). Tabs are made at runtime inside tabs_host.')


def tab_root(id, wd):
    return block('Frame', id, 6, 6, wd, TAB_H, 'mouse_enabled = true;', 'propagate_properties = false;')


def gm_tab(W, LW, SW, suffix):
    """Drawn after the approved mockup. What the chosen command shows (from params_caption to the result bar) is moved
    into place by the code: DetailFlow has the same heights."""
    R = W - 70
    TOP, H = 106, TAB_H - 106                           # DetailFlow.PanelHeight
    with tab_root('gm_tab_root', R):
        with card('toolbar', 0, 0, R, 88):
            label('search_caption', 18, 20, 104, 48, 'Search', NORMALSC, MUTED)
            textbox('search_box', 126, 20, 488, 48)       # GmCommandsTab.SearchWidth
            placeholder('search_placeholder', 350, 20, 250, 48, 'name or /command')
            button('clear_search_button', 624, 20, 120, 48, 'Clear', font=SMALLSC)
            group_rule('toolbar_rule', 762, 18, 52)
            label('category_caption', 780, 20, 134, 48, 'Category', NORMALSC, MUTED)
            picker('category_button', 'category', 920, 20, 424, 48, 'All categories')
            label('result_count_label', R - 518, 20, 500, 48, '', NORMALSC, MUTED, 'MiddleRight')
        with card('list_panel', 0, TOP, LW, H):
            heading('list_title', 24, 24, LW - 48, 'Commands')
            frame('list_ornament', LW - 44, 31, 20, 20, mouse='false', art=skin('Ornament')).leaf()
            frame('list_host', 24, 76, LW - 40, 19 * TALL).leaf()       # GmCommandsTab.ListRows
            pager('cmd', 24, H - 68, LW - 48, 44, 56)                   # WindowLayout.CommandPager
        D = R - LW - SW - 36
        with card('detail_panel', LW + 18, TOP, D, H):
            I = D - 48                                  # WindowLayout.DetailWidth
            N = 280 if W > 1960 else 270                # WindowLayout.ParamLabelWidth
            C = I - N                                   # WindowLayout.ParamWidth
            frame('category_chip', 24, 24, 200, 30, None, EDGE_STRONG, hidden=True, mouse='false').leaf()
            label('detail_category', 24, 24, 200, 30, colour=HEADING, align='MiddleCentre')
            label('detail_title', 24, 62, I, 50, 'Choose a command', LARGESC, HEADING, outline=True)
            # Coloured pieces (PieceLine): the code lays out what it uses, left to right.
            with frame('usage_well', 24, 120, I, 56, WELL, EDGE):
                for k in range(12):
                    label(f'usage_part_{k}', 16, 0, 40, 56, '', NORMAL, TEXT, hidden=True)
            for i in range(3):               # CommandDetailView.DescriptionLines
                label(f'desc_line_{i}', 24, 190 + 32 * i, I, 32, '', NORMAL, TEXT)
            heading('params_caption', 24, 234, I, 'Parameters')
            for i in range(6):
                with frame(f'param_row_{i}', 24, 290 + 78 * i, I, 64):
                    label(f'param_label_{i}', 0, 2, N - 20, 32, 'Parameter', NORMALSC, TEXT)
                    label(f'param_required_{i}', 0, 2, 20, 32, '*', NORMALSC, ACCENT_BRIGHT, hidden=True)
                    label(f'param_hint_{i}', 0, 34, N - 20, 26, '', SMALLSC, FAINT)
                    textbox(f'param_input_{i}', N, 8, C, 48)
                    placeholder(f'param_placeholder_{i}', N + C - 314, 8, 300, 48, 'pick from suggestions')
                    combo_host(f'param_choice_host_{i}', N, 10, C, 44, hidden=True)
                    switch(f'param_switch_{i}', N, 8, C, 48, ('', '', ''), hidden=True, font=SMALLSC)
            # Under the first parameter: only commands with a single one have rolls or a long-text preview.
            label('rolls_caption', 24, 356, I, 26, colour=CAPTION)
            one = I - 96                # CommandDetailView.RollOneBoxLabelWidth
            for i in range(10):
                with frame(f'roll_row_{i}', 24, 390 + 40 * i, I, 36, hidden=True):
                    label(f'roll_label_{i}', 0, 0, one, 36, '', SMALL, TEXT)
                    label(f'roll_full_{i}', 0, 0, I, 36, '', SMALL, MUTED, hidden=True)
                    with push(f'roll_pick_{i}', 0, 0, one, 36, WELL, BUTTON_EDGE, hidden=True):
                        label(f'roll_pick_text_{i}', 8, 0, one - 34, 36, '', SMALL, BRIGHT, passive=True)
                        label(f'roll_pick_arrow_{i}', one - 26, 0, 22, 36, '>', align='MiddleCentre', colour=GOLD, passive=True)
                    textbox(f'roll_value_{i}_0', I - 184, 0, 90, 36, hidden=True)
                    textbox(f'roll_value_{i}_1', I - 90, 0, 90, 36, hidden=True)
            for i in range(5):
                label(f'warning_line_{i}', 24, 590 + 28 * i, I, 28, '', SMALL, CHANGED)
            heading('preview_caption', 24, 608, I, 'Preview', 'preview_count')
            with frame('line_well', 24, 664, I, 56, WELL, EDGE):
                for k in range(8):
                    label(f'line_part_{k}', 16, 0, 40, 56, '', NORMAL, TEXT, hidden=True)
            # In the line's place for a parameter too long for one line (an item's JSON): all of it, wrapped.
            with frame('preview_panel', 24, 448, I, 450, WELL, EDGE, hidden=True):
                for i in range(17):
                    label(f'preview_line_{i}', 8, 4 + 26 * i, I - 16, 26, '', SMALL, TEXT)
            label('result_label', 24, 720, I, 56, '', NORMAL, MUTED)
            result_bar('result_bar', 24, 720, I, 56, NORMAL)
            # What the server answered, from the result down to Execute (DetailFlow.Replies).
            heading('replies_title', 24, 242, I, 'Server replies')
            with frame('replies_well', 24, 298, I, 796, WELL, EDGE):
                for i in range(24):             # DetailFlow.ReplyLines
                    label(f'reply_line_{i}', 16, 12 + 32 * i, I - 32, 32, '', NORMAL, FAINT, hidden=True)
            button('execute_button', 24 + I - 342, H - 104, 342, 80, 'Execute', True, NORMALSC, gems=76)
        # One of the two is shown: the suggestions of a lookup parameter, else the quick list.
        with card('suggestions_card', R - SW, TOP, SW, H):
            heading('suggestions_title', 24, 24, SW - 48, 'Suggestions', 'suggestions_caption')
            textbox('suggestions_search', 24, 78, SW - 48, 48)
            placeholder('suggestions_placeholder', SW - 24 - 114, 78, 100, 48, 'search')
            label('suggestions_hint', 24, 134, SW - 48, 44, '', SMALL, MUTED)
            combo_host('suggestions_source_host', 24, 134, SW - 48, 44, hidden=True)
            combo_host('suggestions_filter_host', 24, 134, SW - 48, 44, hidden=True)
            frame('suggestions_host', 24, 188, SW - 40, 16 * TALL).leaf()  # CommandDetailView.SuggestionRows
            pager('sugg', 24, H - 68, SW - 48, 44, 56)                  # WindowLayout.SuggestionPager
        with card('quick_card', R - SW, TOP, SW, H):
            heading('quick_title', 24, 24, SW - 48, 'Quick access')
            frame('quick_host', 24, 76, SW - 40, 19 * TALL).leaf()      # CommandDetailView.QuickListRows
        # Tall enough for every category and the root's last child, so it draws over the panels below it.
        with popup('category_popup', 920, 70, 424, 17 * ROW + 10):
            frame('category_popup_host', 0, 5, 424, 17 * ROW).leaf()
    save(f'GmCommandsTab{suffix}.ui', 'GM Commands tab layout.')


def item_tab(W, S, P, suffix):
    R = W - 70
    M = R - S - P - 24
    with tab_root('fb_tab_root', R):
        with frame('toolbar', 0, 0, R, 44):
            # Free mode: any modifier on any item, any number of them, any value (the server skips the rules).
            label('free_caption', 0, 0, 66, 44, 'Free', colour=GOLD)
            switch('free_switch', 70, 2, 120, 40, ('Off', 'On'))     # FoulbornCreatorTab.FreeSwitchWidth
            group_rule('toolbar_rule_0', 196, 4, 36)
            host, name = (470, 440) if R > 2000 else (310, 250)
            x = 202
            label('preset_caption', x, 0, 98, 44, 'Preset', colour=GOLD)
            x += 100
            combo_host('preset_host', x, 4, host)
            x += host + 10
            textbox('preset_name_box', x, 2, name, 40)
            x += name + 10
            for id, text, wd in (('save', 'Save', 100), ('load', 'Load', 100), ('delete', 'Delete', 110), ('copy', 'Copy', 100)):
                button(f'preset_{id}_button', x, 0, wd, 44, text)
                x += wd + 6
            group_rule('toolbar_rule_1', R - 560, 4, 36)
            label('code_caption', R - 550, 0, 150, 44, 'Item code', colour=GOLD, align='MiddleRight')
            # Item codes: Import puts the clipboard's code(s) on the item or into the inventory, Export copies the item as
            # a code, Edit loads the item held on the cursor (Generate then replaces it).
            button('code_import_button', R - 390, 0, 130, 44, 'Import')
            button('code_export_button', R - 254, 0, 130, 44, 'Export')
            button('code_held_button', R - 118, 0, 118, 44, 'Edit')
        with card('source_panel', 0, 56, S, 1168):
            I = S - 24                  # WindowLayout.SourceWidth
            title('source_title', 12, 10, I, 'CHOOSE A UNIQUE', 1)
            switch('mode_switch', 12, 50, I, 40, ('Unique items', 'Item bases'))
            textbox('source_search_box', 12, 100, I - 118, 40)
            button('source_clear_button', S - 122, 100, 110, 40, 'Clear')
            # A native ComboBox drops down only a few rows, so this button opens class_popup instead.
            picker('source_class_button', 'source_class', 12, 150, I, 40, 'All item classes')
            button('source_toggle_button', 12, 200, 250, 36, 'Foulborn: only')
            label('source_count_label', 270, 200, S - 282, 36, '', SMALL, MUTED, 'MiddleRight')
            listbox('source_list', 6, 246, S - 12, 24)
            used = pager('source', 12, 1122, S - 24, 36)
            label('source_page_label', 12 + used, 1122, max(0, S - 24 - used), 36, '', SMALL, MUTED, 'MiddleRight')
        with card('browser_panel', S + 12, 56, M, 640):
            halves = row_of(12, M - 24, 2)
            (lx, half), (rx, _) = halves  # half: WindowLayout.FilterWidth
            title('browser_title', 12, 10, M - 24, 'ADD MODIFIERS', 2)
            label('browser_hint', 400, 10, M - 460, 32, '', SMALL, MUTED, 'MiddleRight')
            combo_host('pool_host', lx, 50, half)
            combo_host('side_host', rx, 50, half)
            combo_host('tag_host', lx, 94, half)
            textbox('browser_search_box', rx, 94, half, 36)
            listbox('browser_list', 6, 140, M - 12, 12)
            used = pager('browser', 12, 586, min(460, M - 340), 42)
            label('browser_page_label', 12 + used, 586, max(0, M - 336 - used), 42, '', SMALL, MUTED, 'MiddleCentre')
            button('browser_add_button', M - 312, 586, 300, 42, 'Add to item', True)
        with card('editor_panel', S + 12, 708, M, 516):
            title('editor_title', 12, 10, 330, 'EDIT MODIFIERS', 3, h=36)
            button('editor_allmax_button', M - 396, 10, 122, 36, 'Max all')
            button('editor_allrand_button', M - 266, 10, 132, 36, 'Roll all')
            button('editor_clear_button', M - 126, 10, 114, 36, 'Clear')
            listbox('editor_list', 6, 54, M - 12, 8)
            label('editor_range_label', 12, 352, M - 364, 30, 'Select a modifier to edit its values', SMALL, MUTED)
            # Slot counters (SlotCount): P and S with up to 6 boxes each, filled while used, then fractured/Foulborn.
            sx = M - 342
            for side, caption in (('p', 'P'), ('s', 'S')):
                label(f'slots_{side}_caption', sx, 352, 18, 30, caption, SMALL, MUTED, 'MiddleCentre')
                for k in range(6):          # FoulbornCreatorTab.SlotBoxes
                    bx = sx + 22 + 18 * k
                    frame(f'slot_{side}_{k}', bx, 360, 14, 14, WELL, EDGE_STRONG, hidden=True, mouse='false').leaf()
                    frame(f'slot_{side}_{k}_on', bx, 360, 14, 14, ACCENT_BRIGHT_BG, ACCENT_BRIGHT, hidden=True, mouse='false').leaf()
                sx += 22 + 18 * 6 + 8
            label('slots_extra_label', sx, 352, M - 12 - sx, 30, '', SMALL, FAINT, 'MiddleRight')
            textbox('editor_values_box', 12, 390, M - 496, 46)
            for i, (id, text) in enumerate((('min', 'Min'), ('max', 'Max'), ('random', 'Roll'))):
                button(f'editor_{id}_button', M - 476 + 108 * i, 390, 100, 46, text)
            button('editor_set_button', M - 152, 390, 140, 46, 'Set', True)
            for (x, wd), id, text in zip(row_of(12, M - 24, 4), ('remove', 'fracture', 'empower', 'info'),
                                         ('Remove', 'Fracture', 'Empower', 'Details')):
                button(f'editor_{id}_button', x, 450, wd, 46, text)
        with card('preview_panel', R - P, 56, P, 1168):
            I = P - 24                  # WindowLayout.PreviewWidth
            (lx, half), (rx, _) = row_of(12, I, 2)
            title('preview_title', 12, 10, I, 'PREVIEW', 4)
            with frame('preview_header', 12, 48, I - 96, 84, None, 'rgb( 168, 87, 47 )', art=skin('PreviewHeader')):
                label('preview_name', 0, 6, I - 96, 40, '', LARGESC, UNIQUE, 'MiddleCentre', outline=True)
                label('preview_base', 0, 46, I - 96, 32, '', NORMAL, UNIQUE, 'MiddleCentre')
            # The item's inventory art (ItemArtView), shrunk to fit.
            frame('preview_art_host', I - 76, 48, 88, 84, WELL, EDGE, hidden=True).leaf()
            label('preview_props', 12, 138, I, 30, '', SMALL, 'rgb( 170, 170, 170 )', 'MiddleCentre')
            label('preview_flags', 12, 168, I, 30, '', SMALLSC, FOULBORN, 'MiddleCentre')
            divider('preview_divider', 30, 202, P - 60)
            listbox('preview_list', 6, 216, P - 12, 15)    # ItemPreviewPanel.ListRows
            label('custom_caption', 12, 763, I, 26, 'Type a modifier, e.g. +90 to maximum Life', SMALL, MUTED)
            textbox('custom_box', 12, 792, I - 200, 40)
            button('custom_add_button', P - 204, 792, 92, 40, 'Add')
            button('custom_paste_button', P - 104, 792, 92, 40, 'Paste')
            label('preview_status', 12, 838, I, 34, '', SMALL, MUTED)
            result_bar('generate_result', 12, 836, I, 38)
            label('ilvl_caption', 12, 880, 146, 40, 'Item level', colour=GOLD)
            textbox('ilvl_box', 158, 880, 80, 40)
            label('quality_caption', 254, 880, 112, 40, 'Quality', colour=GOLD)
            textbox('quality_box', 366, 880, 70, 40)
            button('apply_props_button', 446, 880, P - 458, 40, 'Apply')
            # Rarity (base items) and the Volatile Vaal Orb (uniques) share a place: only one of them is shown.
            combo_host('rarity_host', lx, 935, half)
            button('volatile_button', lx, 932, half, 42, 'Volatile: off')
            button('corrupt_button', rx, 932, half, 42, 'Corrupted: no')
            # Free mode only: the item's Vestigial and Foulborn flags, set by hand.
            button('vestigial_button', lx, 984, half, 42, 'Vestigial: no')
            button('foulborn_button', rx, 984, half, 42, 'Foulborn: auto')
            button('reset_button', lx, 1036, half, 42, 'Reset')
            button('preview_refresh_button', rx, 1036, half, 42, 'Refresh')
            button('generate_button', 12, 1092, I, 64, 'GENERATE ITEM', True, NORMALSC)
        # Every item class at once, in four columns; the root's last child, so it draws over the panels. The code sizes
        # it to the rows it shows.
        with popup('class_popup', 12, 250, 1210, 16 * ROW + 10):
            for i in range(4):
                frame(f'class_popup_host_{i}', 5 + i * 300, 5, 300, 16 * ROW).leaf()
    save(f'FoulbornTab{suffix}.ui', 'Item Creator tab layout.')


def list_row(name, font):
    with block('Frame', 'row_root', 0, 0, 400, ROW, 'propagate_properties = false;'):
        with block('BasicButton', 'row_button', 0, 0, 400, ROW, 'mouse_enabled = true;', 'background_colour = argb( 0, 0, 0, 0 );'):
            frame('row_stripe', 0, 0, 400, ROW, 'argb( 255, 20, 11, 11 )', hidden=True, mouse='false').leaf()
            with frame('row_highlight', 0, 1, 400, ROW - 2, None, ACCENT_BRIGHT, hidden=True, mouse='false', art=skin('RowSelected')):
                frame('row_bar', 0, 0, 4, ROW - 2, 'argb( 255, 255, 90, 69 )', mouse='false').leaf()
            label('row_label', 8, 0, 390, ROW, '', font, TEXT, passive=True)
            label('row_note', 190, 0, 200, ROW, '', font, FAINT, 'MiddleRight', passive=True)  # ScrollingList.NoteWidth
    save(name, "one row of a ScrollingList, loaded once per row into the row's own frame (a Label made in code has no font\n"
         "// and draws nothing). row_button takes the click; it is not the root, which is merged into the window, so code could not find it.")


def tall_row():
    """A row of the GM Commands lists: thin lines between the rows, a category's heading in small caps, an item's icon."""
    with block('Frame', 'row_root', 0, 0, 400, TALL, 'propagate_properties = false;'):
        with block('BasicButton', 'row_button', 0, 0, 400, TALL, 'mouse_enabled = true;', 'background_colour = argb( 0, 0, 0, 0 );'):
            frame('row_line', 0, TALL - 1, 400, 1, 'argb( 255, 58, 24, 27 )', mouse='false').leaf()
            frame('row_header_line', 0, TALL - 2, 400, 2, 'argb( 255, 90, 32, 35 )', hidden=True, mouse='false').leaf()
            with frame('row_highlight', 0, 0, 400, TALL - 1, 'argb( 255, 122, 24, 20 )', hidden=True, mouse='false'):
                frame('row_bar', 0, 0, 5, TALL - 1, 'argb( 255, 255, 90, 69 )', mouse='false').leaf()
            frame('row_icon', 16, 7, 36, 36, 'argb( 255, 42, 26, 16 )', 'rgb( 90, 58, 26 )', hidden=True, mouse='false').leaf()
            label('row_label', 16, 0, 380, TALL, '', NORMAL, TEXT, passive=True)
            label('row_header', 16, 10, 380, TALL - 12, '', SMALLSC, HEADING, passive=True, hidden=True)
            label('row_note', 200, 0, 190, TALL, '', SMALL, FAINT, 'MiddleRight', passive=True)
    save('ListRowTall.ui', 'one row of a tall ScrollingList (see ListRow.ui).')


for suffix, (window, source, preview, commands, side) in LAYOUTS.items():
    panel(window, suffix)
    gm_tab(window, commands, side, suffix)
    item_tab(window, source, preview, suffix)
list_row('ListRow.ui', NORMAL)
list_row('ListRowSmall.ui', SMALL)
tall_row()
