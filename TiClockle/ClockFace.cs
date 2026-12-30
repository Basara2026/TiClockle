using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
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
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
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
        // 枠を表示しない場合は、内側(半径475)を外周いっぱいに拡大する
        if (!S.ShowBezel) dc.PushTransform(new ScaleTransform(508.0 / 475, 508.0 / 475, 512, 512));
        var faceImage = Load(S.FaceImage.File);
        if (faceImage != null)
            DrawImage(dc, faceImage, 0, S.FaceImage, Paint(S.FaceColor), null, S.FaceOpacity);
        else dc.DrawEllipse(fill, null, o, 475, 475);
        if (S.ShowBezel)
        {
            dc.DrawGeometry(Metal("#D6DADF", "#62666F", "#AEB2BA"), null, Ring(o, 508, 487));
            dc.DrawGeometry(Metal("#474B54", "#656973", "#8A8E97"), null, Ring(o, 487, 475));
        }

        var mark = Paint(S.MarkColor);
        var minor = Paint(S.MarkColor, 0.5);
        var ticksImage = Load(S.TicksImage.File);
        if (!S.ShowTicks) { } // 目盛を表示しない
        else if (ticksImage != null)
            DrawImage(dc, ticksImage, 0, S.TicksImage, mark, null, S.TicksImage.Opacity);
        else
        {
            for (int i = 0; i < 60; i++)
            {
                if (i % 5 == 0) Line(dc, mark, o, i * 6, 393, 448, 20, PenLineCap.Flat);
                else Line(dc, minor, o, i * 6, 427, 447, 5, PenLineCap.Flat);
            }
        }

        var now = DateTime.Now;
        foreach (var line in new[] { S.Date1, S.Date2 })
            if (line is { Show: true }) DrawDate(dc, o, 475, now, line);

        double h = (now.Hour % 12 + now.Minute / 60.0) * 30;
        double m = (now.Minute + now.Second / 60.0) * 6;
        double s = now.Second * 6;
        // 針を縮小する場合は、針と軸の倍率だけを差し替える
        if (!S.ShowBezel && S.ShrinkHands)
        {
            dc.Pop();
            double k = 508.0 / 475 * S.HandScale;
            dc.PushTransform(new ScaleTransform(k, k, 512, 512));
        }
        var hand = Paint(S.HandColor);
        var second = Paint(S.SecondColor);
        var shadow = Paint("#000000", 0.35);
        var so = new Point(o.X + 7, o.Y + 10);
        var hourImage = Load(S.HourImage.File);
        var minuteImage = Load(S.MinuteImage.File);
        var secondImage = Load(S.SecondImage.File);
        var capImage = S.Cap == CapMode.Image ? Load(S.CapImage.File) : null;
        // 軸に画像を指定して読み込めない場合は、標準の描画にする
        bool standardCap = S.Cap == CapMode.Standard || (S.Cap == CapMode.Image && capImage == null);

        if (hourImage != null) DrawImage(dc, hourImage, h, S.HourImage, hand, shadow, S.HourImage.Opacity);
        else
        {
            Line(dc, shadow, so, h, -58, 255, 34);
            Line(dc, hand, o, h, -58, 255, 34);
        }
        if (minuteImage != null) DrawImage(dc, minuteImage, m, S.MinuteImage, hand, shadow, S.MinuteImage.Opacity);
        else
        {
            Line(dc, shadow, so, m, -70, 385, 24);
            Line(dc, hand, o, m, -70, 385, 24);
        }
        if (standardCap) dc.DrawEllipse(hand, null, o, 34, 34);
        if (secondImage != null) DrawImage(dc, secondImage, s, S.SecondImage, second, shadow, S.SecondImage.Opacity);
        else
        {
            Line(dc, shadow, so, s, -104, 405, 7);
            Line(dc, second, o, s, -104, 405, 7);
            Line(dc, second, o, s, -104, -50, 21);
        }
        if (standardCap)
        {
            dc.DrawEllipse(second, null, o, 23, 23);
            dc.DrawEllipse(Paint("#151923"), null, o, 8, 8);
        }
        else if (capImage != null)
            DrawImage(dc, capImage, 0, S.CapImage, Paint(S.CapColor), shadow, S.CapImage.Opacity);
        if (!S.ShowBezel) dc.Pop();
        dc.Pop();
    }

    static readonly Dictionary<string, BitmapImage?> images = new();

    public static void ClearImageCache() => images.Clear();

    static BitmapImage? Load(string? file)
    {
        if (string.IsNullOrEmpty(file)) return null;
        if (images.TryGetValue(file, out var cached)) return cached;
        BitmapImage? image = null;
        try
        {
            image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad; // ファイルをロックしない
            image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            image.UriSource = new Uri(file, UriKind.Absolute);
            image.EndInit();
            image.Freeze();
        }
        catch { image = null; }
        return images[file] = image;
    }

    // 画像全体を盤面の内側の直径(950)に合わせ、中央を軸にして回転する
    static void DrawImage(DrawingContext dc, BitmapImage image, double deg, HandImage setting, Brush color, Brush? shadow, double opacity)
    {
        double scale = 950.0 / Math.Max(image.PixelWidth, image.PixelHeight);
        double w = image.PixelWidth * scale, h = image.PixelHeight * scale;
        var rect = new Rect(512 - w / 2, 512 - h / 2, w, h);
        var mask = new ImageBrush(image);

        void Paste(Brush brush)
        {
            dc.PushOpacityMask(mask); // 画像の形に切り抜いて塗る
            dc.DrawRectangle(brush, null, rect);
            dc.Pop();
        }

        void Draw(double dx, double dy, bool isShadow)
        {
            dc.PushTransform(new TranslateTransform(dx, dy));
            dc.PushTransform(new RotateTransform(deg, 512, 512));
            dc.PushOpacity(opacity);
            if (isShadow) Paste(shadow!);
            else
            {
                dc.DrawImage(image, rect);
                if (setting.Tint)
                {
                    // 元の画像の上に色を重ねる
                    dc.PushOpacity(setting.TintStrength);
                    Paste(color);
                    dc.Pop();
                }
            }
            dc.Pop();
            dc.Pop();
            dc.Pop();
        }

        if (shadow != null) Draw(7, 10, true);
        Draw(0, 0, false);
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
        try { text = now.ToString(line.Format, CultureInfo.GetCultureInfo(line.English ? "en-US" : "ja-JP")); }
        catch (FormatException) { text = "書式エラー"; }

        FormattedText Create(Brush brush) => new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface(line.Font), Math.Max(1, r * line.Size), brush,
            VisualTreeHelper.GetDpi(this).PixelsPerDip) { TextAlignment = TextAlignment.Center };

        var ft = Create(Paint(line.Color, line.Opacity));
        var position = new Point(o.X + r * line.X, o.Y + r * line.Y - ft.Height / 2);
        // 影は針の影(右へ7、下へ10)と同じ向き。文字は細いので距離は短くする
        if (line.Shadow)
            dc.DrawText(Create(Paint("#000000", 0.5 * line.Opacity)), new Point(position.X + 4.2, position.Y + 6));
        dc.DrawText(ft, position);
    }
}
