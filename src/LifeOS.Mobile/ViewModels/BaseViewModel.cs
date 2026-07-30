using CommunityToolkit.Mvvm.ComponentModel;

namespace LifeOS.Mobile.ViewModels;

public abstract partial class BaseViewModel : ObservableObject
{
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string? _errorMessage;
    protected async Task RunAsync(Func<Task> action)
    {
        if(IsBusy)return;IsBusy=true;ErrorMessage=null;
        try{await action();}catch(Exception ex){ErrorMessage=ex.Message;}finally{IsBusy=false;}
    }
}
