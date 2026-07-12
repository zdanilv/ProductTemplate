using Avalonia.Controls;
using Product.Desktop.Platform;

namespace Product.Desktop.Views.Units;

public partial class UnitEditorWindow : Window
{
    public UnitEditorWindow()
    {
        InitializeComponent();
        EditorWindowBinder.Attach(this);
    }
}
