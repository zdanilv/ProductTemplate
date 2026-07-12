using System.Globalization;
using Dapper;
using Microsoft.Data.Sqlite;
using Product.Application.Abstractions;
using Product.Domain.Categories;
using Product.Domain.Issues;
using Product.Domain.Items;
using Product.Domain.Receipts;
using MeasurementUnit = Product.Domain.Units.Unit;

namespace Product.Infrastructure.Persistence;

public sealed class SqliteWarehouseUnitOfWorkFactory(SqliteConnectionFactory connectionFactory) : IWarehouseUnitOfWorkFactory
{
    public async Task<IWarehouseUnitOfWork> CreateAsync(CancellationToken cancellationToken = default)
    {
        var connection = await connectionFactory.OpenAsync(cancellationToken);
        var transaction = connection.BeginTransaction(deferred: false);
        return new SqliteWarehouseUnitOfWork(connection, transaction);
    }
}

internal sealed class SqliteWarehouseUnitOfWork : IWarehouseUnitOfWork
{
    private readonly SqliteConnection _connection;
    private readonly SqliteTransaction _transaction;
    private bool _committed;

    public SqliteWarehouseUnitOfWork(SqliteConnection connection, SqliteTransaction transaction)
    {
        _connection = connection;
        _transaction = transaction;
        Units = new UnitRepository(connection, transaction);
        Categories = new CategoryRepository(connection, transaction);
        Items = new ItemRepository(connection, transaction);
        Receipts = new ReceiptRepository(connection, transaction);
        Issues = new IssueRepository(connection, transaction);
        Stock = new StockReader(connection, transaction);
    }

    public IUnitRepository Units { get; }
    public ICategoryRepository Categories { get; }
    public IItemRepository Items { get; }
    public IReceiptRepository Receipts { get; }
    public IIssueRepository Issues { get; }
    public IStockReader Stock { get; }

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        await _transaction.CommitAsync(cancellationToken);
        _committed = true;
    }

    public async ValueTask DisposeAsync()
    {
        if (!_committed)
        {
            try
            {
                await _transaction.RollbackAsync();
            }
            catch (InvalidOperationException)
            {
                // The provider has already rolled the transaction back.
            }
        }

        await _transaction.DisposeAsync();
        await _connection.DisposeAsync();
    }
}

internal abstract class RepositoryBase(SqliteConnection connection, SqliteTransaction transaction)
{
    protected SqliteConnection Connection { get; } = connection;
    protected SqliteTransaction Transaction { get; } = transaction;

    protected CommandDefinition Command(string sql, object? parameters, CancellationToken cancellationToken) =>
        new(sql, parameters, Transaction, cancellationToken: cancellationToken);

    protected static decimal DecimalValue(object value) => value switch
    {
        decimal decimalValue => decimalValue,
        double doubleValue => decimal.Round((decimal)doubleValue, 3, MidpointRounding.AwayFromZero),
        long longValue => longValue,
        string text => decimal.Parse(text, NumberStyles.Number, CultureInfo.InvariantCulture),
        _ => Convert.ToDecimal(value, CultureInfo.InvariantCulture)
    };
}

