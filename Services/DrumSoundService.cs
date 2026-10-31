using NAudio.Wave;
using RhythmChartEditor.Utilities;
using System.IO;

namespace RhythmChartEditor.Services;

public class DrumSoundService
{
    public float Volume { get; set; } = 1f;

    public void Play(string? path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;

        try
        {
            var reader = new AudioFileReader(path) { Volume = Math.Clamp(Volume, 0f, 1f) };
            var output = new WaveOutEvent();
            output.Init(reader);
            output.PlaybackStopped += (_, _) =>
            {
                output.Dispose();
                reader.Dispose();
            };
            output.Play();
        }
        catch (Exception ex)
        {
            GlobalLogger.LogException(ex, $"Failed to play drum sound: {path}");
        }
    }
}
