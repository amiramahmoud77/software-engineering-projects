namespace Medix.Views;

public static class SaleForm
{
    public static void View(int id)
    {
        var h = Db.Query(@"SELECT s.SaleDate, s.TotalAmount, s.Discount, s.NetAmount, ISNULL(c.CustomerName,'Walk-in Customer') AS Cust, u.FullName,
            ISNULL((SELECT TOP 1 PaymentMethod FROM Payments WHERE SaleID=s.SaleID),'-') AS Pm
            FROM Sales s LEFT JOIN Customers c ON c.CustomerID=s.CustomerID JOIN Users u ON u.UserID=s.UserID WHERE s.SaleID=@i", Db.P("@i", id)).Rows[0];
        var items = Db.Query(@"SELECT m.MedicineName AS Medicine, sd.Quantity AS Qty, sd.UnitPrice AS Price, sd.Subtotal FROM SaleDetails sd
            JOIN Batches b ON b.BatchID=sd.BatchID JOIN Medicines m ON m.MedicineID=b.MedicineID WHERE sd.SaleID=@i", Db.P("@i", id));
        DocPrinter.Show("Invoice INV-" + (1000 + id), new[] { $"Date: {h["SaleDate"]:dd MMM yyyy HH:mm}", $"Customer: {h["Cust"]}", $"Created by: {h["FullName"]}", $"Payment: {h["Pm"]}" },
            items, new[] { $"Subtotal: {h["TotalAmount"]:N2} EGP", $"Discount: {h["Discount"]:N2} EGP", $"Total: {h["NetAmount"]:N2} EGP" });
    }

    public static bool New()
    {
        var d = new PageHost(); bool saved = false;
        var ct = Db.Query("SELECT CustomerID AS ID, CustomerName AS Name FROM Customers ORDER BY CustomerName");
        var wr = ct.NewRow(); wr["ID"] = DBNull.Value; wr["Name"] = "Walk-in Customer"; ct.Rows.InsertAt(wr, 0);
        var cust = new ComboBox { DisplayMemberPath = "Name", SelectedValuePath = "ID", ItemsSource = ct.DefaultView, SelectedIndex = 0 };
        var q = new TextBox { ToolTip = "Medicine name or barcode (press Enter to add)" };
        var res = new ListBox { MaxHeight = 130, DisplayMemberPath = "Name" };
        var cart = new DataTable();
        cart.Columns.Add("BatchID", typeof(int)); cart.Columns.Add("Item", typeof(string)); cart.Columns.Add("Qty", typeof(int));
        cart.Columns.Add("Price", typeof(decimal)); cart.Columns.Add("Stock", typeof(int)); cart.Columns.Add("Subtotal", typeof(decimal), "Qty * Price");
        var grid = new DataGrid { IsReadOnly = false, ItemsSource = cart.DefaultView, MaxHeight = 220, MinHeight = 120 };
        grid.AutoGeneratingColumn += (s, e) => { if (e.PropertyName == "BatchID") e.Cancel = true; else if (e.PropertyName != "Qty") ((DataGridBoundColumn)e.Column).IsReadOnly = true; };
        var discount = new TextBox { Text = "0", Width = 120, HorizontalAlignment = HorizontalAlignment.Left };
        var method = new ComboBox { ItemsSource = new[] { "Cash", "Card" }, SelectedIndex = 0, Width = 160, HorizontalAlignment = HorizontalAlignment.Left };
        var total = new TextBlock { FontSize = 24, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 12, 0, 0) }; total.Res(TextBlock.ForegroundProperty, "Primary");
        decimal Sub() => cart.Rows.Cast<DataRow>().Sum(x => (int)x["Qty"] * (decimal)x["Price"]);
        decimal Disc() => decimal.TryParse(discount.Text, out var dv) ? dv : 0;
        var subKV = Ui.KV("Subtotal", "0.00 EGP", out var subV); var discKV = Ui.KV("Discount", "0.00 EGP", out var discV);
        void Recalc() { subV.Text = $"{Sub():N2} EGP"; discV.Text = $"{Disc():N2} EGP"; total.Text = $"{Math.Max(0, Sub() - Disc()):N2} EGP"; }
        cart.ColumnChanged += (s, e) => Recalc(); discount.TextChanged += (s, e) => Recalc(); Recalc();
        void Find()
        {
            res.ItemsSource = Db.Query(@"SELECT b.BatchID, m.MedicineName+' ('+b.BatchNumber+') - exp '+CONVERT(varchar(10),b.ExpiryDate,23)+' - '+CAST(b.Quantity AS varchar)+' in stock' AS Name, m.SellingPrice, b.Quantity, m.MedicineName AS Item
                FROM Batches b JOIN Medicines m ON m.MedicineID=b.MedicineID WHERE m.IsActive=1 AND b.Quantity>0 AND b.ExpiryDate>=CAST(GETDATE() AS date)
                AND (m.MedicineName LIKE @q OR m.Barcode LIKE @q) ORDER BY m.MedicineName, b.ExpiryDate", Db.P("@q", "%" + q.Text.Trim() + "%")).DefaultView;
            if (res.Items.Count > 0) res.SelectedIndex = 0;
        }
        void AddSel()
        {
            if (res.SelectedItem is not DataRowView r) return;
            int b = (int)r["BatchID"], stock = (int)r["Quantity"];
            var ex = cart.Rows.Cast<DataRow>().FirstOrDefault(x => (int)x["BatchID"] == b);
            if (ex != null) { if ((int)ex["Qty"] < stock) ex["Qty"] = (int)ex["Qty"] + 1; else MessageBox.Show("No more stock in this batch"); }
            else cart.Rows.Add(b, r["Item"], 1, r["SellingPrice"], stock);
            Recalc();
        }
        q.TextChanged += (s, e) => Find();
        q.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Enter) { AddSel(); q.Clear(); } };
        res.MouseDoubleClick += (s, e) => AddSel();
        Find();
        var sp = new StackPanel { Margin = new Thickness(16) };
        sp.Children.Add(Ui.PageHeader("New Sale", "Sales / Create Invoice",
            Ui.KV("Invoice No.", "INV-" + (1001 + Convert.ToInt32(Db.Scalar("SELECT ISNULL(MAX(SaleID),0) FROM Sales"))), out _), Ui.KV("Date", DateTime.Now.ToString("dd MMM yyyy"), out _)));
        sp.Children.Add(Ui.Section("Customer Information", cust));
        sp.Children.Add(Ui.Section("Add Medicine", Ui.WithHint(q, "🔍  Search medicine name or barcode"), res, Ui.Label("Cart Items"), grid,
            Ui.Btn("Remove selected", (s, e) => { if (grid.SelectedItem is DataRowView rv) { rv.Row.Delete(); Recalc(); } }, false)));
        sp.Children.Add(Ui.Section("Payment Summary", subKV, discKV, Ui.Label("Discount (EGP)"), discount, Ui.Label("Total Amount"), total, Ui.Label("Payment Method"), method));
        var btns = new StackPanel { Margin = new Thickness(0, 4, 0, 16) };
        btns.Children.Add(Ui.BigBtn("Complete Sale & Print Invoice", (s, e) =>
        {
            try
            {
                if (cart.Rows.Count == 0) { MessageBox.Show("Cart is empty"); return; }
                decimal sub = Sub(), disc = Disc();
                if (disc < 0 || disc > sub) { MessageBox.Show("Invalid discount"); return; }
                object cid = cust.SelectedValue is int ci ? ci : null; int saleId = 0; decimal net = sub - disc;
                Db.Tx((c, t) =>
                {
                    saleId = (int)Db.Cmd(c, t, "INSERT Sales(CustomerID,UserID,TotalAmount,Discount,NetAmount) VALUES(@c,@u,@t,@d,@n); SELECT CAST(SCOPE_IDENTITY() AS int)",
                        ("@c", cid), ("@u", Session.UserID), ("@t", sub), ("@d", disc), ("@n", net)).ExecuteScalar();
                    foreach (DataRow r in cart.Rows)
                    {
                        int qty = (int)r["Qty"]; if (qty <= 0) throw new Exception("Quantity must be greater than 0");
                        if (Db.Cmd(c, t, "UPDATE Batches SET Quantity=Quantity-@q WHERE BatchID=@b AND Quantity>=@q", ("@q", qty), ("@b", r["BatchID"])).ExecuteNonQuery() == 0)
                            throw new Exception("Not enough stock for " + r["Item"]);
                        Db.Cmd(c, t, "INSERT SaleDetails(SaleID,BatchID,Quantity,UnitPrice,Subtotal) VALUES(@s,@b,@q,@p,@st)",
                            ("@s", saleId), ("@b", r["BatchID"]), ("@q", qty), ("@p", r["Price"]), ("@st", qty * (decimal)r["Price"])).ExecuteNonQuery();
                    }
                    Db.Cmd(c, t, "INSERT Payments(SaleID,Amount,PaymentMethod) VALUES(@s,@a,@m)", ("@s", saleId), ("@a", net), ("@m", method.SelectedItem.ToString())).ExecuteNonQuery();
                });
                saved = true; d.Close(); View(saleId);
            }
            catch (Exception ex) { Ui.Err(ex); }
        }));
        btns.Children.Add(Ui.CancelBtn((s, e) => d.Close()));
        sp.Children.Add(btns);
        d.Content = new ScrollViewer { Content = sp }; d.Show(); return saved;
    }
}

