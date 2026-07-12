using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Linq;
using ReactiveUI;

namespace Product.Presentation.Common;

public abstract class CrudPageViewModelBase<TRow> : ViewModelBase, IRefreshablePage
    where TRow : class, IActiveRow
{
    private TRow? _selectedRow;
    private string? _errorMessage;
    private bool _isBusy;

    protected CrudPageViewModelBase(bool allowDelete)
    {
        var hasActiveSelection = this.WhenAnyValue(x => x.SelectedRow)
            .Select(row => row?.IsActive == true);

        RefreshCommand = ReactiveCommand.CreateFromTask(() => RefreshAsync());
        CreateCommand = ReactiveCommand.CreateFromTask(RunCreateAsync);
        EditCommand = ReactiveCommand.CreateFromTask(RunEditAsync, hasActiveSelection);
        DeleteCommand = ReactiveCommand.CreateFromTask(RunDeleteAsync,
            allowDelete ? hasActiveSelection : Observable.Return(false));
        DeleteToolTip = allowDelete ? "Пометить выбранную запись как удалённую" : "Удаление операций запрещено";
    }

    public ObservableCollection<TRow> Rows { get; } = [];

    public TRow? SelectedRow
    {
        get => _selectedRow;
        set => this.RaiseAndSetIfChanged(ref _selectedRow, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        protected set => this.RaiseAndSetIfChanged(ref _errorMessage, value);
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool IsBusy
    {
        get => _isBusy;
        private set => this.RaiseAndSetIfChanged(ref _isBusy, value);
    }

    public string DeleteToolTip { get; }
    public ReactiveCommand<Unit, Unit> RefreshCommand { get; }
    public ReactiveCommand<Unit, Unit> CreateCommand { get; }
    public ReactiveCommand<Unit, Unit> EditCommand { get; }
    public ReactiveCommand<Unit, Unit> DeleteCommand { get; }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        await RunBusyAsync(async () =>
        {
            var values = await LoadRowsAsync(cancellationToken);
            Rows.Clear();
            foreach (var value in values)
                Rows.Add(value);
            SelectedRow = null;
        });
    }

    protected abstract Task<IReadOnlyList<TRow>> LoadRowsAsync(CancellationToken cancellationToken);
    protected abstract Task CreateAsync();
    protected abstract Task EditAsync(TRow row);
    protected virtual Task DeleteAsync(TRow row) => Task.CompletedTask;

    private Task RunCreateAsync() => RunBusyAsync(CreateAsync);

    private Task RunEditAsync() => SelectedRow is null ? Task.CompletedTask : RunBusyAsync(() => EditAsync(SelectedRow));

    private Task RunDeleteAsync() => SelectedRow is null ? Task.CompletedTask : RunBusyAsync(() => DeleteAsync(SelectedRow));

    private async Task RunBusyAsync(Func<Task> action)
    {
        if (IsBusy)
            return;

        IsBusy = true;
        ErrorMessage = null;
        this.RaisePropertyChanged(nameof(HasError));
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            ErrorMessage = exception.Message;
            this.RaisePropertyChanged(nameof(HasError));
        }
        finally
        {
            IsBusy = false;
        }
    }
}
