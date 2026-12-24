namespace Medix.Views;

public class SettingsView : UserControl
{
    readonly ContentControl host = new();
    public SettingsView()
    {
        var root = new DockPanel(); root.Children.Add(new Border());
        var top = new StackPanel(); top.Children.Add(Ui.PageHeader("System Settings", "Configure your pharmacy system"));
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        void Tab(string t, Func<UIElement> f) => bar.Children.Add(Ui.Btn(t, (s, e) => host.Content = f(), false));
        Tab("Users & Employees", Users); Tab("Permissions", Permissions); Tab("Pharmacy Info", PharmacyInfo); Tab("Backup", Backup); Tab("Security", Security);
        top.Children.Add(bar); DockPanel.SetDock(top, Dock.Top); root.Children.Clear(); root.Children.Add(top); root.Children.Add(host);
        Content = root; host.Content = Users();
    }

    static UIElement Users() => new CrudView("Users & Employees", "Manage staff accounts and access", "Employee", "Employee Accounts", "+ Add Employee", "Search employee...",
        "SELECT u.UserID, u.FullName AS [Full Name], u.Username, r.RoleName AS Role, CASE WHEN u.IsActive=1 THEN 'Active' ELSE 'Inactive' END AS Status FROM Users u JOIN Roles r ON r.RoleID=u.RoleID",
        "Users", "UserID", new[]
        {
            new Field("Full Name", "FullName", Required: true), new Field("Username", "Username", Required: true), new Field("Password (leave empty to keep)", "PasswordHash", "pass", Required: true),
            new Field("Email", "Email"), new Field("Phone", "Phone"), new Field("Role", "RoleID", "combo", "SELECT RoleID AS ID, RoleName AS Name FROM Roles", true), new Field("Status", "IsActive", "bool")
        }, new[] { "Full Name", "Username", "Role" }, soft: true);

    static UIElement Permissions()
    {
        var t = new DataTable(); t.Columns.Add("Page"); foreach (var r in Perm.Roles) t.Columns.Add(r);
        foreach (var p in Perm.Pages) { var row = t.NewRow(); row["Page"] = p; foreach (var r in Perm.Roles) row[r] = Perm.Allowed(r, p) ? "Allowed" : "Denied"; t.Rows.Add(row); }
        var sp = new StackPanel(); sp.Children.Add(Ui.Heading("User Permissions (by role)")); sp.Children.Add(Ui.Tbl(t, 520));
        return Ui.Card(sp);
    }

    static UIElement PharmacyInfo()
    {
        var sp = new StackPanel { MaxWidth = 460, HorizontalAlignment = HorizontalAlignment.Left }; sp.Children.Add(Ui.Heading("Pharmacy Information (shown on printed invoices)"));
        var n = new TextBox { Text = Cfg.Get("pharmacy", "MEDIX Pharmacy") }; var a = new TextBox { Text = Cfg.Get("address") }; var p = new TextBox { Text = Cfg.Get("phone") };
        sp.Children.Add(Ui.Label("Pharmacy name")); sp.Children.Add(n); sp.Children.Add(Ui.Label("Address")); sp.Children.Add(a); sp.Children.Add(Ui.Label("Phone")); sp.Children.Add(p);
        var b = Ui.Btn("Save", (s, e) => { Cfg.Set("pharmacy", n.Text); Cfg.Set("address", a.Text); Cfg.Set("phone", p.Text); MessageBox.Show("Saved"); }); b.Margin = new Thickness(0, 16, 0, 0); b.HorizontalAlignment = HorizontalAlignment.Left;
        sp.Children.Add(b); return Ui.Card(sp);
    }

    static UIElement Backup()
    {
        var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left }; sp.Children.Add(Ui.Heading("Backup & Database"));
        var info = new TextBlock { Text = "Creates a full backup of MedixDB. To restore, use SSMS > Restore Database.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) }; info.Res(TextBlock.ForegroundProperty, "TextMuted");
        sp.Children.Add(info);
        sp.Children.Add(Ui.Btn("Backup now", (s, e) =>
        {
            try
            {
                var f = new Microsoft.Win32.SaveFileDialog { FileName = $"MedixDB_{DateTime.Now:yyyyMMdd_HHmm}.bak", Filter = "Backup|*.bak" };
                if (f.ShowDialog() == true) { Db.Exec("BACKUP DATABASE MedixDB TO DISK=@p WITH INIT", Db.P("@p", f.FileName)); MessageBox.Show("Backup created"); }
            }
            catch (Exception ex) { Ui.Err(ex); }
        }));
        return Ui.Card(sp);
    }

    static UIElement Security()
    {
        var sp = new StackPanel { MaxWidth = 460, HorizontalAlignment = HorizontalAlignment.Left }; sp.Children.Add(Ui.Heading("Change my password"));
        var o = new PasswordBox(); var n = new PasswordBox(); var c = new PasswordBox();
        sp.Children.Add(Ui.Label("Current password")); sp.Children.Add(o); sp.Children.Add(Ui.Label("New password")); sp.Children.Add(n); sp.Children.Add(Ui.Label("Confirm new password")); sp.Children.Add(c);
        var b = Ui.Btn("Update password", (s, e) =>
        {
            try
            {
                if (n.Password.Length < 4 || n.Password != c.Password) { MessageBox.Show("New passwords must match and be at least 4 characters"); return; }
                if (Db.Exec("UPDATE Users SET PasswordHash=@n WHERE UserID=@u AND PasswordHash=@o", Db.P("@n", Db.Hash(n.Password)), Db.P("@u", Session.UserID), Db.P("@o", Db.Hash(o.Password))) == 0)
                { MessageBox.Show("Current password is wrong"); return; }
                o.Clear(); n.Clear(); c.Clear(); MessageBox.Show("Password updated");
            }
            catch (Exception ex) { Ui.Err(ex); }
        });
        b.Margin = new Thickness(0, 16, 0, 0); b.HorizontalAlignment = HorizontalAlignment.Left; sp.Children.Add(b); return Ui.Card(sp);
    }
}
