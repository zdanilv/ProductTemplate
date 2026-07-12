using Product.Domain.Common;
using Product.Domain.Warehouse;

namespace Product.Domain.Issues;

public sealed class Issue
{
    private Issue(long id, long itemId, Quantity quantity, DateOnly operationDate,
        DocumentNumber? documentNumber, string? note, DateTimeOffset createdAt)
    {
        Id = id;
        ItemId = itemId;
        Quantity = quantity;
        OperationDate = operationDate;
        DocumentNumber = documentNumber;
        Note = note;
        CreatedAt = createdAt;
    }

    public long Id { get; private set; }
    public long ItemId { get; private set; }
    public Quantity Quantity { get; private set; }
    public DateOnly OperationDate { get; private set; }
    public DocumentNumber? DocumentNumber { get; private set; }
    public string? Note { get; private set; }
    public DateTimeOffset CreatedAt { get; }

    public static DomainResult<Issue> Create(long itemId, decimal quantity, DateOnly operationDate,
        string? note, DateTimeOffset createdAt)
    {
        if (itemId <= 0)
            return DomainResult<Issue>.Failure("Необходимо выбрать номенклатуру.");

        var quantityResult = Quantity.Create(quantity);
        if (!quantityResult.IsSuccess)
            return DomainResult<Issue>.Failure(quantityResult.Error!);

        var noteResult = TextRules.Optional(note, "Примечание", 2000);
        return noteResult.IsSuccess
            ? DomainResult<Issue>.Success(new Issue(0, itemId, quantityResult.Value, operationDate,
                null, noteResult.Value, createdAt))
            : DomainResult<Issue>.Failure(noteResult.Error!);
    }

    public static Issue Restore(long id, long itemId, decimal quantity, DateOnly operationDate,
        string documentNumber, string? note, DateTimeOffset createdAt) =>
        new(id, itemId, new Quantity(quantity), operationDate, new DocumentNumber(documentNumber), note, createdAt);

    public DomainResult Update(long itemId, decimal quantity, DateOnly operationDate, string? note)
    {
        var result = Create(itemId, quantity, operationDate, note, CreatedAt);
        if (!result.IsSuccess)
            return DomainResult.Failure(result.Error!);

        ItemId = result.Value!.ItemId;
        Quantity = result.Value.Quantity;
        OperationDate = result.Value.OperationDate;
        Note = result.Value.Note;
        return DomainResult.Success();
    }

    public void AssignIdentity(long id)
    {
        if (Id != 0 || id <= 0)
            throw new InvalidOperationException("Идентификатор расхода уже назначен или некорректен.");

        Id = id;
        DocumentNumber = Warehouse.DocumentNumber.ForIssue(id);
    }
}
