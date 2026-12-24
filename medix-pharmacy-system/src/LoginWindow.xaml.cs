namespace Medix;
public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        txtUser.TextChanged += (s, e) => hUser.Visibility = txtUser.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        txtPass.PasswordChanged += (s, e) => hPass.Visibility = txtPass.Password.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        txtUser.Focus();
    }
    void Theme_Click(object s, RoutedEventArgs e) => App.ApplyTheme(!App.IsDark);
    void Forgot_Click(object s, System.Windows.Input.MouseButtonEventArgs e) => MessageBox.Show("Please contact the system administrator to reset your password.", "MEDIX");
    void Login_Click(object s, RoutedEventArgs e)
    {
        try
        {
            var t = Db.Query(@"SELECT u.UserID, u.Username, u.FullName, r.RoleName FROM Users u JOIN Roles r ON r.RoleID=u.RoleID
                               WHERE u.Username=@u AND u.PasswordHash=@p AND u.IsActive=1",
                Db.P("@u", txtUser.Text.Trim()), Db.P("@p", Db.Hash(txtPass.Password)));
            if (t.Rows.Count == 0) { lblError.Text = "Invalid username or password"; return; }
            var r = t.Rows[0];
            Session.UserID = (int)r["UserID"]; Session.Username = r["Username"].ToString();
            Session.FullName = r["FullName"].ToString(); Session.Role = r["RoleName"].ToString();
            var main = new MainWindow(); Application.Current.MainWindow = main; main.Show(); Close();
        }
        catch (Exception ex) { lblError.Text = "Database error: " + ex.Message; }
    }
}
