using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Product.Desktop.Views;
using Product.Desktop.Views.Receipts;

namespace Product.HeadlessTests;

public sealed class ShellHeadlessTests
{
    [AvaloniaFact]
    public void MainShell_Should_Contain_Five_Russian_Tabs_In_Required_Order()
    {
        var shell = new MainShellView();
        var tabControl = shell.GetLogicalDescendants().OfType<TabControl>().Single();
        var headers = tabControl.Items.Cast<TabItem>().Select(x => x.Header?.ToString() ?? string.Empty).ToArray();

        Assert.Equal(
            ["Приход", "Расход", "Номенклатура", "Категории номенклатуры", "Единицы измерения"],
            headers);
    }

    [AvaloniaFact]
    public void ReceiptEditor_Should_Contain_Required_Input_Control_Types()
    {
        var editor = new ReceiptEditorWindow();
        var controls = editor.GetLogicalDescendants().ToList();

        Assert.True(controls.OfType<TextBox>().Count() >= 3);
        Assert.Single(controls.OfType<DatePicker>());
        Assert.Single(controls.OfType<ComboBox>());
    }
}
