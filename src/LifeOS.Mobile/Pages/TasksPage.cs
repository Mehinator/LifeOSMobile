using LifeOS.Domain.Entities;
using LifeOS.Domain.Enums;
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

        var editor = CreateEditor(vm, text);
        editor.SetBinding(IsVisibleProperty, nameof(TasksViewModel.IsEditorVisible));

        var list = CreateList(vm, text);
        var show = new Switch();
        show.SetBinding(Switch.IsToggledProperty, nameof(TasksViewModel.ShowCompleted), BindingMode.TwoWay);
        var refresh = Ui.Small(text["Refresh"]);
        refresh.Command = vm.RefreshCommand;
        var add = Ui.Primary(text["AddTask"]);
        add.Command = vm.NewTaskCommand;

        var toolbar = new Grid
        {
            Padding = new Thickness(18, 10),
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        toolbar.Add(Ui.Label(text["Tasks"], 22, true), 0, 0);
        toolbar.Add(Ui.Label(text["ShowCompleted"], 12), 1, 0);
        toolbar.Add(show, 2, 0);
        toolbar.Add(refresh, 3, 0);

        var listArea = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star }
            }
        };
        listArea.Add(add, 0, 0);
        listArea.Add(list, 0, 1);

        var editorScroll = new ScrollView { Content = editor };

        var content = new Grid
        {
            Padding = new Thickness(18, 0, 18, 18),
            ColumnSpacing = 14,
            RowSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(1.45, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
            },
            RowDefinitions = { new RowDefinition { Height = GridLength.Star } }
        };
        content.Add(listArea, 0, 0);
        content.Add(editorScroll, 1, 0);

        void ApplyResponsiveLayout(double width)
        {
            content.Children.Clear();
            content.ColumnDefinitions.Clear();
            content.RowDefinitions.Clear();
            if (width >= 900)
            {
                editorScroll.MaximumHeightRequest = double.PositiveInfinity;
                content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.45, GridUnitType.Star) });
                content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Star });
                content.Add(listArea, 0, 0);
                content.Add(editorScroll, 1, 0);
            }
            else
            {
                content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
                content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Star });
                editorScroll.MaximumHeightRequest = 480;
                content.Add(editorScroll, 0, 0);
                content.Add(listArea, 0, 1);
            }
        }

        SizeChanged += (_, _) => ApplyResponsiveLayout(Width);

        var root = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Star }
            }
        };
        root.Add(toolbar, 0, 0);
        root.Add(content, 0, 1);
        Content = root;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }

    private static View CreateEditor(TasksViewModel vm, LocalizationService text)
    {
        var title = Ui.Entry(text["Title"], nameof(TasksViewModel.EditorTitle));
        var description = Ui.Editor(text["Description"], nameof(TasksViewModel.Description));
        var priority = Ui.Picker(text["Priority"], Ui.Priorities(text), nameof(TasksViewModel.SelectedPriorityIndex));
        var status = Ui.Picker(text["Status"], Ui.Statuses(text), nameof(TasksViewModel.SelectedStatusIndex));
        var area = Ui.Picker(text["LifeArea"], Ui.Areas(text, true), nameof(TasksViewModel.SelectedAreaIndex));
        var preferredTime = Ui.Picker(text["PreferredTime"], Ui.PreferredTimes(text), nameof(TasksViewModel.SelectedPreferredTimeIndex));
        var energy = Ui.Picker(text["RequiredEnergy"], Ui.EnergyLevels(text), nameof(TasksViewModel.SelectedEnergyIndex));

        var goal = new Picker { Title = text["Goal"], ItemDisplayBinding = new Binding(nameof(GoalChoice.Title)) };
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

        var startSwitch = new Switch();
        startSwitch.SetBinding(Switch.IsToggledProperty, nameof(TasksViewModel.UseStartTime), BindingMode.TwoWay);
        var startTime = new TimePicker();
        startTime.SetDynamicResource(TimePicker.TextColorProperty, "TextPrimary");
        startTime.SetBinding(TimePicker.TimeProperty, nameof(TasksViewModel.StartTime), BindingMode.TwoWay);
        startTime.SetBinding(IsVisibleProperty, nameof(TasksViewModel.UseStartTime));

        var save = Ui.Primary(text["Save"]);
        save.Command = vm.SaveCommand;
        var cancel = Ui.Small(text["Cancel"]);
        cancel.Command = vm.CancelCommand;

        var durations = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star }
            }
        };
        durations.Add(estimatedMinutes, 0, 0);
        durations.Add(minimumMinutes, 1, 0);

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["TaskEditor"], 18, true),
                title, description, priority, status, area, goal, durations,
                Ui.SettingRow(text["CanSplit"], canSplit), preferredTime, energy,
                Ui.SettingRow(text["UseDueDate"], dueSwitch), dueDate,
                Ui.SettingRow(text["UseStartTime"], startSwitch), startTime,
                new HorizontalStackLayout { Spacing = 8, Children = { save, cancel } },
                Ui.ErrorLabel()
            }
        });
    }

    private static CollectionView CreateList(TasksViewModel vm, LocalizationService text)
    {
        return new CollectionView
        {
            ItemsSource = vm.Items,
            SelectionMode = SelectionMode.None,
            EmptyView = Ui.EmptyState(text["NoTasksYet"], text["TasksQuickUseHint"]),
            ItemTemplate = new DataTemplate(() =>
            {
                var toggle = Ui.Small("☐");
                toggle.FontSize = 20;
                toggle.WidthRequest = 48;
                toggle.SetBinding(Button.TextProperty,
                    new Binding(nameof(TaskItem.Status), converter: new TaskCheckGlyphConverter()));
                toggle.Command = vm.ToggleCommand;
                toggle.SetBinding(Button.CommandParameterProperty, ".");

                var title = Ui.Label(string.Empty, 15, true);
                title.SetBinding(Label.TextProperty, nameof(TaskItem.Title));
                title.SetBinding(Label.TextDecorationsProperty,
                    new Binding(nameof(TaskItem.Status), converter: new TaskTextDecorationConverter()));
                var tap = new TapGestureRecognizer { Command = vm.EditCommand };
                tap.SetBinding(TapGestureRecognizer.CommandParameterProperty, ".");
                title.GestureRecognizers.Add(tap);

                var meta = Ui.Secondary(string.Empty, 11);
                meta.SetBinding(Label.TextProperty,
                    new Binding(nameof(TaskItem.EstimatedMinutes), stringFormat: $"{text["EstimatedMinutes"]}: {{0}}"));

                var time = Ui.Label(string.Empty, 14, true);
                time.VerticalOptions = LayoutOptions.Center;
                time.SetDynamicResource(Label.TextColorProperty, "PrimaryColor");
                time.SetBinding(Label.TextProperty,
                    new Binding(nameof(TaskItem.ScheduledStartUtc), converter: new ScheduledTimeConverter(vm.FormatTime)));

                var delete = Ui.Small(text["Delete"]);
                delete.TextColor = Color.FromArgb("#D63031");
                delete.Command = vm.DeleteCommand;
                delete.SetBinding(Button.CommandParameterProperty, ".");

                var row = new Grid
                {
                    ColumnSpacing = 10,
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = GridLength.Auto },
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Auto },
                        new ColumnDefinition { Width = GridLength.Auto }
                    }
                };
                row.Add(toggle, 0, 0);
                row.Add(new VerticalStackLayout { Spacing = 3, Children = { title, meta } }, 1, 0);
                row.Add(time, 2, 0);
                row.Add(delete, 3, 0);
                return Ui.Card(row);
            })
        };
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
