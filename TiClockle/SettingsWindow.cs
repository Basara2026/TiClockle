using System.IO;
using System.Windows;
using System.Windows.Controls;
namespace TiClockle;

public class SettingsWindow : Window
{
    readonly TabControl tabs = new() { Margin = new Thickness(8) };
    readonly Action apply;
    StackPanel target = new(); // 項目の追加先

    public SettingsWindow(Settings s, Action apply)
    {
        this.apply = apply;
        Title = "TiClockle 設定";
        Width = s.DialogWidth;
        Height = s.DialogHeight;
        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        // タイトルバーが画面内にある場合だけ、前回の位置を復元する
        if (s.DialogLeft is double l && s.DialogTop is double t && screen.Contains(new Point(l + Width / 2, t + 10)))
            (Left, Top) = (l, t);
        Closing += (_, _) =>
        {
            var b = RestoreBounds;
            if (b.IsEmpty) return;
            (s.DialogLeft, s.DialogTop, s.DialogWidth, s.DialogHeight) = (b.Left, b.Top, b.Width, b.Height);
        };
        // 右下にバージョンを表示し、残りの領域をタブにする
        var version = typeof(SettingsWindow).Assembly.GetName().Version!.ToString(3);
        var footer = new TextBlock
        {
            Text = "TiClockle Version " + version,
            FontFamily = SystemFonts.MessageFontFamily,
            FontSize = SystemFonts.MessageFontSize - 96.0 / 72, // 1pt 小さくする
            Foreground = System.Windows.Media.Brushes.Gray,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 0, 12, 8)
        };
        DockPanel.SetDock(footer, Dock.Bottom);
        var root = new DockPanel();
        root.Children.Add(footer);
        root.Children.Add(tabs);
        Content = root;

        var language = System.Windows.Markup.XmlLanguage.GetLanguage("ja-jp");
        var fonts = System.Windows.Media.Fonts.SystemFontFamilies
            .Select(f => new FontItem(f.FamilyNames.TryGetValue(language, out var name) ? name : f.Source, f.Source))
            .OrderBy(f => f.Name, StringComparer.CurrentCulture)
            .ToList();

        AddTab("時計本体");
        Slide("大きさ", 80, 800, s.Size, v => s.Size = v);
        Slide("全体の不透明度", 0.1, 1, s.Opacity, v => s.Opacity = v);
        Slide("文字盤の不透明度", 0, 1, s.FaceOpacity, v => s.FaceOpacity = v);
        Pick("文字盤の色", s.FaceColor, v => s.FaceColor = v);
        ImageRows("文字盤の画像", s.FaceImage, false);
        // 「枠を表示」の右に「針を縮小する」(枠を表示しないときだけ設定できる)
        var bezel = new CheckBox { Content = "枠を表示", IsChecked = s.ShowBezel };
        var shrink = new CheckBox { Content = "針を縮小する", IsChecked = s.ShrinkHands,
            IsEnabled = !s.ShowBezel, Margin = new Thickness(16, 0, 0, 0) };
        var frameRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        frameRow.Children.Add(bezel);
        frameRow.Children.Add(shrink);
        target.Children.Add(frameRow);
        Slide("針の大きさ", 0.5, 1, s.HandScale, v => s.HandScale = v);
        var scaleRow = (FrameworkElement)target.Children[^1];
        // 項目名の文字は無効でも色が変わらないため、行全体を薄くする
        scaleRow.IsEnabledChanged += (_, _) => scaleRow.Opacity = scaleRow.IsEnabled ? 1 : 0.4;
        bezel.Click += (_, _) =>
        {
            s.ShowBezel = bezel.IsChecked == true;
            shrink.IsEnabled = !s.ShowBezel;
            scaleRow.IsEnabled = !s.ShowBezel && s.ShrinkHands;
            apply();
        };
        shrink.Click += (_, _) =>
        {
            s.ShrinkHands = shrink.IsChecked == true;
            scaleRow.IsEnabled = !s.ShowBezel && s.ShrinkHands;
            apply();
        };
        scaleRow.IsEnabled = !s.ShowBezel && s.ShrinkHands;
        Check("目盛を表示", s.ShowTicks, v => s.ShowTicks = v);
        Pick("目盛の色", s.MarkColor, v => s.MarkColor = v);
        ImageRows("目盛の画像", s.TicksImage);
        DateSection("日付 1行目", s.Date1!, fonts);
        DateSection("日付 2行目", s.Date2!, fonts);

