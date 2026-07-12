using Avalonia.Controls;
using Product.Desktop.Platform;

namespace Product.Desktop.Views.Items;

public partial class ItemEditorWindow : Window
{
    public ItemEditorWindow()
    {
        InitializeComponent();
        EditorWindowBinder.Attach(this);
    }
}
