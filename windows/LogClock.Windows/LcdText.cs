using System.Windows;
using System.Windows.Media;
using LogClock.Core;

namespace LogClock.Windows;

/// <summary>Draws LCD digits, scaled to fit the height and width it is given.</summary>
public sealed class LcdText : FrameworkElement
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(LcdText),
        new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsMeasure
            | FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly Brush Lit = Ink(0xFF);
    private static readonly Brush Unlit = Ink(0x0F);

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    protected override Size MeasureOverride(Size available)
    {
        var width = SevenSegment.WidthOf(Text);
        var scale = Math.Min(available.Width / width, available.Height / SevenSegment.Height);
        if (double.IsInfinity(scale)) scale = 1;
        return new Size(width * scale, SevenSegment.Height * scale);
    }

    protected override void OnRender(DrawingContext context)
    {
        var width = SevenSegment.WidthOf(Text);
        var scale = Math.Min(ActualWidth / width, ActualHeight / SevenSegment.Height);
        var left = (ActualWidth - width * scale) / 2;
        var top = (ActualHeight - SevenSegment.Height * scale) / 2;

        foreach (var shape in SevenSegment.Shapes(Text))
        {
            var points = shape.Points.Select(p => new Point(left + p.X * scale, top + p.Y * scale)).ToList();
            var geometry = new StreamGeometry();
            using (var path = geometry.Open())
            {
                path.BeginFigure(points[0], isFilled: true, isClosed: true);
                path.PolyLineTo(points.Skip(1).ToList(), isStroked: false, isSmoothJoin: false);
            }

            geometry.Freeze();
            context.DrawGeometry(shape.IsLit ? Lit : Unlit, null, geometry);
        }
    }

    private static SolidColorBrush Ink(byte alpha)
    {
        var brush = new SolidColorBrush(Color.FromArgb(alpha, 0x17, 0x24, 0x17));
        brush.Freeze();
        return brush;
    }
}
