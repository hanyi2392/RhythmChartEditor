using NAudio.Wave;
using RhythmChartEditor.Utilities;
using System.Diagnostics;

namespace RhythmChartEditor.Services;

public class AudioService : IDisposable
{
    private WaveOutEvent? _waveOut;
    private AudioFileReader? _audioFile;

    public double CurrentTime => _audioFile?.CurrentTime.TotalSeconds ?? 0;
    public double Duration => _audioFile?.TotalTime.TotalSeconds ?? 0;
    public bool IsLoaded => _audioFile != null;
    public bool IsPlaying => _waveOut?.PlaybackState == PlaybackState.Playing;

    public float Volume
    {
        get => _audioFile?.Volume ?? 1f;
        set { if (_audioFile != null) _audioFile.Volume = Math.Clamp(value, 0f, 1f); }
    }

    //public float[] WaveformData { get; private set; } = [];

    public event EventHandler? PlaybackStopped;

    // 오디오 디코드 + 파형 계산은 백그라운드 스레드에서 수행
    public async Task<bool> LoadAsync(string path)
    {
        try
        {
            _waveOut?.Stop();
            _waveOut?.Dispose();
            _audioFile?.Dispose();

            _audioFile = new AudioFileReader(path);
            _waveOut = new WaveOutEvent();
            _waveOut.Init(_audioFile);
            _waveOut.PlaybackStopped += (_, _) => PlaybackStopped?.Invoke(this, EventArgs.Empty);

            // 파형 계산: BelowNormal 우선순위로 CPU 점유 최소화 --> 임시 삭제, 20260604
            //WaveformData = await Task.Run(() =>
            //{
            //    Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;
            //    return ComputeWaveform(path);
            //});
            return true;
        }
        catch (Exception ex)
        {
            GlobalLogger.LogException(ex, System.Reflection.MethodBase.GetCurrentMethod().Name);
            return false;
        }
    }

    public void Play() => _waveOut?.Play();
    public void Pause() => _waveOut?.Pause();
    public void Stop() => _waveOut?.Stop();

    public void Unload()
    {
        _waveOut?.Stop();
        _waveOut?.Dispose();
        _audioFile?.Dispose();
        _waveOut = null;
        _audioFile = null;
    }

    public void Seek(double seconds)
    {
        if (_audioFile == null) return;
        seconds = Math.Max(0, Math.Min(seconds, Duration));
        _audioFile.CurrentTime = TimeSpan.FromSeconds(seconds);
    }

    private static float[] ComputeWaveform(string path)
    {
        using var reader = new AudioFileReader(path);

        const int resolution = 8192;
        var data = new float[resolution];
        int channels = reader.WaveFormat.Channels;
        long samplesTotal = reader.Length / (reader.WaveFormat.BitsPerSample / 8);
        int samplesPerBucket = Math.Max(1, (int)(samplesTotal / channels / resolution));
        var buffer = new float[samplesPerBucket * channels];

        for (int i = 0; i < resolution; i++)
        {
            int read = reader.Read(buffer, 0, buffer.Length);
            if (read == 0) break;
            float peak = 0;
            for (int j = 0; j < read; j++)
                peak = Math.Max(peak, Math.Abs(buffer[j]));
            data[i] = peak;
        }

        return data;
    }

    public void Dispose()
    {
        _waveOut?.Dispose();
        _audioFile?.Dispose();
    }
}
