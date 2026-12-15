using System.Windows.Controls;
using System.Windows.Input;
using InternHub.Desktop.ViewModels;

namespace InternHub.Desktop.Views;

public partial class CommandPaletteDialogView : UserControl
{
    public CommandPaletteDialogView()
    {
        InitializeComponent();
        Loaded += (_, _) => Q.Focus();
    }

    private CommandPaletteDialogViewModel? Vm => DataContext as CommandPaletteDialogViewModel;

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (Vm is null) return;
        switch (e.Key)
        {
            case Key.Down:
                Vm.MoveCommand.Execute("down");
                break;
            case Key.Up:
                Vm.MoveCommand.Execute("up");
                break;
            case Key.Enter:
                Vm.RunCommand.Execute(null);
                break;
            default:
                return;
        }
        if (Vm.Selected is not null) List.ScrollIntoView(Vm.Selected);
        e.Handled = true;
    }

    private void OnClick(object sender, MouseButtonEventArgs e) => Vm?.RunCommand.Execute(null);
}
