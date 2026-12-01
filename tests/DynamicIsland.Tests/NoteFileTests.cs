using System.IO;
using DynamicIsland.Services;
using Xunit;

namespace DynamicIsland.Tests;

/// <summary>
/// The day's note is one Markdown file of bullets. It exists only while it has something in it: a file with no
/// notes is deleted rather than left behind empty.
/// </summary>
[Collection("settings file")]
public class NoteFileTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "atoll-notes-" + Guid.NewGuid().ToString("N"));
    private readonly string _was = Settings.Current.NotesFolder;

    public NoteFileTests()
    {
        Directory.CreateDirectory(_dir);
        Settings.Current.NotesFolder = _dir;
    }

    public void Dispose()
    {
        Settings.Current.NotesFolder = _was;
        try { Directory.Delete(_dir, true); } catch (IOException) { }
    }

    [Fact]
    public void A_note_is_written_as_a_bullet_and_read_back()
    {
        VerjotFiles.AppendNote("买牛奶");
        Assert.True(File.Exists(VerjotFiles.TodayFile));
        Assert.Equal(["买牛奶"], VerjotFiles.ReadToday());
    }

    [Fact]
    public void The_file_goes_away_with_the_last_note()
    {
        VerjotFiles.AppendNote("只有这一条");
        string file = VerjotFiles.TodayFile;
        Assert.True(File.Exists(file));

        VerjotFiles.RemoveNote("只有这一条");
        Assert.False(File.Exists(file));   // an empty day keeps no file
    }

    [Fact]
    public void Another_note_keeps_the_file_and_only_that_one_goes()
    {
        VerjotFiles.AppendNote("第一条");
        VerjotFiles.AppendNote("第二条");

        VerjotFiles.RemoveNote("第一条");

        Assert.True(File.Exists(VerjotFiles.TodayFile));
        Assert.Equal(["第二条"], VerjotFiles.ReadToday());
    }

    [Fact]
    public void An_empty_text_writes_nothing_at_all()
    {
        VerjotFiles.AppendNote("   ");
        Assert.False(File.Exists(VerjotFiles.TodayFile));
    }

    [Fact]
    public void Notes_from_earlier_days_are_read_too()
    {
        // the list used to show today only, so a notebook with older notes looked empty
        string yesterday = Path.Combine(_dir, DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd") + ".md");
        File.WriteAllText(yesterday, "- 昨天的一条\n");
        VerjotFiles.AppendNote("今天的一条");

        var recent = VerjotFiles.RecentNotes();

        Assert.Equal(2, recent.Count);
        Assert.Equal("今天的一条", recent[0].Text);
        Assert.Equal("昨天的一条", recent[1].Text);
    }

    [Fact]
    public void A_note_window_file_of_plain_text_is_read_and_edited_as_notes()
    {
        string file = Path.Combine(_dir, "2026-10-14.md");
        File.WriteAllText(file, "第一段\n还是第一段\n\n第二段\n");

        Assert.Equal(["第一段\n还是第一段", "第二段"], VerjotFiles.ReadNoteFile(file));

        VerjotFiles.RemoveNote("第二段", file);
        Assert.Equal(["第一段\n还是第一段"], VerjotFiles.ReadNoteFile(file));
    }

    [Fact]
    public void The_two_folders_follow_the_settings()
    {
        var wasMeetings = Settings.Current.MeetingsFolder;
        try
        {
            // the notes folder was pointed at the temp folder in the constructor
            Assert.Equal(_dir, VerjotFiles.NotesFolder);
            Settings.Current.MeetingsFolder = _dir;
            Assert.Equal(_dir, VerjotFiles.MeetingsFolder);
            Settings.Current.MeetingsFolder = "";
            Assert.NotEqual("", VerjotFiles.MeetingsFolder);   // empty = the default place, never a blank path
        }
        finally { Settings.Current.MeetingsFolder = wasMeetings; }
    }
}