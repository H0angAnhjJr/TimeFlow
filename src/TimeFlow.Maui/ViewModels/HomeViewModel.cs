using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using TimeFlow.Maui.Services;

namespace TimeFlow.Maui.ViewModels;

public class HomeViewModel : INotifyPropertyChanged
{
    private readonly ApiClient _api;
    private readonly AuthService _auth;
    private string _greeting = "";
    private string _todayDate = "";
    private string _checkInTime = "--:--";
    private string _statusLabel = "Chưa chấm công";
    private int _monthDays;
    private string _monthHours = "0";
    private int _pendingLeaves;

    public string Greeting { get => _greeting; set => SetProperty(ref _greeting, value); }
    public string TodayDate { get => _todayDate; set => SetProperty(ref _todayDate, value); }
    public string CheckInTime { get => _checkInTime; set => SetProperty(ref _checkInTime, value); }
    public string StatusLabel { get => _statusLabel; set => SetProperty(ref _statusLabel, value); }
    public int MonthDays { get => _monthDays; set => SetProperty(ref _monthDays, value); }
    public string MonthHours { get => _monthHours; set => SetProperty(ref _monthHours, value); }
    public int PendingLeaves { get => _pendingLeaves; set => SetProperty(ref _pendingLeaves, value); }

    public ObservableCollection<HistoryRow> Recent { get; } = new();

    public ICommand RefreshCommand { get; }
    private bool _isBusy;
    public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }

    public record AttendanceDto(int Id, DateTime Date, DateTime? CheckInTime, DateTime? CheckOutTime, int Status, double WorkedHours, int? ShiftId, string? ShiftName);
    public record SummaryDto(int MonthDays, double MonthHours, int PendingLeaves);
    public record HistoryRow(string Date, string Shift, string CheckIn, string CheckOut, string Hours, string StatusLabel, string StatusColor);

    public HomeViewModel(ApiClient api, AuthService auth)
    {
        _api = api;
        _auth = auth;
        RefreshCommand = new Command(async () => await LoadAsync());
        TodayDate = DateTime.Now.ToString("dddd, dd/MM/yyyy", new System.Globalization.CultureInfo("vi-VN"));
    }

    public async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            Greeting = $"Xin chào, {_auth.FullName ?? "bạn"} 👋";

            var todayList = await SafeGetAsync<List<AttendanceDto>>("api/attendance/today") ?? new();
            var firstCheckIn = todayList.Where(t => t.CheckInTime != null).OrderBy(t => t.CheckInTime).FirstOrDefault();
            if (firstCheckIn != null)
            {
                CheckInTime = firstCheckIn.CheckInTime!.Value.ToLocalTime().ToString("HH:mm");
                var open = todayList.Where(t => t.CheckInTime != null && t.CheckOutTime == null).ToList();
                StatusLabel = open.Count > 0
                    ? $"Đang trong ca {open[0].ShiftName}"
                    : $"✓ {todayList.Count} ca đã hoàn tất";
            }
            else
            {
                CheckInTime = "--:--";
                StatusLabel = "Chưa chấm công hôm nay";
            }

            var summary = await SafeGetAsync<SummaryDto>("api/attendance/summary");
            MonthDays = summary?.MonthDays ?? 0;
            MonthHours = (summary?.MonthHours ?? 0).ToString("0.#");
            PendingLeaves = summary?.PendingLeaves ?? 0;

            var history = await SafeGetAsync<List<AttendanceDto>>("api/attendance/history?days=7") ?? new();
            Recent.Clear();
            foreach (var a in history.OrderByDescending(x => x.Date))
            {
                var (label, color) = MapStatus(a.Status);
                Recent.Add(new HistoryRow(
                    a.Date.ToString("dd/MM"),
                    a.ShiftName ?? "-",
                    a.CheckInTime?.ToLocalTime().ToString("HH:mm") ?? "-",
                    a.CheckOutTime?.ToLocalTime().ToString("HH:mm") ?? "-",
                    a.WorkedHours > 0 ? a.WorkedHours.ToString("0.#") + "h" : "-",
                    label, color));
            }
        }
        catch { }
        finally { IsBusy = false; }
    }

    private async Task<T?> SafeGetAsync<T>(string path)
    {
        try { return await _api.GetAsync<T>(path); }
        catch { return default; }
    }

    public static (string label, string color) MapStatus(int status) => status switch
    {
        0 => ("Đúng giờ", "#10B981"),
        1 => ("Đi muộn", "#F97316"),
        2 => ("Về sớm", "#F97316"),
        3 => ("Vắng mặt", "#EF4444"),
        4 => ("Nghỉ phép", "#3B82F6"),
        5 => ("Ngoài ca", "#F97316"),
        _ => ("?", "#6B7280")
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
