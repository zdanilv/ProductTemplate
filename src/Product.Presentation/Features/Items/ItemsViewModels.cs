using System.Collections.ObjectModel;
using Product.Application.Common;
using Product.Application.Contracts;
using Product.Application.Items;
using Product.Presentation.Common;
using Product.Presentation.Dialogs;
using Product.Presentation.Navigation;
using ReactiveUI;

namespace Product.Presentation.Features.Items;

public sealed class ItemsPageViewModel(
    GetItemsUseCase getItems,
    DeactivateItemUseCase deactivate,
    IDialogService dialogs,
    IConfirmationDialogService confirmations,
    IViewModelFactory factory) : CrudPageViewModelBase<ItemRowViewModel>(allowDelete: true)
{
    protected override async Task<IReadOnlyList<ItemRowViewModel>> LoadRowsAsync(CancellationToken cancellationToken) =>
        (await getItems.ExecuteAsync(cancellationToken)).Select(ItemRowViewModel.FromDto).ToList();

    protected override async Task CreateAsync()
    {
        var editor = factory.Create<ItemEditorViewModel>();
        if (await dialogs.ShowEditorAsync(editor))
            await RefreshAsync();
    }

    protected override async Task EditAsync(ItemRowViewModel row)
    {
        var editor = factory.Create<ItemEditorViewModel>(row);
        if (await dialogs.ShowEditorAsync(editor))
            await RefreshAsync();
    }

    protected override async Task DeleteAsync(ItemRowViewModel row)
    {
        if (!await confirmations.ConfirmAsync("Удаление", $"Пометить номенклатуру «{row.Name}» как удалённую?"))
            return;

        var result = await deactivate.ExecuteAsync(row.Id);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error!.Message;
            this.RaisePropertyChanged(nameof(HasError));
            return;
        }

        await RefreshAsync();
    }
}

public sealed class ItemEditorViewModel : EditorViewModelBase
{
    private readonly CreateItemUseCase _create;
    private readonly UpdateItemUseCase _update;
    private readonly GetCategoryLookupsUseCase _getCategories;
    private readonly GetUnitLookupsUseCase _getUnits;
    private readonly ItemRowViewModel? _existing;
    private string _article;
    private string _name;
    private LookupDto? _selectedCategory;
    private LookupDto? _selectedUnit;

    public ItemEditorViewModel(
        CreateItemUseCase create,
        UpdateItemUseCase update,
        GetCategoryLookupsUseCase getCategories,
        GetUnitLookupsUseCase getUnits,
        ItemRowViewModel? existing = null)
    {
        _create = create;
        _update = update;
        _getCategories = getCategories;
        _getUnits = getUnits;
        _existing = existing;
        _article = existing?.Article ?? string.Empty;
        _name = existing?.Name ?? string.Empty;
    }

    public string Title => _existing is null ? "Создание номенклатуры" : "Изменение номенклатуры";
    public string IdText => _existing?.Id.ToString() ?? "Будет присвоено после сохранения";
    public string CreatedAtText => _existing?.CreatedAtText ?? "Будет присвоено после сохранения";
    public ObservableCollection<LookupDto> Categories { get; } = [];
    public ObservableCollection<LookupDto> Units { get; } = [];

    public string Article
    {
        get => _article;
        set => this.RaiseAndSetIfChanged(ref _article, value);
    }

    public string Name
    {
        get => _name;
        set => this.RaiseAndSetIfChanged(ref _name, value);
    }

    public LookupDto? SelectedCategory
    {
        get => _selectedCategory;
        set => this.RaiseAndSetIfChanged(ref _selectedCategory, value);
    }

    public LookupDto? SelectedUnit
    {
        get => _selectedUnit;
        set => this.RaiseAndSetIfChanged(ref _selectedUnit, value);
    }

    public override async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        Categories.Clear();
        foreach (var value in await _getCategories.ExecuteAsync(cancellationToken))
            Categories.Add(value);
        Units.Clear();
        foreach (var value in await _getUnits.ExecuteAsync(cancellationToken))
            Units.Add(value);

        SelectedCategory = Categories.FirstOrDefault(x => x.Id == _existing?.CategoryId);
        SelectedUnit = Units.FirstOrDefault(x => x.Id == _existing?.UnitId);
    }

    protected override async Task<bool> SaveAsync(CancellationToken cancellationToken)
    {
        if (SelectedCategory is null || SelectedUnit is null)
        {
            ErrorMessage = "Необходимо выбрать категорию и единицу измерения.";
            return false;
        }

        if (_existing is null)
        {
            OperationResult<long> result = await _create.ExecuteAsync(
                new CreateItemRequest(Article, Name, SelectedCategory.Id, SelectedUnit.Id), cancellationToken);
            ErrorMessage = result.Error?.Message;
            return result.IsSuccess;
        }

        var update = await _update.ExecuteAsync(
            new UpdateItemRequest(_existing.Id, Article, Name, SelectedCategory.Id, SelectedUnit.Id), cancellationToken);
        ErrorMessage = update.Error?.Message;
        return update.IsSuccess;
    }
}
