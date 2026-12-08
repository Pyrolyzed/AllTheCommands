using System.Reflection;
using DualMod.AllTheCommands.Client.Ui;
using LocalExile.Client.Sdk.Engine;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class ToggleKeyTests
{
    [Fact]
    public void TextNamesTheBoundChord()
    {
        Assert.Equal("F8", ToggleKey.Text(KeyChord.FromKey(0x77)));
        Assert.Equal("Ctrl+F6", ToggleKey.Text(KeyChord.FromKey(0x75, KeyModifiers.Control)));
        Assert.Null(ToggleKey.Text(KeyChord.None));
        Assert.Null(ToggleKey.Text(null));
    }

    [Fact]
    public void TooltipAndHintFollowTheKey()
    {
        Assert.Equal("All The Commands (F9)", ToggleKey.Tooltip("F9"));
        Assert.Equal("All The Commands", ToggleKey.Tooltip(null));
        Assert.Equal("F9 - show or hide", ToggleKey.Hint("F9"));
        Assert.Equal("", ToggleKey.Hint(null));
    }

    [Theory]
    [InlineData(false, false, false, true)] // no text box: toggles
    [InlineData(false, true, false, true)]
    [InlineData(true, true, false, false)] // typing in the window's box (or any box): types
    [InlineData(true, true, true, false)]
    [InlineData(true, false, false, false)] // typing in the chat with the window closed: types
    [InlineData(true, false, true, true)] // the hidden box of a closed window kept the focus: opens
    public void ToggleKeyTypesInTextBoxes(bool textFocused, bool windowOpen, bool focusLeftByWindow, bool toggles) =>
        Assert.Equal(toggles, ToggleKey.Toggles(textFocused, windowOpen, focusLeftByWindow));

    [Theory]
    [InlineData(0x1B, false, true, false, true)]
    [InlineData(0x1B, true, true, false, false)] // held: one close per press
    [InlineData(0x1B, false, false, false, false)] // window closed: the game menu
    [InlineData(0x1B, false, true, true, false)] // a dropdown takes it first
    [InlineData(0x77, false, true, false, false)]
    public void EscapeClosesAnOpenWindow(int key, bool repeat, bool open, bool dropdown, bool closes) =>
        Assert.Equal(closes, ToggleKey.EscapeCloses(key, repeat, open, dropdown));

    [Fact]
    public void SlotTooltipFollowsTheMountedButtonAndReadsTheTextOnHover()
    {
        var slot = Fake<ISlotAttachment>.Create(out var slotFake);
        var tips = Fake<ITooltipService>.Create(out var tipsFake);
        var attached = new List<(IUiControl Control, Func<TooltipContent?> Content, Disposable Binding)>();
        tipsFake.Handler = (m, a) =>
        {
            var binding = new Disposable();
            attached.Add(((IUiControl)a[0]!, (Func<TooltipContent?>)a[1]!, binding));
            return binding;
        };
        string key = "F8";
        using var tip = new SlotButtonTooltip(tips, slot, () => ToggleKey.Tooltip(key));

        tip.OnFrame(); // not mounted
        Assert.Empty(attached);

        var first = Window(11);
        slotFake.Handler = (_, _) => first;
        tip.OnFrame();
        tip.OnFrame(); // same mount: no second attach
        Assert.Single(attached);
        Assert.Same(first, attached[0].Control);
        key = "F9"; // rebound after the mount
        Assert.Equal("All The Commands (F9)", attached[0].Content()!.Title);

        var second = Window(12); // LECE remounted the button (area change)
        slotFake.Handler = (_, _) => second;
        tip.OnFrame();
        Assert.True(attached[0].Binding.Disposed);
        Assert.Equal(2, attached.Count);
        Assert.Same(second, attached[1].Control);

        var reused = Window(12); // remounted within one LECE tick at the same address: a new wrapper
        slotFake.Handler = (_, _) => reused;
        tip.OnFrame();
        Assert.True(attached[1].Binding.Disposed);
        Assert.Equal(3, attached.Count);
        Assert.Same(reused, attached[2].Control);

        slotFake.Handler = (_, _) => null; // unmounted
        tip.OnFrame();
        Assert.True(attached[2].Binding.Disposed);
    }

    private static IUiControl Window(nint handle)
    {
        var window = Fake<IUiControl>.Create(out var fake);
        fake.Handler = (m, _) => m.Name == "get_NativeHandle" ? handle : null; // Find<IButton>("btn"): none
        return window;
    }

    private sealed class Disposable : IDisposable
    {
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;
    }

    public class Fake<T> : DispatchProxy where T : class
    {
        public Func<MethodInfo, object?[], object?> Handler { get; set; } = (_, _) => null;

        public static T Create(out Fake<T> fake)
        {
            T proxy = Create<T, Fake<T>>();
            fake = (Fake<T>)(object)proxy;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? method, object?[]? args) => Handler(method!, args ?? []);
    }
}
