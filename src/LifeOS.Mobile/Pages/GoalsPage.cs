using LifeOS.Application.Models;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class GoalsPage : ContentPage
{
    private readonly GoalsViewModel _vm;
    public GoalsPage(GoalsViewModel vm,LocalizationService t)
    {
        _vm=vm;BindingContext=vm;Title=t["Goals"];Ui.StylePage(this,t);
        var importance=Ui.Entry(t["Importance"],"Importance");importance.Keyboard=Keyboard.Numeric;
        var targetSwitch=new Switch();targetSwitch.SetBinding(Switch.IsToggledProperty,"UseTargetDate",BindingMode.TwoWay);var target=new DatePicker();target.SetBinding(DatePicker.DateProperty,"TargetDate",BindingMode.TwoWay);target.SetBinding(IsVisibleProperty,"UseTargetDate");
        var save=Ui.Primary(t["Save"]);save.Command=vm.SaveCommand;var cancel=Ui.Small(t["Cancel"]);cancel.Command=vm.CancelCommand;
        var form=Ui.Card(new VerticalStackLayout{Spacing=8,Children={Ui.Label(t["AddGoal"],18,true),Ui.Entry(t["Title"],"EditorTitle"),Ui.Editor(t["Description"],"Description"),importance,Ui.Picker(t["LifeArea"],Ui.Areas(t),"SelectedAreaIndex"),new HorizontalStackLayout{Children={Ui.Label(t["UseTargetDate"]),targetSwitch}},target,new HorizontalStackLayout{Spacing=8,Children={save,cancel}},Ui.ErrorLabel()}});
        var list=new CollectionView{ItemsSource=vm.Items,SelectionMode=SelectionMode.None,ItemTemplate=new DataTemplate(()=>
        {
            var name=Ui.Label(string.Empty,15,true);name.SetBinding(Label.TextProperty,"Goal.Title");
            var progress=new ProgressBar();progress.SetDynamicResource(ProgressBar.ProgressColorProperty,"PrimaryColor");progress.SetBinding(ProgressBar.ProgressProperty,new Binding("ProgressPercent",converter:new PercentConverter()));
            var value=Ui.Secondary(string.Empty);value.SetBinding(Label.TextProperty,new Binding("ProgressPercent",stringFormat:"{0:0.#}%"));
            var linked=Ui.Secondary(string.Empty);linked.SetBinding(Label.TextProperty,new Binding("TaskCount",stringFormat:$"{t["LinkedTasks"]}: {{0}}"));
            var edit=Ui.Small(t["Edit"]);edit.Command=vm.EditCommand;edit.SetBinding(Button.CommandParameterProperty,".");var complete=Ui.Small(t["Complete"]);complete.SetBinding(Button.TextProperty,new Binding("Goal.Status",converter:new GoalActionTextConverter(t)));complete.Command=vm.ToggleCommand;complete.SetBinding(Button.CommandParameterProperty,".");var delete=Ui.Small(t["Delete"]);delete.Command=vm.DeleteCommand;delete.SetBinding(Button.CommandParameterProperty,".");
            return Ui.Card(new VerticalStackLayout{Spacing=6,Children={name,progress,value,linked,new HorizontalStackLayout{Spacing=6,Children={complete,edit,delete}}}});
        })};
        var grid=new Grid{Padding=18,RowDefinitions={new RowDefinition{Height=GridLength.Auto},new RowDefinition{Height=GridLength.Star}}};grid.Add(form,0,0);grid.Add(list,0,1);Content=grid;
    }
    protected override async void OnAppearing(){base.OnAppearing();await _vm.LoadCommand.ExecuteAsync(null);}
}

internal sealed class PercentConverter : IValueConverter
{
    public object Convert(object? value,Type targetType,object? parameter,System.Globalization.CultureInfo culture)=>value is decimal x?(double)(x/100m):0d;
    public object ConvertBack(object? value,Type targetType,object? parameter,System.Globalization.CultureInfo culture)=>throw new NotSupportedException();
}
