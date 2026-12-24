using System.Windows.Controls.Primitives;
namespace Medix.Views;

public static class Pages
{
    const string LowSql = @"SELECT m.MedicineID FROM Medicines m LEFT JOIN Batches b ON b.MedicineID=m.MedicineID WHERE m.IsActive=1
                            GROUP BY m.MedicineID,m.ReorderLevel HAVING ISNULL(SUM(b.Quantity),0)<=m.ReorderLevel";
    const string Inv = @"SELECT m.MedicineName AS Medicine, c.CategoryName AS Category, ISNULL(SUM(b.Quantity),0) AS Qty,
        CASE WHEN ISNULL(SUM(b.Quantity),0)=0 THEN 'Out of Stock' WHEN ISNULL(SUM(b.Quantity),0)<=m.ReorderLevel THEN 'Low Stock' ELSE 'Available' END AS Status
        FROM Medicines m JOIN Categories c ON c.CategoryID=m.CategoryID LEFT JOIN Batches b ON b.MedicineID=m.MedicineID
        WHERE m.IsActive=1 GROUP BY m.MedicineID,m.MedicineName,c.CategoryName,m.ReorderLevel";
    const string NearSql = "SELECT COUNT(*) FROM Batches WHERE Quantity>0 AND ExpiryDate>=CAST(GETDATE() AS date) AND ExpiryDate<=DATEADD(day,30,GETDATE())";
    const string ExpSql = "SELECT COUNT(*) FROM Batches WHERE Quantity>0 AND ExpiryDate<CAST(GETDATE() AS date)";

    public static UIElement Create(string p) => p switch
    {
        "Dashboard" => Dashboard(), "Medicines" => Medicines(), "Categories" => Categories(), "Stock" => Stock(), "Sales" => Sales(),
        "Returns" => Returns(), "Purchases" => Purchases(), "Suppliers" => Suppliers(), "Customers" => Customers(), "Payments" => Payments(),
        "Reports" => new ReportsView(), _ => new SettingsView()
    };

    static UIElement Dashboard() => new GridPage("Dashboard", "Welcome back, " + Session.FullName.Split(' ')[0] + "! Here's your overview.", new[]
    {
        ("Today's Sales", "SELECT ISNULL(SUM(NetAmount),0) FROM Sales WHERE CAST(SaleDate AS date)=CAST(GETDATE() AS date)", " EGP", "TextMain"),
        ("Total Medicines", "SELECT COUNT(*) FROM Medicines WHERE IsActive=1", "", "TextMain"),
        ("Low Stock", $"SELECT COUNT(*) FROM ({LowSql}) x", "", "Warning"),
        ("Customers", "SELECT COUNT(*) FROM Customers", "", "TextMain")
    }, new[]
    {
        ("Low Stock Alerts", $"SELECT * FROM ({Inv}) t WHERE Status<>'Available' ORDER BY Qty"),
        ("Recent Transactions", "SELECT TOP 8 'INV-'+CAST(1000+s.SaleID AS varchar) AS Sale, ISNULL(c.CustomerName,'Walk-in Customer') AS Customer, s.SaleDate AS [Date], s.NetAmount AS Amount FROM Sales s LEFT JOIN Customers c ON c.CustomerID=s.CustomerID ORDER BY s.SaleDate DESC")
    }, () =>
    {
        var sp = new StackPanel(); sp.Children.Add(Ui.Heading("Sales Overview"));
        var bars = new StackPanel { Orientation = Orientation.Horizontal, Height = 170 }; Ui.FillBars(bars); sp.Children.Add(bars); return Ui.Card(sp);
    });

