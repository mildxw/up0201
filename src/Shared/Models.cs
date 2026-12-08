using System.Globalization;

namespace PracticeShop;

internal enum Role { Guest, Administrator, Manager, Customer }
internal enum FilterKind { Discount, Supplier, Manufacturer }

internal sealed record ShopSettings(
    string Id, string Name, string Title, string Font, string Secondary,
    string Accent, string Promotion, string OutOfStock, string ActionText,
    int PromotionThreshold, FilterKind Filter);

internal sealed record UserSession(Role Role, string FullName)
{
    public static UserSession Guest { get; } = new(Role.Guest, "Гость");
    public bool CanManage => Role == Role.Administrator;
    public bool CanBrowseOrders => Role is Role.Administrator or Role.Manager;
    public string RoleName => Role switch
    {
        Role.Administrator => "Администратор",
        Role.Manager => "Менеджер",
        Role.Customer => "Авторизованный клиент",
        _ => "Гость"
    };
}

internal sealed record Lookup(int Id, string Name);

internal sealed record Product(
    int Id, string Sku, string Name, Lookup Unit, long PriceMinor, Lookup Supplier,
    Lookup Manufacturer, Lookup Category, int DiscountBp, int Stock, string Description, string? ImagePath)
{
    public decimal Price => PriceMinor / 100m;
    public decimal Discount => DiscountBp / 100m;
    public decimal SalePrice => decimal.Round(Price * (100 - Discount) / 100, 2, MidpointRounding.AwayFromZero);
    public IEnumerable<string> TextValues
    {
        get
        {
            yield return Sku;
            yield return Name;
            yield return Description;
            yield return Category.Name;
            yield return Supplier.Name;
            yield return Manufacturer.Name;
            yield return Unit.Name;
        }
    }
}

internal sealed record ProductDraft(
    string Sku, string Name, Lookup Unit, long PriceMinor, Lookup Supplier, Lookup Manufacturer,
    Lookup Category, int DiscountBp, int Stock, string Description, string? ImagePath);

internal sealed record OrderItem(int ProductId, string Sku, int Quantity);

internal sealed record Order(
    int Id, DateTime OrderDate, DateTime PickupDate, Lookup PickupPoint, Lookup Status, List<OrderItem> Items)
{
    public string Articles => string.Join(", ", Items.Select(item => $"{item.Sku} × {item.Quantity}"));
}

internal sealed record OrderDraft(DateTime OrderDate, DateTime PickupDate, Lookup PickupPoint, Lookup Status, List<OrderItem> Items);

internal static class CatalogQuery
{
    public static IEnumerable<Product> Apply(IEnumerable<Product> products, string search, int filter, int sort, FilterKind kind)
    {
        string[] terms = search.Split((char[]?)null, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        CompareInfo comparer = CultureInfo.GetCultureInfo("ru-RU").CompareInfo;
        IEnumerable<Product> matching = products.Where(product =>
            terms.All(term => product.TextValues.Any(value => comparer.IndexOf(value, term, CompareOptions.IgnoreCase) >= 0))
            && MatchesFilter(product, filter, kind));

        return sort switch
        {
            1 => matching.OrderBy(product => product.Stock),
            2 => matching.OrderByDescending(product => product.Stock),
            3 => matching.OrderBy(product => product.PriceMinor),
            4 => matching.OrderByDescending(product => product.PriceMinor),
            5 => matching.OrderBy(product => product.DiscountBp),
            6 => matching.OrderByDescending(product => product.DiscountBp),
            _ => matching
        };
    }

    private static bool MatchesFilter(Product product, int filter, FilterKind kind)
    {
        if (filter <= 0)
        {
            return true;
        }
        return kind switch
        {
            FilterKind.Supplier => product.Supplier.Id == filter,
            FilterKind.Manufacturer => product.Manufacturer.Id == filter,
            _ => filter switch
            {
                1 => product.DiscountBp < 1200,
                2 => product.DiscountBp >= 1200 && product.DiscountBp < 1900,
                3 => product.DiscountBp >= 1900,
                _ => true
            }
        };
    }
}

internal sealed class ValidationException(string message) : Exception(message) { }
