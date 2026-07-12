using Product.Application.Categories;
using Product.Application.Contracts;
using Product.Presentation.Common;
using Product.Presentation.Dialogs;
using Product.Presentation.Navigation;
using ReactiveUI;

namespace Product.Presentation.Features.Categories;

public sealed class CategoriesPageViewModel(
    GetCategoriesUseCase getCategories,
    DeactivateCategoryUseCase deactivate,
    IDialogService dialogs,
    IConfirmationDialogService confirmations,
    IViewModelFactory factory) : CrudPageViewModelBase<CategoryRowViewModel>(allowDelete: true)
{
    protected override async Task<IReadOnlyList<CategoryRowViewModel>> LoadRowsAsync(CancellationToken cancellationToken) =>
        (await getCategories.ExecuteAsync(cancellationToken)).Select(CategoryRowViewModel.FromDto).ToList();

    protected override async Task CreateAsync()
    {
        var editor = factory.Create<CategoryEditorViewModel>();
        if (await dialogs.ShowEditorAsync(editor))
            await RefreshAsync();
    }

    protected override async Task EditAsync(CategoryRowViewModel row)
    {
        var editor = factory.Create<CategoryEditorViewModel>(row);
        if (await dialogs.ShowEditorAsync(editor))
            await RefreshAsync();
    }

    protected override async Task DeleteAsync(CategoryRowViewModel row)
    {
        if (!await confirmations.ConfirmAsync("Удаление", $"Пометить категорию «{row.Name}» как удалённую?"))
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

public sealed class CategoryEditorViewModel : EditorViewModelBase
{
    private readonly CreateCategoryUseCase _create;
    private readonly UpdateCategoryUseCase _update;
    private readonly CategoryRowViewModel? _existing;
    private string _name;

    public CategoryEditorViewModel(CreateCategoryUseCase create, UpdateCategoryUseCase update, CategoryRowViewModel? existing = null)
    {
        _create = create;
        _update = update;
        _existing = existing;
        _name = existing?.Name ?? string.Empty;
    }

    public string Title => _existing is null ? "Создание категории" : "Изменение категории";
    public string IdText => _existing?.Id.ToString() ?? "Будет присвоено после сохранения";

    public string Name
    {
        get => _name;
        set => this.RaiseAndSetIfChanged(ref _name, value);
    }

    protected override async Task<bool> SaveAsync(CancellationToken cancellationToken)
    {
        if (_existing is null)
        {
            var create = await _create.ExecuteAsync(new CreateCategoryRequest(Name), cancellationToken);
            ErrorMessage = create.Error?.Message;
            return create.IsSuccess;
        }

        var update = await _update.ExecuteAsync(new UpdateCategoryRequest(_existing.Id, Name), cancellationToken);
        ErrorMessage = update.Error?.Message;
        return update.IsSuccess;
    }
}
