using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using TimeFlow.Maui.Services;

namespace TimeFlow.Maui.ViewModels;

public class AttendanceViewModel : INotifyPropertyChanged
{
    private readonly ApiClient _api;
    private string _todayDate = "";
    private string _liveClock = "--:--:--";
    private string _summaryLabel = "";
    private bool _isBusy;
    private string? _alert;
    private string? _alertColor;

    public string TodayDate { get => _todayDate; set => SetProperty(ref _todayDate, value); }
    public string LiveClock { get => _liveClock; set => SetProperty(ref _liveClock, value); }
    public string SummaryLabel { get => _summaryLabel; set => SetProperty(ref _summaryLabel, value); }
    public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }
    public string? Alert { get => _alert; set { SetProperty(ref _alert, value); OnPropertyChanged(nameof(HasAlert)); } }
    public string? AlertColor { get => _alertColor; set => SetProperty(ref _alertColor, value); }
    public bool HasAlert => !string.IsNullOrEmpty(_alert);

    public ObservableCollection<ShiftRow> Shifts { get; } = new();
    public ICommand RefreshCommand { get; }
    public ICommand ShiftActionCommand { get; }

    public record TodayRecord(int Id, DateTime Date, DateTime? CheckInTime, DateTime? CheckOutTime, int Status, double WorkedHours, int? ShiftId, string? ShiftName, string? ShiftStart, string? ShiftEnd);
    public record AvailableShift(int Id, string Name, string StartTime, string EndTime);
    public record CheckInRequest(int ShiftId, int Method, string? Location, double? Latitude, double? Longitude);
    public record CheckOutRequest(int ShiftId, int Method, string? Location);

    public class ShiftRow : INotifyPropertyChanged
    {
        public int ShiftId { get; init; }
        public string Name { get; init; } = "";
        public string Time { get; init; } = "";
        public string Status { get; set; } = "";
        public string StatusColor { get; set; } = "#6B7280";
        public string ButtonText { get; set; } = "";
        public string ButtonColor { get; set; } = "#6C3FF5";
        public bool ButtonVisible { get; set; }
        public string Action { get; set; } = ""; // "checkin" | "checkout"
        public event PropertyChangedEventHandler? PropertyChanged;
        public void Notify() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(""));
    }

    public AttendanceViewModel(ApiClient api)
    {
        _api = api;
        TodayDate = DateTime.Now.ToString("dddd, dd/MM/yyyy", new System.Globalization.CultureInfo("vi-VN"));
        RefreshCommand = new Command(async () => await LoadAsync());
        ShiftActionCommand = new Command<ShiftRow>(async (row) => await ActOnShiftAsync(row));
        StartClock();
    }

    private void StartClock()
    {
        Application.Current?.Dispatcher.StartTimer(TimeSpan.FromSeconds(1), () =>
        {
            LiveClock = DateTime.Now.ToString("HH:mm:ss");
            return true;
        });
    }

    public async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var todayList = await SafeGetAsync<List<TodayRecord>>("api/attendance/today") ?? new();
            var available = await SafeGetAsync<List<AvailableShift>>("api/attendance/available-shifts") ?? new();

            Shifts.Clear();

            foreach (var rec in todayList.OrderBy(t => t.ShiftStart ?? ""))
            {
                var inT = rec.CheckInTime?.ToLocalTime().ToString("HH:mm") ?? "-";
                var outT = rec.CheckOutTime?.ToLocalTime().ToString("HH:mm") ?? "-";
                var (statusLabel, color) = HomeViewModel.MapStatus(rec.Status);
                string time = $"{TruncateTime(rec.ShiftStart)} - {TruncateTime(rec.ShiftEnd)}";
                var row = new ShiftRow
                {
                    ShiftId = rec.ShiftId ?? 0,
                    Name = rec.ShiftName ?? "?",
                    Time = time,
                    Status = $"{statusLabel} · Vào {inT} → Ra {outT}" + (rec.WorkedHours > 0 ? $" · {rec.WorkedHours:0.#}h" : ""),
                    StatusColor = color
                };
                if (rec.CheckOutTime == null)
                {
                    row.ButtonText = "🚪 Chấm công ra";
                    row.ButtonColor = "#EF4444";
                    row.ButtonVisible = true;
                    row.Action = "checkout";
                }
                Shifts.Add(row);
            }

            foreach (var s in available)
            {
                Shifts.Add(new ShiftRow
                {
                    ShiftId = s.Id,
                    Name = s.Name,
                    Time = $"{TruncateTime(s.StartTime)} - {TruncateTime(s.EndTime)}",
                    Status = "Chờ chấm công vào",
                    StatusColor = "#6B7280",
                    ButtonText = "📍 Chấm công vào",
                    ButtonColor = "#6C3FF5",
                    ButtonVisible = true,
                    Action = "checkin"
                });
            }

            var openCount = Shifts.Count(s => s.Action == "checkout");
            var availableCount = Shifts.Count(s => s.Action == "checkin");
            SummaryLabel = openCount > 0
                ? $"Đang trong {openCount} ca · Còn {availableCount} ca chờ"
                : (availableCount > 0
                    ? $"Còn {availableCount} ca chờ chấm công"
                    : "✓ Đã hoàn thành các ca trong ngày");
        }
        catch { }
        finally { IsBusy = false; }
    }

    private async Task ActOnShiftAsync(ShiftRow row)
    {
        if (row == null || string.IsNullOrEmpty(row.Action)) return;
        IsBusy = true;
        Alert = null;
        try
        {
            if (row.Action == "checkin")
            {
                string? location = null; double? lat = null, lng = null;
                try
                {
                    var loc = await Geolocation.Default.GetLastKnownLocationAsync();
                    if (loc != null) { lat = loc.Latitude; lng = loc.Longitude; location = $"{lat:F5},{lng:F5}"; }
                } catch { }
                var resp = await _api.PostAsync<CheckInRequest, object>("api/attendance/check-in",
                    new CheckInRequest(row.ShiftId, 1, location, lat, lng));
                Alert = resp != null ? $"✓ Đã chấm công vào {row.Name}!" : "Không chấm công được.";
                AlertColor = resp != null ? "#10B981" : "#EF4444";
            }
            else
            {
                var resp = await _api.PostAsync<CheckOutRequest, object>("api/attendance/check-out",
                    new CheckOutRequest(row.ShiftId, 1, null));
                Alert = resp != null ? $"✓ Đã chấm công ra {row.Name}!" : "Không chấm công được.";
                AlertColor = resp != null ? "#10B981" : "#EF4444";
            }
            await LoadAsync();
        }
        catch (Exception ex) { Alert = "Lỗi: " + ex.Message; AlertColor = "#EF4444"; }
        finally { IsBusy = false; }
    }

    private static string TruncateTime(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "-";
        var parts = s.Split(':');
        return parts.Length >= 2 ? $"{parts[0]}:{parts[1]}" : s;
    }

    private async Task<T?> SafeGetAsync<T>(string path)
    {
        try { return await _api.GetAsync<T>(path); }
        catch { return default; }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (Equals(field, value)) return;
        field = value;
        OnPropertyChanged(name);
    }
    private void OnPropertyChanged(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
