using LifeOS.Domain.Entities;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class TasksPage : ContentPage
{
    private readonly TasksViewModel _vm;

    public TasksPage(TasksViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["Tasks"];
        Ui.StylePage(this, text);

        var title = Ui.Entry(text["Title"], nameof(TasksViewModel.EditorTitle));
        var description = Ui.Editor(text["Description"], nameof(TasksViewModel.Description));
        var priority = Ui.Picker(text["Priority"], Ui.Priorities(text), nameof(TasksViewModel.SelectedPriorityIndex));
        var status = Ui.Picker(text["Status"], Ui.Statuses(text), nameof(TasksViewModel.SelectedStatusIndex));
        var area = Ui.Picker(text["LifeArea"], Ui.Areas(text, true), nameof(TasksViewModel.SelectedAreaIndex));
        var preferredTime = Ui.Picker(text["PreferredTime"], Ui.PreferredTimes(text), nameof(TasksViewModel.SelectedPreferredTimeIndex));
        var energy = Ui.Picker(text["RequiredEnergy"], Ui.EnergyLevels(text), nameof(TasksViewModel.SelectedEnergyIndex));

        var goal = new Picker
        {
            Title = text["Goal"],
            ItemDisplayBinding = new Binding(nameof(GoalChoice.Title))
        };
        goal.SetDynamicResource(Picker.TextColorProperty, "TextPrimary");
        goal.SetBinding(Picker.ItemsSourceProperty, nameof(TasksViewModel.GoalChoices));
        goal.SetBinding(Picker.SelectedItemProperty, nameof(TasksViewModel.SelectedGoal), BindingMode.TwoWay);

        var estimatedMinutes = NumericEntry(text["EstimatedMinutes"], nameof(TasksViewModel.EstimatedMinutes));
        var minimumMinutes = NumericEntry(text["MinimumSessionMinutes"], nameof(TasksViewModel.MinimumSessionMinutes));
        var canSplit = new Switch();
        canSplit.SetBinding(Switch.IsToggledProperty, nameof(TasksViewModel.CanBeSplit), BindingMode.TwoWay);

        var dueSwitch = new Switch();
        dueSwitch.SetBinding(Switch.IsToggledProperty, nameof(TasksViewModel.UseDueDate), BindingMode.TwoWay);
        var dueDate = new DatePicker();
        dueDate.SetBinding(DatePicker.DateProperty, nameof(TasksViewModel.DueDate), BindingMode.TwoWay);
        dueDate.SetBinding(IsVisibleProperty, nameof(TasksViewModel.UseDueDate));

        var save = Ui.Primary(text["Save"]);
        save.Command = vm.SaveCommand;
        var cancel = Ui.Small(text["Cancel"]);
        cancel.Command = vm.CancelCommand;

        var durationGrid = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star }
            }
        };
        durationGrid.Add(estimatedMinutes, 0, 0);
        durationGrid.Add(minimumMinutes, 1, 0);

        var editor = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["AddTask"], 18, true),
                title,
                description,
                priority,
                status,
                area,
                goal,
                durationGrid,
                Ui.SettingRow(text["CanSplit"], canSplit),
                preferredTime,
                energy,
                Ui.SettingRow(text["UseDueDate"], dueSwitch),
                dueDate,
                new HorizontalStackLayout { Spacing = 8, Children = { save, cancel } },
                Ui.ErrorLabel()
            }
        });

        var show = new Switch();
        show.SetBinding(Switch.IsToggledProperty, nameof(TasksViewModel.ShowCompleted), BindingMode.TwoWay);
        var refresh = Ui.Small(text["Refresh"]);
        refresh.Command = vm.RefreshCommand;

        var list = new CollectionView
        {
            ItemsSource = vm.Items,
            SelectionMode = SelectionMode.None,
            ItemTemplate = new DataTemplate(() =>
            {
                var name = Ui.Label(string.Empty, 15, true);
                name.SetBinding(Label.TextProperty, nameof(TaskItem.Title));

                var statusText = Ui.Secondary(string.Empty);
                statusText.SetBinding(Label.TextProperty,
                    new Binding(nameof(TaskItem.Status), converter: new EnumTextConverter(text)));

                var duration = Ui.Secondary(string.Empty);
                duration.SetBinding(Label.TextProperty,
                    new Binding(nameof(TaskItem.EstimatedMinutes), stringFormat: $"{text["EstimatedMinutes"]}: {{0}}"));

                var edit = Ui.Small(text["Edit"]);
                edit.Command = vm.EditCommand;
                edit.SetBinding(Button.CommandParameterProperty, ".");

                var complete = Ui.Small(text["Complete"]);
                complete.SetBinding(Button.TextProperty,
                    new Binding(nameof(TaskItem.Status), converter: new TaskActionTextConverter(text)));
                complete.Command = vm.ToggleCommand;
                complete.SetBinding(Button.CommandParameterProperty, ".");

                var delete = Ui.Small(text["Delete"]);
                delete.TextColor = Color.FromArgb("#D63031");
                delete.Command = vm.DeleteCommand;
                delete.SetBinding(Button.CommandParameterProperty, ".");

                return Ui.Card(new VerticalStackLayout
                {
                    Spacing = 6,
                    Children =
                    {
                        name,
                        statusText,
                        duration,
                        new HorizontalStackLayout { Spacing = 6, Children = { complete, edit, delete } }
                    }
                });
            })
        };

        var grid = new Grid
        {
            Padding = 18,
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star }
            }
        };
        grid.Add(editor, 0, 0);
        grid.Add(new HorizontalStackLayout
        {
            Spacing = 8,
            Children = { Ui.Label(text["ShowCompleted"]), show, refresh }
        }, 0, 1);
        grid.Add(list, 0, 2);
        Content = grid;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }

    private static Entry NumericEntry(string placeholder, string binding)
    {
        var entry = new Entry
        {
            Placeholder = placeholder,
            Keyboard = Keyboard.Numeric,
            ClearButtonVisibility = ClearButtonVisibility.WhileEditing
        };
        entry.SetDynamicResource(Entry.TextColorProperty, "TextPrimary");
        entry.SetDynamicResource(Entry.PlaceholderColorProperty, "TextSecondary");
        entry.SetBinding(Entry.TextProperty, binding, BindingMode.TwoWay);
        return entry;
    }
}
