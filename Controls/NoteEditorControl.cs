using System.Collections.Specialized;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using RhythmChartEditor.Models;

namespace RhythmChartEditor.Controls;

public class NoteEditorControl : FrameworkElement
{
    #region DependencyProperties

    public static readonly DependencyProperty NotesProperty =
        DependencyProperty.Register(nameof(Notes), typeof(IList<Note>), typeof(NoteEditorControl),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnNotesChanged));

    public static readonly DependencyProperty TimingPointsProperty =
        DependencyProperty.Register(nameof(TimingPoints), typeof(IList<TimingPoint>), typeof(NoteEditorControl),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnTimingPointsChanged));

    private static void OnNotesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (NoteEditorControl)d;
        if (e.OldValue is INotifyCollectionChanged oldCollection)
            oldCollection.CollectionChanged -= control.OnNotesCollectionChanged;
        if (e.NewValue is INotifyCollectionChanged newCollection)
            newCollection.CollectionChanged += control.OnNotesCollectionChanged;
    }

    private static void OnTimingPointsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (NoteEditorControl)d;
        if (e.OldValue is INotifyCollectionChanged oldCollection)
            oldCollection.CollectionChanged -= control.OnTimingPointsCollectionChanged;
        if (e.NewValue is INotifyCollectionChanged newCollection)
            newCollection.CollectionChanged += control.OnTimingPointsCollectionChanged;
    }

    private void OnNotesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (Notes is not null)
        {
            foreach (var note in Notes)
                note.IsHovered = false;
        }
        InvalidateVisual();
    }

    private void OnTimingPointsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => InvalidateVisual();

    public static readonly DependencyProperty CurrentTimeProperty =
        DependencyProperty.Register(nameof(CurrentTime), typeof(double), typeof(NoteEditorControl),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SongDurationProperty =
        DependencyProperty.Register(nameof(SongDuration), typeof(double), typeof(NoteEditorControl),
            new FrameworkPropertyMetadata(180.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty PixelsPerSecondProperty =
        DependencyProperty.Register(nameof(PixelsPerSecond), typeof(double), typeof(NoteEditorControl),
            new FrameworkPropertyMetadata(200.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty LaneCountProperty =
        DependencyProperty.Register(nameof(LaneCount), typeof(int), typeof(NoteEditorControl),
            new FrameworkPropertyMetadata(5, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SnapDivisionProperty =
        DependencyProperty.Register(nameof(SnapDivision), typeof(int), typeof(NoteEditorControl),
            new FrameworkPropertyMetadata(4));

    public static readonly DependencyProperty WaveformDataProperty =
        DependencyProperty.Register(nameof(WaveformData), typeof(float[]), typeof(NoteEditorControl),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SelectedNoteTypeProperty =
        DependencyProperty.Register(nameof(SelectedNoteType), typeof(NoteType), typeof(NoteEditorControl),
            new FrameworkPropertyMetadata(NoteType.HiHat));

    public static readonly DependencyProperty IsAudioLoadedProperty =
        DependencyProperty.Register(nameof(IsAudioLoaded), typeof(bool), typeof(NoteEditorControl),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public IList<Note>? Notes { get => (IList<Note>?)GetValue(NotesProperty); set => SetValue(NotesProperty, value); }
    public IList<TimingPoint>? TimingPoints { get => (IList<TimingPoint>?)GetValue(TimingPointsProperty); set => SetValue(TimingPointsProperty, value); }
    public double CurrentTime { get => (double)GetValue(CurrentTimeProperty); set => SetValue(CurrentTimeProperty, value); }
    public double SongDuration { get => (double)GetValue(SongDurationProperty); set => SetValue(SongDurationProperty, value); }
    public double PixelsPerSecond { get => (double)GetValue(PixelsPerSecondProperty); set => SetValue(PixelsPerSecondProperty, value); }
    public int LaneCount { get => (int)GetValue(LaneCountProperty); set => SetValue(LaneCountProperty, value); }
    public int SnapDivision { get => (int)GetValue(SnapDivisionProperty); set => SetValue(SnapDivisionProperty, value); }
    public float[]? WaveformData { get => (float[]?)GetValue(WaveformDataProperty); set => SetValue(WaveformDataProperty, value); }
    public NoteType SelectedNoteType { get => (NoteType)GetValue(SelectedNoteTypeProperty); set => SetValue(SelectedNoteTypeProperty, value); }
    public bool IsAudioLoaded { get => (bool)GetValue(IsAudioLoadedProperty); set => SetValue(IsAudioLoadedProperty, value); }

    #endregion

    public event EventHandler<NoteEventArgs>? NoteAdded;
    public event EventHandler<NoteEventArgs>? NoteRemoved;
    public event EventHandler<double>? TimeSeekRequested;

    private static readonly string[] LaneNames = ["Cymbal", "Tom", "Snare", "Floor", "Kick"];

    private static readonly Brush[] LaneBrushes =
    [
        new SolidColorBrush(Color.FromArgb(25, 255, 220, 80)),
        new SolidColorBrush(Color.FromArgb(25, 80, 180, 255)),
        new SolidColorBrush(Color.FromArgb(25, 255, 100, 100)),
        new SolidColorBrush(Color.FromArgb(25, 80, 220, 140)),
        new SolidColorBrush(Color.FromArgb(25, 200, 100, 255)),
    ];

    private static readonly Dictionary<NoteType, Color> NoteColors = new()
    {
        { NoteType.HiHat,  Color.FromRgb(255, 230, 50)  },
        { NoteType.HiHatOpen,  Color.FromRgb(255, 240, 60)  },
        { NoteType.Crash1, Color.FromRgb(255, 140, 50)  },
        { NoteType.Crash2, Color.FromRgb(255, 80, 50)   },
        { NoteType.Ride,   Color.FromRgb(200, 200, 50)  },
        { NoteType.Bell,   Color.FromRgb(255, 255, 150) },
        { NoteType.HiTom,  Color.FromRgb(80, 160, 255)  },
        { NoteType.LowTom, Color.FromRgb(50, 120, 220)  },
        { NoteType.Snare,  Color.FromRgb(255, 100, 100) },
        { NoteType.Rim,    Color.FromRgb(220, 60, 60)   },
        { NoteType.Floor,  Color.FromRgb(60, 210, 120)  },
        { NoteType.Kick,   Color.FromRgb(180, 90, 255)  },
        { NoteType.Foot,   Color.FromRgb(130, 60, 200)  },
    };

    private readonly Pen _laneDividerPen = new(new SolidColorBrush(Color.FromRgb(55, 55, 60)), 1);
    private readonly Pen _beatPen = new(new SolidColorBrush(Color.FromArgb(80, 180, 180, 180)), 0.5);
    private readonly Pen _measurePen = new(new SolidColorBrush(Color.FromArgb(160, 240, 240, 240)), 1);
    private readonly Pen _playheadPen = new(Brushes.OrangeRed, 2);
    private readonly Brush _waveformBrush = new SolidColorBrush(Color.FromArgb(50, 120, 200, 255));

    // 시간은 X축, 레인은 Y축
    private const double NoteW = 14;      // 노트 폭 (시간 방향)
    private const double NotePad = 3;     // 레인 내 상하 여백
    private const double HeaderW = 70;    // 좌측 레인 이름 패널 폭
    private const double MinLaneH = 50;   // 레인 최소 높이

    private double _hoverX = -1;
    private int _hoverLane = -1;

    static NoteEditorControl()
    {
        foreach (var b in LaneBrushes) b.Freeze();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double w = SongDuration * PixelsPerSecond + HeaderW + 100;
        double h = LaneCount * MinLaneH;
        return new Size(w, h);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double w = SongDuration * PixelsPerSecond + HeaderW + 100;
        return new Size(Math.Max(w, finalSize.Width), finalSize.Height);
    }

    private double LaneH => ActualHeight > 0 ? ActualHeight / LaneCount : MinLaneH;
    private double TimeToX(double t) => t * PixelsPerSecond + HeaderW;
    private double XToTime(double x) => (x - HeaderW) / PixelsPerSecond;
    private int YToLane(double y) => Math.Clamp((int)(y / LaneH), 0, LaneCount - 1);

    private double QuantizeTime(double time)
    {
        if (TimingPoints == null || TimingPoints.Count == 0) return Math.Max(0, time);
        TimingPoint tp = TimingPoints[0];
        for (int i = TimingPoints.Count - 1; i >= 0; i--)
        {
            if (TimingPoints[i].Time <= time) { tp = TimingPoints[i]; break; }
        }
        double snapInterval = 60.0 / tp.Bpm / SnapDivision;
        double offset = time - tp.Time;
        return Math.Max(0, tp.Time + Math.Round(offset / snapInterval) * snapInterval);
    }

    protected override void OnRender(DrawingContext dc)
    {
        double totalW = SongDuration * PixelsPerSecond + HeaderW + 100;
        double h = ActualHeight;

        // Background
        dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(22, 22, 26)), null, new Rect(0, 0, totalW, h));

        // Lane backgrounds (가로 띠)
        for (int i = 0; i < LaneCount; i++)
            dc.DrawRectangle(LaneBrushes[i % LaneBrushes.Length], null,
                new Rect(HeaderW, i * LaneH, totalW - HeaderW, LaneH));

        // Waveform
        DrawWaveform(dc, totalW, h);

        // Grid (세로선)
        DrawGrid(dc, h);

        // Notes
        DrawNotes(dc);

        // Hover
        if (_hoverX >= HeaderW && _hoverLane >= 0)
        {
            double hy = _hoverLane * LaneH + NotePad;
            double hh = LaneH - NotePad * 2;
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)),
                new Pen(Brushes.White, 1),
                new Rect(_hoverX - NoteW / 2, hy, NoteW, hh), 3, 3);
        }

        // Lane dividers (가로 구분선)
        for (int i = 1; i < LaneCount; i++)
            dc.DrawLine(_laneDividerPen, new Point(0, i * LaneH), new Point(totalW, i * LaneH));

        // Headers (좌측 패널)
        DrawHeaders(dc, h);

        // Playhead (세로선)
        double px = TimeToX(CurrentTime);
        dc.DrawLine(_playheadPen, new Point(px, 0), new Point(px, h));
        DrawTimeLabel(dc, px, CurrentTime);
    }

    private void DrawHeaders(DrawingContext dc, double h)
    {
        dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(35, 35, 40)), null,
            new Rect(0, 0, HeaderW, h));

        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        for (int i = 0; i < LaneCount && i < LaneNames.Length; i++)
        {
            var ft = MakeText(LaneNames[i], 11, Brushes.White, dpi);
            dc.DrawText(ft, new Point((HeaderW - ft.Width) / 2, i * LaneH + (LaneH - ft.Height) / 2));
        }
    }

    private void DrawTimeLabel(DrawingContext dc, double x, double time)
    {
        var ts = TimeSpan.FromSeconds(time);
        string label = $"{(int)ts.TotalMinutes:D2}:{ts.Seconds:D2}.{ts.Milliseconds:D3}";
        var ft = MakeText(label, 10, Brushes.OrangeRed, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(ft, new Point(x + 2, 2));
    }

    private void DrawWaveform(DrawingContext dc, double totalW, double h)
    {
        var wf = WaveformData;
        if (wf == null || wf.Length == 0 || SongDuration <= 0) return;

        int pixW = (int)(SongDuration * PixelsPerSecond);
        for (int px = 0; px < pixW; px++)
        {
            int idx = (int)((double)px / pixW * wf.Length);
            if (idx >= wf.Length) break;
            float amp = wf[idx];
            if (amp < 0.02f) continue;
            double barH = amp * h * 0.35;
            dc.DrawRectangle(_waveformBrush, null,
                new Rect(px + HeaderW, (h - barH) / 2, 1, barH));
        }
    }

    private void DrawGrid(DrawingContext dc, double h)
    {
        if (TimingPoints == null || TimingPoints.Count == 0) return;

        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        for (int tpi = 0; tpi < TimingPoints.Count; tpi++)
        {
            var tp = TimingPoints[tpi];
            double endTime = tpi + 1 < TimingPoints.Count ? TimingPoints[tpi + 1].Time : SongDuration;
            double beatDur = 60.0 / tp.Bpm;
            int beat = 0;
            for (double t = tp.Time; t <= endTime + 0.001; t += beatDur, beat++)
            {
                double x = TimeToX(t);
                bool isMeasure = beat % tp.Meter == 0;
                dc.DrawLine(isMeasure ? _measurePen : _beatPen,
                    new Point(x, 0), new Point(x, h));

                if (isMeasure)
                {
                    int mNum = beat / tp.Meter + 1;
                    var ft = MakeText(mNum.ToString(), 9, Brushes.DimGray, dpi);
                    dc.DrawText(ft, new Point(x + 2, h - ft.Height - 2));
                }
            }
        }
    }

    private void DrawNotes(DrawingContext dc)
    {
        var notes = Notes;
        if (notes == null) return;

        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        foreach (var note in notes)
        {
            int lane = note.Lane;
            if (lane < 0 || lane >= LaneCount) continue;

            Color c = NoteColors.TryGetValue(note.Type, out var col) ? col : Colors.White;
            var brush = new SolidColorBrush(c);
            Rect bounds = GetNoteBounds(note);
            note.Bounds = bounds;

            dc.DrawRoundedRectangle(brush, note.IsHovered ? new Pen(Brushes.White, 1) : null, bounds, 3, 3);
            if (note.IsHovered)
            {
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)), null, bounds, 3, 3);
            }

            // 상단 하이라이트 (세로 노트이므로 좌측)
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(140, 255, 255, 255)),
                null, new Rect(bounds.X + 1, bounds.Y + 2, 2, bounds.Height - 4));

            var ft = MakeText(note.Type.GetShortName(), 7, Brushes.Black, dpi);
            if (ft.Width <= NoteW - 2)
                dc.DrawText(ft, new Point(bounds.X + (NoteW - ft.Width) / 2, bounds.Y + (bounds.Height - ft.Height) / 2));
        }
    }

    private Rect GetNoteBounds(Note note) => new(
        TimeToX(note.Time) - NoteW / 2,
        note.Lane * LaneH + NotePad,
        NoteW,
        LaneH - NotePad * 2);

    private static FormattedText MakeText(string text, double size, Brush brush, double dpi) =>
        new(text, System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight, new Typeface("Segoe UI"), size, brush, dpi);

    public void UpdateHoveredNote(Point position)
    {
        if (Notes is null) return;

        bool changed = false;
        foreach (var note in Notes)
        {
            Rect bounds = GetNoteBounds(note);
            note.Bounds = bounds;
            bool isHovered = bounds.Contains(position);
            if (note.IsHovered != isHovered)
            {
                note.IsHovered = isHovered;
                changed = true;
            }
        }

        if (changed)
            InvalidateVisual();
    }

    private void ClearHoveredNotes()
    {
        if (Notes is null) return;
        foreach (var note in Notes)
            note.IsHovered = false;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var pos = e.GetPosition(this);
        UpdateHoveredNote(pos);
        double t = XToTime(pos.X);
        _hoverX = (IsAudioLoaded && t > 0) ? TimeToX(QuantizeTime(t)) : -1;
        _hoverLane = (IsAudioLoaded && t > 0) ? YToLane(pos.Y) : -1;
        InvalidateVisual();
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        _hoverX = -1; _hoverLane = -1;
        ClearHoveredNotes();
        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (!IsAudioLoaded) return;
        var pos = e.GetPosition(this);
        double rawTime = XToTime(pos.X);
        if (rawTime < 0) return;

        double time = QuantizeTime(rawTime);
        int lane = YToLane(pos.Y);

        if (e.ClickCount == 2)
        {
            TimeSeekRequested?.Invoke(this, time);
            return;
        }

        var existing = FindNoteAt(time, lane);
        if (existing != null)
            NoteRemoved?.Invoke(this, new NoteEventArgs(existing));
        else
            NoteAdded?.Invoke(this, new NoteEventArgs(
                new Note { Time = time, Type = LaneDefaultType(lane) }));

        e.Handled = true;
    }

    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
        if (!IsAudioLoaded) return;
        var pos = e.GetPosition(this);
        double rawTime = XToTime(pos.X);
        if (rawTime < 0) return;

        var note = FindNoteAt(QuantizeTime(rawTime), YToLane(pos.Y));
        if (note != null)
            NoteRemoved?.Invoke(this, new NoteEventArgs(note));
        e.Handled = true;
    }

    private Note? FindNoteAt(double time, int lane)
    {
        if (Notes == null) return null;
        const double thr = 0.05;
        return Notes.FirstOrDefault(n => n.Lane == lane && Math.Abs(n.Time - time) < thr);
    }

    private static NoteType LaneDefaultType(int lane) => lane switch
    {
        0 => NoteType.HiHat,
        1 => NoteType.HiTom,
        2 => NoteType.Snare,
        3 => NoteType.Floor,
        4 => NoteType.Kick,
        _ => NoteType.HiHat
    };
}

public class NoteEventArgs(Note note) : EventArgs
{
    public Note Note { get; } = note;
}
