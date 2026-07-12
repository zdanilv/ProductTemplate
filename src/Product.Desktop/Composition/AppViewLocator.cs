using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Product.Desktop.Views.Categories;
using Product.Desktop.Views.Issues;
using Product.Desktop.Views.Items;
using Product.Desktop.Views.Receipts;
using Product.Desktop.Views.Units;
using Product.Presentation.Features.Categories;
using Product.Presentation.Features.Issues;
using Product.Presentation.Features.Items;
using Product.Presentation.Features.Receipts;
using Product.Presentation.Features.Units;

namespace Product.Desktop.Composition;

public sealed class AppViewLocator : IDataTemplate
{
    public Control Build(object? data) => data switch
    {
        ReceiptsPageViewModel => new ReceiptsView(),
        IssuesPageViewModel => new IssuesView(),
        ItemsPageViewModel => new ItemsView(),
        CategoriesPageViewModel => new CategoriesView(),
        UnitsPageViewModel => new UnitsView(),
        _ => new TextBlock { Text = $"View не найден для {data?.GetType().Name ?? "null"}" }
    };

    public bool Match(object? data) => data is
        ReceiptsPageViewModel or IssuesPageViewModel or ItemsPageViewModel or CategoriesPageViewModel or UnitsPageViewModel;
}