    static UIElement Stock() => new GridPage("Stock Management", "Monitor pharmacy inventory", new[]
    {
        ("Available", "SELECT COUNT(*) FROM (SELECT m.MedicineID FROM Medicines m JOIN Batches b ON b.MedicineID=m.MedicineID WHERE m.IsActive=1 GROUP BY m.MedicineID HAVING SUM(b.Quantity)>0) x", "", "Primary"),
        ("Total Products", "SELECT COUNT(*) FROM Medicines WHERE IsActive=1", "", "TextMain"),
        ("Out of Stock", "SELECT COUNT(*) FROM Medicines m WHERE m.IsActive=1 AND ISNULL((SELECT SUM(Quantity) FROM Batches WHERE MedicineID=m.MedicineID),0)=0", "", "Danger"),
        ("Low Stock", $"SELECT COUNT(*) FROM ({LowSql}) x", "", "Warning"),
        ("Near Expiry", NearSql, "", "Warning"), ("Expired Items", ExpSql, "", "Danger")
    }, new[]
    {
        ("Inventory Overview", $"{Inv} ORDER BY m.MedicineName"),
        ("Expiry Alerts", @"SELECT m.MedicineName AS Medicine, b.BatchNumber AS Batch, b.ExpiryDate AS Expiry, b.Quantity AS Qty,
            CASE WHEN b.ExpiryDate<CAST(GETDATE() AS date) THEN 'Expired' ELSE 'Near Expiry' END AS Status
            FROM Batches b JOIN Medicines m ON m.MedicineID=b.MedicineID WHERE b.Quantity>0 AND b.ExpiryDate<=DATEADD(day,30,GETDATE()) ORDER BY b.ExpiryDate")
    });

    static UIElement Payments() => new GridPage("Payments", "Track income and expenses", new[]
    {
        ("Purchase Expenses", "SELECT ISNULL(SUM(TotalAmount),0) FROM Purchases WHERE PaymentStatus='Paid'", " EGP", "Danger"),
        ("Sales Income", "SELECT ISNULL(SUM(Amount),0) FROM Payments", " EGP", "Primary")
    }, new[]
    {
        ("Payment Transactions", @"SELECT PaymentDate AS [Date], 'PAY-'+RIGHT('000'+CAST(PaymentID AS varchar),3) AS Ref, 'Sales Invoice INV-'+CAST(1000+SaleID AS varchar) AS Details, PaymentMethod AS Method, Amount FROM Payments
            UNION ALL SELECT PurchaseDate, 'PUR-'+CAST(2000+PurchaseID AS varchar), 'Purchase PUR-'+CAST(2000+PurchaseID AS varchar), 'Supplier', -TotalAmount FROM Purchases WHERE PaymentStatus='Paid' ORDER BY 1 DESC")
    });

    static UIElement Medicines() => new CrudView("Medicines", "Manage, track and control your medicine inventory", "Medicine", "Medicine Inventory", "+ Add New Medicine", "Search by name or barcode...",
        @"SELECT m.MedicineID, m.MedicineName AS Medicine, ISNULL(SUM(b.Quantity),0) AS Qty, m.SellingPrice AS Price, m.Barcode, c.CategoryName AS Category
          FROM Medicines m JOIN Categories c ON c.CategoryID=m.CategoryID LEFT JOIN Batches b ON b.MedicineID=m.MedicineID WHERE m.IsActive=1
          GROUP BY m.MedicineID,m.MedicineName,m.Barcode,c.CategoryName,m.SellingPrice",
        "Medicines", "MedicineID", new[]
        {
            new Field("Medicine Name", "MedicineName", Required: true, Section: "Basic Information"), new Field("Barcode", "Barcode", Required: true, Section: "Basic Information"),
            new Field("Category", "CategoryID", "combo", "SELECT CategoryID AS ID, CategoryName AS Name FROM Categories ORDER BY 2", true, Section: "Basic Information"),
            new Field("Description", "Description", Section: "Basic Information"),
            new Field("Purchase Price", "PurchasePrice", "dec", Required: true, Section: "Stock & Pricing"), new Field("Selling Price", "SellingPrice", "dec", Required: true, Section: "Stock & Pricing"),
            new Field("Quantity (optional)", "Quantity", "int", Extra: true, Section: "Stock & Pricing"), new Field("Minimum Stock Alert", "ReorderLevel", "int", Required: true, Section: "Stock & Pricing"),
            new Field("Batch Number (optional)", "BatchNumber", Extra: true, Section: "Expiry Information"), new Field("Expiry Date", "ExpiryDate", "date", Extra: true, Section: "Expiry Information")
        }, new[] { "Medicine", "Barcode", "Category" }, soft: true, qtyChip: true,
        validate: v => v.TryGetValue("Quantity", out var qo) && qo is int q && q > 0 && (!v.TryGetValue("ExpiryDate", out var ed) || ed == null) ? "Expiry date is required when quantity is entered" : null,
        afterInsert: (id, v) =>
        {
            if (v["Quantity"] is int q && q > 0)
                Db.Exec("INSERT Batches(MedicineID,BatchNumber,ExpiryDate,Quantity,PurchasePrice) VALUES(@m,@n,@e,@q,@p)",
                    Db.P("@m", id), Db.P("@n", v["BatchNumber"] ?? "B-" + DateTime.Now.ToString("yyMMddHHmm")), Db.P("@e", v["ExpiryDate"]), Db.P("@q", q), Db.P("@p", v["PurchasePrice"]));
        },
        stats: new[]
        {
            ("Available", "SELECT COUNT(*) FROM (SELECT m.MedicineID FROM Medicines m JOIN Batches b ON b.MedicineID=m.MedicineID WHERE m.IsActive=1 GROUP BY m.MedicineID HAVING SUM(b.Quantity)>0) x", "", "TextMain"),
            ("Total Medicines", "SELECT COUNT(*) FROM Medicines WHERE IsActive=1", "", "TextMain"),
            ("Expired / Near", $"SELECT ({ExpSql})+({NearSql})", "", "Danger"),
            ("Low Stock", $"SELECT COUNT(*) FROM ({LowSql}) x", "", "Warning")
        }, links: new[] { ("Categories", "Categories"), ("Stock & Alerts", "Stock") });

    static UIElement Categories() => new CrudView("Categories", "Organize and manage medicine categories", "Category", "Category List", "+ Add Category", "Search category...",
        "SELECT c.CategoryID, c.CategoryName AS Category, c.Description, COUNT(m.MedicineID) AS Medicines FROM Categories c LEFT JOIN Medicines m ON m.CategoryID=c.CategoryID AND m.IsActive=1 GROUP BY c.CategoryID,c.CategoryName,c.Description",
        "Categories", "CategoryID", new[] { new Field("Category Name", "CategoryName", Required: true, Section: "Category Information"), new Field("Description", "Description", Section: "Category Information") },
        new[] { "Category" }, stats: new[]
        {
            ("Total Categories", "SELECT COUNT(*) FROM Categories", "", "TextMain"), ("Total Medicines", "SELECT COUNT(*) FROM Medicines WHERE IsActive=1", "", "TextMain")
        });

    static UIElement Suppliers() => new CrudView("Suppliers", "Manage your medicine suppliers", "Supplier", "Supplier List", "+ Add New Supplier", "Search supplier...",
        "SELECT SupplierID, SupplierName AS Supplier, Phone, Email, Address FROM Suppliers", "Suppliers", "SupplierID",
        new[]
        {
            new Field("Company Name", "SupplierName", Required: true, Section: "Company Information"), new Field("Phone Number", "Phone", Required: true, Section: "Company Information"),
            new Field("Email Address", "Email", Section: "Company Information"), new Field("Full Address", "Address", Section: "Address Information")
        }, new[] { "Supplier", "Phone" }, stats: new[]
        {
            ("Total Suppliers", "SELECT COUNT(*) FROM Suppliers", "", "TextMain"), ("Active Suppliers", "SELECT COUNT(*) FROM Suppliers", "", "TextMain")
        });

    static UIElement Customers() => new CrudView("Customers Management", "Manage all pharmacy customers", "Customer", "Customers List", "Add +", "Search customers...",
        "SELECT CustomerID, CustomerName AS Customer, Phone, Address FROM Customers", "Customers", "CustomerID",
        new[]
        {
            new Field("Full Name", "CustomerName", Required: true, Section: "Customer Information"), new Field("Phone Number", "Phone", Required: true, Section: "Customer Information"),
            new Field("Address", "Address", Section: "Customer Information")
        }, new[] { "Customer", "Phone" }, compact: true, stats: new[]
        {
            ("Total Customers", "SELECT COUNT(*) FROM Customers", "", "TextMain"), ("Active Customers", "SELECT COUNT(*) FROM Customers", "", "TextMain")
        });

    static UIElement Sales() => new DocListView("Sales Management", "Manage and track pharmacy sales", "New Sale +", "Sales Invoices", "Search invoice...", "SaleID",
        "SELECT s.SaleID, 'INV-'+CAST(1000+s.SaleID AS varchar) AS Invoice, ISNULL(c.CustomerName,'Walk-in Customer') AS Customer, s.SaleDate AS [Date], s.NetAmount AS Total, CASE WHEN ISNULL((SELECT SUM(Amount) FROM Payments WHERE SaleID=s.SaleID),0)>=s.NetAmount THEN 'Paid' ELSE 'Unpaid' END AS Status FROM Sales s LEFT JOIN Customers c ON c.CustomerID=s.CustomerID",
        new[] { "Invoice", "Customer" }, new[]
        {
            ("Total Sales (EGP)", "SELECT ISNULL(SUM(NetAmount),0) FROM Sales", "", "TextMain"), ("Total Invoices", "SELECT COUNT(*) FROM Sales", "", "TextMain"),
            ("Today's Revenue (EGP)", "SELECT ISNULL(SUM(NetAmount),0) FROM Sales WHERE CAST(SaleDate AS date)=CAST(GETDATE() AS date)", "", "Primary"),
            ("Today's Sales", "SELECT COUNT(*) FROM Sales WHERE CAST(SaleDate AS date)=CAST(GETDATE() AS date)", "", "TextMain")
        }, SaleForm.New, SaleForm.View, true, new[] { ("Returns", "Returns") });

    static UIElement Purchases() => new DocListView("Purchases Management", "Manage supplier purchases and invoices", "New +", "Purchase Invoices", "Search purchase...", "PurchaseID",
        "SELECT p.PurchaseID, 'PUR-'+CAST(2000+p.PurchaseID AS varchar) AS [Purchase No], s.SupplierName AS Supplier, p.PurchaseDate AS [Date], p.TotalAmount AS Total, CASE WHEN p.PaymentStatus='Paid' THEN 'Received' ELSE p.PaymentStatus END AS Status FROM Purchases p JOIN Suppliers s ON s.SupplierID=p.SupplierID",
        new[] { "Purchase No", "Supplier" }, new[]
        {
            ("Total Amount (EGP)", "SELECT ISNULL(SUM(TotalAmount),0) FROM Purchases", "", "TextMain"), ("Total Purchases", "SELECT COUNT(*) FROM Purchases", "", "TextMain"),
            ("Active Suppliers", "SELECT COUNT(*) FROM Suppliers", "", "TextMain"),
            ("Today's Purchases", "SELECT COUNT(*) FROM Purchases WHERE CAST(PurchaseDate AS date)=CAST(GETDATE() AS date)", "", "Primary")
        }, PurchaseForm.New, PurchaseForm.View, true, null);

    static UIElement Returns() => new DocListView("Returns Management", "Manage customer returns", "+ Create Return", "Recent Returns", "Search return...", "ReturnID",
        "SELECT r.ReturnID, 'RET-'+RIGHT('000'+CAST(r.ReturnID AS varchar),3) AS [Return No], 'INV-'+CAST(1000+r.SaleID AS varchar) AS Invoice, ISNULL(c.CustomerName,'Walk-in Customer') AS Customer, r.ReturnDate AS [Date], r.TotalAmount AS Refund, 'Approved' AS Status FROM Returns r JOIN Sales s ON s.SaleID=r.SaleID LEFT JOIN Customers c ON c.CustomerID=s.CustomerID",
        new[] { "Return No", "Invoice", "Customer" }, new[]
        {
            ("Total Returns", "SELECT COUNT(*) FROM Returns", "", "TextMain"), ("Refunded (EGP)", "SELECT ISNULL(SUM(TotalAmount),0) FROM Returns", "", "Primary")
        }, ReturnForm.New, ReturnForm.View, false, null);
}

public class GridPage : UserControl
{
    public GridPage(string title, string subtitle, (string label, string sql, string suffix, string color)[] stats, (string heading, string sql)[] sections, Func<UIElement> extra = null)
    {
        var root = new StackPanel(); root.Children.Add(Ui.PageHeader(title, subtitle));
        var g = new UniformGrid { Columns = 2 }; Ui.FillStats(g, stats); root.Children.Add(g);
        if (extra != null) root.Children.Add(extra());
        foreach (var s in sections)
        {
            var sp = new StackPanel(); sp.Children.Add(Ui.Heading(s.heading));
            try { sp.Children.Add(Ui.Tbl(Db.Query(s.sql))); } catch (Exception ex) { sp.Children.Add(new TextBlock { Text = ex.Message, TextWrapping = TextWrapping.Wrap }); }
            root.Children.Add(Ui.Card(sp));
        }
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = root, Padding = new Thickness(0, 0, 8, 0) };
    }
}

public record Field(string Label, string Col, string Kind = "text", string Lookup = null, bool Required = false, bool Extra = false, string Section = null);

public class CrudView : UserControl
{
    readonly string title, noun, listSql, table, pk; readonly Field[] fields; readonly string[] searchCols; readonly bool soft;
    readonly Action<int, Dictionary<string, object>> afterInsert; readonly Func<Dictionary<string, object>, string> validate;
    readonly (string, string, string, string)[] stats;
    readonly DataGrid grid = new(); readonly TextBox search = new(); readonly UniformGrid statPanel = new() { Columns = 2 };
    readonly TextBlock footer = new(); UIElement listPage;

