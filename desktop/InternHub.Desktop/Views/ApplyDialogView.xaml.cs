using System.Windows.Controls;

namespace InternHub.Desktop.Views;

public partial class ApplyDialogView : UserControl
{
    public ApplyDialogView()
    {
        InitializeComponent();
        Loaded += (_, _) => Letter.Focus();
    }
}
