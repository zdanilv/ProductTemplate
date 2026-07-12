using System.Reactive;
using Product.Presentation.Common;
using ReactiveUI;

namespace Product.Presentation.Dialogs;

public interface IDialogService
{
    Task<bool> ShowEditorAsync(EditorViewModelBase viewModel, CancellationToken cancellationToken = default);
}

public interface IConfirmationDialogService
{
    Task<bool> ConfirmAsync(string title, string message, CancellationToken cancellationToken = default);
}

public abstract class EditorViewModelBase : ViewModelBase
{
    private string? _errorMessage;
    private bool _isBusy;

    protected EditorViewModelBase()
    {
        SaveCommand = ReactiveCommand.CreateFromTask(SaveCoreAsync);
        CancelCommand = ReactiveCommand.Create(() => CloseRequested?.Invoke(false));
    }

    public event Action<bool>? CloseRequested;

    public string? ErrorMessage
    {
        get => _errorMessage;
        protected set
        {
            this.RaiseAndSetIfChanged(ref _errorMessage, value);
            this.RaisePropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool IsBusy
    {
        get => _isBusy;
        private set => this.RaiseAndSetIfChanged(ref _isBusy, value);
    }

    public ReactiveCommand<Unit, Unit> SaveCommand { get; }
    public ReactiveCommand<Unit, Unit> CancelCommand { get; }

    public virtual Task InitializeAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    protected abstract Task<bool> SaveAsync(CancellationToken cancellationToken);

    private async Task SaveCoreAsync(CancellationToken cancellationToken)
    {
        if (IsBusy)
            return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            if (await SaveAsync(cancellationToken))
                CloseRequested?.Invoke(true);
        }
        catch (Exception exception)
        {
            ErrorMessage = exception.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
