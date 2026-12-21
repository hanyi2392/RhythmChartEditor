using System.Text.Json.Serialization;
using System.Windows;

namespace RhythmChartEditor.Models;

public enum NoteType
{
    // Lane 0: Cymbals
    HiHat, HiHatOpen, Crash1, Crash2, Ride, Bell,
    // Lane 1: Toms
    HiTom, LowTom,
    // Lane 2: Snare
    Snare, Rim,
    // Lane 3: Floor
    Floor,
    // Lane 4: Kick
    Kick, Foot
}

public static class NoteTypeExtensions
{
    public static int GetLaneIndex(this NoteType type) => type switch
    {
        NoteType.HiHat or NoteType.HiHatOpen or NoteType.Crash1 or NoteType.Crash2
            or NoteType.Ride or NoteType.Bell => 0,
        NoteType.HiTom or NoteType.LowTom => 1,
        NoteType.Snare or NoteType.Rim => 2,
        NoteType.Floor => 3,
        NoteType.Kick or NoteType.Foot => 4,
        _ => 0
    };

    public static string GetShortName(this NoteType type) => type switch
    {
        NoteType.HiHat => "HH", NoteType.HiHatOpen => "HO",
        NoteType.Crash1 => "C1", NoteType.Crash2 => "C2",
        NoteType.Ride => "RD", NoteType.Bell => "BL",
        NoteType.HiTom => "HT", NoteType.LowTom => "LT",
        NoteType.Snare => "SN", NoteType.Rim => "RM",
        NoteType.Floor => "FL",
        NoteType.Kick => "KK", NoteType.Foot => "FT",
        _ => "??"
    };
}

public class Note
{
    public double Time { get; set; }
    public NoteType Type { get; set; }

    public int Lane => Type.GetLaneIndex();

    // 2026.12.16 추가
    [JsonIgnore]
    public Rect Bounds { get; set; }      // 화면상 노트 영역
    [JsonIgnore]
    public bool IsHovered { get; set; }
    [JsonIgnore]
    public bool IsSelected { get; set; }
}
