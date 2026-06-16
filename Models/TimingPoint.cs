namespace RhythmChartEditor.Models;

public class TimingPoint
{
    public double Time { get; set; }
    public double Bpm { get; set; } = 120;
    public int Meter { get; set; } = 4;
}
