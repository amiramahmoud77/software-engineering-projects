using Medix.Views;
namespace Medix;
public partial class MainWindow : Window
{
    static readonly Dictionary<string, string> Parent = new() { ["Categories"] = "Medicines", ["Stock"] = "Medicines", ["Returns"] = "Sales", ["Payments"] = "Reports" };
    readonly Dictionary<string, Button> btns = new(); object prev;
    public MainWindow()
    {
        InitializeComponent();
        lblName.Text = Session.FullName; lblRole.Text = Session.Role;
        var dock = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 16, 0, 14) };
        var logout = new Button { Style = (Style)FindResource("NavBtn"), Content = Item("⎋", "Logout"), Foreground = (Brush)new BrushConverter().ConvertFromString("#F28B82") };
        logout.Click += Logout_Click; DockPanel.SetDock(logout, Dock.Bottom); dock.Children.Add(logout);
        var top = new StackPanel(); DockPanel.SetDock(top, Dock.Top); dock.Children.Add(top);
        void Group(string name, params (string page, string icon)[] items)
        {
            top.Children.Add(new TextBlock { Text = name, Foreground = (Brush)new BrushConverter().ConvertFromString("#9FB3C8"), FontWeight = FontWeights.SemiBold, FontSize = 12, Margin = new Thickness(20, 6, 20, 8) });
            foreach (var (page, icon) in items)
            {
                if (!Perm.Can(page)) continue;
                var b = new Button { Style = (Style)FindResource("NavBtn"), Content = Item(icon, page), Tag = page };
                b.Click += (s, e) => Go(page); btns[page] = b; top.Children.Add(b);
            }
        }
        Group("MAIN MENU", ("Dashboard", "▦"), ("Medicines", "💊"), ("Sales", "🛒"), ("Purchases", "📦"), ("Suppliers", "🚚"), ("Customers", "👥"));
        top.Children.Add(new Border { Height = 1, Background = (Brush)new BrushConverter().ConvertFromString("#2B4660"), Margin = new Thickness(16, 12, 16, 12) });
        Group("MANAGEMENT", ("Reports", "📊"), ("Settings", "⚙"));
        side.Child = dock; Nav.Goto = Go; Nav.Open = ui => { prev = Host.Content; Host.Content = ui; };
        Nav.Back = () => { Host.Content = prev; (prev as IReload)?.Reload(); }; Go("Dashboard");
    }
    static StackPanel Item(string icon, string text)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        sp.Children.Add(new TextBlock { Text = icon, Width = 30, FontSize = 16 }); sp.Children.Add(new TextBlock { Text = text, FontSize = 15 }); return sp;
    }
    void Go(string page)
    {
        if (!Perm.Can(page)) { MessageBox.Show("You don't have permission to open this page.", "MEDIX"); return; }
        var hi = Parent.TryGetValue(page, out var p) ? p : page;
        foreach (var kv in btns) { if (kv.Key == hi) kv.Value.Res(Control.BackgroundProperty, "Primary"); else kv.Value.Background = Brushes.Transparent; }
        try { Host.Content = Pages.Create(page); } catch (Exception ex) { Ui.Err(ex); }
    }
    void Theme_Click(object s, RoutedEventArgs e) => App.ApplyTheme(!App.IsDark);
    void Logout_Click(object s, RoutedEventArgs e) { var l = new LoginWindow(); Application.Current.MainWindow = l; l.Show(); Close(); }
}
