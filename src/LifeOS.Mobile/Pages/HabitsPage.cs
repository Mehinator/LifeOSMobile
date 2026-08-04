using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class HabitsPage : ContentPage
{
    private readonly HabitsViewModel _vm;

    public HabitsPage(HabitsViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["Habits"];
        Ui.StylePage(this, text);

        var save = Ui.Primary(text["Save"]);
        save.Command = vm.SaveCommand;
        var cancel = Ui.Small(text["Cancel"]);
        cancel.Command = vm.CancelCommand;

        var direction = Ui.Picker(text["HabitDirection"], Ui.HabitDirections(text), nameof(HabitsViewModel.SelectedDirectionIndex));
        var limit = new Entry { Keyboard = Keyboard.Numeric, Placeholder = "30" };
        limit.SetBinding(Entry.TextProperty, nameof(HabitsViewModel.DailyLimitMinutes), BindingMode.TwoWay);
        var limitField = Ui.Field(text["DailyLimitMinutes"], limit, text["HabitReduceHint"]);
        limitField.SetBinding(IsVisibleProperty, nameof(HabitsViewModel.ShowDailyLimit));

        var directionHint = Ui.Secondary(
            $"{text["HabitBuild"]}: {text["HabitBuildHint"]}\n" +
            $"{text["HabitMaintain"]}: {text["HabitMaintainHint"]}\n" +
            $"{text["HabitReduce"]}: {text["HabitReduceHint"]}\n" +
            $"{text["HabitQuit"]}: {text["HabitQuitHint"]}",
            11);

        var form = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["AddHabit"], 18, true),
                Ui.Entry(text["Title"], nameof(HabitsViewModel.EditorTitle)),
                Ui.Editor(text["Description"], nameof(HabitsViewModel.Description)),
                Ui.Picker(text["LifeArea"], Ui.Areas(text), nameof(HabitsViewModel.SelectedAreaIndex)),
                direction,
                directionHint,
                limitField,
                new HorizontalStackLayout { Spacing = 8, Children = { save, cancel } },
                Ui.ErrorLabel()
            }
        });

        var legend = Ui.Secondary(text["HabitStatusLegend"], 11);
        var list = new CollectionView
        {
            ItemsSource = vm.Items,
            SelectionMode = SelectionMode.None,
            ItemTemplate = new DataTemplate(() =>
            {
                var name = Ui.Label(string.Empty, 15, true);
                name.SetBinding(Label.TextProperty, "Habit.Title");

                var area = Ui.Secondary(string.Empty, 11);
                area.SetBinding(Label.TextProperty, new Binding("Habit.LifeArea", converter: new LifeAreaTextConverter(text)));
                var directionText = Ui.Secondary(string.Empty, 11);
                directionText.SetBinding(Label.TextProperty, new Binding(
                    "Habit.Direction",
                    converter: new HabitDirectionTextConverter(text),
                    stringFormat: text["HabitDirectionFormat"]));

                var todayStatus = Ui.Secondary(string.Empty, 12);
                todayStatus.SetBinding(
                    Label.TextProperty,
                    new Binding("TodayResolution", converter: new HabitResolutionTextConverter(text)));
                var streak = Ui.Secondary(string.Empty);
                streak.SetBinding(Label.TextProperty, new Binding("CurrentStreak", stringFormat: $"{text["Streak"]}: {{0}}"));
                var consistency = Ui.Secondary(string.Empty);
                consistency.SetBinding(Label.TextProperty, new Binding("SevenDayConsistency", converter: new NullableConsistencyTextConverter(text)));
                var history = Ui.Secondary(string.Empty);
                history.SetBinding(Label.TextProperty, new Binding("SevenDayHistory", stringFormat: $"{text["History"]}: {{0}}"));

                var toggle = Ui.Small(text["Complete"]);
                toggle.SetBinding(Button.TextProperty, new Binding(".", converter: new HabitPrimaryActionTextConverter(text)));
                toggle.Command = vm.ToggleCommand;
                toggle.SetBinding(Button.CommandParameterProperty, ".");

                var skip = Ui.Small(text["Skip"]);
                skip.SetBinding(Button.TextProperty, new Binding(".", converter: new HabitSecondaryActionTextConverter(text)));
                skip.Command = vm.SkipCommand;
                skip.SetBinding(Button.CommandParameterProperty, ".");

                var edit = Ui.Small(text["Edit"]);
                edit.Command = vm.EditCommand;
                edit.SetBinding(Button.CommandParameterProperty, ".");
                var delete = Ui.Small(text["Delete"]);
                delete.Command = vm.DeleteCommand;
                delete.SetBinding(Button.CommandParameterProperty, ".");

                return Ui.Card(new VerticalStackLayout
                {
                    Spacing = 5,
                    Children =
                    {
                        name,
                        new HorizontalStackLayout { Spacing = 10, Children = { area, directionText } },
                        todayStatus,
                        streak,
                        consistency,
                        history,
                        new FlexLayout
                        {
                            Direction = Microsoft.Maui.Layouts.FlexDirection.Row,
                            Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap,
                            Children = { toggle, skip, edit, delete }
                        }
                    }
                });
            })
        };

        var content = new Grid
        {
            Padding = 18,
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star }
            }
        };
        content.Add(form, 0, 0);
        content.Add(legend, 0, 1);
        content.Add(list, 0, 2);
        Content = content;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }
}
