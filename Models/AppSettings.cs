using System.Windows.Input;

namespace RhythmChartEditor.Models;

public class AppSettings
{
    public float Volume { get; set; } = 1f;
    public bool PlaySoundOnPreview { get; set; }
    public bool PlaySoundOnRecord { get; set; }
    public Dictionary<Key, NoteType> KeyBindings { get; set; } = new();
    public Dictionary<Key, NoteType> SecondaryKeyBindings { get; set; } = new();
    public Dictionary<NoteType, string?> SoundFilePaths { get; set; } = new();
}
