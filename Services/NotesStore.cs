using System.IO;

namespace DynamicIsland.Services;

/// <summary>A quick note: its text, the day it was written, and the file it lives in ("" until it is written).</summary>
public sealed class Note
{
    public string Text { get; set; } = "";
    public DateTime Created { get; set; } = DateTime.Now;
    /// <summary>The day file it came from; "" while it is still only in memory.</summary>
    public string File { get; set; } = "";
}

/// <summary>
/// The notes of the notebook, newest first: the five latest are on the page, and the Markdown files behind them are
/// the user's own, one per day. A new note goes into today's file; a deleted one is taken out of the file it came
/// from — even when that file belongs to an earlier day.
/// </summary>
public static class NotesStore
{
    private static string _signature = "";
    private static List<(string Text, string File)> _onDisk = [];

    public static List<Note> Notes { get; } = Load();

    private static List<Note> Load()
    {
        _signature = VerjotFiles.NotesSignature();
        var found = VerjotFiles.RecentNotes();
        _onDisk = found.Select(n => (n.Text, n.File)).ToList();
        return found.Select(n => new Note { Text = n.Text, Created = n.At, File = n.File }).ToList();
    }

    /// <summary>Another program (the note window) may have written the folder: then the list is that folder again.</summary>
    public static void Resync()
    {
        try
        {
            if (_signature == VerjotFiles.NotesSignature()) return;
            Notes.Clear();
            foreach (var note in Load()) Notes.Add(note);
        }
        catch (Exception ex) { Log.Write("notes: read: " + ex.GetType().Name + ": " + ex.Message); }
    }

    /// <summary>Brings the files and the list together: new notes are appended, removed ones are taken out.</summary>
    public static void Save()
    {
        if (Settings.ReadOnly) return;
        try
        {
            string today = VerjotFiles.TodayFile;
            // a note that is not on disk yet (just written, or put back by an undo): into its own day's file
            foreach (var note in Notes.AsEnumerable().Reverse())
            {
                if (note.File.Length > 0 && _onDisk.Any(d => d.Text == note.Text && d.File == note.File)) continue;
                string file = note.File.Length > 0 ? note.File : today;
                VerjotFiles.AppendNote(note.Text, file);
                note.File = file;
                if (!_onDisk.Any(d => d.Text == note.Text && d.File == file)) _onDisk.Add((note.Text, file));
            }
            // entries that are gone from the list: out of the file they came from
            foreach (var (text, file) in _onDisk.ToList())
            {
                if (Notes.Any(n => n.Text == text && n.File == file)) continue;
                VerjotFiles.RemoveNote(text, file);
                _onDisk.Remove((text, file));
            }
            _signature = VerjotFiles.NotesSignature();
        }
        catch (Exception ex) { Log.Write("notes: save: " + ex.GetType().Name + ": " + ex.Message); }
    }
}
