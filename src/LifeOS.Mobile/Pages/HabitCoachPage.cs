using LifeOS.Application.Services;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class HabitCoachPage : ContentPage
{
    private readonly HabitCoachViewModel _vm;

    public HabitCoachPage(HabitCoachViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["HabitCoach"];
        Ui.StylePage(this, text);

        var habit = new Picker
        {
            Title = text["ChooseHabit"],
            ItemDisplayBinding = new Binding(nameof(HabitChoice.Title))
        };
        habit.SetDynamicResource(Picker.TextColorProperty, "TextPrimary");
        habit.SetBinding(Picker.ItemsSourceProperty, nameof(HabitCoachViewModel.HabitChoices));
        habit.SetBinding(Picker.SelectedItemProperty, nameof(HabitCoachViewModel.SelectedHabit), BindingMode.TwoWay);

        var minimum = Ui.Editor(text["MinimumVersion"], nameof(HabitCoachViewModel.MinimumVersion));
        var minutes = new Entry { Placeholder = text["DailyMinuteBudget"], Keyboard = Keyboard.Numeric };
        minutes.SetDynamicResource(Entry.TextColorProperty, "TextPrimary");
        minutes.SetDynamicResource(Entry.PlaceholderColorProperty, "TextSecondary");
        minutes.SetBinding(Entry.TextProperty, nameof(HabitCoachViewModel.DailyMinuteBudget), BindingMode.TwoWay);
        var start = Ui.Primary(text["StartCoaching"]);
        start.Command = vm.StartCommand;

        var startCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 9,
            Children =
            {
                Ui.Label(text["StartHabitCoach"], 19, true),
                Ui.Secondary(text["HabitCoachIntro"], 12),
                habit,
                minimum,
                minutes,
                start,
                Ui.ErrorLabel()
            }
        });

        var reflection = Ui.Editor(text["ReflectionOptional"], nameof(HabitCoachViewModel.Reflection));

        var programs = new VerticalStackLayout { Spacing = 8 };
        BindableLayout.SetItemsSource(programs, vm.Programs);
        BindableLayout.SetItemTemplate(programs, new DataTemplate(() =>
        {
            var title = Ui.Label(string.Empty, 17, true);
            title.SetBinding(Label.TextProperty, "Habit.Title");
            var mission = Ui.Label(string.Empty, 14, true);
            mission.SetBinding(Label.TextProperty, "TodayMission.Description");
            var progress = Ui.Secondary(string.Empty, 12);
            progress.SetBinding(Label.TextProperty,
                new MultiBinding
                {
                    StringFormat = $"{text["Level"]}: {{0}} • XP: {{1}} • {text["Consistency"]}: {{2:0.#}}%",
                    Bindings =
                    {
                        new Binding(nameof(HabitCoachDashboard.CurrentLevel)),
                        new Binding("Program.ExperiencePoints"),
                        new Binding(nameof(HabitCoachDashboard.SevenDayConsistency))
                    }
                });
            var missionStatus = Ui.Secondary(string.Empty, 11);
            missionStatus.SetBinding(
                Label.TextProperty,
                new Binding("TodayMission.Status", converter: new EnumTextConverter(text)));
            var complete = Ui.Primary(text["MissionCompleted"]);
            complete.Command = vm.CompleteCommand;
            complete.SetBinding(Button.CommandParameterProperty, ".");
            complete.SetBinding(IsEnabledProperty, nameof(HabitCoachDashboard.IsMissionPending));
            var skip = Ui.Small(text["SkipToday"]);
            skip.Command = vm.SkipCommand;
            skip.SetBinding(Button.CommandParameterProperty, ".");
            skip.SetBinding(IsEnabledProperty, nameof(HabitCoachDashboard.IsMissionPending));

            return Ui.Card(new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    title,
                    mission,
                    missionStatus,
                    progress,
                    new HorizontalStackLayout { Spacing = 8, Children = { complete, skip } }
                }
            });
        }));

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 18,
                Spacing = 12,
                MaximumWidthRequest = 900,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    Ui.Label(text["HabitCoach"], 27, true),
                    startCard,
                    Ui.Label(text["TodayMissions"], 20, true),
                    reflection,
                    programs
                }
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }
}