        AddTab("針・軸");
        Pick("短針・長針の色", s.HandColor, v => s.HandColor = v);
        Pick("秒針の色", s.SecondColor, v => s.SecondColor = v);
        Header("画像の指定");
        target.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap,
            Text = "正方形の透過PNG(12時の向き、中央が回転の中心)を指定してください。" });
        ImageRows("短針", s.HourImage);
        ImageRows("長針", s.MinuteImage);
        ImageRows("秒針", s.SecondImage);
        Header("中心の軸");
        var mode = new ComboBox { ItemsSource = new[] { "標準の描画", "画像", "表示しない" }, SelectedIndex = (int)s.Cap };
        mode.SelectionChanged += (_, _) => { s.Cap = (CapMode)mode.SelectedIndex; apply(); };
        Row("中心の軸", mode);
        ImageRows("軸の画像", s.CapImage);
        Pick("軸を塗る色", s.CapColor, v => s.CapColor = v);
    }

    // タブを追加して、以降の項目の追加先にする
    void AddTab(string header)
    {
        target = new StackPanel { Margin = new Thickness(8) };
        Grid.SetIsSharedSizeScope(target, true);
        tabs.Items.Add(new TabItem { Header = header, Content = new ScrollViewer
            { Content = target, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
    }

    void Header(string text) => target.Children.Add(new TextBlock
        { Text = text, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 20, 0, 0) });

    // 左に項目名、右に操作部品を置く。項目名の列幅はタブ内で共有する
    void Row(string label, FrameworkElement control)
    {
        var row = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, SharedSizeGroup = "Label" });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center });
        control.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(control, 1);
        row.Children.Add(control);
        target.Children.Add(row);
    }

    void Check(string text, bool value, Action<bool> set)
    {
        var box = new CheckBox { Content = text, IsChecked = value, Margin = new Thickness(0, 8, 0, 0) };
        box.Click += (_, _) => { set(box.IsChecked == true); apply(); };
        target.Children.Add(box);
    }

    void Slide(string label, double min, double max, double value, Action<double> set)
    {
        var slider = new Slider { Minimum = min, Maximum = max, Value = value };
        slider.ValueChanged += (_, e) => { set(e.NewValue); apply(); };
        Row(label, slider);
    }

    void Pick(string label, string value, Action<string> set)
    {
        var box = new ComboBox { IsEditable = true, Text = value, ToolTip = "#RRGGBB の形式でも入力できます",
            ItemsSource = new[] { "#FFFFFF", "#000000", "#202020", "#808080", "#E03030", "#2070E0", "#20A060", "#F0B020" } };
        Watch(box, set);
        Row(label, box);
    }

    void Watch(ComboBox box, Action<string> set) =>
        box.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent,
            new TextChangedEventHandler((_, _) => { set(box.Text); apply(); }));

    void ImageRows(string label, HandImage setting, bool withOpacity = true)
    {
        var name = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center };

        void Show()
        {
            name.Text = Path.GetFileName(setting.File) ?? "指定なし";
            name.ToolTip = setting.File;
        }

        void Set(string? file)
        {
            setting.File = file;
            Show();
            ClockFace.ClearImageCache();
            apply();
        }

        var select = new Button { Content = "選択...", Margin = new Thickness(8, 0, 0, 0) };
        select.Click += (_, _) =>
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "PNG 画像|*.png" };
            if (dialog.ShowDialog(this) != true) return;
            try
            {
                // 画像として読めることを確認して、元の場所のパスを保存する
                using (var stream = File.OpenRead(dialog.FileName))
                    System.Windows.Media.Imaging.BitmapDecoder.Create(stream,
                        System.Windows.Media.Imaging.BitmapCreateOptions.None,
                        System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
                Set(dialog.FileName);
            }
            catch (Exception ex) { MessageBox.Show(this, "画像を設定できません。\n" + ex.Message, "TiClockle"); }
        };
        var clear = new Button { Content = "解除", Margin = new Thickness(8, 0, 0, 0) };
        clear.Click += (_, _) => Set(null);

        // ボタンは右端に置き、残りの幅にファイル名を表示する
        var panel = new DockPanel();
        DockPanel.SetDock(clear, Dock.Right);
        DockPanel.SetDock(select, Dock.Right);
        panel.Children.Add(clear);
        panel.Children.Add(select);
        panel.Children.Add(name);
        Show();
        Row(label, panel);
        Check("設定の色で塗る", setting.Tint, v => setting.Tint = v);
        Slide("色の濃さ", 0, 1, setting.TintStrength, v => setting.TintStrength = v);
        if (withOpacity) Slide("画像の不透明度", 0.1, 1, setting.Opacity, v => setting.Opacity = v);
    }

    void DateSection(string title, DateLine line, List<FontItem> fonts)
    {
        // 見出しの右側に「表示する」を置く
        var show = new CheckBox { Content = "表示する", IsChecked = line.Show, Margin = new Thickness(16, 0, 0, 0) };
        show.Click += (_, _) => { line.Show = show.IsChecked == true; apply(); };
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 20, 0, 0) };
        head.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.Bold,
            VerticalAlignment = VerticalAlignment.Center });
        head.Children.Add(show);
        target.Children.Add(head);

        Check("文字に影を付ける", line.Shadow, v => line.Shadow = v);
        Check("月・曜日を英語で表示", line.English, v => line.English = v);

        var format = new ComboBox { IsEditable = true, Text = line.Format,
            ItemsSource = new[] { "M/d (ddd)", "MMM d (ddd)", "MMMM d, yyyy", "yyyy/MM/dd", "M月d日(dddd)", "yyyy年", "dddd", "MM.dd ddd" } };
        Watch(format, v => line.Format = v);
        Row("書式", format);

        var font = new ComboBox { ItemsSource = fonts, ItemTemplate = FontTemplate, ItemsPanel = FontPanel,
            SelectedValuePath = nameof(FontItem.Source), SelectedValue = line.Font };
        font.SelectionChanged += (_, _) =>
        {
            if (font.SelectedValue is string source) { line.Font = source; apply(); }
        };
        TextSearch.SetTextPath(font, nameof(FontItem.Name)); // キー入力で名前を検索
        Row("フォント", font);
        Pick("色", line.Color, v => line.Color = v);
        Slide("横位置", -0.6, 0.6, line.X, v => line.X = v);
        Slide("縦位置", -0.7, 0.7, line.Y, v => line.Y = v);
        Slide("文字サイズ", 0.07, 0.3, line.Size, v => line.Size = v);
        Slide("不透明度", 0, 1, line.Opacity, v => line.Opacity = v);
    }

    const string Xaml = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'";

    // 一覧の各項目を、そのフォントの書体で表示する
    static readonly DataTemplate FontTemplate = (DataTemplate)System.Windows.Markup.XamlReader.Parse(
        $"<DataTemplate {Xaml}><TextBlock Text='{{Binding Name}}' FontFamily='{{Binding Preview}}'/></DataTemplate>");

    // 表示される項目だけを作成して、一覧を軽くする
    static readonly ItemsPanelTemplate FontPanel = (ItemsPanelTemplate)System.Windows.Markup.XamlReader.Parse(
        $"<ItemsPanelTemplate {Xaml}><VirtualizingStackPanel/></ItemsPanelTemplate>");

    // record にはしないこと。record は Preview のキャッシュまで比較に含めるため、
    // 表示後にハッシュ値が変わり、ComboBox の選択が正しく動かなくなる
    sealed class FontItem(string name, string source)
    {
        public string Name { get; } = name;
        public string Source { get; } = source;

        System.Windows.Media.FontFamily? preview;

        // 記号フォントは名前が読めないため、標準のフォントで表示する
        public System.Windows.Media.FontFamily Preview => preview ??=
            new System.Windows.Media.Typeface(Source).TryGetGlyphTypeface(out var glyph) && glyph.Symbol
                ? SystemFonts.MessageFontFamily
                : new System.Windows.Media.FontFamily(Source);
    }
}
