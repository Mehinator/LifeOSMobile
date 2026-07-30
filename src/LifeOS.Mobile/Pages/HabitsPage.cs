using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class HabitsPage : ContentPage
{
    private readonly HabitsViewModel _vm;
    public HabitsPage(HabitsViewModel vm,LocalizationService t)
    {
        _vm=vm;BindingContext=vm;Title=t["Habits"];Ui.StylePage(this,t);
        var save=Ui.Primary(t["Save"]);save.Command=vm.SaveCommand;var cancel=Ui.Small(t["Cancel"]);cancel.Command=vm.CancelCommand;
        var form=Ui.Card(new VerticalStackLayout{Spacing=8,Children={Ui.Label(t["AddHabit"],18,true),Ui.Entry(t["Title"],"EditorTitle"),Ui.Editor(t["Description"],"Description"),Ui.Picker(t["LifeArea"],Ui.Areas(t),"SelectedAreaIndex"),new HorizontalStackLayout{Spacing=8,Children={save,cancel}},Ui.ErrorLabel()}});
        var list=new CollectionView{ItemsSource=vm.Items,SelectionMode=SelectionMode.None,ItemTemplate=new DataTemplate(()=>
        {
            var name=Ui.Label(string.Empty,15,true);name.SetBinding(Label.TextProperty,"Habit.Title");var streak=Ui.Secondary(string.Empty);streak.SetBinding(Label.TextProperty,new Binding("CurrentStreak",stringFormat:$"{t["Streak"]}: {{0}}"));var consistency=Ui.Secondary(string.Empty);consistency.SetBinding(Label.TextProperty,new Binding("SevenDayConsistency",stringFormat:$"{t["Consistency"]}: {{0:0.#}}%"));var history=Ui.Secondary(string.Empty);history.SetBinding(Label.TextProperty,new Binding("SevenDayHistory",stringFormat:$"{t["History"]}: {{0}}"));
            var toggle=Ui.Small(t["Complete"]);toggle.SetBinding(Button.TextProperty,new Binding("CompletedToday",converter:new HabitActionTextConverter(t)));toggle.Command=vm.ToggleCommand;toggle.SetBinding(Button.CommandParameterProperty,".");var edit=Ui.Small(t["Edit"]);edit.Command=vm.EditCommand;edit.SetBinding(Button.CommandParameterProperty,".");var delete=Ui.Small(t["Delete"]);delete.Command=vm.DeleteCommand;delete.SetBinding(Button.CommandParameterProperty,".");
            return Ui.Card(new VerticalStackLayout{Spacing=5,Children={name,streak,consistency,history,new HorizontalStackLayout{Spacing=6,Children={toggle,edit,delete}}}});
        })};
        var grid=new Grid{Padding=18,RowDefinitions={new RowDefinition{Height=GridLength.Auto},new RowDefinition{Height=GridLength.Star}}};grid.Add(form,0,0);grid.Add(list,0,1);Content=grid;
    }
    protected override async void OnAppearing(){base.OnAppearing();await _vm.LoadCommand.ExecuteAsync(null);}
}
