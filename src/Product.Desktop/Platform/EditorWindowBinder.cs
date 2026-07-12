using Avalonia.Controls;
using Product.Presentation.Dialogs;

namespace Product.Desktop.Platform;

public static class EditorWindowBinder
{
    public static void Attach(Window window)
    {
        EditorViewModelBase? current = null;

        void Close(bool result) => window.Close(result);

        void Rebind()
        {
            if (current is not null)
                current.CloseRequested -= Close;
            current = window.DataContext as EditorViewModelBase;
            if (current is not null)
                current.CloseRequested += Close;
        }

        window.DataContextChanged += (_, _) => Rebind();
        window.Closed += (_, _) =>
        {
            if (current is not null)
                current.CloseRequested -= Close;
        };
        Rebind();
    }
}
