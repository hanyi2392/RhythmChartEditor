using Microsoft.Win32;
using RhythmChartEditor.Models;
using RhythmChartEditor.ViewModels;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RhythmChartEditor.Views
{
    public partial class SettingWindow : Window
    {
        private readonly MainViewModel _vm;
        private readonly ObservableCollection<KeyBindingRow> _rows = [];

        public SettingWindow(MainViewModel vm)
        {
            InitializeComponent();
            _vm = vm;

            VolumeSlider.Value = vm.Volume;
            VolumeLabel.Text = $"{(int)(vm.Volume * 100)}%";
            chkPlaySoundOnPriview.IsChecked = vm.PlaySoundOnPreview;
            chkPlaySoundOnRecord.IsChecked = vm.PlaySoundOnRecord;

            // NoteType → Key 역방향 조회
            var primaryLookup = new Dictionary<NoteType, Key>();
            foreach (var kv in vm.KeyBindings)
                primaryLookup[kv.Value] = kv.Key;

            var secondaryLookup = new Dictionary<NoteType, Key>();
            foreach (var kv in vm.SecondaryKeyBindings)
                secondaryLookup[kv.Value] = kv.Key;

            foreach (NoteType noteType in Enum.GetValues<NoteType>())
            {
                _rows.Add(new KeyBindingRow
                {
                    NoteType = noteType,
                    PrimaryKey   = primaryLookup.TryGetValue(noteType, out var pk)   ? pk : (Key?)null,
                    SecondaryKey = secondaryLookup.TryGetValue(noteType, out var sk) ? sk : (Key?)null,
                    SoundFilePath = vm.SoundFilePaths.TryGetValue(noteType, out var sound) ? sound : null,
                });
            }

            foreach (var row in _rows)
                row.PropertyChanged += Row_PropertyChanged;
            UpdateDuplicatePrimaryKeys();

            KeyBindingGrid.ItemsSource = _rows;
            KeyBindingGrid.Height = 375;
            KeyBindingGrid.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        }

        private void Row_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(KeyBindingRow.PrimaryKey))
                UpdateDuplicatePrimaryKeys();
        }

        // 다른 드럼 파트와 겹치는 주 키를 찾아 각 행의 IsPrimaryKeyDuplicate를 갱신
        private void UpdateDuplicatePrimaryKeys()
        {
            var duplicateKeys = _rows
                .Where(r => r.PrimaryKey.HasValue)
                .GroupBy(r => r.PrimaryKey!.Value)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToHashSet();

            foreach (var row in _rows)
                row.IsPrimaryKeyDuplicate = row.PrimaryKey.HasValue && duplicateKeys.Contains(row.PrimaryKey.Value);
        }

        private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (VolumeLabel != null)
                VolumeLabel.Text = $"{(int)(e.NewValue * 100)}%";
        }

        // 편집 모드 진입 시 자동 포커스
        private void KeyInput_Loaded(object sender, RoutedEventArgs e)
        {
            ((TextBox)sender).Focus();
        }

        private void KeyInput_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            var key = e.Key == Key.System ? e.SystemKey : e.Key;

            // Escape → 편집 취소 (DataGrid 기본 동작 유지)
            if (key == Key.Escape) return;

            // 단독 수식키 / 탐색키는 무시
            if (key is Key.LeftShift or Key.RightShift or
                       Key.LeftCtrl  or Key.RightCtrl  or
                       Key.LeftAlt   or Key.RightAlt   or
                       Key.LWin      or Key.RWin       or
                       Key.Tab       or Key.Enter) return;

            e.Handled = true;

            var tb  = (TextBox)sender;
            var row = (KeyBindingRow)tb.DataContext;
            string tag = tb.Tag?.ToString() ?? "";

            if (key is Key.Delete or Key.Back)
            {
                if (tag == "Primary")   row.PrimaryKey   = null;
                else if (tag == "Secondary") row.SecondaryKey = null;
            }
            else
            {
                if (tag == "Primary")   row.PrimaryKey   = key;
                else if (tag == "Secondary") row.SecondaryKey = key;
            }

            KeyBindingGrid.CommitEdit(DataGridEditingUnit.Cell, true);
        }

        private void BrowseSoundFile_Click(object sender, RoutedEventArgs e)
        {
            var row = (KeyBindingRow)((Button)sender).DataContext;
            var dlg = new OpenFileDialog
            {
                Filter = "오디오 파일 (*.wav;*.mp3;*.ogg;*.flac)|*.wav;*.mp3;*.ogg;*.flac|모든 파일|*.*",
                Title  = $"{row.NoteTypeName} 음원 파일 선택"
            };
            if (dlg.ShowDialog() == true)
                row.SoundFilePath = dlg.FileName;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!doublecheck())
            {
                MessageBox.Show("주 키에 중복된 키가 들어갔습니다. 설정값을 다시 확인하여 주십시오.");
                return;
            }
            _vm.Volume = (float)VolumeSlider.Value;
            _vm.PlaySoundOnPreview = chkPlaySoundOnPriview.IsChecked == true;
            _vm.PlaySoundOnRecord = chkPlaySoundOnRecord.IsChecked == true;

            _vm.KeyBindings.Clear();
            _vm.SecondaryKeyBindings.Clear();
            _vm.SoundFilePaths.Clear();
            foreach (var row in _rows)
            {
                if (row.PrimaryKey.HasValue)
                    _vm.KeyBindings[row.PrimaryKey.Value] = row.NoteType;
                if (row.SecondaryKey.HasValue)
                    _vm.SecondaryKeyBindings[row.SecondaryKey.Value] = row.NoteType;
                if (!string.IsNullOrEmpty(row.SoundFilePath))
                    _vm.SoundFilePaths[row.NoteType] = row.SoundFilePath;
            }

            _vm.SaveSettings();
            _vm.OnKeyBindingsChanged();
            DialogResult = true;
        }

        private bool doublecheck()
        {
            return !_rows.Any(r => r.IsPrimaryKeyDuplicate);
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }

    public class KeyBindingRow : INotifyPropertyChanged
    {
        private Key? _primaryKey;
        private Key? _secondaryKey;
        private string? _soundFilePath;
        private bool _isPrimaryKeyDuplicate;

        public NoteType NoteType { get; init; }

        public string NoteTypeName => NoteType switch
        {
            NoteType.HiHat  => "하이햇",
            NoteType.HiHatOpen  => "하이햇 오픈",
            NoteType.Crash1 => "크래시 1",
            NoteType.Crash2 => "크래시 2",
            NoteType.Ride   => "라이드",
            NoteType.Bell   => "벨",
            NoteType.HiTom  => "하이 탐",
            NoteType.LowTom => "로우 탐",
            NoteType.Snare  => "스네어",
            NoteType.Rim    => "림",
            NoteType.Floor  => "플로어 탐",
            NoteType.Kick   => "킥",
            NoteType.Foot   => "하이햇 풋",
            _               => NoteType.ToString(),
        };

        public Key? PrimaryKey
        {
            get => _primaryKey;
            set { _primaryKey = value; OnPropertyChanged(); OnPropertyChanged(nameof(PrimaryKeyDisplay)); }
        }

        public Key? SecondaryKey
        {
            get => _secondaryKey;
            set { _secondaryKey = value; OnPropertyChanged(); OnPropertyChanged(nameof(SecondaryKeyDisplay)); }
        }

        public string? SoundFilePath
        {
            get => _soundFilePath;
            set { _soundFilePath = value; OnPropertyChanged(); OnPropertyChanged(nameof(SoundFileDisplay)); }
        }

        public bool IsPrimaryKeyDuplicate
        {
            get => _isPrimaryKeyDuplicate;
            set { _isPrimaryKeyDuplicate = value; OnPropertyChanged(); }
        }

        public string PrimaryKeyDisplay   => _primaryKey?.ToString()   ?? "—";
        public string SecondaryKeyDisplay => _secondaryKey?.ToString() ?? "—";
        public string SoundFileDisplay    => string.IsNullOrEmpty(_soundFilePath)
            ? "기본값"
            : Path.GetFileName(_soundFilePath);

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
