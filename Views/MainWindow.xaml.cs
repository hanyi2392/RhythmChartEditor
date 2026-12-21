using System.Windows;
using System.Windows.Input;
using RhythmChartEditor.Controls;
using RhythmChartEditor.Models;
using RhythmChartEditor.ViewModels;

namespace RhythmChartEditor;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private bool _seekerDragging;
    private bool _isAutoScrolling;

    public MainWindow()
    {
        InitializeComponent();
        _vm = new MainViewModel();
        DataContext = _vm;

        RefreshKeyBindingList();

        // Sync seek slider from ViewModel
        _vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(_vm.KeyBindings) or nameof(_vm.SecondaryKeyBindings))
                RefreshKeyBindingList();
            else if (e.PropertyName == nameof(_vm.CurrentTime) && !_seekerDragging)
            {
                SeekSlider.Value = _vm.CurrentTime;
                AutoScrollToPlayhead();
            }
        };
    }

    private void RefreshKeyBindingList()
    {
        KeyBindingList.ItemsSource = _vm.KeyBindings
            .OrderBy(binding => binding.Value)
            .Select(binding => new
            {
                Key = FormatKey(binding.Key),
                Color = GetNoteColor(binding.Value),
                Label = binding.Value.ToString(),
            })
            .ToArray();
    }

    private static string FormatKey(Key key) => key == Key.Space ? "Spc" : key.ToString();

    private static string GetNoteColor(NoteType noteType) => noteType switch
    {
        NoteType.HiHat  => "#FFE632",
        NoteType.HiHatOpen  => "#FFF642",
        NoteType.Crash1 => "#FF8C32",
        NoteType.Crash2 => "#FF5032",
        NoteType.Ride   => "#C8C832",
        NoteType.Bell   => "#FFFF96",
        NoteType.HiTom  => "#50A0FF",
        NoteType.LowTom => "#3278DC",
        NoteType.Snare  => "#FF6464",
        NoteType.Rim    => "#DC3C3C",
        NoteType.Floor  => "#3CD278",
        NoteType.Kick   => "#B45AFF",
        NoteType.Foot   => "#823CC8",
        _               => "#999999",
    };

    private void AutoScrollToPlayhead()
    {
        if (!_vm.AutoScroll || !_vm.IsPlaying) return;
        double x = _vm.CurrentTime * _vm.PixelsPerSecond + 70; // HeaderW offset
        double viewW = EditorScroll.ActualWidth;
        double offset = x - viewW * 0.35;
        _isAutoScrolling = true;
        EditorScroll.ScrollToHorizontalOffset(Math.Max(0, offset));
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        // Recording key input
        if (_vm.IsRecording)
        {
            _vm.HandleRecordingKey(e.Key);
            e.Handled = true;
            return;
        }

        // Global shortcuts
        switch (e.Key)
        {
            case Key.Space when e.KeyboardDevice.Modifiers == ModifierKeys.None:
                _vm.PlayPauseCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.S when e.KeyboardDevice.Modifiers == ModifierKeys.Control:
                _vm.SaveCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.O when e.KeyboardDevice.Modifiers == ModifierKeys.Control:
                _vm.OpenCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.N when e.KeyboardDevice.Modifiers == ModifierKeys.Control:
                _vm.NewCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }

    private void NoteEditor_NoteAdded(object sender, NoteEventArgs e)
    {
        // Override type with the currently selected type from the panel
        e.Note.Type = _vm.SelectedNoteType;
        _vm.AddNote(e.Note);
    }

    private void NoteEditor_NoteRemoved(object sender, NoteEventArgs e)
    {
        _vm.RemoveNote(e.Note);
    }

    private void NoteEditor_TimeSeekRequested(object sender, double time)
    {
        _vm.SeekTo(time);
    }

    private void AddTimingPoint_Click(object sender, RoutedEventArgs e)
    {
        _vm.TimingPoints.Add(new TimingPoint
        {
            Time = Math.Round(_vm.CurrentTime, 3),
            Bpm = _vm.TimingPoints.Count > 0 ? _vm.TimingPoints[^1].Bpm : 120,
            Meter = 4
        });
    }

    private void SeekSlider_GotMouseCapture(object sender, MouseEventArgs e)
    {
        _seekerDragging = true;
    }

    private void SeekSlider_LostMouseCapture(object sender, MouseEventArgs e)
    {
        _seekerDragging = false;
    }

    private void SeekSlider_ValueChanged(object sender, System.Windows.RoutedPropertyChangedEventArgs<double> e)
    {
        if (_seekerDragging)
            _vm.SeekTo(e.NewValue);
    }

    private void EditorScroll_MouseMove(object sender, MouseEventArgs e)
    {
        NoteEditor.UpdateHoveredNote(e.GetPosition(NoteEditor));
    }

    private void EditorScroll_ScrollChanged(object sender, System.Windows.Controls.ScrollChangedEventArgs e)
    {
        if (_isAutoScrolling)
        {
            _isAutoScrolling = false;
            return;
        }
        if (_vm.AutoScroll && _vm.IsPlaying)
            AutoScrollToPlayhead();
    }
}
