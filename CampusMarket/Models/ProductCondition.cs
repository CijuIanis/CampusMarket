namespace CampusMarket.Models;

public static class ProductCondition
{
    public const string New = "Nou";
    public const string LikeNew = "Ca nou";
    public const string Used = "Folosit";

    public static readonly string[] All = { New, LikeNew, Used };
}