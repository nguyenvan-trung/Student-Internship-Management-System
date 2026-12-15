using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using InternHub.Desktop.ViewModels;

namespace InternHub.Desktop.Views;

public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();
        Loaded += (_, _) => EmailBox.Focus();
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is INotifyPropertyChanged o) o.PropertyChanged -= OnVmChanged;
            if (e.NewValue is INotifyPropertyChanged n) n.PropertyChanged += OnVmChanged;
        };
    }

    // PasswordBox.Password is not bindable (by design); keep the VM in sync both ways.
    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is LoginViewModel vm && vm.Password != Pwd.Password) vm.Password = Pwd.Password;
    }

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LoginViewModel.Password) && sender is LoginViewModel vm && Pwd.Password != vm.Password)
            Pwd.Password = vm.Password;
    }
}
