using Product.Presentation.Common;
using Product.Presentation.Features.Categories;
using Product.Presentation.Features.Issues;
using Product.Presentation.Features.Items;
using Product.Presentation.Features.Receipts;
using Product.Presentation.Features.Units;
using ReactiveUI;

namespace Product.Presentation.Shell;

public sealed class ShellViewModel : ViewModelBase
{
    private readonly IRefreshablePage[] _pages;
    private int _selectedIndex;

    public ShellViewModel(
        ReceiptsPageViewModel receipts,
        IssuesPageViewModel issues,
        ItemsPageViewModel items,
        CategoriesPageViewModel categories,
        UnitsPageViewModel units)
    {
        Receipts = receipts;
        Issues = issues;
        Items = items;
        Categories = categories;
        Units = units;
        _pages = [receipts, issues, items, categories, units];
    }

    public ReceiptsPageViewModel Receipts { get; }
    public IssuesPageViewModel Issues { get; }
    public ItemsPageViewModel Items { get; }
    public CategoriesPageViewModel Categories { get; }
    public UnitsPageViewModel Units { get; }

    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (value < 0 || value >= _pages.Length || value == _selectedIndex)
                return;

            this.RaiseAndSetIfChanged(ref _selectedIndex, value);
            _ = RefreshSelectedAsync();
        }
    }

    public Task InitializeAsync(CancellationToken cancellationToken = default) =>
        _pages[_selectedIndex].RefreshAsync(cancellationToken);

    private async Task RefreshSelectedAsync()
    {
        try
        {
            await _pages[_selectedIndex].RefreshAsync();
        }
        catch
        {
            // Each page turns load failures into its own ErrorMessage.
        }
    }
}
