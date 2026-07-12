using Product.Application.Contracts;
using Product.Domain.Categories;
using Product.Domain.Issues;
using Product.Domain.Items;
using Product.Domain.Receipts;
using MeasurementUnit = Product.Domain.Units.Unit;

namespace Product.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public interface IWarehouseQueries
{
    Task<IReadOnlyList<UnitRowDto>> GetUnitsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategoryRowDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ItemRowDto>> GetItemsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReceiptRowDto>> GetReceiptsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IssueRowDto>> GetIssuesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LookupDto>> GetUnitLookupsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LookupDto>> GetCategoryLookupsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LookupDto>> GetItemLookupsAsync(long? includeInactiveId = null, CancellationToken cancellationToken = default);
}

public interface IWarehouseUnitOfWorkFactory
{
    Task<IWarehouseUnitOfWork> CreateAsync(CancellationToken cancellationToken = default);
}

public interface IWarehouseUnitOfWork : IAsyncDisposable
{
    IUnitRepository Units { get; }
    ICategoryRepository Categories { get; }
    IItemRepository Items { get; }
    IReceiptRepository Receipts { get; }
    IIssueRepository Issues { get; }
    IStockReader Stock { get; }
    Task CommitAsync(CancellationToken cancellationToken = default);
}

public interface IUnitRepository
{
    Task<MeasurementUnit?> GetAsync(long id, CancellationToken cancellationToken);
    Task<bool> NameExistsAsync(string name, long? excludingId, CancellationToken cancellationToken);
    Task<bool> ShortNameExistsAsync(string shortName, long? excludingId, CancellationToken cancellationToken);
    Task<long> AddAsync(MeasurementUnit unit, CancellationToken cancellationToken);
    Task UpdateAsync(MeasurementUnit unit, CancellationToken cancellationToken);
}

public interface ICategoryRepository
{
    Task<Category?> GetAsync(long id, CancellationToken cancellationToken);
    Task<bool> NameExistsAsync(string name, long? excludingId, CancellationToken cancellationToken);
    Task<long> AddAsync(Category category, CancellationToken cancellationToken);
    Task UpdateAsync(Category category, CancellationToken cancellationToken);
}

public interface IItemRepository
{
    Task<Item?> GetAsync(long id, CancellationToken cancellationToken);
    Task<bool> ArticleExistsAsync(string article, long? excludingId, CancellationToken cancellationToken);
    Task<bool> HasActiveByCategoryAsync(long categoryId, CancellationToken cancellationToken);
    Task<bool> HasActiveByUnitAsync(long unitId, CancellationToken cancellationToken);
    Task<long> AddAsync(Item item, CancellationToken cancellationToken);
    Task UpdateAsync(Item item, CancellationToken cancellationToken);
}

public interface IReceiptRepository
{
    Task<Receipt?> GetAsync(long id, CancellationToken cancellationToken);
    Task<long> AddAsync(Receipt receipt, CancellationToken cancellationToken);
    Task SetDocumentNumberAsync(long id, string documentNumber, CancellationToken cancellationToken);
    Task UpdateAsync(Receipt receipt, CancellationToken cancellationToken);
}

public interface IIssueRepository
{
    Task<Issue?> GetAsync(long id, CancellationToken cancellationToken);
    Task<long> AddAsync(Issue issue, CancellationToken cancellationToken);
    Task SetDocumentNumberAsync(long id, string documentNumber, CancellationToken cancellationToken);
    Task UpdateAsync(Issue issue, CancellationToken cancellationToken);
}

public interface IStockReader
{
    Task<decimal> GetCurrentAsync(long itemId, CancellationToken cancellationToken);
}
