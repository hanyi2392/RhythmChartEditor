using Microsoft.Win32;
using RhythmChartEditor.Models;
using RhythmChartEditor.Services;
using RhythmChartEditor.Utilities;
using RhythmChartEditor.Views;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Threading;

namespace RhythmChartEditor.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly AudioService _audio = new();
    private readonly ChartService _chartService = new();
    private readonly DrumSoundService _drumSounds = new();
    private readonly SettingsService _settingsService = new();
    private readonly DispatcherTimer _timer;
    private string? _currentFilePath;
    private double _lastScanTime;

    // 주 키 바인딩: keyboard key → NoteType
    public Dictionary<Key, NoteType> KeyBindings { get; } = new()
    {
        { Key.Q, NoteType.HiHat   }, { Key.W, NoteType.HiHatOpen   }, { Key.E, NoteType.Crash1 },
        { Key.R, NoteType.Crash2  }, { Key.T, NoteType.Ride   },
        { Key.Y, NoteType.Bell    },
        { Key.U, NoteType.HiTom  }, { Key.I, NoteType.LowTom },
        { Key.F, NoteType.Snare  }, { Key.G, NoteType.Rim    },
        { Key.V, NoteType.Floor  },
        { Key.Space, NoteType.Kick }, { Key.B, NoteType.Foot  },
    };

    // 보조 키 바인딩: 초기값 없음, 설정창에서 지정
    public Dictionary<Key, NoteType> SecondaryKeyBindings { get; } = new();

    // 드럼 파트별 음원 파일: 초기값 없음, 설정창에서 지정
    public Dictionary<NoteType, string?> SoundFilePaths { get; } = new();

    #region Observable Properties

    private Chart _chart = new();
    public Chart Chart { get => _chart; private set { _chart = value; OnPropertyChanged(); OnPropertyChanged(nameof(Notes)); OnPropertyChanged(nameof(TimingPoints)); } }

    public ObservableCollection<Note> Notes { get; } = [];
    public ObservableCollection<TimingPoint> TimingPoints { get; } = [];

    private double _currentTime;
    public double CurrentTime { get => _currentTime; set { _currentTime = value; OnPropertyChanged(); OnPropertyChanged(nameof(TimeDisplay)); } }

    private double _duration = 180;
    public double Duration { get => _duration; private set { _duration = value; OnPropertyChanged(); } }

    private bool _isPlaying;
    public bool IsPlaying { get => _isPlaying; private set { _isPlaying = value; OnPropertyChanged(); OnPropertyChanged(nameof(PlayPauseLabel)); } }

    private bool _isRecording;
    public bool IsRecording { get => _isRecording; private set { _isRecording = value; OnPropertyChanged(); OnPropertyChanged(nameof(RecordingBackground)); } }

    private bool _isLoading;
    public bool IsLoading { get => _isLoading; private set { _isLoading = value; OnPropertyChanged(); } }

    public bool IsAudioLoaded => _audio.IsLoaded;

    private double _pixelsPerSecond = 200;
    public double PixelsPerSecond { get => _pixelsPerSecond; set { _pixelsPerSecond = value; OnPropertyChanged(); } }

    private int _snapDivision = 4;
    public int SnapDivision { get => _snapDivision; set { _snapDivision = value; OnPropertyChanged(); } }

    private NoteType _selectedNoteType = NoteType.HiHat;
    public NoteType SelectedNoteType { get => _selectedNoteType; set { _selectedNoteType = value; OnPropertyChanged(); } }

    private bool _autoScroll = true;
    public bool AutoScroll { get => _autoScroll; set { _autoScroll = value; OnPropertyChanged(); } }

    private float _volume = 1f;
    public float Volume
    {
        get => _volume;
        set { _volume = Math.Clamp(value, 0f, 1f); _audio.Volume = _volume; _drumSounds.Volume = _volume; OnPropertyChanged(); }
    }

    private bool _playSoundOnPreview;
    public bool PlaySoundOnPreview { get => _playSoundOnPreview; set { _playSoundOnPreview = value; OnPropertyChanged(); } }

    private bool _playSoundOnRecord;
    public bool PlaySoundOnRecord { get => _playSoundOnRecord; set { _playSoundOnRecord = value; OnPropertyChanged(); } }

    private string _statusMessage = "준비";
    public string StatusMessage { get => _statusMessage; set { _statusMessage = value; OnPropertyChanged(); } }

    private string _statusError = "";
    public string StatusError { get => _statusError; set { _statusError = value; OnPropertyChanged(); } }

    public string PlayPauseLabel => IsPlaying ? "⏸ 일시정지" : "▶ 재생";
    public string RecordingBackground => IsRecording ? "#CC3333" : "#555555";
    public string TimeDisplay
    {
        get
        {
            var ts = TimeSpan.FromSeconds(CurrentTime);
            return $"{(int)ts.TotalMinutes:D2}:{ts.Seconds:D2}.{ts.Milliseconds:D3}";
        }
    }

    //public float[] WaveformData => _audio.WaveformData;
    public IEnumerable<NoteType> AllNoteTypes => Enum.GetValues<NoteType>();
    public IEnumerable<int> SnapDivisions => [1, 2, 4, 8, 16, 32];

    #endregion

    #region Commands

    public ICommand NewCommand { get; }
    public ICommand OpenCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand SaveAsCommand { get; }
    public ICommand LoadAudioCommand { get; }
    public ICommand SettingCommand { get; }
    public ICommand PlayPauseCommand { get; }
    public ICommand StopCommand { get; }
    public ICommand ToggleRecordingCommand { get; }

    #endregion

    public MainViewModel()
    {
        NewCommand = new RelayCommand(_ => NewChart());
        OpenCommand = new RelayCommand(_ => OpenChart());
        SaveCommand = new RelayCommand(_ => SaveChart(), _ => _audio.IsLoaded);
        SaveAsCommand = new RelayCommand(_ => SaveChartAs(), _ => _audio.IsLoaded);
        LoadAudioCommand = new RelayCommand(_ => LoadAudio());
        SettingCommand = new RelayCommand(_ => Setting());
        PlayPauseCommand = new RelayCommand(_ => TogglePlayPause(), _ => _audio.IsLoaded);
        StopCommand = new RelayCommand(_ => StopPlayback(), _ => _audio.IsLoaded);
        ToggleRecordingCommand = new RelayCommand(_ => ToggleRecording(), _ => _audio.IsLoaded);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += OnTimerTick;
        GlobalLogger.ErrorCountChanged += OnErrorCountChanged;

        if (GlobalLogger.ErrorCount > 0)
            StatusError = $"AppError: {GlobalLogger.ErrorCount}";

        _audio.PlaybackStopped += (_, _) =>
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                IsPlaying = false;
                IsRecording = false;
                _timer.Stop();
            });
        };

        Notes.CollectionChanged += (_, _) => SyncNotesToChart();
        TimingPoints.CollectionChanged += (_, _) => SyncTimingPointsToChart();

        LoadSettings();
        LoadChart(new Chart());
    }

    private void OnErrorCountChanged(int errorCount)
    {
        void UpdateStatusError() => StatusError = errorCount > 0 ? $"AppError: {errorCount}" : string.Empty;

        var dispatcher = App.Current?.Dispatcher;
        if (dispatcher == null || dispatcher.CheckAccess())
            UpdateStatusError();
        else
            dispatcher.BeginInvoke(UpdateStatusError);
    }

    private void LoadSettings()
    {
        var settings = _settingsService.Load();

        if (settings.KeyBindings.Count > 0)
        {
            KeyBindings.Clear();
            foreach (var kv in settings.KeyBindings) KeyBindings[kv.Key] = kv.Value;
        }
        foreach (var kv in settings.SecondaryKeyBindings) SecondaryKeyBindings[kv.Key] = kv.Value;
        foreach (var kv in settings.SoundFilePaths) SoundFilePaths[kv.Key] = kv.Value;

        Volume = settings.Volume;
        _playSoundOnPreview = settings.PlaySoundOnPreview;
        _playSoundOnRecord = settings.PlaySoundOnRecord;
    }

    public void SaveSettings()
    {
        _settingsService.Save(new AppSettings
        {
            Volume = Volume,
            PlaySoundOnPreview = PlaySoundOnPreview,
            PlaySoundOnRecord = PlaySoundOnRecord,
            KeyBindings = new Dictionary<Key, NoteType>(KeyBindings),
            SecondaryKeyBindings = new Dictionary<Key, NoteType>(SecondaryKeyBindings),
            SoundFilePaths = new Dictionary<NoteType, string?>(SoundFilePaths),
        });
    }

    public void OnKeyBindingsChanged()
    {
        OnPropertyChanged(nameof(KeyBindings));
        OnPropertyChanged(nameof(SecondaryKeyBindings));
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        double previous = _lastScanTime;
        CurrentTime = _audio.CurrentTime;
        _lastScanTime = CurrentTime;

        if (CurrentTime >= Duration)
        {
            StopPlayback();
            return;
        }

        bool shouldPlay = IsRecording ? PlaySoundOnRecord : PlaySoundOnPreview;
        if (shouldPlay && CurrentTime > previous)
        {
            foreach (var note in Notes)
            {
                if (note.Time > previous && note.Time <= CurrentTime)
                    PlayDrumSound(note.Type);
            }
        }
    }

    private void LoadChart(Chart chart)
    {
        var notes = chart.Notes;
        var timingPoints = chart.TimingPoints;

        Chart = chart;
        Notes.Clear();
        foreach (var n in notes) Notes.Add(n);
        TimingPoints.Clear();
        foreach (var tp in timingPoints) TimingPoints.Add(tp);
    }

    private void SyncNotesToChart() { _chart.Notes = [.. Notes]; }
    private void SyncTimingPointsToChart() { _chart.TimingPoints = [.. TimingPoints]; }

    private void NewChart()
    {
        StopPlayback();
        _audio.Unload();
        LoadChart(new Chart());
        _currentFilePath = null;
        Duration = 180;
        CurrentTime = 0;
        OnPropertyChanged(nameof(IsAudioLoaded));
        System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        StatusMessage = "새 채보 생성됨";
    }

    private async void OpenChart()
    {
        var dlg = new OpenFileDialog { Filter = "채보 파일 (*.json)|*.json|모든 파일|*.*" };
        if (dlg.ShowDialog() != true) return;
        try
        {
            var chart = _chartService.Load(dlg.FileName);
            LoadChart(chart);
            _currentFilePath = dlg.FileName;
            StatusMessage = $"불러옴: {System.IO.Path.GetFileName(dlg.FileName)}";

            if (!string.IsNullOrEmpty(chart.AudioPath) && System.IO.File.Exists(chart.AudioPath))
                await LoadAudioFileAsync(chart.AudioPath);
        }
        catch (Exception ex)
        {
            GlobalLogger.LogException(ex, System.Reflection.MethodBase.GetCurrentMethod().Name);
        }
    }

    private void SaveChart()
    {
        if (_currentFilePath == null) { SaveChartAs(); return; }
        SyncNotesToChart();
        _chartService.Save(_chart, _currentFilePath);
        StatusMessage = $"저장됨: {System.IO.Path.GetFileName(_currentFilePath)}";
    }

    private void SaveChartAs()
    {
        var title = _chart.Title?.Trim();
        var artist = _chart.Artist?.Trim();
        var suggestion = (title, artist) switch
        {
            ({ Length: > 0 }, { Length: > 0 }) => $"{title}-{artist}",
            ({ Length: > 0 }, _) => title,
            (_, { Length: > 0 }) => artist,
            _ => "새 채보"
        };
        var invalid = System.IO.Path.GetInvalidFileNameChars();
        var safeName = string.Concat(suggestion.Select(c => invalid.Contains(c) ? '_' : c));

        var dlg = new SaveFileDialog { Filter = "채보 파일 (*.json)|*.json", DefaultExt = "json", FileName = safeName };
        if (dlg.ShowDialog() != true) return;
        _currentFilePath = dlg.FileName;
        SaveChart();
    }

    private async void LoadAudio()
    {
        var dlg = new OpenFileDialog
        {
            Filter = "오디오 파일 (*.mp3;*.wav;*.ogg;*.flac)|*.mp3;*.wav;*.ogg;*.flac|모든 파일|*.*"
        };
        if (dlg.ShowDialog() != true) return;
        await LoadAudioFileAsync(dlg.FileName);
    }

    private void Setting()
    {
        var window = new SettingWindow(this)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };
        window.ShowDialog();
    }

    public async Task LoadAudioFileAsync(string path)
    {
        IsLoading = true;
        StatusMessage = $"오디오 로드 중... {System.IO.Path.GetFileName(path)}";

        bool success = await _audio.LoadAsync(path);

        IsLoading = false;
        if (!success)
        {
            StatusMessage = "오디오 로드 실패";
            return;
        }
        _chart.AudioPath = path;
        Duration = _audio.Duration;
        CurrentTime = 0;

        try
        {
            using var tags = TagLib.File.Create(path);
            if (!string.IsNullOrWhiteSpace(tags.Tag.Title))
                _chart.Title = tags.Tag.Title;
            var artist = tags.Tag.FirstPerformer ?? tags.Tag.FirstAlbumArtist;
            if (!string.IsNullOrWhiteSpace(artist))
                _chart.Artist = artist;
        }
        catch (Exception ex)
        {
            GlobalLogger.LogException(ex, System.Reflection.MethodBase.GetCurrentMethod().Name);
        }

        OnPropertyChanged(nameof(Chart));
        OnPropertyChanged(nameof(IsAudioLoaded));
        System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        //OnPropertyChanged(nameof(WaveformData));
        StatusMessage = $"오디오: {System.IO.Path.GetFileName(path)} ({Duration:F1}초)";
    }

    private void TogglePlayPause()
    {
        if (IsPlaying)
        {
            _audio.Pause();
            IsPlaying = false;
            _timer.Stop();
        }
        else
        {
            _audio.Play();
            IsPlaying = true;
            _lastScanTime = CurrentTime;
            _timer.Start();
        }
    }

    private void StopPlayback()
    {
        _audio.Stop();
        _audio.Seek(0);
        CurrentTime = 0;
        _lastScanTime = 0;
        IsPlaying = false;
        IsRecording = false;
        _timer.Stop();
    }

    private void ToggleRecording()
    {
        if (!IsPlaying)
            TogglePlayPause();
        IsRecording = !IsRecording;
        StatusMessage = IsRecording ? "녹화 중... (키 입력으로 노트 추가)" : "녹화 중지";
    }

    public void HandleRecordingKey(Key key)
    {
        if (!IsRecording || !IsPlaying) return;
        if (!KeyBindings.TryGetValue(key, out NoteType noteType) &&
            !SecondaryKeyBindings.TryGetValue(key, out noteType)) return;

        var note = new Note { Time = CurrentTime, Type = noteType };
        Notes.Add(note);
        SyncNotesToChart();
        if (PlaySoundOnRecord)
            PlayDrumSound(noteType);
        StatusMessage = $"노트 추가: {noteType} @ {TimeDisplay}";
    }

    private void PlayDrumSound(NoteType noteType)
    {
        if (SoundFilePaths.TryGetValue(noteType, out var path))
            _drumSounds.Play(path);
    }

    public void AddNote(Note note)
    {
        Notes.Add(note);
        SyncNotesToChart();
    }

    public void RemoveNote(Note note)
    {
        var target = Notes.FirstOrDefault(n => n.Time == note.Time && n.Type == note.Type);
        if (target != null) Notes.Remove(target);
        SyncNotesToChart();
    }

    public void SeekTo(double time)
    {
        _audio.Seek(time);
        CurrentTime = time;
        _lastScanTime = time;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null) : ICommand
{
    public bool CanExecute(object? parameter) => canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => execute(parameter);
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }
}
