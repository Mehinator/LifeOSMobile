using LifeOS.Application.Models;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

/// <summary>Goals: add one by name, then follow its progress, which comes from the tasks linked to it.</summary>
public sealed class GoalsPage : ContentPage
{
    private readonly GoalsViewModel _vm;

    public GoalsPage(GoalsViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["Goals"];
        Ui.StylePage(this, text);

        Content = Ui.Column(CreateForm(vm, text), CreateList(vm, text));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }

    private static View CreateForm(GoalsViewModel vm, LocalizationService text)
    {
        var importance = new Entry { Keyboard = Keyboard.Numeric, Placeholder = "3" };
        importance.SetBinding(Entry.TextProperty, nameof(GoalsViewModel.Importance), BindingMode.TwoWay);
        var targetSwitch = new Switch();
        targetSwitch.SetBinding(Switch.IsToggledProperty, nameof(GoalsViewModel.UseTargetDate), BindingMode.TwoWay);
        var target = new DatePicker();
        target.SetBinding(DatePicker.DateProperty, nameof(GoalsViewModel.TargetDate), BindingMode.TwoWay);
        target.SetBinding(IsVisibleProperty, nameof(GoalsViewModel.UseTargetDate));

        var save = Ui.Primary(text["AddGoal"]);
        save.SetBinding(Button.TextProperty, new Binding(
            nameof(GoalsViewModel.IsEditing),
            converter: new ChoiceConverter(text["Save"], text["AddGoal"])));
        save.Command = vm.SaveCommand;
        var cancel = Ui.Outline(text["Cancel"]);
        cancel.Command = vm.CancelCommand;
        cancel.SetBinding(IsVisibleProperty, nameof(GoalsViewModel.IsEditing));

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                Ui.Entry(text["GoalNameHint"], nameof(GoalsViewModel.EditorTitle)),
                Ui.MoreOptions(text,
                    Ui.Editor(text["Description"], nameof(GoalsViewModel.Description)),
                    Ui.Field(text["Importance"], importance),
                    Ui.Field(text["LifeArea"], Ui.Picker(text["LifeArea"], Ui.Areas(text), nameof(GoalsViewModel.SelectedAreaIndex))),
                    Ui.SettingRow(text["UseTargetDate"], targetSwitch),
                    target),
                Ui.ButtonRow(save, cancel),
                Ui.ErrorLabel()
            }
        });
    }

    private static View CreateList(GoalsViewModel vm, LocalizationService text)
    {
        var items = new VerticalStackLayout { Spacing = 0 };
        BindableLayout.SetItemsSource(items, vm.Items);
        BindableLayout.SetEmptyView(items, Ui.EmptyState(text["NoGoalsYet"], text["GoalsEmptyHint"]));
        BindableLayout.SetItemTemplate(items, new DataTemplate(() =>
        {
            var name = Ui.Label(string.Empty, 16, true);
            name.SetBinding(Label.TextProperty, "Goal.Title");
            var progress = new ProgressBar { HeightRequest = 6 };
            progress.SetDynamicResource(ProgressBar.ProgressColorProperty, "PrimaryColor");
            progress.SetBinding(ProgressBar.ProgressProperty,
                new Binding(nameof(GoalWithProgress.ProgressPercent), converter: new PercentConverter()));
            var meta = Ui.Secondary(string.Empty, 12);
            meta.SetBinding(Label.TextProperty, new MultiBinding
            {
                Bindings =
                {
                    new Binding(nameof(GoalWithProgress.ProgressPercent)),
                    new Binding(nameof(GoalWithProgress.TaskCount))
                },
                Converter = new GoalMetaConverter(text)
            });

            var complete = Ui.Small(text["Complete"]);
            complete.SetBinding(Button.TextProperty, new Binding("Goal.Status", converter: new GoalActionTextConverter(text)));
            complete.Command = vm.ToggleCommand;
            complete.SetBinding(Button.CommandParameterProperty, ".");
            var edit = Ui.Small(text["Edit"]);
            edit.Command = vm.EditCommand;
            edit.SetBinding(Button.CommandParameterProperty, ".");
            var delete = Ui.Small(text["Delete"]);
            delete.SetDynamicResource(Button.TextColorProperty, "DangerColor");
            delete.Command = vm.DeleteCommand;
            delete.SetBinding(Button.CommandParameterProperty, ".");

            return new VerticalStackLayout
            {
                Spacing = 0,
                Children =
                {
                    new VerticalStackLayout
                    {
                        Spacing = 6,
                        Padding = new Thickness(0, 12),
                        Children =
                        {
                            name,
                            progress,
                            meta,
                            new HorizontalStackLayout { Spacing = 8, Margin = new Thickness(0, 4, 0, 0), Children = { complete, edit, delete } }
                        }
                    },
                    Ui.Hairline()
                }
            };
        }));

        var card = Ui.Card(items);
        card.Padding = new Thickness(16, 6);
        return card;
    }
}

internal sealed class PercentConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
        value is decimal x ? (double)(x / 100m) : 0d;

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Builds the "40% · 3 linked tasks" line under a goal.</summary>
internal sealed class GoalMetaConverter(LocalizationService text) : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
    {
        var percent = values.Length > 0 && values[0] is decimal p ? p : 0m;
        var count = values.Length > 1 && values[1] is int c ? c : 0;
        return text.Digits($"{percent:0.#}% · {text["LinkedTasks"]}: {count}");
    }

    public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, System.Globalization.CultureInfo culture) =>
        throw new NotSupportedException();
}
