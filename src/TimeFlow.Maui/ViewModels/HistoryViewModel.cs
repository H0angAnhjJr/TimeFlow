using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using TimeFlow.Maui.Services;

namespace TimeFlow.Maui.ViewModels;

public class HistoryViewModel : INotifyPropertyChanged
{
    private readonly ApiClient _api;
    private int _totalDays;
    private string _totalHours = "0";
    private int _onTimeDays;
    private int _lateDays;
    private bool _isBusy;
    private bool _hasItems;

    public int TotalDays { get => _totalDays; set => SetProperty(ref _totalDays, value); }
    public string TotalHours { get => _totalHours; set => SetProperty(ref _totalHours, value); }
    public int OnTimeDays { get => _onTimeDays; set => SetProperty(ref _onTimeDays, value); }
    public int LateDays { get => _lateDays; set => SetProperty(ref _lateDays, value); }
    public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }
    public bool HasItems { get => _hasItems; set => SetProperty(ref _hasItems, value); }

    public ObservableCollection<HistoryRow> Items { get; } = new();
    public ICommand RefreshCommand { get; }

    public record AttendanceDto(int Id, DateTime Date, DateTime? CheckInTime, DateTime? CheckOutTime, int Status, double WorkedHours, int? ShiftId, string? ShiftName);
    public record HistoryRow(string Date, string Weekday, string Shift, string CheckIn, string CheckOut, string Hours, string StatusLabel, string StatusColor);

    public HistoryViewModel(ApiClient api)
    {
        _api = api;
        RefreshCommand = new Command(async () => await LoadAsync());
    }

    public async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var list = await SafeGetAsync<List<AttendanceDto>>("api/attendance/history?days=60") ?? new();
            list = list.OrderByDescending(a => a.Date).ToList();

            TotalDays = list.Count;
            TotalHours = list.Sum(a => a.WorkedHours).ToString("0.#");
            OnTimeDays = list.Count(a => a.Status == 0);
            LateDays = list.Count(a => a.Status == 1);

            Items.Clear();
            var vi = new System.Globalization.CultureInfo("vi-VN");
            foreach (var a in list)
            {
                var (label, color) = HomeViewModel.MapStatus(a.Status);
                Items.Add(new HistoryRow(
                    a.Date.ToString("dd/MM/yyyy"),
                    a.Date.ToString("dddd", vi),
                    a.ShiftName ?? "-",
                    a.CheckInTime?.ToLocalTime().ToString("HH:mm") ?? "-",
                    a.CheckOutTime?.ToLocalTime().ToString("HH:mm") ?? "-",
                    a.WorkedHours > 0 ? a.WorkedHours.ToString("0.##") + "h" : "-",
                    label, color));
            }
            HasItems = Items.Count > 0;
        }
        catch { }
        finally { IsBusy = false; }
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
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