internal sealed class UnitRepository(SqliteConnection connection, SqliteTransaction transaction)
    : RepositoryBase(connection, transaction), IUnitRepository
{
    public async Task<MeasurementUnit?> GetAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = "SELECT id AS Id, name AS Name, short_name AS ShortName, is_active AS IsActive FROM units WHERE id = @Id;";
        var row = await Connection.QuerySingleOrDefaultAsync<UnitRecord>(Command(sql, new { Id = id }, cancellationToken));
        return row is null ? null : MeasurementUnit.Restore(row.Id, row.Name, row.ShortName, row.IsActive != 0);
    }

    public Task<bool> NameExistsAsync(string name, long? excludingId, CancellationToken cancellationToken) =>
        Connection.ExecuteScalarAsync<bool>(Command(
            "SELECT EXISTS(SELECT 1 FROM units WHERE name = @Name AND (@ExcludingId IS NULL OR id <> @ExcludingId));",
            new { Name = name, ExcludingId = excludingId }, cancellationToken));

    public Task<bool> ShortNameExistsAsync(string shortName, long? excludingId, CancellationToken cancellationToken) =>
        Connection.ExecuteScalarAsync<bool>(Command(
            "SELECT EXISTS(SELECT 1 FROM units WHERE short_name = @ShortName AND (@ExcludingId IS NULL OR id <> @ExcludingId));",
            new { ShortName = shortName, ExcludingId = excludingId }, cancellationToken));

    public Task<long> AddAsync(MeasurementUnit unit, CancellationToken cancellationToken) =>
        Connection.ExecuteScalarAsync<long>(Command(
            "INSERT INTO units (name, short_name, is_active) VALUES (@Name, @ShortName, @IsActive); SELECT last_insert_rowid();",
            new { unit.Name, unit.ShortName, unit.IsActive }, cancellationToken));

    public async Task UpdateAsync(MeasurementUnit unit, CancellationToken cancellationToken) =>
        await Connection.ExecuteAsync(Command(
            "UPDATE units SET name = @Name, short_name = @ShortName, is_active = @IsActive WHERE id = @Id;",
            new { unit.Id, unit.Name, unit.ShortName, unit.IsActive }, cancellationToken));

    private sealed record UnitRecord(long Id, string Name, string ShortName, long IsActive);
}

internal sealed class CategoryRepository(SqliteConnection connection, SqliteTransaction transaction)
    : RepositoryBase(connection, transaction), ICategoryRepository
{
    public async Task<Category?> GetAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = "SELECT id AS Id, name AS Name, is_active AS IsActive FROM categories WHERE id = @Id;";
        var row = await Connection.QuerySingleOrDefaultAsync<CategoryRecord>(Command(sql, new { Id = id }, cancellationToken));
        return row is null ? null : Category.Restore(row.Id, row.Name, row.IsActive != 0);
    }

    public Task<bool> NameExistsAsync(string name, long? excludingId, CancellationToken cancellationToken) =>
        Connection.ExecuteScalarAsync<bool>(Command(
            "SELECT EXISTS(SELECT 1 FROM categories WHERE name = @Name AND (@ExcludingId IS NULL OR id <> @ExcludingId));",
            new { Name = name, ExcludingId = excludingId }, cancellationToken));

    public Task<long> AddAsync(Category category, CancellationToken cancellationToken) =>
        Connection.ExecuteScalarAsync<long>(Command(
            "INSERT INTO categories (name, is_active) VALUES (@Name, @IsActive); SELECT last_insert_rowid();",
            new { category.Name, category.IsActive }, cancellationToken));

    public async Task UpdateAsync(Category category, CancellationToken cancellationToken) =>
        await Connection.ExecuteAsync(Command(
            "UPDATE categories SET name = @Name, is_active = @IsActive WHERE id = @Id;",
            new { category.Id, category.Name, category.IsActive }, cancellationToken));

    private sealed record CategoryRecord(long Id, string Name, long IsActive);
}

