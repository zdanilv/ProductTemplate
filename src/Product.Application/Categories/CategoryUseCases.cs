using Product.Application.Abstractions;
using Product.Application.Common;
using Product.Application.Contracts;
using Product.Domain.Categories;

namespace Product.Application.Categories;

public sealed class GetCategoriesUseCase(IWarehouseQueries queries)
{
    public Task<IReadOnlyList<CategoryRowDto>> ExecuteAsync(CancellationToken cancellationToken = default) =>
        queries.GetCategoriesAsync(cancellationToken);
}

public sealed class CreateCategoryUseCase(IWarehouseUnitOfWorkFactory factory)
{
    public async Task<OperationResult<long>> ExecuteAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var domain = Category.Create(request.Name);
        if (!domain.IsSuccess)
            return OperationResult<long>.Failure(OperationErrorCode.Validation, domain.Error!);

        try
        {
            await using var work = await factory.CreateAsync(cancellationToken);
            if (await work.Categories.NameExistsAsync(domain.Value!.Name, null, cancellationToken))
                return OperationResult<long>.Failure(OperationErrorCode.Conflict, "Категория с таким названием уже существует.");

            var id = await work.Categories.AddAsync(domain.Value, cancellationToken);
            await work.CommitAsync(cancellationToken);
            return OperationResult<long>.Success(id);
        }
        catch (Exception exception)
        {
            return OperationResult<long>.Failure(OperationErrorCode.Persistence, $"Не удалось создать категорию: {exception.Message}");
        }
    }
}

public sealed class UpdateCategoryUseCase(IWarehouseUnitOfWorkFactory factory)
{
    public async Task<OperationResult<bool>> ExecuteAsync(UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var work = await factory.CreateAsync(cancellationToken);
            var category = await work.Categories.GetAsync(request.Id, cancellationToken);
            if (category is null)
                return OperationResult.Failure(OperationErrorCode.NotFound, "Категория не найдена.");
            if (!category.IsActive)
                return OperationResult.Failure(OperationErrorCode.Validation, "Удалённую категорию нельзя изменять.");

            var update = category.Update(request.Name);
            if (!update.IsSuccess)
                return OperationResult.Failure(OperationErrorCode.Validation, update.Error!);
            if (await work.Categories.NameExistsAsync(category.Name, category.Id, cancellationToken))
                return OperationResult.Failure(OperationErrorCode.Conflict, "Категория с таким названием уже существует.");

            await work.Categories.UpdateAsync(category, cancellationToken);
            await work.CommitAsync(cancellationToken);
            return OperationResult.Success();
        }
        catch (Exception exception)
        {
            return OperationResult.Failure(OperationErrorCode.Persistence, $"Не удалось изменить категорию: {exception.Message}");
        }
    }
}

public sealed class DeactivateCategoryUseCase(IWarehouseUnitOfWorkFactory factory)
{
    public async Task<OperationResult<bool>> ExecuteAsync(long id, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var work = await factory.CreateAsync(cancellationToken);
            var category = await work.Categories.GetAsync(id, cancellationToken);
            if (category is null)
                return OperationResult.Failure(OperationErrorCode.NotFound, "Категория не найдена.");
            if (await work.Items.HasActiveByCategoryAsync(id, cancellationToken))
                return OperationResult.Failure(OperationErrorCode.DependencyExists, "Категория используется активной номенклатурой.");

            category.Deactivate();
            await work.Categories.UpdateAsync(category, cancellationToken);
            await work.CommitAsync(cancellationToken);
            return OperationResult.Success();
        }
        catch (Exception exception)
        {
            return OperationResult.Failure(OperationErrorCode.Persistence, $"Не удалось удалить категорию: {exception.Message}");
        }
    }
}