    public CrudView(string title, string subtitle, string noun, string listTitle, string addLabel, string searchHint, string listSql, string table, string pk,
        Field[] fields, string[] searchCols, bool soft = false, Action<int, Dictionary<string, object>> afterInsert = null,
        Func<Dictionary<string, object>, string> validate = null, (string, string, string, string)[] stats = null, bool compact = false,
        (string label, string page)[] links = null, bool qtyChip = false)
    {
        this.title = title; this.noun = noun; this.listSql = listSql; this.table = table; this.pk = pk; this.fields = fields; this.searchCols = searchCols;
        this.soft = soft; this.afterInsert = afterInsert; this.validate = validate; this.stats = stats;
        var hdr = new List<UIElement>(); var sb = Ui.WithHint(search, "🔍  " + searchHint);
        if (compact)
        {
            var row = new DockPanel(); var b = Ui.Btn(addLabel, (s, e) => Edit(null)); b.Margin = new Thickness(6, 0, 6, 0);
            DockPanel.SetDock(b, Dock.Right); row.Children.Add(b); row.Children.Add(sb); hdr.Add(row);
        }
        else { hdr.Add(sb); hdr.Add(Ui.BigBtn(addLabel, (s, e) => Edit(null))); }
        if (links != null)
        {
            var lp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            foreach (var l in links) { var pg = l.page; lp.Children.Add(Ui.Btn(l.label, (s, e) => Nav.Goto(pg), false)); }
            hdr.Add(lp);
        }
        var root = new StackPanel(); root.Children.Add(Ui.PageHeader(title, subtitle, hdr.ToArray()));
        if (stats != null) root.Children.Add(statPanel);
        search.TextChanged += (s, e) => Load();
        Ui.Setup(grid, pk, qtyChip, Act);
        footer.Margin = new Thickness(0, 8, 0, 0); footer.Res(TextBlock.ForegroundProperty, "TextMuted");
        var sp = new StackPanel(); sp.Children.Add(Ui.Heading(listTitle)); sp.Children.Add(grid); sp.Children.Add(footer);
        root.Children.Add(Ui.Card(sp));
        listPage = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = root, Padding = new Thickness(0, 0, 8, 0) };
        Content = listPage; Load();
    }

