namespace Medix.Views;

public class ReportsView : UserControl
{
    readonly TextBox from = new() { Width = 130 }, to = new() { Width = 130 };
    readonly System.Windows.Controls.Primitives.UniformGrid stats = new() { Columns = 2 }; readonly StackPanel bars = new() { Orientation = Orientation.Horizontal, Height = 170 };

    public ReportsView()
    {
        var root = new StackPanel(); root.Children.Add(Ui.PageHeader("Reports & Analytics", "Business performance overview"));
        from.Text = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).ToString("yyyy-MM-dd"); to.Text = DateTime.Today.ToString("yyyy-MM-dd");
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        bar.Children.Add(Ui.Label("From  ")); bar.Children.Add(from); bar.Children.Add(Ui.Label("   To  ")); bar.Children.Add(to);
        var rf = Ui.Btn("Refresh", (s, e) => Refresh()); rf.Margin = new Thickness(12, 0, 0, 0); bar.Children.Add(rf);
        bar.Children.Add(Ui.Btn("Payments", (s, e) => Nav.Goto("Payments"), false)); root.Children.Add(bar); root.Children.Add(stats);
        var chart = new StackPanel(); chart.Children.Add(Ui.Heading("Sales Performance (last 7 days)")); chart.Children.Add(bars);
        root.Children.Add(Ui.Card(chart));
        var list = new StackPanel(); list.Children.Add(Ui.Heading("Available Reports (export to CSV / Excel)"));
        void Add(string name, string sql) => list.Children.Add(Ui.Btn("⬇  " + name, (s, e) => Export(name, sql), false));
        Add("Sales Report", "SELECT 'INV-'+CAST(1000+s.SaleID AS varchar) AS Invoice, s.SaleDate AS [Date], ISNULL(c.CustomerName,'Walk-in Customer') AS Customer, s.TotalAmount, s.Discount, s.NetAmount FROM Sales s LEFT JOIN Customers c ON c.CustomerID=s.CustomerID WHERE s.SaleDate>=@f AND s.SaleDate<@t ORDER BY s.SaleDate");
        Add("Purchase Report", "SELECT 'PUR-'+CAST(2000+p.PurchaseID AS varchar) AS Purchase, p.PurchaseDate AS [Date], s.SupplierName AS Supplier, p.TotalAmount, p.PaymentStatus FROM Purchases p JOIN Suppliers s ON s.SupplierID=p.SupplierID WHERE p.PurchaseDate>=@f AND p.PurchaseDate<@t ORDER BY p.PurchaseDate");
        Add("Inventory Report", "SELECT m.MedicineName AS Medicine, c.CategoryName AS Category, ISNULL(SUM(b.Quantity),0) AS Qty, m.PurchasePrice AS Cost, m.SellingPrice AS Price, ISNULL(SUM(b.Quantity),0)*m.PurchasePrice AS StockValue FROM Medicines m JOIN Categories c ON c.CategoryID=m.CategoryID LEFT JOIN Batches b ON b.MedicineID=m.MedicineID WHERE m.IsActive=1 AND @f=@f AND @t=@t GROUP BY m.MedicineName,c.CategoryName,m.PurchasePrice,m.SellingPrice ORDER BY m.MedicineName");
        Add("Profit & Loss Report", "SELECT CAST(s.SaleDate AS date) AS [Date], SUM(s.NetAmount) AS Revenue, SUM(k.cost) AS Cost, SUM(s.NetAmount)-SUM(k.cost) AS Profit FROM Sales s CROSS APPLY (SELECT ISNULL(SUM(sd.Quantity*b.PurchasePrice),0) AS cost FROM SaleDetails sd JOIN Batches b ON b.BatchID=sd.BatchID WHERE sd.SaleID=s.SaleID) k WHERE s.SaleDate>=@f AND s.SaleDate<@t GROUP BY CAST(s.SaleDate AS date) ORDER BY 1");
        Add("Customer Report", "SELECT c.CustomerName AS Customer, c.Phone, COUNT(s.SaleID) AS Invoices, ISNULL(SUM(s.NetAmount),0) AS Spent FROM Customers c LEFT JOIN Sales s ON s.CustomerID=c.CustomerID AND s.SaleDate>=@f AND s.SaleDate<@t GROUP BY c.CustomerName,c.Phone ORDER BY Spent DESC");
        foreach (Button b in list.Children.OfType<Button>()) { b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 0, 0, 8); }
        root.Children.Add(Ui.Card(list));
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = root, Padding = new Thickness(0, 0, 8, 0) };
        Refresh();
    }

    SqlParameter[] Range() => new[] { Db.P("@f", Ui.ParseDate(from.Text)), Db.P("@t", Ui.ParseDate(to.Text).AddDays(1)) };
    void Export(string name, string sql) { try { Csv.Save(name.Replace(" ", ""), Db.Query(sql, Range())); } catch (Exception ex) { Ui.Err(ex); } }

    void Refresh()
    {
        try
        {
            decimal Num(string sql) => Convert.ToDecimal(Db.Scalar(sql, Range()));
            var rev = Num("SELECT ISNULL(SUM(NetAmount),0) FROM Sales WHERE SaleDate>=@f AND SaleDate<@t");
            var pur = Num("SELECT ISNULL(SUM(TotalAmount),0) FROM Purchases WHERE PaymentStatus='Paid' AND PurchaseDate>=@f AND PurchaseDate<@t");
            var ret = Num("SELECT ISNULL(SUM(TotalAmount),0) FROM Returns WHERE ReturnDate>=@f AND ReturnDate<@t");
            var cogs = Num("SELECT ISNULL(SUM(sd.Quantity*b.PurchasePrice),0) FROM Sales s JOIN SaleDetails sd ON sd.SaleID=s.SaleID JOIN Batches b ON b.BatchID=sd.BatchID WHERE s.SaleDate>=@f AND s.SaleDate<@t");
            stats.Children.Clear();
            stats.Children.Add(Ui.Stat("Total Revenue (EGP)", rev.ToString("N2"), "Primary"));
            stats.Children.Add(Ui.Stat("Purchases Paid (EGP)", pur.ToString("N2"), "Danger"));
            stats.Children.Add(Ui.Stat("Refunds (EGP)", ret.ToString("N2"), "Warning"));
            stats.Children.Add(Ui.Stat("Net Profit (EGP)", (rev - ret - cogs).ToString("N2"), "Primary"));
            Ui.FillBars(bars);
        }
        catch (Exception ex) { Ui.Err(ex); }
    }
}
