using LifeOS.Application.Models;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

/// <summary>
/// Habits: one box to add a habit by name, and a list to tick today. Area, direction and limits are optional and
/// stay folded under "More options".
/// </summary>
public sealed class HabitsPage : ContentPage
{
    private readonly HabitsViewModel _vm;

    public HabitsPage(HabitsViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["Habits"];
        Ui.StylePage(this, text);

        Content = Ui.Column(
            Ui.PageTitle(text["Habits"]),
            CreateForm(vm, text),
            CreateList(vm, text),
            Ui.Secondary(text["HabitStatusLegend"], 12));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }

    private static View CreateForm(HabitsViewModel vm, LocalizationService text)
    {
        var limit = new Entry { Keyboard = Keyboard.Numeric, Placeholder = "30" };
        limit.SetBinding(Entry.TextProperty, nameof(HabitsViewModel.DailyLimitMinutes), BindingMode.TwoWay);
        var limitField = Ui.Field(text["DailyLimitMinutes"], limit, text["HabitReduceHint"]);
        limitField.SetBinding(IsVisibleProperty, nameof(HabitsViewModel.ShowDailyLimit));

        var directionHint = Ui.Secondary(
            $"{text["HabitBuild"]}: {text["HabitBuildHint"]}\n" +
            $"{text["HabitMaintain"]}: {text["HabitMaintainHint"]}\n" +
            $"{text["HabitReduce"]}: {text["HabitReduceHint"]}\n" +
            $"{text["HabitQuit"]}: {text["HabitQuitHint"]}",
            12);

        var advanced = new VerticalStackLayout
        {
            Spacing = 10,
            IsVisible = false,
            Children =
            {
                Ui.Editor(text["Description"], nameof(HabitsViewModel.Description)),
                Ui.Field(text["LifeArea"], Ui.Picker(text["LifeArea"], Ui.Areas(text), nameof(HabitsViewModel.SelectedAreaIndex))),
                Ui.Field(text["HabitDirection"], Ui.Picker(text["HabitDirection"], Ui.HabitDirections(text), nameof(HabitsViewModel.SelectedDirectionIndex))),
                directionHint,
                limitField
            }
        };
        var more = Ui.Link(text["MoreOptions"]);
        more.Clicked += (_, _) =>
        {
            advanced.IsVisible = !advanced.IsVisible;
            more.Text = advanced.IsVisible ? text["FewerOptions"] : text["MoreOptions"];
        };

        var save = Ui.Primary(text["AddHabit"]);
        save.SetBinding(Button.TextProperty, new Binding(
            nameof(HabitsViewModel.IsEditing),
            converter: new ChoiceConverter(text["Save"], text["AddHabit"])));
        save.Command = vm.SaveCommand;
        var cancel = Ui.Outline(text["Cancel"]);
        cancel.Command = vm.CancelCommand;
        cancel.SetBinding(IsVisibleProperty, nameof(HabitsViewModel.IsEditing));
        var buttons = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        buttons.Add(save, 0, 0);
        buttons.Add(cancel, 1, 0);

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                Ui.Entry(text["HabitNameHint"], nameof(HabitsViewModel.EditorTitle)),
                more,
                advanced,
                buttons,
                Ui.ErrorLabel()
            }
        });
    }

    private static View CreateList(HabitsViewModel vm, LocalizationService text)
    {
        var items = new VerticalStackLayout { Spacing = 0 };
        BindableLayout.SetItemsSource(items, vm.Items);
        BindableLayout.SetEmptyView(items, Ui.EmptyState(text["NoHabitsYet"], text["HabitsEmptyHint"]));
        BindableLayout.SetItemTemplate(items, new DataTemplate(() =>
        {
            var check = Ui.Check(false);
            check.SetBinding(Button.TextProperty,
                new Binding(nameof(HabitDayStatus.CompletedToday), converter: new ChoiceConverter("✓", string.Empty)));
            check.SetBinding(Button.BackgroundColorProperty,
                new Binding(nameof(HabitDayStatus.CompletedToday), converter: new ThemedChoiceConverter("PrimaryColor", null)));
            check.SetBinding(Button.BorderColorProperty,
                new Binding(nameof(HabitDayStatus.CompletedToday), converter: new ThemedChoiceConverter("PrimaryColor", "TextSecondary")));
            check.VerticalOptions = LayoutOptions.Start;
            check.Command = vm.ToggleCommand;
            check.SetBinding(Button.CommandParameterProperty, ".");
            check.SetBinding(SemanticProperties.DescriptionProperty, "Habit.Title");

            var name = Ui.Label(string.Empty, 16);
            name.SetBinding(Label.TextProperty, "Habit.Title");
            var todayStatus = Ui.Secondary(string.Empty, 12);
            todayStatus.SetBinding(Label.TextProperty,
                new Binding(nameof(HabitDayStatus.TodayResolution), converter: new HabitResolutionTextConverter(text)));
            var history = Ui.Secondary(string.Empty, 12);
            history.SetBinding(Label.TextProperty,
                new Binding(nameof(HabitDayStatus.SevenDayHistory), stringFormat: $"{text["History"]}: {{0}}"));

            var skip = Ui.Small(text["Skip"]);
            skip.SetBinding(Button.TextProperty, new Binding(".", converter: new HabitSecondaryActionTextConverter(text)));
            skip.Command = vm.SkipCommand;
            skip.SetBinding(Button.CommandParameterProperty, ".");
            var edit = Ui.Small(text["Edit"]);
            edit.Command = vm.EditCommand;
            edit.SetBinding(Button.CommandParameterProperty, ".");
            var delete = Ui.Small(text["Delete"]);
            delete.SetDynamicResource(Button.TextColorProperty, "DangerColor");
            delete.Command = vm.DeleteCommand;
            delete.SetBinding(Button.CommandParameterProperty, ".");

            var row = new Grid
            {
                Padding = new Thickness(0, 12),
                ColumnSpacing = 12,
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Star }
                }
            };
            row.Add(check, 0, 0);
            row.Add(new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    name,
                    todayStatus,
                    history,
                    new HorizontalStackLayout { Spacing = 8, Margin = new Thickness(0, 4, 0, 0), Children = { skip, edit, delete } }
                }
            }, 1, 0);
            return new VerticalStackLayout { Spacing = 0, Children = { row, Ui.Hairline() } };
        }));

        var card = Ui.Card(items);
        card.Padding = new Thickness(16, 6);
        return card;
    }
}
