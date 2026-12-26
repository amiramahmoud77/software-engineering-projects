namespace Sms.Web.ViewModels.Home;

public sealed record HomeStatVm(string Label, string Value, string Note, string Variant);

public sealed record HomeRowVm(string Title, string Meta, string Badge);

public sealed class HomeSummaryVm
{
    public string Role { get; set; } = string.Empty;

    public IReadOnlyList<HomeStatVm> Stats { get; set; } = [];

    public string ListTitle { get; set; } = string.Empty;

    public string ListHint { get; set; } = string.Empty;

    public string ListController { get; set; } = "Home";

    public string ListAction { get; set; } = "Index";

    public string ListLinkText { get; set; } = "Open";

    public IReadOnlyList<HomeRowVm> Rows { get; set; } = [];

    public string EmptyText { get; set; } = string.Empty;
}
