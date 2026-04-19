using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using TimeFlow.Maui.Services;

namespace TimeFlow.Maui.ViewModels;

public class LoginViewModel : INotifyPropertyChanged
{
    private readonly AuthService _auth;
    private string _email = "";
    private string _password = "";
    private bool _isBusy;
    private string? _error;

    public string Email { get => _email; set => SetProperty(ref _email, value); }
    public string Password { get => _password; set => SetProperty(ref _password, value); }
    public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }
    public string? Error { get => _error; set => SetProperty(ref _error, value); }
    public ICommand LoginCommand { get; }

    public LoginViewModel(AuthService auth)
    {
        _auth = auth;
        LoginCommand = new Command(async () => await LoginAsync(), () => !IsBusy);
    }

    private async Task LoginAsync()
    {
        Error = null;
        IsBusy = true;
        try
        {
            var ok = await _auth.LoginAsync(Email, Password);
            if (ok)
            {
                await Shell.Current.GoToAsync("//home");
            }
            else
            {
                Error = "Email hoặc mật khẩu không đúng.";
            }
        }
        catch (Exception ex)
        {
            Error = "Không kết nối được máy chủ: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
