using System.Globalization;
using System.Text;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
namespace Medix;

public static class Ui
{
    public static void Res(this FrameworkElement e, DependencyProperty p, string key) => e.SetResourceReference(p, key);
    public static TextBlock Label(string t) { var l = new TextBlock { Text = t, Margin = new Thickness(0, 10, 0, 3) }; l.Res(TextBlock.ForegroundProperty, "TextMuted"); return l; }
    public static TextBlock Title(string t) { var l = new TextBlock { Text = t, FontSize = 26, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) }; l.Res(TextBlock.ForegroundProperty, "TextMain"); return l; }
    public static TextBlock Heading(string t) { var l = new TextBlock { Text = t, FontSize = 17, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) }; l.Res(TextBlock.ForegroundProperty, "TextMain"); return l; }
    public static Button Btn(string t, RoutedEventHandler click, bool primary = true)
    {
        var b = new Button { Content = t, Margin = new Thickness(0, 0, 8, 0), MinWidth = 90 };
        if (!primary) { b.Res(Control.BackgroundProperty, "InputBg"); b.Res(Control.ForegroundProperty, "TextMain"); }
        b.Click += click; return b;
    }
    public static Border Card(UIElement child, double pad = 18)
    {
        var b = new Border { CornerRadius = new CornerRadius(16), Padding = new Thickness(pad), Margin = new Thickness(0, 0, 0, 12), Child = child };
        b.Res(Border.BackgroundProperty, "CardBg"); return b;
    }
    static Brush Hex(string h) => (Brush)new BrushConverter().ConvertFromString(h);
    static (string icon, string hex) IconFor(string l)
    {
        l = l.ToLower();
        if (l.Contains("expired") || l.Contains("out of")) return ("⏰", "#D9534F");
        if (l.Contains("low") || l.Contains("near")) return ("⚠", "#D9822B");
        if (l.Contains("customer") || l.Contains("supplier")) return ("👥", "#8B5CF6");
        if (l.Contains("medicine") || l.Contains("product") || l.Contains("categor")) return ("💊", "#12A084");
        if (l.Contains("invoice") || l.Contains("return") || l.Contains("purchases") || l.Contains("refund")) return ("🧾", "#12A084");
        if (l.Contains("today")) return ("📅", "#12A084");
        if (l.Contains("available")) return ("✔", "#12A084");
        return ("💰", "#3B82C4");
    }
    public static Border Stat(string label, string value, string color = "TextMain")
    {
        var (ic, hex) = IconFor(label);
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = ic, FontSize = 18, Foreground = Hex(hex) });
        var l = new TextBlock { Text = label, Margin = new Thickness(0, 4, 0, 0) }; l.Res(TextBlock.ForegroundProperty, "TextMuted");
        var v = new TextBlock { Text = value, FontSize = 26, FontWeight = FontWeights.Bold }; v.Res(TextBlock.ForegroundProperty, color);
        sp.Children.Add(l); sp.Children.Add(v);
        var b = new Border { CornerRadius = new CornerRadius(16), Padding = new Thickness(18), Margin = new Thickness(6), Child = sp };
        b.Res(Border.BackgroundProperty, "CardBg"); return b;
    }
    static string Fmt(object o) => o is decimal d ? d.ToString(d == Math.Floor(d) ? "N0" : "N2") : o is int i ? i.ToString("N0") : Convert.ToString(o);
    public static void FillStats(Panel p, IEnumerable<(string label, string sql, string suffix, string color)> stats)
    {
        p.Children.Clear();
        foreach (var s in stats)
        {
            string v; try { v = Fmt(Db.Scalar(s.sql)) + s.suffix; } catch { v = "-"; }
            p.Children.Add(Stat(s.label, v, s.color));
        }
    }
    public static DataGrid Tbl(DataTable dt, double maxH = 0) { var g = new DataGrid { ItemsSource = dt.DefaultView }; Setup(g, "", false, null); return g; }

    public static Grid WithHint(TextBox tb, string hint)
    {
        var g = new Grid(); g.Children.Add(tb);
        var h = new TextBlock { Text = hint, IsHitTestVisible = false, Margin = new Thickness(10, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        h.Res(TextBlock.ForegroundProperty, "TextMuted"); g.Children.Add(h);
        void Upd() => h.Visibility = tb.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        tb.TextChanged += (s, e) => Upd(); Upd(); return g;
    }
    public static Border PageHeader(string title, string subtitle, params UIElement[] extra)
    {
        var sp = new StackPanel();
        var t = new TextBlock { Text = title, FontSize = 28, FontWeight = FontWeights.Bold }; t.Res(TextBlock.ForegroundProperty, "TextMain");
        var s = new TextBlock { Text = subtitle, Margin = new Thickness(0, 4, 0, 12) }; s.Res(TextBlock.ForegroundProperty, "TextMuted");
        sp.Children.Add(t); sp.Children.Add(s); foreach (var e in extra) sp.Children.Add(e);
        return Card(sp);
    }
    public static Button BigBtn(string t, RoutedEventHandler click)
    {
        var b = new Button { Content = t, Padding = new Thickness(0, 14, 0, 14), FontSize = 15, Margin = new Thickness(0, 10, 0, 0) };
        b.Click += click; return b;
    }
    public static Button CancelBtn(RoutedEventHandler click)
    {
        var b = BigBtn("Cancel", click); b.Res(Control.BackgroundProperty, "InputBg"); b.Res(Control.ForegroundProperty, "TextMain"); return b;
    }
    public static Border Section(string title, params UIElement[] kids)
    {
        var sp = new StackPanel(); sp.Children.Add(Heading(title)); foreach (var k in kids) sp.Children.Add(k); return Card(sp);
    }
    public static Grid KV(string k, string v, out TextBlock val)
    {
        var g = new Grid { Margin = new Thickness(0, 4, 0, 4) };
        g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition());
        var a = new TextBlock { Text = k }; a.Res(TextBlock.ForegroundProperty, "TextMuted");
        val = new TextBlock { Text = v, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right }; val.Res(TextBlock.ForegroundProperty, "TextMain");
        Grid.SetColumn(val, 1); g.Children.Add(a); g.Children.Add(val); return g;
    }
    public static DateTime ParseDate(string t) =>
        DateTime.ParseExact(t.Trim(), new[] { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "dd / MM / yyyy", "dd-MM-yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None);

    public static void FillBars(StackPanel bars)
    {
        bars.Children.Clear();
        try
        {
            var t = Db.Query("SELECT CAST(SaleDate AS date) AS D, SUM(NetAmount) AS S FROM Sales WHERE SaleDate>=DATEADD(day,-6,CAST(GETDATE() AS date)) GROUP BY CAST(SaleDate AS date)");
            var map = t.Rows.Cast<DataRow>().ToDictionary(r => ((DateTime)r["D"]).Date, r => (decimal)r["S"]);
            var max = map.Count == 0 ? 1 : Math.Max(1, map.Values.Max());
            for (int i = 6; i >= 0; i--)
            {
                var day = DateTime.Today.AddDays(-i); map.TryGetValue(day, out var v);
                var col = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 14, 0), Width = 70 };
                var amt = new TextBlock { Text = v.ToString("N0"), HorizontalAlignment = HorizontalAlignment.Center, FontSize = 11 }; amt.Res(TextBlock.ForegroundProperty, "TextMuted");
                var bar = new Border { Height = Math.Max(4, (double)(v / max) * 110), CornerRadius = new CornerRadius(8) }; bar.Res(Border.BackgroundProperty, "Primary");
                var lbl = new TextBlock { Text = day.ToString("ddd"), HorizontalAlignment = HorizontalAlignment.Center }; lbl.Res(TextBlock.ForegroundProperty, "TextMuted");
                col.Children.Add(amt); col.Children.Add(bar); col.Children.Add(lbl); bars.Children.Add(col);
            }
        }
        catch { }
    }

    static DataGridTemplateColumn ChipCol(string header, string path)
    {
        var conv = new ChipConv();
        var b = new FrameworkElementFactory(typeof(Border));
        b.SetValue(Border.CornerRadiusProperty, new CornerRadius(12)); b.SetValue(Border.PaddingProperty, new Thickness(10, 3, 10, 3));
        b.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        b.SetBinding(Border.BackgroundProperty, new Binding(path) { Converter = conv, ConverterParameter = "bg" });
        var t = new FrameworkElementFactory(typeof(TextBlock));
        t.SetBinding(TextBlock.TextProperty, new Binding(path));
        t.SetBinding(TextBlock.ForegroundProperty, new Binding(path) { Converter = conv, ConverterParameter = "fg" });
        t.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
        b.AppendChild(t);
        return new DataGridTemplateColumn { Header = header, CellTemplate = new DataTemplate { VisualTree = b } };
    }
    static DataGridTemplateColumn ActionsCol(string pk, Action<string, int> act, bool edit, bool del, bool view)
    {
        var sp = new FrameworkElementFactory(typeof(StackPanel)); sp.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        void B(string glyph, string kind, string hex)
        {
            var b = new FrameworkElementFactory(typeof(Button));
            b.SetValue(ContentControl.ContentProperty, glyph); b.SetValue(Control.BackgroundProperty, Brushes.Transparent);
            b.SetValue(Control.ForegroundProperty, Hex(hex)); b.SetValue(Control.PaddingProperty, new Thickness(6, 2, 6, 2)); b.SetValue(Control.FontSizeProperty, 16.0);
            b.AddHandler(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, new RoutedEventHandler((s, e) =>
            { if (((FrameworkElement)s).DataContext is DataRowView r) act(kind, Convert.ToInt32(r[pk])); }));
            sp.AppendChild(b);
        }
        if (del) B("🗑", "delete", "#D9534F"); if (edit) B("✎", "edit", "#3B82C4"); if (view) B("👁", "view", "#12A084");
        return new DataGridTemplateColumn { Header = "ACTIONS", Width = 130, CellTemplate = new DataTemplate { VisualTree = sp } };
    }
    public static void Setup(DataGrid g, string pk, bool qtyChip, Action<string, int> act, bool edit = true, bool del = true, bool view = true)
    {
        g.AutoGeneratingColumn += (s, e) =>
        {
            var n = e.PropertyName;
            if (n == pk) { e.Cancel = true; return; }
            if (n == "Status" || n == "Payment" || (qtyChip && n == "Qty")) { e.Column = ChipCol(n.ToUpper(), "[" + n + "]"); return; }
            e.Column.Header = n.ToUpper();
        };
        if (act != null)
            g.AutoGeneratedColumns += (s, e) =>
            {
                var old = g.Columns.FirstOrDefault(c => Equals(c.Header, "ACTIONS")); if (old != null) g.Columns.Remove(old);
                g.Columns.Add(ActionsCol(pk, act, edit, del, view));
            };
        g.PreviewMouseWheel += (s, e) =>
        {
            if (e.Handled || g.Parent is not UIElement par) return;
            e.Handled = true;
            par.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = UIElement.MouseWheelEvent, Source = s });
        };
    }
    public static Window Dialog(string title, double w, double h)
    {
        var d = new Window { Title = title, Width = w, Height = h, WindowStartupLocation = WindowStartupLocation.CenterOwner, FlowDirection = FlowDirection.RightToLeft };
        if (Application.Current.MainWindow != null && Application.Current.MainWindow.IsLoaded) d.Owner = Application.Current.MainWindow;
        d.Res(Window.BackgroundProperty, "AppBg"); d.Res(Window.ForegroundProperty, "TextMain"); return d;
    }
    public static void Err(Exception ex) => MessageBox.Show(ex.Message, "MEDIX", MessageBoxButton.OK, MessageBoxImage.Warning);
}

