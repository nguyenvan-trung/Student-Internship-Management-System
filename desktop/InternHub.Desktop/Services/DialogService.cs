using System.Collections.ObjectModel;
using System.Windows.Input;
using InternHub.Desktop.Mvvm;

namespace InternHub.Desktop.Services;

/// <summary>
/// In-window modal dialogs. A dialog is a <see cref="DialogViewModel"/>; its view is found by convention
/// (ViewModels.FooDialogViewModel → Views.FooDialogView), so new dialogs need no registration.
/// Dialogs stack, so a form dialog can open a confirmation on top of itself.
/// </summary>
public sealed class DialogService
{
    public ObservableCollection<DialogViewModel> Stack { get; } = [];

    public Task<bool> ShowAsync(DialogViewModel dialog)
    {
        dialog.Attach(this);
        Stack.Add(dialog);
        return dialog.Result;
    }

    internal void Remove(DialogViewModel dialog) => Stack.Remove(dialog);

    /// <summary>Close the top-most dialog as cancelled (Esc key).</summary>
    public void CancelTop()
    {
        if (Stack.Count > 0) Stack[^1].Close(false);
    }

    public async Task<(bool Ok, string Reason)> ConfirmAsync(
        string title, string? text = null, string confirmLabel = "Xác nhận", bool danger = false,
        string? reasonLabel = null, bool reasonRequired = false, string? reasonPlaceholder = null)
    {
        var vm = new ConfirmDialogViewModel
        {
            Title = title,
            Text = text,
            ConfirmLabel = confirmLabel,
            Danger = danger,
            ReasonLabel = reasonLabel,
            ReasonRequired = reasonRequired,
            ReasonPlaceholder = reasonPlaceholder ?? (reasonRequired ? "Bắt buộc" : "Không bắt buộc"),
        };
        var ok = await ShowAsync(vm);
        return (ok, vm.Reason.Trim());
    }
}

/// <summary>Base for every modal dialog. Call <see cref="Close"/> to finish it.</summary>
public abstract class DialogViewModel : ObservableObject
{
    private readonly TaskCompletionSource<bool> _tcs = new();
    private DialogService? _owner;
    private string _title = "";
    private string? _subtitle;

    public string Title { get => _title; set => Set(ref _title, value); }
    public string? Subtitle { get => _subtitle; set => Set(ref _subtitle, value); }
    public virtual double Width => 520;

    public Task<bool> Result => _tcs.Task;
    public ICommand CancelCommand => new RelayCommand(() => Close(false));

    internal void Attach(DialogService owner) => _owner = owner;

    public void Close(bool ok)
    {
        _owner?.Remove(this);
        _tcs.TrySetResult(ok);
    }
}

public sealed class ConfirmDialogViewModel : DialogViewModel
{
    private string _reason = "";
    private string? _reasonError;

    public string? Text { get; init; }
    public bool HasText => !string.IsNullOrWhiteSpace(Text);
    public string ConfirmLabel { get; init; } = "Xác nhận";
    public bool Danger { get; init; }
    public string? ReasonLabel { get; init; }
    public bool AsksReason => ReasonLabel is not null;
    public bool ReasonRequired { get; init; }
    public string ReasonPlaceholder { get; init; } = "";
    public override double Width => 460;

    public string Reason { get => _reason; set { Set(ref _reason, value); ReasonError = null; } }
    public string? ReasonError { get => _reasonError; set => Set(ref _reasonError, value); }

    public ICommand OkCommand => new RelayCommand(() =>
    {
        if (ReasonRequired && string.IsNullOrWhiteSpace(Reason))
        {
            ReasonError = "Vui lòng nhập lý do.";
            return;
        }
        Close(true);
    });
}
