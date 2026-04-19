using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using TimeFlow.Maui.Services;

namespace TimeFlow.Maui.ViewModels;

public class LeaveViewModel : INotifyPropertyChanged
{
    private readonly ApiClient _api;
    private DateTime _startDate = DateTime.Today;
    private DateTime _endDate = DateTime.Today;
    private string? _reason;
    private int _selectedTypeIndex;
    private bool _isBusy;
    private string? _alert;
    private string? _alertColor;

    public DateTime StartDate { get => _startDate; set => SetProperty(ref _startDate, value); }
    public DateTime EndDate { get => _endDate; set => SetProperty(ref _endDate, value); }
    public string? Reason { get => _reason; set => SetProperty(ref _reason, value); }
    public int SelectedTypeIndex { get => _selectedTypeIndex; set => SetProperty(ref _selectedTypeIndex, value); }
    public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }
    public string? Alert { get => _alert; set { SetProperty(ref _alert, value); OnPropertyChanged(nameof(HasAlert)); } }
    public string? AlertColor { get => _alertColor; set => SetProperty(ref _alertColor, value); }
    public bool HasAlert => !string.IsNullOrEmpty(_alert);

    public List<string> Types { get; } = new() { "Nghỉ phép năm", "Nghỉ ốm", "Nghỉ không lương", "Nghỉ thai sản", "Khác" };
    public ObservableCollection<LeaveRow> Items { get; } = new();
    public ICommand RefreshCommand { get; }
    public ICommand SubmitCommand { get; }

    public record LeaveDto(int Id, int Type, DateTime StartDate, DateTime EndDate, string? Reason, int Status, DateTime CreatedAt, int Days);
    public record CreateRequest(int Type, DateTime StartDate, DateTime EndDate, string? Reason);
    public record LeaveRow(string CreatedAt, string TypeLabel, string Range, int Days, string StatusLabel, string StatusColor, string? Reason);

    public LeaveViewModel(ApiClient api)
    {
        _api = api;
        RefreshCommand = new Command(async () => await LoadAsync());
        SubmitCommand = new Command(async () => await SubmitAsync(), () => !IsBusy);
    }

    public async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var list = await SafeGetAsync<List<LeaveDto>>("api/leave") ?? new();
            Items.Clear();
            foreach (var l in list)
            {
                Items.Add(new LeaveRow(
                    l.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy"),
                    MapType(l.Type),
                    $"{l.StartDate:dd/MM} → {l.EndDate:dd/MM}",
                    l.Days,
                    MapStatusLabel(l.Status),
                    MapStatusColor(l.Status),
                    l.Reason));
            }
        }
        catch { }
        finally { IsBusy = false; }
    }

    private async Task SubmitAsync()
    {
        Alert = null;
        if (EndDate < StartDate)
        {
            Alert = "Ngày kết thúc phải sau ngày bắt đầu.";
            AlertColor = "#EF4444";
            return;
        }
        if (string.IsNullOrWhiteSpace(Reason))
        {
            Alert = "Vui lòng nhập lý do.";
            AlertColor = "#EF4444";
            return;
        }

        IsBusy = true;
        (SubmitCommand as Command)?.ChangeCanExecute();
        try
        {
            var resp = await _api.PostAsync<CreateRequest, object>("api/leave",
                new CreateRequest(SelectedTypeIndex, StartDate, EndDate, Reason));
            if (resp != null)
            {
                Alert = "✓ Đã gửi đơn nghỉ phép thành công!";
                AlertColor = "#10B981";
                Reason = "";
                await LoadAsync();
            }
            else
            {
                Alert = "Không gửi được đơn. Thử lại.";
                AlertColor = "#EF4444";
            }
        }
        catch (Exception ex) { Alert = "Lỗi: " + ex.Message; AlertColor = "#EF4444"; }
        finally { IsBusy = false; (SubmitCommand as Command)?.ChangeCanExecute(); }
    }

    private async Task<T?> SafeGetAsync<T>(string path)
    {
        try { return await _api.GetAsync<T>(path); }
        catch { return default; }
    }

    private static string MapType(int t) => t switch
    {
        0 => "Phép năm", 1 => "Nghỉ ốm", 2 => "Không lương", 3 => "Thai sản", _ => "Khác"
    };
    private static string MapStatusLabel(int s) => s switch
    {
        1 => "Đã duyệt", 2 => "Từ chối", _ => "Chờ duyệt"
    };
    private static string MapStatusColor(int s) => s switch
    {
        1 => "#10B981", 2 => "#EF4444", _ => "#3B82F6"
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (Equals(field, value)) return;
        field = value;
        OnPropertyChanged(name);
    }
    private void OnPropertyChanged(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
