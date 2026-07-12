using System.Collections.ObjectModel;
using Product.Application.Common;
using Product.Application.Contracts;
using Product.Application.Issues;
using Product.Application.Items;
using Product.Presentation.Common;
using Product.Presentation.Dialogs;
using Product.Presentation.Navigation;
using ReactiveUI;

namespace Product.Presentation.Features.Issues;

public sealed class IssuesPageViewModel(
    GetIssuesUseCase getIssues,
    IDialogService dialogs,
    IViewModelFactory factory) : CrudPageViewModelBase<IssueRowViewModel>(allowDelete: false)
{
    protected override async Task<IReadOnlyList<IssueRowViewModel>> LoadRowsAsync(CancellationToken cancellationToken) =>
        (await getIssues.ExecuteAsync(cancellationToken)).Select(IssueRowViewModel.FromDto).ToList();

    protected override async Task CreateAsync()
    {
        var editor = factory.Create<IssueEditorViewModel>();
        if (await dialogs.ShowEditorAsync(editor))
            await RefreshAsync();
    }

    protected override async Task EditAsync(IssueRowViewModel row)
    {
        var editor = factory.Create<IssueEditorViewModel>(row);
        if (await dialogs.ShowEditorAsync(editor))
            await RefreshAsync();
    }
}

public sealed class IssueEditorViewModel : EditorViewModelBase
{
    private readonly CreateIssueUseCase _create;
    private readonly UpdateIssueUseCase _update;
    private readonly GetItemLookupsUseCase _getItems;
    private readonly IssueRowViewModel? _existing;
    private LookupDto? _selectedItem;
    private string _quantity;
    private DateTimeOffset? _operationDate;
    private string? _note;

    public IssueEditorViewModel(
        CreateIssueUseCase create,
        UpdateIssueUseCase update,
        GetItemLookupsUseCase getItems,
        IssueRowViewModel? existing = null)
    {
        _create = create;
        _update = update;
        _getItems = getItems;
        _existing = existing;
        _quantity = existing?.QuantityText ?? string.Empty;
        _operationDate = existing is null
            ? new DateTimeOffset(DateTime.Today)
            : new DateTimeOffset(existing.OperationDate.ToDateTime(TimeOnly.MinValue));
        _note = existing?.Note;
    }

    public string Title => _existing is null ? "Создание расхода" : "Изменение расхода";
    public string IdText => _existing?.Id.ToString() ?? "Будет присвоено после сохранения";
    public string DocumentNumberText => _existing?.DocumentNumber ?? "Будет присвоено после сохранения";
    public string CreatedAtText => _existing?.CreatedAtText ?? "Будет присвоено после сохранения";
    public ObservableCollection<LookupDto> Items { get; } = [];

    public LookupDto? SelectedItem
    {
        get => _selectedItem;
        set => this.RaiseAndSetIfChanged(ref _selectedItem, value);
    }

    public string Quantity
    {
        get => _quantity;
        set => this.RaiseAndSetIfChanged(ref _quantity, value);
    }

    public DateTimeOffset? OperationDate
    {
        get => _operationDate;
        set => this.RaiseAndSetIfChanged(ref _operationDate, value);
    }

    public string? Note
    {
        get => _note;
        set => this.RaiseAndSetIfChanged(ref _note, value);
    }

    public override async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        Items.Clear();
        foreach (var value in await _getItems.ExecuteAsync(_existing?.ItemId, cancellationToken))
            Items.Add(value);
        SelectedItem = Items.FirstOrDefault(x => x.Id == _existing?.ItemId);
    }

    protected override async Task<bool> SaveAsync(CancellationToken cancellationToken)
    {
        if (SelectedItem is null || OperationDate is null)
        {
            ErrorMessage = "Необходимо выбрать номенклатуру и дату операции.";
            return false;
        }
        if (!DecimalParser.TryParse(Quantity, out var quantity))
        {
            ErrorMessage = "Количество должно быть числом.";
            return false;
        }

        var date = DateOnly.FromDateTime(OperationDate.Value.Date);
        if (_existing is null)
        {
            OperationResult<long> result = await _create.ExecuteAsync(
                new CreateIssueRequest(SelectedItem.Id, quantity, date, Note), cancellationToken);
            ErrorMessage = result.Error?.Message;
            return result.IsSuccess;
        }

        var update = await _update.ExecuteAsync(
            new UpdateIssueRequest(_existing.Id, SelectedItem.Id, quantity, date, Note), cancellationToken);
        ErrorMessage = update.Error?.Message;
        return update.IsSuccess;
    }
}
