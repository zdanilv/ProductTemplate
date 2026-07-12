using Product.Application.Contracts;
using Product.Application.Units;
using Product.Presentation.Common;
using Product.Presentation.Dialogs;
using Product.Presentation.Navigation;
using ReactiveUI;

namespace Product.Presentation.Features.Units;

public sealed class UnitsPageViewModel(
    GetUnitsUseCase getUnits,
    DeactivateUnitUseCase deactivate,
    IDialogService dialogs,
    IConfirmationDialogService confirmations,
    IViewModelFactory factory) : CrudPageViewModelBase<UnitRowViewModel>(allowDelete: true)
{
    protected override async Task<IReadOnlyList<UnitRowViewModel>> LoadRowsAsync(CancellationToken cancellationToken) =>
        (await getUnits.ExecuteAsync(cancellationToken)).Select(UnitRowViewModel.FromDto).ToList();

    protected override async Task CreateAsync()
    {
        var editor = factory.Create<UnitEditorViewModel>();
        if (await dialogs.ShowEditorAsync(editor))
            await RefreshAsync();
    }

    protected override async Task EditAsync(UnitRowViewModel row)
    {
        var editor = factory.Create<UnitEditorViewModel>(row);
        if (await dialogs.ShowEditorAsync(editor))
            await RefreshAsync();
    }

    protected override async Task DeleteAsync(UnitRowViewModel row)
    {
        if (!await confirmations.ConfirmAsync("Удаление", $"Пометить единицу «{row.Name}» как удалённую?"))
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

public sealed class UnitEditorViewModel : EditorViewModelBase
{
    private readonly CreateUnitUseCase _create;
    private readonly UpdateUnitUseCase _update;
    private readonly UnitRowViewModel? _existing;
    private string _name;
    private string _shortName;

    public UnitEditorViewModel(CreateUnitUseCase create, UpdateUnitUseCase update, UnitRowViewModel? existing = null)
    {
        _create = create;
        _update = update;
        _existing = existing;
        _name = existing?.Name ?? string.Empty;
        _shortName = existing?.ShortName ?? string.Empty;
    }

    public string Title => _existing is null ? "Создание единицы измерения" : "Изменение единицы измерения";
    public string IdText => _existing?.Id.ToString() ?? "Будет присвоено после сохранения";

    public string Name
    {
        get => _name;
        set => this.RaiseAndSetIfChanged(ref _name, value);
    }

    public string ShortName
    {
        get => _shortName;
        set => this.RaiseAndSetIfChanged(ref _shortName, value);
    }

    protected override async Task<bool> SaveAsync(CancellationToken cancellationToken)
    {
        if (_existing is null)
        {
            var create = await _create.ExecuteAsync(new CreateUnitRequest(Name, ShortName), cancellationToken);
            ErrorMessage = create.Error?.Message;
            return create.IsSuccess;
        }

        var update = await _update.ExecuteAsync(new UpdateUnitRequest(_existing.Id, Name, ShortName), cancellationToken);
        ErrorMessage = update.Error?.Message;
        return update.IsSuccess;
    }
}
