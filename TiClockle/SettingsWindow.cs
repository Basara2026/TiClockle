using System.Windows;
using System.Windows.Controls;
namespace TiClockle;

public class SettingsWindow : Window
{
    readonly StackPanel panel = new() { Margin = new Thickness(16) };
    readonly Action apply;
    StackPanel target; // 項目の追加先

    public SettingsWindow(Settings s, Action apply)
    {
        this.apply = apply;
        target = panel;
        Title = "TiClockle 設定";
        Grid.SetIsSharedSizeScope(panel, true);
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
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

        Slide("大きさ", 80, 800, s.Size, v => s.Size = v);
        Slide("全体の不透明度", 0.1, 1, s.Opacity, v => s.Opacity = v);
        Slide("盤面の不透明度", 0, 1, s.FaceOpacity, v => s.FaceOpacity = v);
        Pick("盤面の色", s.FaceColor, v => s.FaceColor = v);
        Pick("目盛の色", s.MarkColor, v => s.MarkColor = v);
        Pick("時針・分針の色", s.HandColor, v => s.HandColor = v);
        Pick("秒針の色", s.SecondColor, v => s.SecondColor = v);

        var language = System.Windows.Markup.XmlLanguage.GetLanguage("ja-jp");
        var fonts = System.Windows.Media.Fonts.SystemFontFamilies
            .Select(f => new FontItem(f.FamilyNames.TryGetValue(language, out var name) ? name : f.Source, f.Source))
            .OrderBy(f => f.Name, StringComparer.CurrentCulture)
            .ToList();
        DateSection("日付 1行目", s.Date1!, fonts);
        DateSection("日付 2行目", s.Date2!, fonts);
    }

    void DateSection(string title, DateLine line, List<FontItem> fonts)
    {
        var parent = target;
        target = new StackPanel();
        parent.Children.Add(new Expander { Header = title, Content = target, IsExpanded = true,
            HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 12, 0, 0) });

        var show = new CheckBox { Content = "表示する", IsChecked = line.Show };
        show.Click += (_, _) => { line.Show = show.IsChecked == true; apply(); };
        target.Children.Add(show);

        var format = new ComboBox { IsEditable = true, Text = line.Format,
            ItemsSource = new[] { "M/d (ddd)", "yyyy/MM/dd", "M月d日(dddd)", "yyyy年", "dddd", "MM.dd ddd" } };
        Watch(format, v => line.Format = v);
        Row("書式", format);

        var font = new ComboBox { ItemsSource = fonts, DisplayMemberPath = nameof(FontItem.Name),
            SelectedValuePath = nameof(FontItem.Source), SelectedValue = line.Font };
        font.SelectionChanged += (_, _) =>
        {
            if (font.SelectedValue is string source) { line.Font = source; apply(); }
        };
        Row("フォント", font);
        Pick("色", line.Color, v => line.Color = v);
        Slide("横位置", -0.6, 0.6, line.X, v => line.X = v);
        Slide("縦位置", -0.7, 0.7, line.Y, v => line.Y = v);
        Slide("文字サイズ", 0.07, 0.3, line.Size, v => line.Size = v);
        Slide("不透明度", 0, 1, line.Opacity, v => line.Opacity = v);
        target = parent;
    }

    record FontItem(string Name, string Source);

    void Row(string label, UIElement control)
    {
        target.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 10, 0, 4) });
        target.Children.Add(control);
    }

    void Slide(string label, double min, double max, double value, Action<double> set)
    {
        var slider = new Slider { Minimum = min, Maximum = max, Value = value };
        slider.ValueChanged += (_, e) => { set(e.NewValue); apply(); };
        slider.VerticalAlignment = VerticalAlignment.Center;
        // 項目名の列は一番長い文字列に合わせ、全スライダーで幅を共有する
        var row = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, SharedSizeGroup = "Label" });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(slider, 1);
        row.Children.Add(slider);
        target.Children.Add(row);
    }

    void Pick(string label, string value, Action<string> set)
    {
        var box = new ComboBox { IsEditable = true, Text = value,
            ItemsSource = new[] { "#FFFFFF", "#000000", "#202020", "#808080", "#E03030", "#2070E0", "#20A060", "#F0B020" } };
        Watch(box, set);
        Row(label + "(#RRGGBB)", box);
    }

    void Watch(ComboBox box, Action<string> set) =>
        box.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent,
            new TextChangedEventHandler((_, _) => { set(box.Text); apply(); }));
}
