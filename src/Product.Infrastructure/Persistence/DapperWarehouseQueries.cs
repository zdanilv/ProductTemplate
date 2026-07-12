using System.Globalization;
using Dapper;
using Product.Application.Abstractions;
using Product.Application.Contracts;

namespace Product.Infrastructure.Persistence;

public sealed class DapperWarehouseQueries(SqliteConnectionFactory connectionFactory) : IWarehouseQueries
{
    public async Task<IReadOnlyList<UnitRowDto>> GetUnitsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id AS Id, name AS Name, short_name AS ShortName, is_active AS IsActive
            FROM units ORDER BY is_active DESC, name;
            """;
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<UnitQueryRow>(Command(sql, cancellationToken));
        return rows.Select(x => new UnitRowDto(x.Id, x.Name, x.ShortName, x.IsActive != 0)).ToList();
    }

    public async Task<IReadOnlyList<CategoryRowDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id AS Id, name AS Name, is_active AS IsActive
            FROM categories ORDER BY is_active DESC, name;
            """;
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<CategoryQueryRow>(Command(sql, cancellationToken));
        return rows.Select(x => new CategoryRowDto(x.Id, x.Name, x.IsActive != 0)).ToList();
    }

    public async Task<IReadOnlyList<ItemRowDto>> GetItemsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT i.id AS Id, i.article AS Article, i.name AS Name,
                   i.category_id AS CategoryId, c.name AS CategoryName,
                   i.unit_id AS UnitId, u.short_name AS UnitShortName,
                   ROUND(COALESCE(s.current_quantity, 0), 3) AS CurrentQuantity,
                   i.is_active AS IsActive, i.created_at AS CreatedAt
            FROM items i
            JOIN categories c ON c.id = i.category_id
            JOIN units u ON u.id = i.unit_id
            LEFT JOIN current_stock s ON s.item_id = i.id
            ORDER BY i.is_active DESC, i.name;
            """;
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<ItemQueryRow>(Command(sql, cancellationToken));
        return rows.Select(x => new ItemRowDto(x.Id, x.Article, x.Name, x.CategoryId, x.CategoryName,
            x.UnitId, x.UnitShortName, DecimalValue(x.CurrentQuantity), x.IsActive != 0, ParseTimestamp(x.CreatedAt))).ToList();
    }

    public async Task<IReadOnlyList<ReceiptRowDto>> GetReceiptsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT r.id AS Id, r.item_id AS ItemId, i.name AS ItemName,
                   r.quantity AS Quantity, r.price AS Price, r.operation_date AS OperationDate,
                   r.document_number AS DocumentNumber, r.note AS Note, r.created_at AS CreatedAt
            FROM receipts r JOIN items i ON i.id = r.item_id
            ORDER BY r.operation_date DESC, r.id DESC;
            """;
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<ReceiptQueryRow>(Command(sql, cancellationToken));
        return rows.Select(x => new ReceiptRowDto(x.Id, x.ItemId, x.ItemName, DecimalValue(x.Quantity),
            DecimalValue(x.Price), ParseDate(x.OperationDate), x.DocumentNumber, x.Note, ParseTimestamp(x.CreatedAt))).ToList();
    }

    public async Task<IReadOnlyList<IssueRowDto>> GetIssuesAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT s.id AS Id, s.item_id AS ItemId, i.name AS ItemName,
                   s.quantity AS Quantity, s.operation_date AS OperationDate,
                   s.document_number AS DocumentNumber, s.note AS Note, s.created_at AS CreatedAt
            FROM issues s JOIN items i ON i.id = s.item_id
            ORDER BY s.operation_date DESC, s.id DESC;
            """;
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<IssueQueryRow>(Command(sql, cancellationToken));
        return rows.Select(x => new IssueRowDto(x.Id, x.ItemId, x.ItemName, DecimalValue(x.Quantity),
            ParseDate(x.OperationDate), x.DocumentNumber, x.Note, ParseTimestamp(x.CreatedAt))).ToList();
    }

    public async Task<IReadOnlyList<LookupDto>> GetUnitLookupsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT id AS Id, short_name AS DisplayName, is_active AS IsActive FROM units WHERE is_active = 1 ORDER BY name;";
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<LookupRecord>(Command(sql, cancellationToken));
        return rows.Select(ToLookup).ToList();
    }

    public async Task<IReadOnlyList<LookupDto>> GetCategoryLookupsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT id AS Id, name AS DisplayName, is_active AS IsActive FROM categories WHERE is_active = 1 ORDER BY name;";
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<LookupRecord>(Command(sql, cancellationToken));
        return rows.Select(ToLookup).ToList();
    }

    public async Task<IReadOnlyList<LookupDto>> GetItemLookupsAsync(long? includeInactiveId = null, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id AS Id, name AS DisplayName, is_active AS IsActive
            FROM items
            WHERE is_active = 1 OR id = @IncludeInactiveId
            ORDER BY is_active DESC, name;
            """;
        await using var connection = await connectionFactory.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<LookupRecord>(new CommandDefinition(sql,
            new { IncludeInactiveId = includeInactiveId }, cancellationToken: cancellationToken));
        return rows.Select(ToLookup).ToList();
    }

    private static CommandDefinition Command(string sql, CancellationToken cancellationToken) =>
        new(sql, cancellationToken: cancellationToken);

    private static decimal DecimalValue(object value) => value switch
    {
        decimal decimalValue => decimalValue,
        double doubleValue => decimal.Round((decimal)doubleValue, 3, MidpointRounding.AwayFromZero),
        long longValue => longValue,
        string text => decimal.Parse(text, NumberStyles.Number, CultureInfo.InvariantCulture),
        _ => Convert.ToDecimal(value, CultureInfo.InvariantCulture)
    };

    private static DateOnly ParseDate(string value) => DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static DateTimeOffset ParseTimestamp(string value) => DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    private static LookupDto ToLookup(LookupRecord value) => new(value.Id, value.DisplayName, value.IsActive != 0);

    private sealed record UnitQueryRow(long Id, string Name, string ShortName, long IsActive);
    private sealed record CategoryQueryRow(long Id, string Name, long IsActive);
    private sealed record LookupRecord(long Id, string DisplayName, long IsActive);
    private sealed class ItemQueryRow
    {
        public long Id { get; init; }
        public string Article { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public long CategoryId { get; init; }
        public string CategoryName { get; init; } = string.Empty;
        public long UnitId { get; init; }
        public string UnitShortName { get; init; } = string.Empty;
        public object CurrentQuantity { get; init; } = 0L;
        public long IsActive { get; init; }
        public string CreatedAt { get; init; } = string.Empty;
    }

    private sealed class ReceiptQueryRow
    {
        public long Id { get; init; }
        public long ItemId { get; init; }
        public string ItemName { get; init; } = string.Empty;
        public object Quantity { get; init; } = 0L;
        public object Price { get; init; } = 0L;
        public string OperationDate { get; init; } = string.Empty;
        public string DocumentNumber { get; init; } = string.Empty;
        public string? Note { get; init; }
        public string CreatedAt { get; init; } = string.Empty;
    }

    private sealed class IssueQueryRow
    {
        public long Id { get; init; }
        public long ItemId { get; init; }
        public string ItemName { get; init; } = string.Empty;
        public object Quantity { get; init; } = 0L;
        public string OperationDate { get; init; } = string.Empty;
        public string DocumentNumber { get; init; } = string.Empty;
        public string? Note { get; init; }
        public string CreatedAt { get; init; } = string.Empty;
    }
}
