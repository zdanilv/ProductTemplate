using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Product.Desktop.Views;
using Product.Presentation.Shell;

namespace Product.Desktop;

public partial class App : Avalonia.Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var shell = Program.Services.GetRequiredService<ShellViewModel>();
            var mainWindow = Program.Services.GetRequiredService<MainWindow>();
            mainWindow.DataContext = shell;
            desktop.MainWindow = mainWindow;
            _ = shell.InitializeAsync();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
