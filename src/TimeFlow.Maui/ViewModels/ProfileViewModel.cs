using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using TimeFlow.Maui.Services;

namespace TimeFlow.Maui.ViewModels;

public class ProfileViewModel : INotifyPropertyChanged
{
    private readonly ApiClient _api;
    private readonly AuthService _auth;
    private string _fullName = "";
    private string _email = "";
    private string _initials = "?";
    private string _employeeCode = "-";
    private string _position = "-";
    private string _department = "-";
    private string _shift = "-";
    private string _hireDate = "-";

    public string FullName { get => _fullName; set => SetProperty(ref _fullName, value); }
    public string Email { get => _email; set => SetProperty(ref _email, value); }
    public string Initials { get => _initials; set => SetProperty(ref _initials, value); }
    public string EmployeeCode { get => _employeeCode; set => SetProperty(ref _employeeCode, value); }
    public string Position { get => _position; set => SetProperty(ref _position, value); }
    public string Department { get => _department; set => SetProperty(ref _department, value); }
    public string Shift { get => _shift; set => SetProperty(ref _shift, value); }
    public string HireDate { get => _hireDate; set => SetProperty(ref _hireDate, value); }

    public ICommand LogoutCommand { get; }
    public ICommand RefreshCommand { get; }

    private bool _isBusy;
    public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }

    public record EmployeeDto(int Id, string FullName, string EmployeeCode, string? Position, DateTime HireDate, string? Department, ShiftDto? Shift);
    public record ShiftDto(string Name, string StartTime, string EndTime);

    public ProfileViewModel(ApiClient api, AuthService auth)
    {
        _api = api;
        _auth = auth;
        LogoutCommand = new Command(async () => await DoLogoutAsync());
        RefreshCommand = new Command(async () => await LoadAsync());
    }

    public async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            FullName = _auth.FullName ?? "";
            Email = _auth.Email ?? "";
            Initials = MakeInitials(FullName);

            var emp = await SafeGetAsync<EmployeeDto>("api/attendance/me");
            if (emp != null)
            {
                EmployeeCode = emp.EmployeeCode;
                Position = emp.Position ?? "-";
                Department = emp.Department ?? "-";
                Shift = emp.Shift != null ? $"{emp.Shift.Name} ({Trim(emp.Shift.StartTime)} - {Trim(emp.Shift.EndTime)})" : "-";
                HireDate = emp.HireDate.ToString("dd/MM/yyyy");
            }
        }
        catch { }
        finally { IsBusy = false; }
    }

    private async Task DoLogoutAsync()
    {
        bool confirm = await Application.Current!.Windows[0].Page!.DisplayAlert(
            "Đăng xuất", "Bạn chắc chắn muốn đăng xuất?", "Đăng xuất", "Huỷ");
        if (!confirm) return;
        _auth.Logout();
        await Shell.Current.GoToAsync("//login");
    }

    private async Task<T?> SafeGetAsync<T>(string path)
    {
        try { return await _api.GetAsync<T>(path); }
        catch { return default; }
    }

    private static string MakeInitials(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var s = string.Concat(parts.Select(p => p[0])).ToUpper();
        return s.Length > 2 ? s[^2..] : s;
    }

    private static string Trim(string s)
    {
        var parts = s.Split(':');
        return parts.Length >= 2 ? $"{parts[0]}:{parts[1]}" : s;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
