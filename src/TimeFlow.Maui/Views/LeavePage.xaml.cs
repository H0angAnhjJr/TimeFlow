using TimeFlow.Maui.ViewModels;

namespace TimeFlow.Maui.Views;

public partial class LeavePage : ContentPage
{
    private readonly LeaveViewModel _vm;

    public LeavePage(LeaveViewModel vm)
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
