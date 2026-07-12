using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Product.Desktop.Views;
using Product.Presentation.Dialogs;

namespace Product.Desktop.Platform;

public sealed class AvaloniaConfirmationDialogService(MainWindow owner) : IConfirmationDialogService
{
    public async Task<bool> ConfirmAsync(string title, string message, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var yes = new Button { Content = "Удалить", MinWidth = 90 };
        var no = new Button { Content = "Отмена", MinWidth = 90 };
        var dialog = new Window
        {
            Title = title,
            Width = 430,
            Height = 190,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new Grid
            {
                RowDefinitions = new RowDefinitions("*,Auto"),
                Margin = new Thickness(20),
                Children =
                {
                    new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                    new StackPanel
                    {
                        [Grid.RowProperty] = 1,
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Spacing = 8,
                        Children = { no, yes }
                    }
                }
            }
        };

        yes.Click += (_, _) => dialog.Close(true);
        no.Click += (_, _) => dialog.Close(false);
        return await dialog.ShowDialog<bool>(owner);
    }
}
