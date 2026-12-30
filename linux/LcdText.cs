using LogClock.Core;

namespace LogClock.Linux;

/// <summary>Draws LCD digits, as large as fit.</summary>
internal sealed class LcdText : Gtk.DrawingArea
{
    private readonly int _height;
    private string _text = "";
    private double _opacity = 1;

    public LcdText(int height) => _height = height;

    public string Text
    {
        set
        {
            if (_text == value) return;
            var isResized = _text.Length != value.Length;
            _text = value;
            if (isResized) QueueResize();
            QueueDraw();
        }
    }

    public double InkOpacity
    {
        set
        {
            if (_opacity == value) return;
            _opacity = value;
            QueueDraw();
        }
    }

    private int NaturalWidth => (int)Math.Ceiling(SevenSegment.WidthOf(_text) * _height / SevenSegment.Height);

    protected override void OnGetPreferredWidth(out int minimum, out int natural) => minimum = natural = NaturalWidth;

    protected override void OnGetPreferredHeight(out int minimum, out int natural) => minimum = natural = _height;

    protected override bool OnDrawn(Cairo.Context context)
    {
        var width = SevenSegment.WidthOf(_text);
        var scale = Math.Min(AllocatedWidth / width, AllocatedHeight / SevenSegment.Height);
        context.Translate((AllocatedWidth - width * scale) / 2, (AllocatedHeight - SevenSegment.Height * scale) / 2);
        context.Scale(scale, scale);

        foreach (var shape in SevenSegment.Shapes(_text))
        {
            context.SetSourceRGBA(0.09, 0.14, 0.09, (shape.IsLit ? 1 : 0.06) * _opacity);
            context.MoveTo(shape.Points[0].X, shape.Points[0].Y);
            foreach (var (x, y) in shape.Points.Skip(1)) context.LineTo(x, y);
            context.ClosePath();
            context.Fill();
        }

        return true;
    }
}