public static class PurchaseForm
{
    public static void View(int id)
    {
        var h = Db.Query(@"SELECT p.PurchaseDate, p.TotalAmount, p.PaymentStatus, s.SupplierName, s.Phone FROM Purchases p JOIN Suppliers s ON s.SupplierID=p.SupplierID WHERE p.PurchaseID=@i", Db.P("@i", id)).Rows[0];
        var items = Db.Query(@"SELECT m.MedicineName AS Medicine, b.BatchNumber AS Batch, b.ExpiryDate AS Expiry, pd.Quantity AS Qty, pd.UnitCost AS Cost, pd.Subtotal FROM PurchaseDetails pd
            JOIN Batches b ON b.BatchID=pd.BatchID JOIN Medicines m ON m.MedicineID=b.MedicineID WHERE pd.PurchaseID=@i", Db.P("@i", id));
        DocPrinter.Show("Purchase PUR-" + (2000 + id), new[] { $"Date: {h["PurchaseDate"]:dd MMM yyyy}", $"Supplier: {h["SupplierName"]}  {h["Phone"]}", $"Payment: {h["PaymentStatus"]}" },
            items, new[] { $"Total: {h["TotalAmount"]:N2} EGP" });
    }

    public static bool New()
    {
        var d = new PageHost(); bool saved = false;
        var sup = new ComboBox { DisplayMemberPath = "Name", SelectedValuePath = "ID", ItemsSource = Db.Query("SELECT SupplierID AS ID, SupplierName AS Name FROM Suppliers ORDER BY 2").DefaultView, SelectedIndex = 0 };
        var pay = new ComboBox { ItemsSource = new[] { "Paid", "Unpaid", "Partial" }, SelectedIndex = 0, Width = 160, HorizontalAlignment = HorizontalAlignment.Left };
        var med = new ComboBox { DisplayMemberPath = "Name", SelectedValuePath = "ID", ItemsSource = Db.Query("SELECT MedicineID AS ID, MedicineName AS Name, PurchasePrice FROM Medicines WHERE IsActive=1 ORDER BY 2").DefaultView };
        var qty = new TextBox(); var cost = new TextBox(); var batch = new TextBox(); var exp = new TextBox { ToolTip = "yyyy-MM-dd" };
        med.SelectionChanged += (s, e) => { if (med.SelectedItem is DataRowView r) cost.Text = Convert.ToDecimal(r["PurchasePrice"]).ToString("0.##"); };
        var cart = new DataTable();
        cart.Columns.Add("MedicineID", typeof(int)); cart.Columns.Add("Medicine", typeof(string)); cart.Columns.Add("Batch", typeof(string)); cart.Columns.Add("Expiry", typeof(string));
        cart.Columns.Add("Qty", typeof(int)); cart.Columns.Add("Cost", typeof(decimal)); cart.Columns.Add("Subtotal", typeof(decimal), "Qty * Cost");
        var grid = new DataGrid { ItemsSource = cart.DefaultView, MaxHeight = 200, MinHeight = 100 };
        grid.AutoGeneratingColumn += (s, e) => { if (e.PropertyName == "MedicineID") e.Cancel = true; };
        var total = new TextBlock { FontSize = 24, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 12, 0, 0) }; total.Res(TextBlock.ForegroundProperty, "Primary");
        decimal Sum() => cart.Rows.Cast<DataRow>().Sum(x => (int)x["Qty"] * (decimal)x["Cost"]);
        void Recalc() => total.Text = $"Total: {Sum():N2} EGP";
        Recalc();
        var add = Ui.Btn("+ Add to purchase", (s, e) =>
        {
            try
            {
                if (med.SelectedValue == null) { MessageBox.Show("Select a medicine"); return; }
                var qv = int.Parse(qty.Text); var cv = decimal.Parse(cost.Text); var ev = Ui.ParseDate(exp.Text);
                if (qv <= 0 || cv < 0 || batch.Text.Trim() == "") { MessageBox.Show("Check quantity, cost and batch number"); return; }
                cart.Rows.Add(med.SelectedValue, ((DataRowView)med.SelectedItem)["Name"], batch.Text.Trim(), ev.ToString("yyyy-MM-dd"), qv, cv);
                qty.Clear(); batch.Clear(); exp.Clear(); Recalc();
            }
            catch (Exception ex) { Ui.Err(ex); }
        });
        add.Margin = new Thickness(0, 12, 0, 12);
        var sp = new StackPanel { Margin = new Thickness(16) };
        sp.Children.Add(Ui.PageHeader("New Purchase", "Purchases / Create Purchase",
            Ui.KV("Purchase No.", "PUR-" + (2001 + Convert.ToInt32(Db.Scalar("SELECT ISNULL(MAX(PurchaseID),0) FROM Purchases"))), out _), Ui.KV("Date", DateTime.Now.ToString("dd MMM yyyy"), out _)));
        sp.Children.Add(Ui.Section("Supplier Information", sup));
        sp.Children.Add(Ui.Section("Add Medicines", Ui.Label("Medicine"), med, Ui.Label("Quantity"), qty, Ui.Label("Unit cost (EGP)"), cost, Ui.Label("Batch number"), batch,
            Ui.Label("Expiry date (DD / MM / YYYY)"), exp, add, grid, Ui.Btn("Remove selected", (s, e) => { if (grid.SelectedItem is DataRowView rv) { rv.Row.Delete(); Recalc(); } }, false)));
        sp.Children.Add(Ui.Section("Purchase Summary", total, Ui.Label("Payment Status"), pay));
        var btns = new StackPanel { Margin = new Thickness(0, 4, 0, 16) };
        btns.Children.Add(Ui.BigBtn("Save Purchase & Update Stock", (s, e) =>
        {
            try
            {
                if (cart.Rows.Count == 0) { MessageBox.Show("Add at least one medicine"); return; }
                int pid = 0; var tot = Sum();
                Db.Tx((c, t) =>
                {
                    pid = (int)Db.Cmd(c, t, "INSERT Purchases(SupplierID,UserID,TotalAmount,PaymentStatus) VALUES(@s,@u,@t,@p); SELECT CAST(SCOPE_IDENTITY() AS int)",
                        ("@s", sup.SelectedValue), ("@u", Session.UserID), ("@t", tot), ("@p", pay.SelectedItem.ToString())).ExecuteScalar();
                    foreach (DataRow r in cart.Rows)
                    {
                        var ev = Ui.ParseDate((string)r["Expiry"]); int q = (int)r["Qty"]; decimal uc = (decimal)r["Cost"];
                        var found = Db.Cmd(c, t, "SELECT BatchID FROM Batches WHERE MedicineID=@m AND BatchNumber=@n AND ExpiryDate=@e", ("@m", r["MedicineID"]), ("@n", r["Batch"]), ("@e", ev)).ExecuteScalar();
                        int bid;
                        if (found != null) { bid = Convert.ToInt32(found); Db.Cmd(c, t, "UPDATE Batches SET Quantity=Quantity+@q WHERE BatchID=@b", ("@q", q), ("@b", bid)).ExecuteNonQuery(); }
                        else bid = (int)Db.Cmd(c, t, "INSERT Batches(MedicineID,BatchNumber,ExpiryDate,Quantity,PurchasePrice) VALUES(@m,@n,@e,@q,@p); SELECT CAST(SCOPE_IDENTITY() AS int)",
                            ("@m", r["MedicineID"]), ("@n", r["Batch"]), ("@e", ev), ("@q", q), ("@p", uc)).ExecuteScalar();
                        Db.Cmd(c, t, "INSERT PurchaseDetails(PurchaseID,BatchID,Quantity,UnitCost,Subtotal) VALUES(@p,@b,@q,@u,@s)", ("@p", pid), ("@b", bid), ("@q", q), ("@u", uc), ("@s", q * uc)).ExecuteNonQuery();
                    }
                });
                saved = true; d.Close(); View(pid);
            }
            catch (Exception ex) { Ui.Err(ex); }
        }));
        btns.Children.Add(Ui.CancelBtn((s, e) => d.Close()));
        sp.Children.Add(btns);
        d.Content = new ScrollViewer { Content = sp }; d.Show(); return saved;
    }
}

