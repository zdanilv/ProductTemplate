using System.Reactive.Linq;
using Product.Application.Abstractions;
using Product.Application.Contracts;
using Product.Application.Receipts;
using Product.Presentation.Dialogs;
using Product.Presentation.Features.Receipts;
using Product.Presentation.Navigation;

namespace Product.UnitTests.Presentation;

public sealed class ReceiptsPageViewModelTests
{
    [Fact]
    public async Task Delete_Command_Should_Always_Be_Disabled()
    {
        var viewModel = new ReceiptsPageViewModel(
            new GetReceiptsUseCase(new EmptyQueries()),
            new NoDialogService(),
            new NoViewModelFactory());

        Assert.False(await viewModel.DeleteCommand.CanExecute.FirstAsync());
    }

    private sealed class NoDialogService : IDialogService
    {
        public Task<bool> ShowEditorAsync(EditorViewModelBase viewModel, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
    }

    private sealed class NoViewModelFactory : IViewModelFactory
    {
        public TViewModel Create<TViewModel>(params object[] parameters) where TViewModel : notnull =>
            throw new NotSupportedException();
    }

    private sealed class EmptyQueries : IWarehouseQueries
    {
        public Task<IReadOnlyList<UnitRowDto>> GetUnitsAsync(CancellationToken cancellationToken = default) => Empty<UnitRowDto>();
        public Task<IReadOnlyList<CategoryRowDto>> GetCategoriesAsync(CancellationToken cancellationToken = default) => Empty<CategoryRowDto>();
        public Task<IReadOnlyList<ItemRowDto>> GetItemsAsync(CancellationToken cancellationToken = default) => Empty<ItemRowDto>();
        public Task<IReadOnlyList<ReceiptRowDto>> GetReceiptsAsync(CancellationToken cancellationToken = default) => Empty<ReceiptRowDto>();
        public Task<IReadOnlyList<IssueRowDto>> GetIssuesAsync(CancellationToken cancellationToken = default) => Empty<IssueRowDto>();
        public Task<IReadOnlyList<LookupDto>> GetUnitLookupsAsync(CancellationToken cancellationToken = default) => Empty<LookupDto>();
        public Task<IReadOnlyList<LookupDto>> GetCategoryLookupsAsync(CancellationToken cancellationToken = default) => Empty<LookupDto>();
        public Task<IReadOnlyList<LookupDto>> GetItemLookupsAsync(long? includeInactiveId = null, CancellationToken cancellationToken = default) => Empty<LookupDto>();

        private static Task<IReadOnlyList<T>> Empty<T>() => Task.FromResult<IReadOnlyList<T>>([]);
    }
}
