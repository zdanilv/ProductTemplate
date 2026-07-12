using Avalonia.Controls;
using Product.Desktop.Views;
using Product.Desktop.Views.Categories;
using Product.Desktop.Views.Issues;
using Product.Desktop.Views.Items;
using Product.Desktop.Views.Receipts;
using Product.Desktop.Views.Units;
using Product.Presentation.Dialogs;
using Product.Presentation.Features.Categories;
using Product.Presentation.Features.Issues;
using Product.Presentation.Features.Items;
using Product.Presentation.Features.Receipts;
using Product.Presentation.Features.Units;

namespace Product.Desktop.Platform;

public sealed class AvaloniaDialogService(MainWindow owner) : IDialogService
{
    public async Task<bool> ShowEditorAsync(EditorViewModelBase viewModel, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await viewModel.InitializeAsync(cancellationToken);

        Window window = viewModel switch
        {
            ReceiptEditorViewModel => new ReceiptEditorWindow(),
            IssueEditorViewModel => new IssueEditorWindow(),
            ItemEditorViewModel => new ItemEditorWindow(),
            CategoryEditorViewModel => new CategoryEditorWindow(),
            UnitEditorViewModel => new UnitEditorWindow(),
            _ => throw new InvalidOperationException($"Неизвестный редактор: {viewModel.GetType().Name}")
        };

        window.DataContext = viewModel;
        return await window.ShowDialog<bool>(owner);
    }
}
