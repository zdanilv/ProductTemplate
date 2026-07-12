using Product.Application.Abstractions;
using Product.Application.Common;
using Product.Application.Contracts;
using Product.Domain.Receipts;
using Product.Domain.Warehouse;

namespace Product.Application.Receipts;

public sealed class GetReceiptsUseCase(IWarehouseQueries queries)
{
    public Task<IReadOnlyList<ReceiptRowDto>> ExecuteAsync(CancellationToken cancellationToken = default) =>
        queries.GetReceiptsAsync(cancellationToken);
}

public sealed class CreateReceiptUseCase(IWarehouseUnitOfWorkFactory factory, IClock clock)
{
    public async Task<OperationResult<long>> ExecuteAsync(CreateReceiptRequest request, CancellationToken cancellationToken = default)
    {
        var domain = Receipt.Create(request.ItemId, request.Quantity, request.Price, request.OperationDate, request.Note, clock.UtcNow);
        if (!domain.IsSuccess)
            return OperationResult<long>.Failure(OperationErrorCode.Validation, domain.Error!);

        try
        {
            await using var work = await factory.CreateAsync(cancellationToken);
            var item = await work.Items.GetAsync(request.ItemId, cancellationToken);
            if (item is null || !item.IsActive)
                return OperationResult<long>.Failure(OperationErrorCode.Validation, "Для прихода необходимо выбрать активную номенклатуру.");

            var id = await work.Receipts.AddAsync(domain.Value!, cancellationToken);
            domain.Value!.AssignIdentity(id);
            await work.Receipts.SetDocumentNumberAsync(id, domain.Value.DocumentNumber!.Value.Value, cancellationToken);
            await work.CommitAsync(cancellationToken);
            return OperationResult<long>.Success(id);
        }
        catch (Exception exception)
        {
            return OperationResult<long>.Failure(OperationErrorCode.Persistence, $"Не удалось создать приход: {exception.Message}");
        }
    }
}

public sealed class UpdateReceiptUseCase(IWarehouseUnitOfWorkFactory factory)
{
    public async Task<OperationResult<bool>> ExecuteAsync(UpdateReceiptRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var work = await factory.CreateAsync(cancellationToken);
            var receipt = await work.Receipts.GetAsync(request.Id, cancellationToken);
            if (receipt is null)
                return OperationResult.Failure(OperationErrorCode.NotFound, "Приход не найден.");

            var targetItem = await work.Items.GetAsync(request.ItemId, cancellationToken);
            if (targetItem is null || (!targetItem.IsActive && targetItem.Id != receipt.ItemId))
                return OperationResult.Failure(OperationErrorCode.Validation, "Новая номенклатура должна быть активна.");

            var quantity = Quantity.Create(request.Quantity);
            if (!quantity.IsSuccess)
                return OperationResult.Failure(OperationErrorCode.Validation, quantity.Error!);

            if (receipt.ItemId == request.ItemId)
            {
                var current = await work.Stock.GetCurrentAsync(receipt.ItemId, cancellationToken);
                var balance = StockBalance.EnsureProjected(current, request.Quantity - receipt.Quantity.Value);
                if (!balance.IsSuccess)
                    return OperationResult.Failure(OperationErrorCode.InsufficientStock, balance.Error!);
            }
            else
            {
                var oldCurrent = await work.Stock.GetCurrentAsync(receipt.ItemId, cancellationToken);
                var oldBalance = StockBalance.EnsureProjected(oldCurrent, -receipt.Quantity.Value);
                if (!oldBalance.IsSuccess)
                    return OperationResult.Failure(OperationErrorCode.InsufficientStock, oldBalance.Error!);
            }

            var update = receipt.Update(request.ItemId, request.Quantity, request.Price, request.OperationDate, request.Note);
            if (!update.IsSuccess)
                return OperationResult.Failure(OperationErrorCode.Validation, update.Error!);

            await work.Receipts.UpdateAsync(receipt, cancellationToken);
            await work.CommitAsync(cancellationToken);
            return OperationResult.Success();
        }
        catch (Exception exception)
        {
            return OperationResult.Failure(OperationErrorCode.Persistence, $"Не удалось изменить приход: {exception.Message}");
        }
    }
}
