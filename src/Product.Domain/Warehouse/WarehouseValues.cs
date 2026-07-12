using Product.Domain.Common;

namespace Product.Domain.Warehouse;

public readonly record struct Quantity(decimal Value)
{
    public static DomainResult<Quantity> Create(decimal value)
    {
        if (value <= 0)
            return DomainResult<Quantity>.Failure("Количество должно быть больше нуля.");

        if (decimal.Round(value, 3, MidpointRounding.AwayFromZero) != value)
            return DomainResult<Quantity>.Failure("Количество должно содержать не более 3 знаков после запятой.");

        return DomainResult<Quantity>.Success(new Quantity(value));
    }
}

public readonly record struct UnitPrice(decimal Value)
{
    public static DomainResult<UnitPrice> Create(decimal value)
    {
        if (value < 0)
            return DomainResult<UnitPrice>.Failure("Цена не может быть отрицательной.");

        if (decimal.Round(value, 2, MidpointRounding.AwayFromZero) != value)
            return DomainResult<UnitPrice>.Failure("Цена должна содержать не более 2 знаков после запятой.");

        return DomainResult<UnitPrice>.Success(new UnitPrice(value));
    }
}

public readonly record struct Article(string Value)
{
    public static DomainResult<Article> Create(string? value)
    {
        var result = TextRules.Required(value, "Артикул", 100);
        return result.IsSuccess
            ? DomainResult<Article>.Success(new Article(result.Value!))
            : DomainResult<Article>.Failure(result.Error!);
    }
}

public readonly record struct DocumentNumber(string Value)
{
    public static DocumentNumber ForReceipt(long id) => new($"ПР-{id:D6}");

    public static DocumentNumber ForIssue(long id) => new($"РС-{id:D6}");

    public static DomainResult<DocumentNumber> Restore(string? value)
    {
        var result = TextRules.Required(value, "Номер документа", 100);
        return result.IsSuccess
            ? DomainResult<DocumentNumber>.Success(new DocumentNumber(result.Value!))
            : DomainResult<DocumentNumber>.Failure(result.Error!);
    }
}

public static class StockBalance
{
    public static DomainResult EnsureProjected(decimal current, decimal delta)
    {
        var projected = decimal.Round(current + delta, 3, MidpointRounding.AwayFromZero);
        return projected < 0
            ? DomainResult.Failure($"Недостаточный остаток. После операции получится {projected:0.###}.")
            : DomainResult.Success();
    }
}
