using System.ComponentModel;

namespace PomodoroTimer;

public class SegmentedProgressBar : Control
{
    private double _progress;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SegmentCount { get; set; } = 10;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double Progress
    {
        get => _progress;
        set
        {
            _progress = Math.Clamp(value, 0.0, 1.0);
            Invalidate();
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FilledColor { get; set; } = Color.FromArgb(45, 150, 145);

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color EmptyColor { get; set; } = Color.Black;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BorderColor { get; set; } = Color.FromArgb(0, 220, 220);

    public SegmentedProgressBar()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);
        BackColor = Color.Black;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        const int gap = 4;
        var segmentWidth = (Width - gap * (SegmentCount - 1)) / (float)SegmentCount;
        var filled = (int)Math.Floor(Progress * SegmentCount + 1e-9);

        for (var i = 0; i < SegmentCount; i++)
        {
            var rect = new RectangleF(i * (segmentWidth + gap), 0, segmentWidth, Height);
            var isFilled = i < filled;

            using (var brush = new SolidBrush(isFilled ? FilledColor : EmptyColor))
            {
                e.Graphics.FillRectangle(brush, rect);
            }

            using (var pen = new Pen(BorderColor, 2))
            {
                e.Graphics.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
            }
        }
    }
}