public static class Csv
{
    public static void Save(string name, DataTable dt)
    {
        var f = new Microsoft.Win32.SaveFileDialog { FileName = name + ".csv", Filter = "CSV|*.csv" };
        if (f.ShowDialog() != true) return;
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", dt.Columns.Cast<DataColumn>().Select(c => Q(c.ColumnName))));
        foreach (DataRow r in dt.Rows) sb.AppendLine(string.Join(",", r.ItemArray.Select(v => Q(Convert.ToString(v)))));
        File.WriteAllText(f.FileName, sb.ToString(), new UTF8Encoding(true));
        MessageBox.Show("Saved: " + f.FileName, "MEDIX");
    }
    static string Q(string s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
}

public static class DocPrinter
{
    public static void Show(string title, string[] info, DataTable items, string[] totals)
    {
        FlowDocument Build()
        {
            var d = new FlowDocument { FlowDirection = FlowDirection.LeftToRight, FontFamily = new FontFamily("Segoe UI"), FontSize = 13, PagePadding = new Thickness(40), Foreground = Brushes.Black, Background = Brushes.White };
            d.Blocks.Add(new Paragraph(new Run(Cfg.Get("pharmacy", "MEDIX Pharmacy"))) { FontSize = 22, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center });
            d.Blocks.Add(new Paragraph(new Run((Cfg.Get("address") + "  " + Cfg.Get("phone")).Trim())) { TextAlignment = TextAlignment.Center });
            d.Blocks.Add(new Paragraph(new Run(title)) { FontSize = 16, FontWeight = FontWeights.Bold });
            foreach (var l in info) d.Blocks.Add(new Paragraph(new Run(l)) { Margin = new Thickness(0, 0, 0, 2) });
            var t = new Table { CellSpacing = 0, Margin = new Thickness(0, 12, 0, 12) };
            foreach (DataColumn c in items.Columns) t.Columns.Add(new TableColumn());
            var g = new TableRowGroup(); t.RowGroups.Add(g);
            var hr = new TableRow { FontWeight = FontWeights.Bold, Background = Brushes.LightGray };
            foreach (DataColumn c in items.Columns) hr.Cells.Add(new TableCell(new Paragraph(new Run(c.ColumnName))));
            g.Rows.Add(hr);
            foreach (DataRow r in items.Rows)
            {
                var tr = new TableRow();
                foreach (var v in r.ItemArray) tr.Cells.Add(new TableCell(new Paragraph(new Run(v is decimal m ? m.ToString("N2") : Convert.ToString(v)))));
                g.Rows.Add(tr);
            }
            d.Blocks.Add(t);
            foreach (var l in totals) d.Blocks.Add(new Paragraph(new Run(l)) { FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Right, Margin = new Thickness(0, 0, 0, 2) });
            return d;
        }
        var w = Ui.Dialog(title, 760, 780);
        var dock = new DockPanel();
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12), HorizontalAlignment = HorizontalAlignment.Center };
        bar.Children.Add(Ui.Btn("Print", (s, e) =>
        {
            var pd = new PrintDialog();
            if (pd.ShowDialog() == true)
            {
                var doc = Build(); doc.PageWidth = pd.PrintableAreaWidth; doc.PageHeight = pd.PrintableAreaHeight;
                pd.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator, title);
            }
        }));
        bar.Children.Add(Ui.Btn("Close", (s, e) => w.Close(), false));
        DockPanel.SetDock(bar, Dock.Bottom); dock.Children.Add(bar);
        dock.Children.Add(new FlowDocumentScrollViewer { Document = Build(), Background = Brushes.White, FlowDirection = FlowDirection.LeftToRight });
        w.Content = dock; w.ShowDialog();
    }
}

public class ChipConv : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        var x = (v?.ToString() ?? "").Trim().ToLower(); string bg, fg;
        if (int.TryParse(x, out var n)) { if (n <= 0) (bg, fg) = ("#FDE0E0", "#B02A2A"); else if (n <= 10) (bg, fg) = ("#FDE8D8", "#A34A12"); else (bg, fg) = ("#DDF4EA", "#12805C"); }
        else if (x is "paid" or "active" or "available" or "received" or "approved" or "allowed") (bg, fg) = ("#DDF4EA", "#12805C");
        else if (x is "low stock" or "pending" or "near expiry" or "partial" or "unpaid") (bg, fg) = ("#FDE8D8", "#A34A12");
        else if (x is "out of stock" or "expired") (bg, fg) = ("#FDE0E0", "#B02A2A");
        else (bg, fg) = ("#E8EAED", "#4B5563");
        return new BrushConverter().ConvertFromString((string)p == "bg" ? bg : fg);
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}
