using Product.Application.Abstractions;
using Product.Application.Common;
using Product.Application.Contracts;
using Product.Domain.Items;

namespace Product.Application.Items;

public sealed class GetItemsUseCase(IWarehouseQueries queries)
{
    public Task<IReadOnlyList<ItemRowDto>> ExecuteAsync(CancellationToken cancellationToken = default) =>
        queries.GetItemsAsync(cancellationToken);
}

public sealed class GetItemLookupsUseCase(IWarehouseQueries queries)
{
    public Task<IReadOnlyList<LookupDto>> ExecuteAsync(long? includeInactiveId = null, CancellationToken cancellationToken = default) =>
        queries.GetItemLookupsAsync(includeInactiveId, cancellationToken);
}

public sealed class GetCategoryLookupsUseCase(IWarehouseQueries queries)
{
    public Task<IReadOnlyList<LookupDto>> ExecuteAsync(CancellationToken cancellationToken = default) =>
        queries.GetCategoryLookupsAsync(cancellationToken);
}

public sealed class GetUnitLookupsUseCase(IWarehouseQueries queries)
{
    public Task<IReadOnlyList<LookupDto>> ExecuteAsync(CancellationToken cancellationToken = default) =>
        queries.GetUnitLookupsAsync(cancellationToken);
}

public sealed class CreateItemUseCase(IWarehouseUnitOfWorkFactory factory, IClock clock)
{
    public async Task<OperationResult<long>> ExecuteAsync(CreateItemRequest request, CancellationToken cancellationToken = default)
    {
        var domain = Item.Create(request.Article, request.Name, request.CategoryId, request.UnitId, clock.UtcNow);
        if (!domain.IsSuccess)
            return OperationResult<long>.Failure(OperationErrorCode.Validation, domain.Error!);

        try
        {
            await using var work = await factory.CreateAsync(cancellationToken);
            var category = await work.Categories.GetAsync(request.CategoryId, cancellationToken);
            var unit = await work.Units.GetAsync(request.UnitId, cancellationToken);
            if (category is null || !category.IsActive || unit is null || !unit.IsActive)
                return OperationResult<long>.Failure(OperationErrorCode.Validation, "Категория и единица измерения должны быть активны.");
            if (await work.Items.ArticleExistsAsync(domain.Value!.Article.Value, null, cancellationToken))
                return OperationResult<long>.Failure(OperationErrorCode.Conflict, "Номенклатура с таким артикулом уже существует.");

            var id = await work.Items.AddAsync(domain.Value, cancellationToken);
            await work.CommitAsync(cancellationToken);
            return OperationResult<long>.Success(id);
        }
        catch (Exception exception)
        {
            return OperationResult<long>.Failure(OperationErrorCode.Persistence, $"Не удалось создать номенклатуру: {exception.Message}");
        }
    }
}

public sealed class UpdateItemUseCase(IWarehouseUnitOfWorkFactory factory)
{
    public async Task<OperationResult<bool>> ExecuteAsync(UpdateItemRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var work = await factory.CreateAsync(cancellationToken);
            var item = await work.Items.GetAsync(request.Id, cancellationToken);
            if (item is null)
                return OperationResult.Failure(OperationErrorCode.NotFound, "Номенклатура не найдена.");
            if (!item.IsActive)
                return OperationResult.Failure(OperationErrorCode.Validation, "Удалённую номенклатуру нельзя изменять.");

            var category = await work.Categories.GetAsync(request.CategoryId, cancellationToken);
            var unit = await work.Units.GetAsync(request.UnitId, cancellationToken);
            if (category is null || !category.IsActive || unit is null || !unit.IsActive)
                return OperationResult.Failure(OperationErrorCode.Validation, "Категория и единица измерения должны быть активны.");

            var update = item.Update(request.Article, request.Name, request.CategoryId, request.UnitId);
            if (!update.IsSuccess)
                return OperationResult.Failure(OperationErrorCode.Validation, update.Error!);
            if (await work.Items.ArticleExistsAsync(item.Article.Value, item.Id, cancellationToken))
                return OperationResult.Failure(OperationErrorCode.Conflict, "Номенклатура с таким артикулом уже существует.");

            await work.Items.UpdateAsync(item, cancellationToken);
            await work.CommitAsync(cancellationToken);
            return OperationResult.Success();
        }
        catch (Exception exception)
        {
            return OperationResult.Failure(OperationErrorCode.Persistence, $"Не удалось изменить номенклатуру: {exception.Message}");
        }
    }
}

public sealed class DeactivateItemUseCase(IWarehouseUnitOfWorkFactory factory)
{
    public async Task<OperationResult<bool>> ExecuteAsync(long id, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var work = await factory.CreateAsync(cancellationToken);
            var item = await work.Items.GetAsync(id, cancellationToken);
            if (item is null)
                return OperationResult.Failure(OperationErrorCode.NotFound, "Номенклатура не найдена.");

            var stock = await work.Stock.GetCurrentAsync(id, cancellationToken);
            if (stock != 0)
                return OperationResult.Failure(OperationErrorCode.DependencyExists, $"Нельзя удалить номенклатуру с остатком {stock:0.###}.");

            item.Deactivate();
            await work.Items.UpdateAsync(item, cancellationToken);
            await work.CommitAsync(cancellationToken);
            return OperationResult.Success();
        }
        catch (Exception exception)
        {
            return OperationResult.Failure(OperationErrorCode.Persistence, $"Не удалось удалить номенклатуру: {exception.Message}");
        }
    }
}
