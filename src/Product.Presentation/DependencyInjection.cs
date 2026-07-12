using Microsoft.Extensions.DependencyInjection;
using Product.Presentation.Features.Categories;
using Product.Presentation.Features.Issues;
using Product.Presentation.Features.Items;
using Product.Presentation.Features.Receipts;
using Product.Presentation.Features.Units;
using Product.Presentation.Navigation;
using Product.Presentation.Shell;

namespace Product.Presentation;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddSingleton<IViewModelFactory, ViewModelFactory>();
        services.AddSingleton<ReceiptsPageViewModel>();
        services.AddSingleton<IssuesPageViewModel>();
        services.AddSingleton<ItemsPageViewModel>();
        services.AddSingleton<CategoriesPageViewModel>();
        services.AddSingleton<UnitsPageViewModel>();
        services.AddSingleton<ShellViewModel>();
        return services;
    }
}