    void Act(string kind, int id) { if (kind == "delete") Delete(id); else Edit(id); }

    void Load()
    {
        try
        {
            if (stats != null) Ui.FillStats(statPanel, stats);
            var q = search.Text.Trim();
            var cond = q == "" || searchCols.Length == 0 ? "" : " WHERE " + string.Join(" OR ", searchCols.Select(c => $"CAST([{c}] AS nvarchar(200)) LIKE @q"));
            var dt = Db.Query($"SELECT * FROM ({listSql}) t{cond} ORDER BY 2", Db.P("@q", "%" + q + "%"));
            grid.ItemsSource = dt.DefaultView; footer.Text = $"Showing {dt.Rows.Count} record(s)";
        }
        catch (Exception ex) { Ui.Err(ex); }
    }

    void Back() { Content = listPage; Load(); }

    void Edit(int? id)
    {
        DataRow row = id == null ? null : Db.Query($"SELECT * FROM {table} WHERE {pk}=@i", Db.P("@i", id)).Rows[0];
        var inputs = new Dictionary<string, FrameworkElement>(); var page = new StackPanel();
        page.Children.Add(Ui.PageHeader((id == null ? "Add New " : "Edit ") + noun, title + " / " + (id == null ? "Add " : "Edit ") + noun));
        string sec = "\0"; StackPanel cur = null;
        foreach (var f in fields)
        {
            if (id != null && f.Extra) continue;
            if (cur == null || f.Section != sec) { sec = f.Section; cur = new StackPanel(); cur.Children.Add(Ui.Heading(sec ?? "Details")); page.Children.Add(Ui.Card(cur)); }
            cur.Children.Add(Ui.Label(f.Label + (f.Required ? " *" : "")));
            var hint = "Enter " + f.Label.ToLower().Replace(" (optional)", "");
            switch (f.Kind)
            {
                case "bool": { var cb = new CheckBox { Content = "Active", IsChecked = row == null || (bool)row[f.Col] }; inputs[f.Col] = cb; cur.Children.Add(cb); break; }
                case "combo":
                    {
                        var cb = new ComboBox { DisplayMemberPath = "Name", SelectedValuePath = "ID", ItemsSource = Db.Query(f.Lookup).DefaultView, Tag = "Select " + f.Label.ToLower(), SelectedIndex = -1 };
                        if (row != null) cb.SelectedValue = row[f.Col];
                        inputs[f.Col] = cb; cur.Children.Add(cb); break;
                    }
                case "pass": { var pb = new PasswordBox(); inputs[f.Col] = pb; cur.Children.Add(pb); break; }
                default:
                    {
                        var tb = new TextBox();
                        if (row != null && row[f.Col] != DBNull.Value) tb.Text = row[f.Col] is DateTime dt ? dt.ToString("dd/MM/yyyy") : Convert.ToString(row[f.Col]);
                        inputs[f.Col] = tb; cur.Children.Add(Ui.WithHint(tb, f.Kind == "date" ? "DD / MM / YYYY" : hint)); break;
                    }
            }
        }
        var bar = new Grid { Margin = new Thickness(0, 4, 0, 16) };
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) }); bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        var save = Ui.BigBtn("Save " + noun, (s, e) => { try { if (Save(id, inputs)) Back(); } catch (Exception ex) { Ui.Err(ex); } }); save.Margin = new Thickness(0, 0, 8, 0);
        var cancel = Ui.BigBtn("Cancel", (s, e) => Back()); cancel.Res(Control.BackgroundProperty, "InputBg"); cancel.Res(Control.ForegroundProperty, "TextMain"); cancel.Margin = new Thickness(0);
        Grid.SetColumn(cancel, 1); bar.Children.Add(save); bar.Children.Add(cancel); page.Children.Add(bar);
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = page, Padding = new Thickness(0, 0, 8, 0) };
    }

    bool Save(int? id, Dictionary<string, FrameworkElement> inputs)
    {
        var vals = new Dictionary<string, object>();
        foreach (var f in fields)
        {
            if (!inputs.TryGetValue(f.Col, out var el)) continue;
            object v;
            switch (f.Kind)
            {
                case "bool": v = ((CheckBox)el).IsChecked == true; break;
                case "combo": v = ((ComboBox)el).SelectedValue; break;
                case "pass": var pw = ((PasswordBox)el).Password; v = pw == "" ? null : Db.Hash(pw); break;
                default:
                    var t = ((TextBox)el).Text.Trim();
                    if (t == "") v = null;
                    else if (f.Kind == "int") v = int.Parse(t);
                    else if (f.Kind == "dec") v = decimal.Parse(t);
                    else if (f.Kind == "date") v = Ui.ParseDate(t);
                    else v = t;
                    break;
            }
            if (v == null && f.Required && !(f.Kind == "pass" && id != null)) { MessageBox.Show(f.Label + " is required"); return false; }
            vals[f.Col] = v;
        }
        var msg = validate?.Invoke(vals); if (msg != null) { MessageBox.Show(msg); return false; }
        var cols = fields.Where(f => !f.Extra && vals.ContainsKey(f.Col) && !(f.Kind == "pass" && vals[f.Col] == null && id != null)).ToList();
        var ps = cols.Select(c => Db.P("@" + c.Col, vals[c.Col])).ToList();
        if (id == null)
        {
            var sql = $"INSERT {table}({string.Join(",", cols.Select(c => c.Col))}) VALUES({string.Join(",", cols.Select(c => "@" + c.Col))}); SELECT CAST(SCOPE_IDENTITY() AS int)";
            var nid = (int)Db.Scalar(sql, ps.ToArray()); afterInsert?.Invoke(nid, vals);
        }
        else
        {
            ps.Add(Db.P("@id", id));
            Db.Exec($"UPDATE {table} SET {string.Join(",", cols.Select(c => c.Col + "=@" + c.Col))} WHERE {pk}=@id", ps.ToArray());
        }
        return true;
    }

    void Delete(int id)
    {
        if (MessageBox.Show("Delete this " + noun.ToLower() + "?", "MEDIX", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        try
        {
            if (soft) Db.Exec($"UPDATE {table} SET IsActive=0 WHERE {pk}=@i", Db.P("@i", id));
            else Db.Exec($"DELETE FROM {table} WHERE {pk}=@i", Db.P("@i", id));
            Load();
        }
        catch (SqlException ex) when (ex.Number == 547) { MessageBox.Show("Can't delete: it is used in other records."); }
        catch (Exception ex) { Ui.Err(ex); }
    }
}

public class DocListView : UserControl, IReload
{
    public void Reload() => Load();
    readonly string listSql, pk; readonly string[] searchCols; readonly (string, string, string, string)[] stats;
    readonly DataGrid grid = new(); readonly TextBox search = new(); readonly ComboBox range = new(); readonly UniformGrid statPanel = new() { Columns = 2 };
    readonly Func<bool> onNew; readonly Action<int> onView; readonly TextBlock footer = new(); bool ready;

    public DocListView(string title, string subtitle, string newLabel, string listTitle, string searchHint, string pk, string listSql, string[] searchCols,
        (string, string, string, string)[] stats, Func<bool> onNew, Action<int> onView, bool compact, (string label, string page)[] links)
    {
        this.pk = pk; this.listSql = listSql; this.searchCols = searchCols; this.stats = stats; this.onNew = onNew; this.onView = onView;
        var hdr = new List<UIElement>(); var sb = Ui.WithHint(search, "🔍  " + searchHint);
        Button nb = Ui.Btn(newLabel, (s, e) => { if (onNew()) Load(); });
        if (compact) { nb.Margin = new Thickness(6, 0, 6, 0); var row = new DockPanel(); DockPanel.SetDock(nb, Dock.Right); row.Children.Add(nb); row.Children.Add(sb); hdr.Add(row); }
        else { hdr.Add(sb); hdr.Add(Ui.BigBtn(newLabel, (s, e) => { if (onNew()) Load(); })); }
        if (links != null)
        {
            var lp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            foreach (var l in links) { var pg = l.page; lp.Children.Add(Ui.Btn(l.label, (s, e) => Nav.Goto(pg), false)); }
            hdr.Add(lp);
        }
        var root = new StackPanel(); root.Children.Add(Ui.PageHeader(title, subtitle, hdr.ToArray())); root.Children.Add(statPanel);
        range.ItemsSource = new[] { "All", "Today", "This Month" }; range.SelectedIndex = 0; range.Width = 150;
        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 8) }; DockPanel.SetDock(range, Dock.Right); top.Children.Add(range); top.Children.Add(Ui.Heading(listTitle));
        Ui.Setup(grid, pk, false, (k, id) => onView(id), edit: false, del: false, view: true);
        search.TextChanged += (s, e) => Load(); range.SelectionChanged += (s, e) => Load();
        footer.Margin = new Thickness(0, 8, 0, 0); footer.Res(TextBlock.ForegroundProperty, "TextMuted");
        var sp = new StackPanel(); sp.Children.Add(top); sp.Children.Add(grid); sp.Children.Add(footer); root.Children.Add(Ui.Card(sp));
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = root, Padding = new Thickness(0, 0, 8, 0) }; ready = true; Load();
    }
    void Load()
    {
        if (!ready) return;
        try
        {
            Ui.FillStats(statPanel, stats);
            var conds = new List<string>(); var q = search.Text.Trim();
            if (q != "") conds.Add("(" + string.Join(" OR ", searchCols.Select(c => $"CAST([{c}] AS nvarchar(200)) LIKE @q")) + ")");
            if (range.SelectedIndex == 1) conds.Add("CAST([Date] AS date)=CAST(GETDATE() AS date)");
            if (range.SelectedIndex == 2) conds.Add("[Date]>=DATEFROMPARTS(YEAR(GETDATE()),MONTH(GETDATE()),1)");
            var w = conds.Count > 0 ? " WHERE " + string.Join(" AND ", conds) : "";
            var dt = Db.Query($"SELECT * FROM ({listSql}) t{w} ORDER BY [Date] DESC", Db.P("@q", "%" + q + "%"));
            grid.ItemsSource = dt.DefaultView; footer.Text = $"Showing {dt.Rows.Count} record(s)";
        }
        catch (Exception ex) { Ui.Err(ex); }
    }
}
