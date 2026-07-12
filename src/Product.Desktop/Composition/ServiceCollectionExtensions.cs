using Microsoft.Extensions.DependencyInjection;
using Product.Desktop.Platform;
using Product.Desktop.Views;
using Product.Presentation.Dialogs;

namespace Product.Desktop.Composition;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDesktopServices(this IServiceCollection services)
    {
        services.AddSingleton<MainWindow>();
        services.AddSingleton<IDialogService, AvaloniaDialogService>();
        services.AddSingleton<IConfirmationDialogService, AvaloniaConfirmationDialogService>();
        return services;
    }
}
