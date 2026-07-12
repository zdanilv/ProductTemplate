using Avalonia.Controls;
using Product.Desktop.Platform;

namespace Product.Desktop.Views.Categories;

public partial class CategoryEditorWindow : Window
{
    public CategoryEditorWindow()
    {
        InitializeComponent();
        EditorWindowBinder.Attach(this);
    }
}
