using System.Globalization;
using System.Windows;
using System.Windows.Media;
namespace TiClockle;

public class ClockFace : FrameworkElement
{
    public Settings S { get; set; } = new();

    static Color Parse(string color)
    {
        try { return (Color)ColorConverter.ConvertFromString(color); }
        catch { return Colors.Gray; }
    }

    static Brush Paint(string color, double opacity = 1) => new SolidColorBrush(Parse(color)) { Opacity = opacity };

    static Color Mix(Color a, Color b, double t) => Color.FromArgb(a.A,
        (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));

    static Brush Metal(string c1, string c2, string c3) => new LinearGradientBrush(new GradientStopCollection
    {
        new(Parse(c1), 0), new(Parse(c2), 0.6), new(Parse(c3), 1)
    }, new Point(0, 0), new Point(1, 1));

    // リング形状(盤面を透過してもベゼルの色が透けないようにする)
    static Geometry Ring(Point o, double outer, double inner) => new CombinedGeometry(GeometryCombineMode.Exclude,
        new EllipseGeometry(o, outer, outer), new EllipseGeometry(o, inner, inner));

    protected override void OnRender(DrawingContext dc)
    {
        // 元画像(1024x1024)の座標で描いて、表示サイズに拡大縮小する
        double size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0) return;
        dc.PushTransform(new ScaleTransform(size / 1024, size / 1024));
        var o = new Point(512, 512);

        var face = Parse(S.FaceColor);
        var fill = new RadialGradientBrush
        {
            Center = new Point(0.5, 0.32), GradientOrigin = new Point(0.5, 0.32),
            RadiusX = 0.7, RadiusY = 0.7, Opacity = S.FaceOpacity
        };
        fill.GradientStops.Add(new(Mix(face, Colors.White, 0.07), 0));
        fill.GradientStops.Add(new(Mix(face, Colors.Black, 0.25), 0.55));
        fill.GradientStops.Add(new(Mix(face, Colors.Black, 0.75), 1));

        dc.DrawEllipse(Paint("#01000000"), null, o, 508, 508);
        dc.DrawEllipse(fill, null, o, 475, 475);
        dc.DrawGeometry(Metal("#D6DADF", "#62666F", "#AEB2BA"), null, Ring(o, 508, 487));
        dc.DrawGeometry(Metal("#474B54", "#656973", "#8A8E97"), null, Ring(o, 487, 475));

        var mark = Paint(S.MarkColor);
        var minor = Paint(S.MarkColor, 0.5);
        for (int i = 0; i < 60; i++)
        {
            if (i % 5 == 0) Line(dc, mark, o, i * 6, 393, 448, 20, PenLineCap.Flat);
            else Line(dc, minor, o, i * 6, 427, 447, 5, PenLineCap.Flat);
        }

        var now = DateTime.Now;
        foreach (var line in new[] { S.Date1, S.Date2 })
            if (line is { Show: true }) DrawDate(dc, o, 475, now, line);

        double h = (now.Hour % 12 + now.Minute / 60.0) * 30;
        double m = (now.Minute + now.Second / 60.0) * 6;
        double s = now.Second * 6;
        var hand = Paint(S.HandColor);
        var second = Paint(S.SecondColor);
        var shadow = Paint("#000000", 0.35);
        var so = new Point(o.X + 7, o.Y + 10);

        Line(dc, shadow, so, h, -58, 255, 34);
        Line(dc, hand, o, h, -58, 255, 34);
        Line(dc, shadow, so, m, -70, 385, 24);
        Line(dc, hand, o, m, -70, 385, 24);
        dc.DrawEllipse(hand, null, o, 34, 34);
        Line(dc, shadow, so, s, -104, 405, 7);
        Line(dc, second, o, s, -104, 405, 7);
        Line(dc, second, o, s, -104, -50, 21);
        dc.DrawEllipse(second, null, o, 23, 23);
        dc.DrawEllipse(Paint("#151923"), null, o, 8, 8);
        dc.Pop();
    }

    static void Line(DrawingContext dc, Brush b, Point o, double deg, double from, double to, double width,
        PenLineCap cap = PenLineCap.Round)
    {
        double a = deg * Math.PI / 180, x = Math.Sin(a), y = -Math.Cos(a);
        var pen = new Pen(b, width) { StartLineCap = cap, EndLineCap = cap };
        dc.DrawLine(pen, new Point(o.X + x * from, o.Y + y * from), new Point(o.X + x * to, o.Y + y * to));
    }

    void DrawDate(DrawingContext dc, Point o, double r, DateTime now, DateLine line)
    {
        string text;
        try { text = now.ToString(line.Format, CultureInfo.GetCultureInfo("ja-JP")); }
        catch (FormatException) { text = "書式エラー"; }

        var ft = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface(line.Font), Math.Max(1, r * line.Size), Paint(line.Color, line.Opacity),
            VisualTreeHelper.GetDpi(this).PixelsPerDip) { TextAlignment = TextAlignment.Center };
        dc.DrawText(ft, new Point(o.X + r * line.X, o.Y + r * line.Y - ft.Height / 2));
    }
}
