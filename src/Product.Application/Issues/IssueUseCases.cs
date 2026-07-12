using Product.Application.Abstractions;
using Product.Application.Common;
using Product.Application.Contracts;
using Product.Domain.Issues;
using Product.Domain.Warehouse;

namespace Product.Application.Issues;

public sealed class GetIssuesUseCase(IWarehouseQueries queries)
{
    public Task<IReadOnlyList<IssueRowDto>> ExecuteAsync(CancellationToken cancellationToken = default) =>
        queries.GetIssuesAsync(cancellationToken);
}

public sealed class CreateIssueUseCase(IWarehouseUnitOfWorkFactory factory, IClock clock)
{
    public async Task<OperationResult<long>> ExecuteAsync(CreateIssueRequest request, CancellationToken cancellationToken = default)
    {
        var domain = Issue.Create(request.ItemId, request.Quantity, request.OperationDate, request.Note, clock.UtcNow);
        if (!domain.IsSuccess)
            return OperationResult<long>.Failure(OperationErrorCode.Validation, domain.Error!);

        try
        {
            await using var work = await factory.CreateAsync(cancellationToken);
            var item = await work.Items.GetAsync(request.ItemId, cancellationToken);
            if (item is null || !item.IsActive)
                return OperationResult<long>.Failure(OperationErrorCode.Validation, "Для расхода необходимо выбрать активную номенклатуру.");

            var current = await work.Stock.GetCurrentAsync(request.ItemId, cancellationToken);
            var balance = StockBalance.EnsureProjected(current, -request.Quantity);
            if (!balance.IsSuccess)
                return OperationResult<long>.Failure(OperationErrorCode.InsufficientStock, balance.Error!);

            var id = await work.Issues.AddAsync(domain.Value!, cancellationToken);
            domain.Value!.AssignIdentity(id);
            await work.Issues.SetDocumentNumberAsync(id, domain.Value.DocumentNumber!.Value.Value, cancellationToken);
            await work.CommitAsync(cancellationToken);
            return OperationResult<long>.Success(id);
        }
        catch (Exception exception)
        {
            return OperationResult<long>.Failure(OperationErrorCode.Persistence, $"Не удалось создать расход: {exception.Message}");
        }
    }
}

public sealed class UpdateIssueUseCase(IWarehouseUnitOfWorkFactory factory)
{
    public async Task<OperationResult<bool>> ExecuteAsync(UpdateIssueRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var work = await factory.CreateAsync(cancellationToken);
            var issue = await work.Issues.GetAsync(request.Id, cancellationToken);
            if (issue is null)
                return OperationResult.Failure(OperationErrorCode.NotFound, "Расход не найден.");

            var targetItem = await work.Items.GetAsync(request.ItemId, cancellationToken);
            if (targetItem is null || (!targetItem.IsActive && targetItem.Id != issue.ItemId))
                return OperationResult.Failure(OperationErrorCode.Validation, "Новая номенклатура должна быть активна.");

            var quantity = Quantity.Create(request.Quantity);
            if (!quantity.IsSuccess)
                return OperationResult.Failure(OperationErrorCode.Validation, quantity.Error!);

            if (issue.ItemId == request.ItemId)
            {
                var current = await work.Stock.GetCurrentAsync(issue.ItemId, cancellationToken);
                var balance = StockBalance.EnsureProjected(current, issue.Quantity.Value - request.Quantity);
                if (!balance.IsSuccess)
                    return OperationResult.Failure(OperationErrorCode.InsufficientStock, balance.Error!);
            }
            else
            {
                var targetCurrent = await work.Stock.GetCurrentAsync(request.ItemId, cancellationToken);
                var targetBalance = StockBalance.EnsureProjected(targetCurrent, -request.Quantity);
                if (!targetBalance.IsSuccess)
                    return OperationResult.Failure(OperationErrorCode.InsufficientStock, targetBalance.Error!);
            }

            var update = issue.Update(request.ItemId, request.Quantity, request.OperationDate, request.Note);
            if (!update.IsSuccess)
                return OperationResult.Failure(OperationErrorCode.Validation, update.Error!);

            await work.Issues.UpdateAsync(issue, cancellationToken);
            await work.CommitAsync(cancellationToken);
            return OperationResult.Success();
        }
        catch (Exception exception)
        {
            return OperationResult.Failure(OperationErrorCode.Persistence, $"Не удалось изменить расход: {exception.Message}");
        }
    }
}
