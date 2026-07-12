using Avalonia.Controls;
using Product.Desktop.Platform;

namespace Product.Desktop.Views.Receipts;

public partial class ReceiptEditorWindow : Window
{
    public ReceiptEditorWindow()
    {
        InitializeComponent();
        EditorWindowBinder.Attach(this);
    }
}