internal sealed class ItemRepository(SqliteConnection connection, SqliteTransaction transaction)
    : RepositoryBase(connection, transaction), IItemRepository
{
    public async Task<Item?> GetAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id AS Id, article AS Article, name AS Name, category_id AS CategoryId,
                   unit_id AS UnitId, is_active AS IsActive, created_at AS CreatedAt
            FROM items WHERE id = @Id;
            """;
        var row = await Connection.QuerySingleOrDefaultAsync<ItemRecord>(Command(sql, new { Id = id }, cancellationToken));
        return row is null ? null : Item.Restore(row.Id, row.Article, row.Name, row.CategoryId, row.UnitId,
            row.IsActive != 0, DateTimeOffset.Parse(row.CreatedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));
    }

    public Task<bool> ArticleExistsAsync(string article, long? excludingId, CancellationToken cancellationToken) =>
        Connection.ExecuteScalarAsync<bool>(Command(
            "SELECT EXISTS(SELECT 1 FROM items WHERE article = @Article AND (@ExcludingId IS NULL OR id <> @ExcludingId));",
            new { Article = article, ExcludingId = excludingId }, cancellationToken));

    public Task<bool> HasActiveByCategoryAsync(long categoryId, CancellationToken cancellationToken) =>
        Connection.ExecuteScalarAsync<bool>(Command(
            "SELECT EXISTS(SELECT 1 FROM items WHERE category_id = @CategoryId AND is_active = 1);",
            new { CategoryId = categoryId }, cancellationToken));

    public Task<bool> HasActiveByUnitAsync(long unitId, CancellationToken cancellationToken) =>
        Connection.ExecuteScalarAsync<bool>(Command(
            "SELECT EXISTS(SELECT 1 FROM items WHERE unit_id = @UnitId AND is_active = 1);",
            new { UnitId = unitId }, cancellationToken));

    public Task<long> AddAsync(Item item, CancellationToken cancellationToken) =>
        Connection.ExecuteScalarAsync<long>(Command(
            """
            INSERT INTO items (article, name, category_id, unit_id, is_active, created_at)
            VALUES (@Article, @Name, @CategoryId, @UnitId, @IsActive, @CreatedAt);
            SELECT last_insert_rowid();
            """,
            new
            {
                Article = item.Article.Value,
                item.Name,
                item.CategoryId,
                item.UnitId,
                item.IsActive,
                CreatedAt = item.CreatedAt.ToString("O")
            }, cancellationToken));

    public async Task UpdateAsync(Item item, CancellationToken cancellationToken) =>
        await Connection.ExecuteAsync(Command(
            """
            UPDATE items SET article = @Article, name = @Name, category_id = @CategoryId,
                unit_id = @UnitId, is_active = @IsActive WHERE id = @Id;
            """,
            new { item.Id, Article = item.Article.Value, item.Name, item.CategoryId, item.UnitId, item.IsActive }, cancellationToken));

    private sealed record ItemRecord(long Id, string Article, string Name, long CategoryId, long UnitId, long IsActive, string CreatedAt);
}

internal sealed class ReceiptRepository(SqliteConnection connection, SqliteTransaction transaction)
    : RepositoryBase(connection, transaction), IReceiptRepository
{
    public async Task<Receipt?> GetAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id AS Id, item_id AS ItemId, quantity AS Quantity, price AS Price,
                   operation_date AS OperationDate, document_number AS DocumentNumber,
                   note AS Note, created_at AS CreatedAt
            FROM receipts WHERE id = @Id;
            """;
        var row = await Connection.QuerySingleOrDefaultAsync<ReceiptRecord>(Command(sql, new { Id = id }, cancellationToken));
        return row is null ? null : Receipt.Restore(row.Id, row.ItemId, DecimalValue(row.Quantity), DecimalValue(row.Price),
            DateOnly.ParseExact(row.OperationDate, "yyyy-MM-dd", CultureInfo.InvariantCulture), row.DocumentNumber,
            row.Note, DateTimeOffset.Parse(row.CreatedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));
    }

    public Task<long> AddAsync(Receipt receipt, CancellationToken cancellationToken) =>
        Connection.ExecuteScalarAsync<long>(Command(
            """
            INSERT INTO receipts (item_id, quantity, price, operation_date, document_number, note, created_at)
            VALUES (@ItemId, @Quantity, @Price, @OperationDate, NULL, @Note, @CreatedAt);
            SELECT last_insert_rowid();
            """,
            new
            {
                receipt.ItemId,
                Quantity = receipt.Quantity.Value.ToString(CultureInfo.InvariantCulture),
                Price = receipt.Price.Value.ToString(CultureInfo.InvariantCulture),
                OperationDate = receipt.OperationDate.ToString("yyyy-MM-dd"),
                receipt.Note,
                CreatedAt = receipt.CreatedAt.ToString("O")
            }, cancellationToken));

    public async Task SetDocumentNumberAsync(long id, string documentNumber, CancellationToken cancellationToken) =>
        await Connection.ExecuteAsync(Command(
            "UPDATE receipts SET document_number = @DocumentNumber WHERE id = @Id;",
            new { Id = id, DocumentNumber = documentNumber }, cancellationToken));

    public async Task UpdateAsync(Receipt receipt, CancellationToken cancellationToken) =>
        await Connection.ExecuteAsync(Command(
            """
            UPDATE receipts SET item_id = @ItemId, quantity = @Quantity, price = @Price,
                operation_date = @OperationDate, note = @Note WHERE id = @Id;
            """,
            new
            {
                receipt.Id,
                receipt.ItemId,
                Quantity = receipt.Quantity.Value.ToString(CultureInfo.InvariantCulture),
                Price = receipt.Price.Value.ToString(CultureInfo.InvariantCulture),
                OperationDate = receipt.OperationDate.ToString("yyyy-MM-dd"),
                receipt.Note
            }, cancellationToken));

    private sealed class ReceiptRecord
    {
        public long Id { get; init; }
        public long ItemId { get; init; }
        public object Quantity { get; init; } = 0L;
        public object Price { get; init; } = 0L;
        public string OperationDate { get; init; } = string.Empty;
        public string DocumentNumber { get; init; } = string.Empty;
        public string? Note { get; init; }
        public string CreatedAt { get; init; } = string.Empty;
    }
}

