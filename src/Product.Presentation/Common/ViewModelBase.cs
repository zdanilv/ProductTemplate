using ReactiveUI;

namespace Product.Presentation.Common;

public abstract class ViewModelBase : ReactiveObject;

public interface IActiveRow
{
    bool IsActive { get; }
    double Opacity { get; }
}

public interface IRefreshablePage
{
    Task RefreshAsync(CancellationToken cancellationToken = default);
}
