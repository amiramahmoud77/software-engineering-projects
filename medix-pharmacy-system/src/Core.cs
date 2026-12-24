using System.Security.Cryptography;
using System.Text;
namespace Medix;

public static partial class Db
{
  
    public static SqlParameter P(string n, object v) => new SqlParameter(n, v ?? DBNull.Value);
    public static DataTable Query(string sql, params SqlParameter[] p)
    {
        using var c = new SqlConnection(Conn); using var cmd = new SqlCommand(sql, c);
        cmd.Parameters.AddRange(p); var t = new DataTable(); new SqlDataAdapter(cmd).Fill(t); return t;
    }
    public static object Scalar(string sql, params SqlParameter[] p)
    {
        using var c = new SqlConnection(Conn); using var cmd = new SqlCommand(sql, c);
        cmd.Parameters.AddRange(p); c.Open(); return cmd.ExecuteScalar();
    }
    public static int Exec(string sql, params SqlParameter[] p)
    {
        using var c = new SqlConnection(Conn); using var cmd = new SqlCommand(sql, c);
        cmd.Parameters.AddRange(p); c.Open(); return cmd.ExecuteNonQuery();
    }
    public static void Tx(Action<SqlConnection, SqlTransaction> work)
    {
        using var c = new SqlConnection(Conn); c.Open(); using var t = c.BeginTransaction();
        try { work(c, t); t.Commit(); } catch { t.Rollback(); throw; }
    }
    public static SqlCommand Cmd(SqlConnection c, SqlTransaction t, string sql, params (string n, object v)[] ps)
    {
        var cmd = new SqlCommand(sql, c, t);
        foreach (var (n, v) in ps) cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
        return cmd;
    }
    public static string Hash(string s) => Convert.ToHexString(SHA256.HashData(Encoding.Unicode.GetBytes(s)));
}

public static class Session { public static int UserID; public static string Username, FullName, Role; }

public static class Cfg
{
    static readonly string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Medix", "settings.txt");
    static Dictionary<string, string> d = Load();
    static Dictionary<string, string> Load()
    {
        var r = new Dictionary<string, string>();
        try { foreach (var l in File.ReadAllLines(path)) { var i = l.IndexOf('='); if (i > 0) r[l[..i]] = l[(i + 1)..]; } } catch { }
        return r;
    }
    public static string Get(string k, string def = "") => d.TryGetValue(k, out var v) ? v : def;
    public static void Set(string k, string v)
    {
        d[k] = v;
        try { Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllLines(path, d.Select(x => x.Key + "=" + x.Value)); } catch { }
    }
}

public static class Perm
{
    public static readonly string[] Pages = { "Dashboard", "Medicines", "Categories", "Stock", "Sales", "Returns", "Purchases", "Suppliers", "Customers", "Payments", "Reports", "Settings" };
    public static readonly string[] Roles = { "Administrator", "Pharmacist", "Cashier" };
    static readonly Dictionary<string, string[]> map = new()
    {
        ["Administrator"] = Pages,
        ["Pharmacist"] = Pages.Where(p => p != "Settings").ToArray(),
        ["Cashier"] = new[] { "Dashboard", "Medicines", "Stock", "Sales", "Returns", "Customers" }
    };
    public static bool Allowed(string role, string page) => map.TryGetValue(role ?? "", out var l) && l.Contains(page);
    public static bool Can(string page) => Allowed(Session.Role, page);
}

public interface IReload { void Reload(); }
public static class Nav { public static Action<string> Goto; public static Action<UIElement> Open; public static Action Back; }
public class PageHost { public object Content; public void Close() => Nav.Back(); public void Show() => Nav.Open((UIElement)Content); }