internal sealed class IssueRepository(SqliteConnection connection, SqliteTransaction transaction)
    : RepositoryBase(connection, transaction), IIssueRepository
{
    public async Task<Issue?> GetAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id AS Id, item_id AS ItemId, quantity AS Quantity, operation_date AS OperationDate,
                   document_number AS DocumentNumber, note AS Note, created_at AS CreatedAt
            FROM issues WHERE id = @Id;
            """;
        var row = await Connection.QuerySingleOrDefaultAsync<IssueRecord>(Command(sql, new { Id = id }, cancellationToken));
        return row is null ? null : Issue.Restore(row.Id, row.ItemId, DecimalValue(row.Quantity),
            DateOnly.ParseExact(row.OperationDate, "yyyy-MM-dd", CultureInfo.InvariantCulture), row.DocumentNumber,
            row.Note, DateTimeOffset.Parse(row.CreatedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));
    }

    public Task<long> AddAsync(Issue issue, CancellationToken cancellationToken) =>
        Connection.ExecuteScalarAsync<long>(Command(
            """
            INSERT INTO issues (item_id, quantity, operation_date, document_number, note, created_at)
            VALUES (@ItemId, @Quantity, @OperationDate, NULL, @Note, @CreatedAt);
            SELECT last_insert_rowid();
            """,
            new
            {
                issue.ItemId,
                Quantity = issue.Quantity.Value.ToString(CultureInfo.InvariantCulture),
                OperationDate = issue.OperationDate.ToString("yyyy-MM-dd"),
                issue.Note,
                CreatedAt = issue.CreatedAt.ToString("O")
            }, cancellationToken));

    public async Task SetDocumentNumberAsync(long id, string documentNumber, CancellationToken cancellationToken) =>
        await Connection.ExecuteAsync(Command(
            "UPDATE issues SET document_number = @DocumentNumber WHERE id = @Id;",
            new { Id = id, DocumentNumber = documentNumber }, cancellationToken));

    public async Task UpdateAsync(Issue issue, CancellationToken cancellationToken) =>
        await Connection.ExecuteAsync(Command(
            "UPDATE issues SET item_id = @ItemId, quantity = @Quantity, operation_date = @OperationDate, note = @Note WHERE id = @Id;",
            new
            {
                issue.Id,
                issue.ItemId,
                Quantity = issue.Quantity.Value.ToString(CultureInfo.InvariantCulture),
                OperationDate = issue.OperationDate.ToString("yyyy-MM-dd"),
                issue.Note
            }, cancellationToken));

    private sealed class IssueRecord
    {
        public long Id { get; init; }
        public long ItemId { get; init; }
        public object Quantity { get; init; } = 0L;
        public string OperationDate { get; init; } = string.Empty;
        public string DocumentNumber { get; init; } = string.Empty;
        public string? Note { get; init; }
        public string CreatedAt { get; init; } = string.Empty;
    }
}

internal sealed class StockReader(SqliteConnection connection, SqliteTransaction transaction)
    : RepositoryBase(connection, transaction), IStockReader
{
    public async Task<decimal> GetCurrentAsync(long itemId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT ROUND(
                COALESCE((SELECT SUM(quantity) FROM receipts WHERE item_id = @ItemId), 0)
                - COALESCE((SELECT SUM(quantity) FROM issues WHERE item_id = @ItemId), 0), 3);
            """;
        var value = await Connection.ExecuteScalarAsync<object>(Command(sql, new { ItemId = itemId }, cancellationToken));
        return DecimalValue(value ?? 0L);
    }
}
