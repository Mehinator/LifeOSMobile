using LifeOS.Domain.Entities;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class TasksPage : ContentPage
{
    private readonly TasksViewModel _vm;
    public TasksPage(TasksViewModel vm,LocalizationService t)
    {
        _vm=vm;BindingContext=vm;Title=t["Tasks"];Ui.StylePage(this,t);
        var title=Ui.Entry(t["Title"],"EditorTitle");var description=Ui.Editor(t["Description"],"Description");
        var priority=Ui.Picker(t["Priority"],Ui.Priorities(t),"SelectedPriorityIndex");var status=Ui.Picker(t["Status"],Ui.Statuses(t),"SelectedStatusIndex");var area=Ui.Picker(t["LifeArea"],Ui.Areas(t,true),"SelectedAreaIndex");
        var goal=new Picker{Title=t["Goal"],ItemDisplayBinding=new Binding(nameof(GoalChoice.Title))};goal.SetDynamicResource(Picker.TextColorProperty,"TextPrimary");goal.SetBinding(Picker.ItemsSourceProperty,"GoalChoices");goal.SetBinding(Picker.SelectedItemProperty,"SelectedGoal",BindingMode.TwoWay);
        var dueSwitch=new Switch();dueSwitch.SetBinding(Switch.IsToggledProperty,"UseDueDate",BindingMode.TwoWay);var dueDate=new DatePicker();dueDate.SetBinding(DatePicker.DateProperty,"DueDate",BindingMode.TwoWay);
        var save=Ui.Primary(t["Save"]);save.Command=vm.SaveCommand;var cancel=Ui.Small(t["Cancel"]);cancel.Command=vm.CancelCommand;
        var editor=Ui.Card(new VerticalStackLayout{Spacing=8,Children={Ui.Label(t["AddTask"],18,true),title,description,priority,status,area,goal,new HorizontalStackLayout{Children={Ui.Label(t["UseDueDate"]),dueSwitch}},dueDate,new HorizontalStackLayout{Spacing=8,Children={save,cancel}},Ui.ErrorLabel()}});
        var show=new Switch();show.SetBinding(Switch.IsToggledProperty,"ShowCompleted",BindingMode.TwoWay);var refresh=Ui.Small(t["Refresh"]);refresh.Command=vm.RefreshCommand;
        var list=new CollectionView{ItemsSource=vm.Items,SelectionMode=SelectionMode.None,ItemTemplate=new DataTemplate(()=>
        {
            var name=Ui.Label(string.Empty,15,true);name.SetBinding(Label.TextProperty,nameof(TaskItem.Title));
            var info=Ui.Secondary(string.Empty);info.SetBinding(Label.TextProperty,new Binding(nameof(TaskItem.Status),converter:new EnumTextConverter(t)));
            var edit=Ui.Small(t["Edit"]);edit.Command=vm.EditCommand;edit.SetBinding(Button.CommandParameterProperty,".");
            var complete=Ui.Small(t["Complete"]);complete.SetBinding(Button.TextProperty,new Binding(nameof(TaskItem.Status),converter:new TaskActionTextConverter(t)));complete.Command=vm.ToggleCommand;complete.SetBinding(Button.CommandParameterProperty,".");
            var delete=Ui.Small(t["Delete"]);delete.TextColor=Color.FromArgb("#D63031");delete.Command=vm.DeleteCommand;delete.SetBinding(Button.CommandParameterProperty,".");
            return Ui.Card(new VerticalStackLayout{Spacing=6,Children={name,info,new HorizontalStackLayout{Spacing=6,Children={complete,edit,delete}}}});
        })};
        var grid=new Grid{Padding=18,RowDefinitions={new RowDefinition{Height=GridLength.Auto},new RowDefinition{Height=GridLength.Auto},new RowDefinition{Height=GridLength.Star}}};
        grid.Add(editor,0,0);grid.Add(new HorizontalStackLayout{Spacing=8,Children={Ui.Label(t["ShowCompleted"]),show,refresh}},0,1);grid.Add(list,0,2);Content=grid;
    }
    protected override async void OnAppearing(){base.OnAppearing();await _vm.LoadCommand.ExecuteAsync(null);}
}
