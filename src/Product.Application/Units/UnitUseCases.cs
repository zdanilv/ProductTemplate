using Product.Application.Abstractions;
using Product.Application.Common;
using Product.Application.Contracts;
using MeasurementUnit = Product.Domain.Units.Unit;

namespace Product.Application.Units;

public sealed class GetUnitsUseCase(IWarehouseQueries queries)
{
    public Task<IReadOnlyList<UnitRowDto>> ExecuteAsync(CancellationToken cancellationToken = default) =>
        queries.GetUnitsAsync(cancellationToken);
}

public sealed class CreateUnitUseCase(IWarehouseUnitOfWorkFactory factory)
{
    public async Task<OperationResult<long>> ExecuteAsync(CreateUnitRequest request, CancellationToken cancellationToken = default)
    {
        var domain = MeasurementUnit.Create(request.Name, request.ShortName);
        if (!domain.IsSuccess)
            return OperationResult<long>.Failure(OperationErrorCode.Validation, domain.Error!);

        try
        {
            await using var work = await factory.CreateAsync(cancellationToken);
            if (await work.Units.NameExistsAsync(domain.Value!.Name, null, cancellationToken) ||
                await work.Units.ShortNameExistsAsync(domain.Value.ShortName, null, cancellationToken))
                return OperationResult<long>.Failure(OperationErrorCode.Conflict, "Единица с таким названием или сокращением уже существует.");

            var id = await work.Units.AddAsync(domain.Value, cancellationToken);
            await work.CommitAsync(cancellationToken);
            return OperationResult<long>.Success(id);
        }
        catch (Exception exception)
        {
            return OperationResult<long>.Failure(OperationErrorCode.Persistence, $"Не удалось создать единицу измерения: {exception.Message}");
        }
    }
}

public sealed class UpdateUnitUseCase(IWarehouseUnitOfWorkFactory factory)
{
    public async Task<OperationResult<bool>> ExecuteAsync(UpdateUnitRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var work = await factory.CreateAsync(cancellationToken);
            var unit = await work.Units.GetAsync(request.Id, cancellationToken);
            if (unit is null)
                return OperationResult.Failure(OperationErrorCode.NotFound, "Единица измерения не найдена.");
            if (!unit.IsActive)
                return OperationResult.Failure(OperationErrorCode.Validation, "Удалённую единицу нельзя изменять.");

            var update = unit.Update(request.Name, request.ShortName);
            if (!update.IsSuccess)
                return OperationResult.Failure(OperationErrorCode.Validation, update.Error!);

            if (await work.Units.NameExistsAsync(unit.Name, unit.Id, cancellationToken) ||
                await work.Units.ShortNameExistsAsync(unit.ShortName, unit.Id, cancellationToken))
                return OperationResult.Failure(OperationErrorCode.Conflict, "Единица с таким названием или сокращением уже существует.");

            await work.Units.UpdateAsync(unit, cancellationToken);
            await work.CommitAsync(cancellationToken);
            return OperationResult.Success();
        }
        catch (Exception exception)
        {
            return OperationResult.Failure(OperationErrorCode.Persistence, $"Не удалось изменить единицу измерения: {exception.Message}");
        }
    }
}

public sealed class DeactivateUnitUseCase(IWarehouseUnitOfWorkFactory factory)
{
    public async Task<OperationResult<bool>> ExecuteAsync(long id, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var work = await factory.CreateAsync(cancellationToken);
            var unit = await work.Units.GetAsync(id, cancellationToken);
            if (unit is null)
                return OperationResult.Failure(OperationErrorCode.NotFound, "Единица измерения не найдена.");
            if (await work.Items.HasActiveByUnitAsync(id, cancellationToken))
                return OperationResult.Failure(OperationErrorCode.DependencyExists, "Единица используется активной номенклатурой.");

            unit.Deactivate();
            await work.Units.UpdateAsync(unit, cancellationToken);
            await work.CommitAsync(cancellationToken);
            return OperationResult.Success();
        }
        catch (Exception exception)
        {
            return OperationResult.Failure(OperationErrorCode.Persistence, $"Не удалось удалить единицу измерения: {exception.Message}");
        }
    }
}