public static class ReturnForm
{
    public static void View(int id)
    {
        var h = Db.Query(@"SELECT r.ReturnDate, r.TotalAmount, r.SaleID, u.FullName FROM Returns r JOIN Users u ON u.UserID=r.UserID WHERE r.ReturnID=@i", Db.P("@i", id)).Rows[0];
        var items = Db.Query(@"SELECT m.MedicineName AS Medicine, rd.Quantity AS Qty, rd.UnitPrice AS Price, rd.Subtotal FROM ReturnDetails rd
            JOIN Batches b ON b.BatchID=rd.BatchID JOIN Medicines m ON m.MedicineID=b.MedicineID WHERE rd.ReturnID=@i", Db.P("@i", id));
        DocPrinter.Show("Return RET-" + id.ToString("000"), new[] { $"Date: {h["ReturnDate"]:dd MMM yyyy HH:mm}", $"Invoice: INV-{1000 + (int)h["SaleID"]}", $"Created by: {h["FullName"]}" },
            items, new[] { $"Refund: {h["TotalAmount"]:N2} EGP" });
    }

    public static bool New()
    {
        var d = new PageHost(); bool saved = false; int saleId = 0; DataTable items = null;
        var inv = new TextBox { ToolTip = "e.g. INV-1005 or 1005" };
        var grid = new DataGrid { IsReadOnly = false, MaxHeight = 260, MinHeight = 120 };
        grid.AutoGeneratingColumn += (s, e) => { if (e.PropertyName == "BatchID") e.Cancel = true; else if (e.PropertyName != "ReturnQty") ((DataGridBoundColumn)e.Column).IsReadOnly = true; };
        void LoadLines(object s, RoutedEventArgs e)
        {
            try
            {
                saleId = int.Parse(new string(inv.Text.Where(char.IsDigit).ToArray())) - 1000;
                items = Db.Query(@"SELECT sd.BatchID, m.MedicineName AS Medicine,
                    sd.Quantity-ISNULL((SELECT SUM(rd.Quantity) FROM ReturnDetails rd JOIN Returns r ON r.ReturnID=rd.ReturnID WHERE r.SaleID=sd.SaleID AND rd.BatchID=sd.BatchID),0) AS Available,
                    sd.UnitPrice AS Price, 0 AS ReturnQty
                    FROM SaleDetails sd JOIN Batches b ON b.BatchID=sd.BatchID JOIN Medicines m ON m.MedicineID=b.MedicineID WHERE sd.SaleID=@s", Db.P("@s", saleId));
                if (items.Rows.Count == 0) { MessageBox.Show("Invoice not found"); return; }
                grid.ItemsSource = items.DefaultView;
            }
            catch (Exception ex) { Ui.Err(ex); }
        }
        var load = Ui.Btn("Load invoice items", LoadLines, false); load.Margin = new Thickness(0, 10, 0, 4);
        var sp = new StackPanel { Margin = new Thickness(16) };
        sp.Children.Add(Ui.PageHeader("Create Return", "Returns / Create Return"));
        sp.Children.Add(Ui.Section("Invoice", Ui.Label("Invoice number (e.g. INV-1005)"), inv, load));
        sp.Children.Add(Ui.Section("Items to return", Ui.Label("Enter the quantity to return in the ReturnQty column"), grid));
        var btns = new StackPanel { Margin = new Thickness(0, 4, 0, 16) };
        btns.Children.Add(Ui.BigBtn("Save Return", (s, e) =>
        {
            try
            {
                if (items == null) { MessageBox.Show("Load an invoice first"); return; }
                var lines = items.Rows.Cast<DataRow>().Where(r => (int)r["ReturnQty"] > 0).ToList();
                if (lines.Count == 0) { MessageBox.Show("Enter a return quantity"); return; }
                foreach (var r in lines) if ((int)r["ReturnQty"] > (int)r["Available"]) throw new Exception("Return quantity is more than available for " + r["Medicine"]);
                decimal tot = lines.Sum(r => (int)r["ReturnQty"] * (decimal)r["Price"]); int rid = 0;
                Db.Tx((c, t) =>
                {
                    rid = (int)Db.Cmd(c, t, "INSERT Returns(SaleID,UserID,TotalAmount) VALUES(@s,@u,@t); SELECT CAST(SCOPE_IDENTITY() AS int)", ("@s", saleId), ("@u", Session.UserID), ("@t", tot)).ExecuteScalar();
                    foreach (var r in lines)
                    {
                        int q = (int)r["ReturnQty"]; decimal p = (decimal)r["Price"];
                        Db.Cmd(c, t, "INSERT ReturnDetails(ReturnID,BatchID,Quantity,UnitPrice,Subtotal) VALUES(@r,@b,@q,@p,@s)", ("@r", rid), ("@b", r["BatchID"]), ("@q", q), ("@p", p), ("@s", q * p)).ExecuteNonQuery();
                        Db.Cmd(c, t, "UPDATE Batches SET Quantity=Quantity+@q WHERE BatchID=@b", ("@q", q), ("@b", r["BatchID"])).ExecuteNonQuery();
                    }
                });
                saved = true; d.Close(); View(rid);
            }
            catch (Exception ex) { Ui.Err(ex); }
        }));
        btns.Children.Add(Ui.CancelBtn((s, e) => d.Close()));
        sp.Children.Add(btns);
        d.Content = new ScrollViewer { Content = sp }; d.Show(); return saved;
    }
}
