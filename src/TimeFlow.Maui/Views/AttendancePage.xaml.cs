using TimeFlow.Maui.ViewModels;

namespace TimeFlow.Maui.Views;

public partial class AttendancePage : ContentPage
{
    private readonly AttendanceViewModel _vm;

    public AttendancePage(AttendanceViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try { await _vm.LoadAsync(); } catch { }
    }
}
