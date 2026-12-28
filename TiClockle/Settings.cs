using System.IO;
using System.Text.Json;
namespace TiClockle;

public class Settings
{
    public double? Left { get; set; }
    public double? Top { get; set; }
    public double Size { get; set; } = 240;
    public bool Locked { get; set; }
    public bool Topmost { get; set; }
    public double Opacity { get; set; } = 1;
    public double FaceOpacity { get; set; } = 1;
    public double? DialogLeft { get; set; }
    public double? DialogTop { get; set; }
    public double DialogWidth { get; set; } = 420;
    public double DialogHeight { get; set; } = 640;
    public string FaceColor { get; set; } = "#151923";
    public string MarkColor { get; set; } = "#F4F5F8";
    public string HandColor { get; set; } = "#F4F5F8";
    public string SecondColor { get; set; } = "#FF453A";
    public DateLine? Date1 { get; set; }
    public DateLine? Date2 { get; set; }

    static string FilePath => Path.Combine(AppContext.BaseDirectory, "TiClockle.json");

    public static Settings Load()
    {
        Settings s;
        try { s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new(); }
        catch { s = new(); }
        // 日付の行がない場合(初回起動など)は初期値を入れる
        s.Date1 ??= new DateLine();
        s.Date2 ??= new DateLine { Format = "yyyy年", Y = 0.17 };
        return s;
    }

    public void Save()
    {
        try { File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true })); }
        catch (Exception ex) { System.Windows.MessageBox.Show("設定を保存できません。\n" + ex.Message, "TiClockle"); }
    }
}

public class DateLine
{
    public bool Show { get; set; } = true;
    public string Format { get; set; } = "M/d (ddd)";
    public string Font { get; set; } = "Yu Gothic UI";
    public string Color { get; set; } = "#C8CCD4";
    public double X { get; set; }
    public double Y { get; set; } = 0.35;
    public double Size { get; set; } = 0.13;
    public double Opacity { get; set; } = 1;
}
