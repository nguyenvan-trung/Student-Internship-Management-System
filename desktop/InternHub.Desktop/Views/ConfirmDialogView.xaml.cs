using System.Windows;
using System.Windows.Controls;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.Views;

public partial class ConfirmDialogView : UserControl
{
    public ConfirmDialogView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            if (DataContext is not ConfirmDialogViewModel vm) return;
            if (vm.Danger) Ok.Style = (Style)FindResource("BtnDanger");
            if (vm.AsksReason) Reason.Focus();
            else Ok.Focus();
        };
    }
}
