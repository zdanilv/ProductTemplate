using Microsoft.Extensions.DependencyInjection;

namespace Product.Presentation.Navigation;

public interface IViewModelFactory
{
    TViewModel Create<TViewModel>(params object[] parameters) where TViewModel : notnull;
}

public sealed class ViewModelFactory(IServiceProvider serviceProvider) : IViewModelFactory
{
    public TViewModel Create<TViewModel>(params object[] parameters) where TViewModel : notnull =>
        ActivatorUtilities.CreateInstance<TViewModel>(serviceProvider, parameters);
}
