using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class BrainDumpPage : ContentPage
{
    private readonly BrainDumpViewModel _vm;

    public BrainDumpPage(BrainDumpViewModel vm,LocalizationService t)
    {
        _vm=vm;BindingContext=vm;Title=t["BrainDump"];Ui.StylePage(this,t);
        var editor=Ui.Editor(t["CaptureHint"],"InputText");editor.MinimumHeightRequest=190;
        var button=Ui.Primary(t["Organize"]);button.Command=vm.ProcessCommand;
        var result=Ui.Label(string.Empty,15,true);result.SetBinding(Label.TextProperty,"ResultText");
        var resultCard=Ui.Card(result);resultCard.SetBinding(IsVisibleProperty,"HasResult");
        var busy=new ActivityIndicator();busy.SetDynamicResource(ActivityIndicator.ColorProperty,"PrimaryColor");busy.SetBinding(ActivityIndicator.IsRunningProperty,"IsBusy");busy.SetBinding(IsVisibleProperty,"IsBusy");
        var recent=new CollectionView{ItemsSource=vm.RecentEntries,SelectionMode=SelectionMode.None,HeightRequest=360,ItemTemplate=new DataTemplate(()=>
        {
            var raw=Ui.Label(string.Empty,14,true);raw.SetBinding(Label.TextProperty,"RawText");
            var classification=Ui.Secondary(string.Empty);
            classification.SetBinding(Label.TextProperty,new Binding("Classification",converter:new BrainDumpEnumTextConverter(t),stringFormat:$"{t["Classification"]}: {{0}}"));
            var status=Ui.Secondary(string.Empty);
            status.SetBinding(Label.TextProperty,new Binding("ProcessingStatus",converter:new BrainDumpEnumTextConverter(t),stringFormat:$"{t["Status"]}: {{0}}"));
            return Ui.Card(new VerticalStackLayout{Spacing=4,Children={raw,classification,status}});
        })};
        Content=new ScrollView{Content=new VerticalStackLayout{Padding=18,Spacing=14,Children={Ui.Label(t["BrainDump"],28,true),Ui.Secondary(t["LocalMode"]),Ui.Card(editor),button,busy,resultCard,Ui.ErrorLabel(),Ui.Label(t["RecentEntries"],20,true),recent}}};
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }
}
