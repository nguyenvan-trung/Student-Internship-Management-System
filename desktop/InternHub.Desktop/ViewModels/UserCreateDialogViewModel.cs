using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows.Input;
using System.Windows.Media;
using InternHub.Desktop.Models;
using InternHub.Desktop.Mvvm;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.ViewModels;

/// <summary>Admin creates an account with a temporary password (min 6 chars).</summary>
public sealed class UserCreateDialogViewModel : DialogViewModel
{
    private string _fullName = "", _email = "", _password = "";
    private UserRole _role = UserRole.Student;
    private string? _fullNameError, _emailError, _passwordError, _formError;

    public UserCreateDialogViewModel()
    {
        Title = "Tạo tài khoản";
        Subtitle = "Người dùng sẽ đăng nhập bằng email và mật khẩu này.";
        SaveCommand = new AsyncCommand(Save);
    }

    public override double Width => 520;
    public IReadOnlyList<RoleOption> Roles { get; } =
        new[] { UserRole.Student, UserRole.InternshipCoordinator, UserRole.SystemAdministrator }.Select(r => new RoleOption(r, Ui.Of(r).Label)).ToList();

    public string FullName { get => _fullName; set { Set(ref _fullName, value); FullNameError = null; OnPropertyChanged(nameof(PreviewName)); } }
    public string Email { get => _email; set { Set(ref _email, value); EmailError = null; } }
    public string Password { get => _password; set { Set(ref _password, value); PasswordError = null; } }
    public UserRole Role
    {
        get => _role;
        set { Set(ref _role, value); OnPropertyChanged(nameof(PreviewGradient)); OnPropertyChanged(nameof(PreviewRole)); OnPropertyChanged(nameof(PreviewColor)); }
    }

    public string PreviewName => string.IsNullOrWhiteSpace(FullName) ? "Họ và tên" : FullName;
    public string AvatarName => string.IsNullOrWhiteSpace(FullName) ? "?" : FullName;
    public Brush PreviewGradient { get { var (a, b) = Ui.RoleGradient(Role); return Ui.Gradient(a, b); } }
    public string PreviewRole => Ui.Of(Role).Label;
    public Brush PreviewColor => Ui.Of(Role).Color;

    public string? FullNameError { get => _fullNameError; set => Set(ref _fullNameError, value); }
    public string? EmailError { get => _emailError; set => Set(ref _emailError, value); }
    public string? PasswordError { get => _passwordError; set => Set(ref _passwordError, value); }
    public string? FormError { get => _formError; set => Set(ref _formError, value); }

    public ICommand SaveCommand { get; }
    public ICommand GenerateCommand => new RelayCommand(() =>
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
        Password = new string(Enumerable.Range(0, 10).Select(_ => chars[RandomNumberGenerator.GetInt32(chars.Length)]).ToArray()) + "@1";
    });

    private async Task Save()
    {
        FormError = null;
        if (string.IsNullOrWhiteSpace(FullName)) FullNameError = "Nhập họ tên.";
        if (!Regex.IsMatch(Email.Trim(), @"^\S+@\S+\.\S+$")) EmailError = "Email chưa đúng định dạng.";
        if (Password.Length < 6) PasswordError = "Mật khẩu tối thiểu 6 ký tự.";
        if (FullNameError is not null || EmailError is not null || PasswordError is not null) return;
        try
        {
            await AppServices.Api.CreateUserAsync(new CreateUserRequest(Email.Trim(), FullName.Trim(), Password, Role));
            AppServices.Toast.Success("Đã tạo tài khoản", $"{FullName.Trim()} · {Ui.Of(Role).Label}");
            Close(true);
        }
        catch (ApiException e)
        {
            FullNameError = e.FieldError("fullName");
            EmailError = e.FieldError("email") ?? (e.Status == 409 ? e.Message : null);
            PasswordError = e.FieldError("password");
            FormError = e.Status == 409 ? null : e.Message;
        }
        catch (Exception)
        {
            FormError = "Không tạo được tài khoản.";
        }
    }

    public sealed record RoleOption(UserRole Value, string Label);
}
