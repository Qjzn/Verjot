using DynamicIsland.Services;
using Xunit;

namespace DynamicIsland.Tests;

/// <summary>
/// The shortcut text is what the settings file keeps and what the recorder compares, so parsing and
/// formatting must round-trip exactly: two spellings of one combination would look like two shortcuts.
/// </summary>
public class HotkeyTests
{
    [Theory]
    [InlineData("Ctrl+Alt+O")]
    [InlineData("Ctrl+Alt+Shift+P")]
    [InlineData("Alt+Q")]
    [InlineData("Ctrl+Shift+Space")]
    [InlineData("Win+D")]
    [InlineData("Ctrl+F5")]
    [InlineData("Ctrl+Alt+NumPad3")]
    [InlineData("Ctrl+,")]
    public void Text_round_trips(string text)
    {
        var key = Hotkey.Parse(text);
        Assert.False(key.IsEmpty);
        Assert.Equal(text, key.ToString());
    }

    [Theory]
    [InlineData("ctrl+alt+o", "Ctrl+Alt+O")]
    [InlineData("ALT+CTRL+O", "Ctrl+Alt+O")]      // one canonical order, whatever was typed
    [InlineData("Control+Alt+O", "Ctrl+Alt+O")]
    [InlineData(" Ctrl + Alt + O ", "Ctrl+Alt+O")]
    public void Spelling_is_normalised(string input, string expected) =>
        Assert.Equal(expected, Hotkey.Parse(input).ToString());

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("Ctrl+Alt+NoSuchKey")]
    public void Nothing_usable_reads_as_off(string? text) => Assert.True(Hotkey.Parse(text).IsEmpty);

    [Theory]
    [InlineData("O")]              // a bare letter would eat typing everywhere
    [InlineData("Shift+O")]        // Shift+O is just a capital O
    [InlineData("F5")]
    public void A_key_without_Ctrl_Alt_Win_is_refused(string text) =>
        Assert.False(Hotkey.Parse(text).IsUsable);

    [Theory]
    [InlineData("Ctrl+O")]
    [InlineData("Alt+F4")]
    [InlineData("Win+E")]
    public void With_a_real_modifier_it_is_usable(string text) => Assert.True(Hotkey.Parse(text).IsUsable);

    [Fact]
    public void Empty_is_not_usable() => Assert.False(default(Hotkey).IsUsable);

    [Theory]
    [InlineData(0x11u)]   // Ctrl
    [InlineData(0x12u)]   // Alt
    [InlineData(0x10u)]   // Shift
    [InlineData(0x5Bu)]   // left Win
    [InlineData(0xA0u)]   // left Shift
    public void Modifiers_are_not_keys_of_their_own(uint vk) => Assert.True(Hotkey.IsModifierVk(vk));

    [Theory]
    [InlineData(0x4Fu)]   // O
    [InlineData(0x20u)]   // Space
    [InlineData(0x70u)]   // F1
    public void Ordinary_keys_are_not_modifiers(uint vk) => Assert.False(Hotkey.IsModifierVk(vk));

    [Fact]
    public void Every_action_has_its_own_id_and_default()
    {
        Assert.Equal(6, Hotkeys.All.Length);
        Assert.Equal(Hotkeys.All.Length, Hotkeys.All.Select(e => e.Id).Distinct().Count());
        foreach (var e in Hotkeys.All)
        {
            Assert.True(Hotkey.Parse(e.Default).IsUsable, $"{e.Action}: {e.Default}");
            Assert.NotNull(Hotkeys.Of(e.Action));
            Assert.Equal(e.Action, Hotkeys.ActionOfId(e.Id));
        }
    }

    [Fact]
    public void Defaults_do_not_collide_with_each_other()
    {
        var s = new Settings();
        foreach (var e in Hotkeys.All)
            Assert.Null(Hotkeys.OwnerOf(s, Hotkey.Parse(e.Default), e.Action));
    }

    [Fact]
    public void A_combination_used_by_another_action_is_reported()
    {
        var s = new Settings { NoteHotkey = "Ctrl+Alt+O" };   // the same keys as "open"
        Assert.Equal(HotkeyAction.Open, Hotkeys.OwnerOf(s, Hotkey.Parse("Ctrl+Alt+O"), HotkeyAction.Note));
        // and the other way round: "open" now sees the note sitting on its keys
        Assert.Equal(HotkeyAction.Note, Hotkeys.OwnerOf(s, Hotkey.Parse("Ctrl+Alt+O"), HotkeyAction.Open));
        // its own choice is never a conflict with itself
        Assert.Null(Hotkeys.OwnerOf(new Settings(), Hotkey.Parse("Ctrl+Alt+O"), HotkeyAction.Open));
        // and an unused combination is free
        Assert.Null(Hotkeys.OwnerOf(s, Hotkey.Parse("Ctrl+Alt+Shift+Z"), HotkeyAction.Note));
    }

    [Fact]
    public void Off_never_conflicts()
    {
        var s = new Settings { NoteHotkey = "", OpenHotkey = "" };
        Assert.Null(Hotkeys.OwnerOf(s, default, HotkeyAction.Note));
    }

    [Fact]
    public void The_choice_is_read_and_written_through_the_table()
    {
        var s = new Settings();
        Hotkeys.Of(HotkeyAction.Meeting)!.Set(s, "Ctrl+Alt+Shift+R");
        Assert.Equal("Ctrl+Alt+Shift+R", Hotkeys.Text(s, HotkeyAction.Meeting));
        Assert.Equal(Hotkey.Parse("Ctrl+Alt+Shift+R"), Hotkeys.Current(s, HotkeyAction.Meeting));
        // switching it off shows nothing rather than a stale hint
        Hotkeys.Of(HotkeyAction.Meeting)!.Set(s, "");
        Assert.Equal("", Hotkeys.Text(s, HotkeyAction.Meeting));
    }

    [Fact]
    public void An_unknown_id_belongs_to_no_action() => Assert.Null(Hotkeys.ActionOfId(999));
}