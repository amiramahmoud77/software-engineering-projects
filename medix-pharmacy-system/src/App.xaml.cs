namespace Medix;
public partial class App : Application
{
    public static bool IsDark;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ApplyTheme(Cfg.Get("theme") == "dark");
    }
    public static void ApplyTheme(bool dark)
    {
        IsDark = dark;
        var m = Current.Resources.MergedDictionaries;
        var old = m.FirstOrDefault(d => d.Source != null && (d.Source.OriginalString.EndsWith("Light.xaml") || d.Source.OriginalString.EndsWith("Dark.xaml")));
        if (old != null) m.Remove(old);
        m.Add(new ResourceDictionary { Source = new Uri($"Themes/{(dark ? "Dark" : "Light")}.xaml", UriKind.Relative) });
        Cfg.Set("theme", dark ? "dark" : "light");
    }
}
