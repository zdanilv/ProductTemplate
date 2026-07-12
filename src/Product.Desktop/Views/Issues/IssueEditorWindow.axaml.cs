using Avalonia.Controls;
using Product.Desktop.Platform;

namespace Product.Desktop.Views.Issues;

public partial class IssueEditorWindow : Window
{
    public IssueEditorWindow()
    {
        InitializeComponent();
        EditorWindowBinder.Attach(this);
    }
}
