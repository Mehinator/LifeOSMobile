using System.Globalization;
using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

/// <summary>
/// Every task in one list. The editor asks only for a title, a day and a time; the rarely used fields stay folded
/// under "More options".
/// </summary>
public sealed class TasksPage : ContentPage
{
    private readonly TasksViewModel _vm;

    public TasksPage(TasksViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["Tasks"];
        Ui.StylePage(this, text);

        var add = Ui.Primary(text["NewTask"]);
        add.Command = vm.NewTaskCommand;
        add.SetBinding(IsVisibleProperty,
            new Binding(nameof(TasksViewModel.IsEditorVisible), converter: new InverseBoolConverter()));

        var editor = CreateEditor(vm, text);
        editor.SetBinding(IsVisibleProperty, nameof(TasksViewModel.IsEditorVisible));

        var show = new Switch();
        show.SetBinding(Switch.IsToggledProperty, nameof(TasksViewModel.ShowCompleted), BindingMode.TwoWay);
        show.Toggled += async (_, _) => await vm.LoadCommand.ExecuteAsync(null);

        Content = Ui.Column(
            Ui.PageTitle(text["Tasks"]),
            add,
            editor,
            CreateList(vm, text),
            Ui.SettingRow(text["ShowCompleted"], show));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }

    private static View CreateEditor(TasksViewModel vm, LocalizationService text)
    {
        var title = Ui.Entry(text["Title"], nameof(TasksViewModel.EditorTitle));

        var dueSwitch = new Switch();
        dueSwitch.SetBinding(Switch.IsToggledProperty, nameof(TasksViewModel.UseDueDate), BindingMode.TwoWay);
        var dueDate = new DatePicker();
        dueDate.SetBinding(DatePicker.DateProperty, nameof(TasksViewModel.DueDate), BindingMode.TwoWay);
        dueDate.SetBinding(IsVisibleProperty, nameof(TasksViewModel.UseDueDate));

        var startSwitch = new Switch();
        startSwitch.SetBinding(Switch.IsToggledProperty, nameof(TasksViewModel.UseStartTime), BindingMode.TwoWay);
        var startTime = new TimePicker { Format = "HH:mm" };
        startTime.SetBinding(TimePicker.TimeProperty, nameof(TasksViewModel.StartTime), BindingMode.TwoWay);
        startTime.SetBinding(IsVisibleProperty, nameof(TasksViewModel.UseStartTime));

        var goal = new Picker { Title = text["Goal"], ItemDisplayBinding = new Binding(nameof(GoalChoice.Title)) };
        goal.SetBinding(Picker.ItemsSourceProperty, nameof(TasksViewModel.GoalChoices));
        goal.SetBinding(Picker.SelectedItemProperty, nameof(TasksViewModel.SelectedGoal), BindingMode.TwoWay);
        var canSplit = new Switch();
        canSplit.SetBinding(Switch.IsToggledProperty, nameof(TasksViewModel.CanBeSplit), BindingMode.TwoWay);

        var advanced = new VerticalStackLayout
        {
            Spacing = 10,
            IsVisible = false,
            Children =
            {
                Ui.Editor(text["Description"], nameof(TasksViewModel.Description)),
                Ui.Field(text["Priority"], Ui.Picker(text["Priority"], Ui.Priorities(text), nameof(TasksViewModel.SelectedPriorityIndex))),
                Ui.Field(text["Status"], Ui.Picker(text["Status"], Ui.Statuses(text), nameof(TasksViewModel.SelectedStatusIndex))),
                Ui.Field(text["LifeArea"], Ui.Picker(text["LifeArea"], Ui.Areas(text, true), nameof(TasksViewModel.SelectedAreaIndex))),
                Ui.Field(text["Goal"], goal),
                Ui.Field(text["EstimatedMinutes"], NumericEntry("30", nameof(TasksViewModel.EstimatedMinutes))),
                Ui.Field(text["MinimumSessionMinutes"], NumericEntry("10", nameof(TasksViewModel.MinimumSessionMinutes))),
                Ui.SettingRow(text["CanSplit"], canSplit),
                Ui.Field(text["PreferredTime"], Ui.Picker(text["PreferredTime"], Ui.PreferredTimes(text), nameof(TasksViewModel.SelectedPreferredTimeIndex))),
                Ui.Field(text["RequiredEnergy"], Ui.Picker(text["RequiredEnergy"], Ui.EnergyLevels(text), nameof(TasksViewModel.SelectedEnergyIndex)))
            }
        };
        var more = Ui.Link(text["MoreOptions"]);
        more.Clicked += (_, _) =>
        {
            advanced.IsVisible = !advanced.IsVisible;
            more.Text = advanced.IsVisible ? text["FewerOptions"] : text["MoreOptions"];
        };

        var save = Ui.Primary(text["Save"]);
        save.Command = vm.SaveCommand;
        var cancel = Ui.Outline(text["Cancel"]);
        cancel.Command = vm.CancelCommand;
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
                Ui.Label(text["TaskEditor"], 18, true),
                title,
                Ui.SettingRow(text["UseDueDate"], dueSwitch), dueDate,
                Ui.SettingRow(text["UseStartTime"], startSwitch), startTime,
                more,
                advanced,
                buttons,
                Ui.ErrorLabel()
            }
        });
    }

    private static View CreateList(TasksViewModel vm, LocalizationService text)
    {
        var items = new VerticalStackLayout { Spacing = 0 };
        BindableLayout.SetItemsSource(items, vm.Items);
        BindableLayout.SetEmptyView(items, Ui.EmptyState(text["NoTasksYet"], text["TasksQuickUseHint"]));
        BindableLayout.SetItemTemplate(items, new DataTemplate(() =>
        {
            var check = Ui.Check(false);
            check.SetBinding(Button.TextProperty,
                new Binding(nameof(TaskItem.Status), converter: new TaskCheckGlyphConverter()));
            check.SetBinding(Button.BackgroundColorProperty,
                new Binding(nameof(TaskItem.Status), converter: new TaskDoneColorConverter("PrimaryColor", null)));
            check.SetBinding(Button.BorderColorProperty,
                new Binding(nameof(TaskItem.Status), converter: new TaskDoneColorConverter("PrimaryColor", "TextSecondary")));
            check.Command = vm.ToggleCommand;
            check.SetBinding(Button.CommandParameterProperty, ".");
            check.SetBinding(SemanticProperties.DescriptionProperty, nameof(TaskItem.Title));

            var title = Ui.Label(string.Empty, 16);
            title.VerticalOptions = LayoutOptions.Center;
            title.SetBinding(Label.TextProperty, nameof(TaskItem.Title));
            title.SetBinding(Label.TextDecorationsProperty,
                new Binding(nameof(TaskItem.Status), converter: new TaskTextDecorationConverter()));

            var time = Ui.Label(string.Empty, 14, true);
            time.VerticalOptions = LayoutOptions.Center;
            time.SetDynamicResource(Label.TextColorProperty, "PrimaryColor");
            time.SetBinding(Label.TextProperty, new Binding(
                nameof(TaskItem.ScheduledStartUtc),
                converter: new ScheduledTimeConverter(utc => text.Digits(vm.FormatTime(utc)))));

            var edit = Ui.Small(text["Edit"]);
            edit.VerticalOptions = LayoutOptions.Center;
            edit.Command = vm.EditCommand;
            edit.SetBinding(Button.CommandParameterProperty, ".");
            var delete = Ui.Small(text["Delete"]);
            delete.VerticalOptions = LayoutOptions.Center;
            delete.SetDynamicResource(Button.TextColorProperty, "DangerColor");
            delete.Command = vm.DeleteCommand;
            delete.SetBinding(Button.CommandParameterProperty, ".");

            var row = new Grid
            {
                Padding = new Thickness(0, 10),
                ColumnSpacing = 10,
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Auto }
                }
            };
            row.Add(check, 0, 0);
            row.Add(title, 1, 0);
            row.Add(time, 2, 0);
            row.Add(edit, 3, 0);
            row.Add(delete, 4, 0);
            return new VerticalStackLayout { Spacing = 0, Children = { row, Ui.Hairline() } };
        }));

        var card = Ui.Card(items);
        card.Padding = new Thickness(16, 6);
        return card;
    }

    private static Entry NumericEntry(string placeholder, string binding)
    {
        var entry = new Entry { Placeholder = placeholder, Keyboard = Keyboard.Numeric };
        entry.SetBinding(Entry.TextProperty, binding, BindingMode.TwoWay);
        return entry;
    }
}

/// <summary>Picks one of two themed colors depending on whether a task is completed. A null key means transparent.</summary>
internal sealed class TaskDoneColorConverter(string? whenDone, string? whenOpen) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var key = value is WorkItemStatus.Completed ? whenDone : whenOpen;
        return key is null ? Colors.Transparent : Ui.ResourceColor(key, Colors.Gray);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
