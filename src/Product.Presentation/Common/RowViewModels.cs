using System.Globalization;
using Product.Application.Contracts;

namespace Product.Presentation.Common;

public sealed record UnitRowViewModel(long Id, string Name, string ShortName, bool IsActive) : IActiveRow
{
    public string Status => IsActive ? "Активен" : "Удалён";
    public double Opacity => IsActive ? 1 : 0.55;
    public static UnitRowViewModel FromDto(UnitRowDto value) => new(value.Id, value.Name, value.ShortName, value.IsActive);
}

public sealed record CategoryRowViewModel(long Id, string Name, bool IsActive) : IActiveRow
{
    public string Status => IsActive ? "Активна" : "Удалена";
    public double Opacity => IsActive ? 1 : 0.55;
    public static CategoryRowViewModel FromDto(CategoryRowDto value) => new(value.Id, value.Name, value.IsActive);
}

public sealed record ItemRowViewModel(
    long Id, string Article, string Name, long CategoryId, string CategoryName,
    long UnitId, string UnitShortName, decimal CurrentQuantity, bool IsActive, DateTimeOffset CreatedAt) : IActiveRow
{
    public string CurrentQuantityText => CurrentQuantity.ToString("0.###", CultureInfo.GetCultureInfo("ru-RU"));
    public string CreatedAtText => CreatedAt.ToLocalTime().ToString("g", CultureInfo.GetCultureInfo("ru-RU"));
    public string Status => IsActive ? "Активна" : "Удалена";
    public double Opacity => IsActive ? 1 : 0.55;
    public static ItemRowViewModel FromDto(ItemRowDto value) => new(value.Id, value.Article, value.Name,
        value.CategoryId, value.CategoryName, value.UnitId, value.UnitShortName, value.CurrentQuantity, value.IsActive, value.CreatedAt);
}

public sealed record ReceiptRowViewModel(
    long Id, long ItemId, string ItemName, decimal Quantity, decimal Price, DateOnly OperationDate,
    string DocumentNumber, string? Note, DateTimeOffset CreatedAt) : IActiveRow
{
    public bool IsActive => true;
    public double Opacity => 1;
    public string QuantityText => Quantity.ToString("0.###", CultureInfo.GetCultureInfo("ru-RU"));
    public string PriceText => Price.ToString("0.00", CultureInfo.GetCultureInfo("ru-RU"));
    public string OperationDateText => OperationDate.ToString("d", CultureInfo.GetCultureInfo("ru-RU"));
    public string CreatedAtText => CreatedAt.ToLocalTime().ToString("g", CultureInfo.GetCultureInfo("ru-RU"));
    public static ReceiptRowViewModel FromDto(ReceiptRowDto value) => new(value.Id, value.ItemId, value.ItemName,
        value.Quantity, value.Price, value.OperationDate, value.DocumentNumber, value.Note, value.CreatedAt);
}

public sealed record IssueRowViewModel(
    long Id, long ItemId, string ItemName, decimal Quantity, DateOnly OperationDate,
    string DocumentNumber, string? Note, DateTimeOffset CreatedAt) : IActiveRow
{
    public bool IsActive => true;
    public double Opacity => 1;
    public string QuantityText => Quantity.ToString("0.###", CultureInfo.GetCultureInfo("ru-RU"));
    public string OperationDateText => OperationDate.ToString("d", CultureInfo.GetCultureInfo("ru-RU"));
    public string CreatedAtText => CreatedAt.ToLocalTime().ToString("g", CultureInfo.GetCultureInfo("ru-RU"));
    public static IssueRowViewModel FromDto(IssueRowDto value) => new(value.Id, value.ItemId, value.ItemName,
        value.Quantity, value.OperationDate, value.DocumentNumber, value.Note, value.CreatedAt);
}
