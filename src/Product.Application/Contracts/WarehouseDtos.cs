namespace Product.Application.Contracts;

public sealed record LookupDto(long Id, string DisplayName, bool IsActive = true);

public sealed record UnitRowDto(long Id, string Name, string ShortName, bool IsActive);

public sealed record CategoryRowDto(long Id, string Name, bool IsActive);

public sealed record ItemRowDto(
    long Id,
    string Article,
    string Name,
    long CategoryId,
    string CategoryName,
    long UnitId,
    string UnitShortName,
    decimal CurrentQuantity,
    bool IsActive,
    DateTimeOffset CreatedAt);

public sealed record ReceiptRowDto(
    long Id,
    long ItemId,
    string ItemName,
    decimal Quantity,
    decimal Price,
    DateOnly OperationDate,
    string DocumentNumber,
    string? Note,
    DateTimeOffset CreatedAt);

public sealed record IssueRowDto(
    long Id,
    long ItemId,
    string ItemName,
    decimal Quantity,
    DateOnly OperationDate,
    string DocumentNumber,
    string? Note,
    DateTimeOffset CreatedAt);

public sealed record CreateUnitRequest(string Name, string ShortName);
public sealed record UpdateUnitRequest(long Id, string Name, string ShortName);
public sealed record CreateCategoryRequest(string Name);
public sealed record UpdateCategoryRequest(long Id, string Name);
public sealed record CreateItemRequest(string Article, string Name, long CategoryId, long UnitId);
public sealed record UpdateItemRequest(long Id, string Article, string Name, long CategoryId, long UnitId);
public sealed record CreateReceiptRequest(long ItemId, decimal Quantity, decimal Price, DateOnly OperationDate, string? Note);
public sealed record UpdateReceiptRequest(long Id, long ItemId, decimal Quantity, decimal Price, DateOnly OperationDate, string? Note);
public sealed record CreateIssueRequest(long ItemId, decimal Quantity, DateOnly OperationDate, string? Note);
public sealed record UpdateIssueRequest(long Id, long ItemId, decimal Quantity, DateOnly OperationDate, string? Note);
