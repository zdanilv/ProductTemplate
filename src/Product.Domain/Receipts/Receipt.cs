using Product.Domain.Common;
using Product.Domain.Warehouse;

namespace Product.Domain.Receipts;

public sealed class Receipt
{
    private Receipt(long id, long itemId, Quantity quantity, UnitPrice price, DateOnly operationDate,
        DocumentNumber? documentNumber, string? note, DateTimeOffset createdAt)
    {
        Id = id;
        ItemId = itemId;
        Quantity = quantity;
        Price = price;
        OperationDate = operationDate;
        DocumentNumber = documentNumber;
        Note = note;
        CreatedAt = createdAt;
    }

    public long Id { get; private set; }
    public long ItemId { get; private set; }
    public Quantity Quantity { get; private set; }
    public UnitPrice Price { get; private set; }
    public DateOnly OperationDate { get; private set; }
    public DocumentNumber? DocumentNumber { get; private set; }
    public string? Note { get; private set; }
    public DateTimeOffset CreatedAt { get; }

    public static DomainResult<Receipt> Create(long itemId, decimal quantity, decimal price, DateOnly operationDate,
        string? note, DateTimeOffset createdAt)
    {
        if (itemId <= 0)
            return DomainResult<Receipt>.Failure("Необходимо выбрать номенклатуру.");

        var quantityResult = Quantity.Create(quantity);
        if (!quantityResult.IsSuccess)
            return DomainResult<Receipt>.Failure(quantityResult.Error!);

        var priceResult = UnitPrice.Create(price);
        if (!priceResult.IsSuccess)
            return DomainResult<Receipt>.Failure(priceResult.Error!);

        var noteResult = TextRules.Optional(note, "Примечание", 2000);
        return noteResult.IsSuccess
            ? DomainResult<Receipt>.Success(new Receipt(0, itemId, quantityResult.Value, priceResult.Value,
                operationDate, null, noteResult.Value, createdAt))
            : DomainResult<Receipt>.Failure(noteResult.Error!);
    }

    public static Receipt Restore(long id, long itemId, decimal quantity, decimal price, DateOnly operationDate,
        string documentNumber, string? note, DateTimeOffset createdAt) =>
        new(id, itemId, new Quantity(quantity), new UnitPrice(price), operationDate,
            new DocumentNumber(documentNumber), note, createdAt);

    public DomainResult Update(long itemId, decimal quantity, decimal price, DateOnly operationDate, string? note)
    {
        var result = Create(itemId, quantity, price, operationDate, note, CreatedAt);
        if (!result.IsSuccess)
            return DomainResult.Failure(result.Error!);

        ItemId = result.Value!.ItemId;
        Quantity = result.Value.Quantity;
        Price = result.Value.Price;
        OperationDate = result.Value.OperationDate;
        Note = result.Value.Note;
        return DomainResult.Success();
    }

    public void AssignIdentity(long id)
    {
        if (Id != 0 || id <= 0)
            throw new InvalidOperationException("Идентификатор прихода уже назначен или некорректен.");

        Id = id;
        DocumentNumber = Warehouse.DocumentNumber.ForReceipt(id);
    }
}
