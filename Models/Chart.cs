namespace RhythmChartEditor.Models;

public class Chart
{
    public string Title { get; set; } = "Untitled";
    public string Artist { get; set; } = "";
    public string AudioPath { get; set; } = "";
    public int LaneCount { get; set; } = 5;
    public List<TimingPoint> TimingPoints { get; set; } = [new TimingPoint { Time = 0, Bpm = 120 }];
    public List<Note> Notes { get; set; } = [];
}
