using System.Collections.ObjectModel;
using Product.Application.Common;
using Product.Application.Contracts;
using Product.Application.Items;
using Product.Application.Receipts;
using Product.Presentation.Common;
using Product.Presentation.Dialogs;
using Product.Presentation.Navigation;
using ReactiveUI;

namespace Product.Presentation.Features.Receipts;

public sealed class ReceiptsPageViewModel(
    GetReceiptsUseCase getReceipts,
    IDialogService dialogs,
    IViewModelFactory factory) : CrudPageViewModelBase<ReceiptRowViewModel>(allowDelete: false)
{
    protected override async Task<IReadOnlyList<ReceiptRowViewModel>> LoadRowsAsync(CancellationToken cancellationToken) =>
        (await getReceipts.ExecuteAsync(cancellationToken)).Select(ReceiptRowViewModel.FromDto).ToList();

    protected override async Task CreateAsync()
    {
        var editor = factory.Create<ReceiptEditorViewModel>();
        if (await dialogs.ShowEditorAsync(editor))
            await RefreshAsync();
    }

    protected override async Task EditAsync(ReceiptRowViewModel row)
    {
        var editor = factory.Create<ReceiptEditorViewModel>(row);
        if (await dialogs.ShowEditorAsync(editor))
            await RefreshAsync();
    }
}

public sealed class ReceiptEditorViewModel : EditorViewModelBase
{
    private readonly CreateReceiptUseCase _create;
    private readonly UpdateReceiptUseCase _update;
    private readonly GetItemLookupsUseCase _getItems;
    private readonly ReceiptRowViewModel? _existing;
    private LookupDto? _selectedItem;
    private string _quantity;
    private string _price;
    private DateTimeOffset? _operationDate;
    private string? _note;

    public ReceiptEditorViewModel(
        CreateReceiptUseCase create,
        UpdateReceiptUseCase update,
        GetItemLookupsUseCase getItems,
        ReceiptRowViewModel? existing = null)
    {
        _create = create;
        _update = update;
        _getItems = getItems;
        _existing = existing;
        _quantity = existing?.QuantityText ?? string.Empty;
        _price = existing?.PriceText ?? "0,00";
        _operationDate = existing is null
            ? new DateTimeOffset(DateTime.Today)
            : new DateTimeOffset(existing.OperationDate.ToDateTime(TimeOnly.MinValue));
        _note = existing?.Note;
    }

    public string Title => _existing is null ? "Создание прихода" : "Изменение прихода";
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

    public string Price
    {
        get => _price;
        set => this.RaiseAndSetIfChanged(ref _price, value);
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
        if (!DecimalParser.TryParse(Quantity, out var quantity) || !DecimalParser.TryParse(Price, out var price))
        {
            ErrorMessage = "Количество и цена должны быть числами.";
            return false;
        }

        var date = DateOnly.FromDateTime(OperationDate.Value.Date);
        if (_existing is null)
        {
            OperationResult<long> result = await _create.ExecuteAsync(
                new CreateReceiptRequest(SelectedItem.Id, quantity, price, date, Note), cancellationToken);
            ErrorMessage = result.Error?.Message;
            return result.IsSuccess;
        }

        var update = await _update.ExecuteAsync(
            new UpdateReceiptRequest(_existing.Id, SelectedItem.Id, quantity, price, date, Note), cancellationToken);
        ErrorMessage = update.Error?.Message;
        return update.IsSuccess;
    }
}
