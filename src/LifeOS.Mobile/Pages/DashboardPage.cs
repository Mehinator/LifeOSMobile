using System.Globalization;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

/// <summary>
/// The Today screen, in the order a day is used: add a task, tick tasks and habits, see what waits for tomorrow,
/// and tell Zistara in plain words what happened.
/// </summary>
public sealed class DashboardPage : ContentPage
{
    private readonly DashboardViewModel _vm;

    public DashboardPage(DashboardViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["Today"];
        Ui.StylePage(this, text);

        var busy = new ActivityIndicator { HeightRequest = 24, WidthRequest = 24 };
        busy.SetDynamicResource(ActivityIndicator.ColorProperty, "PrimaryColor");
        busy.SetBinding(ActivityIndicator.IsRunningProperty, nameof(DashboardViewModel.IsBusy));
        busy.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.IsBusy));

        Content = Ui.Column(
            BuildHeader(),
            BuildReturnCard(vm, text),
            BuildAddCard(vm, text),
            Ui.ErrorLabel(),
            BuildTodayCard(vm, text),
            BuildHabitsCard(vm, text),
            BuildFoldedList(vm, text, nameof(DashboardViewModel.TomorrowTitle), vm.ToggleTomorrowCommand,
                nameof(DashboardViewModel.HasTomorrow), nameof(DashboardViewModel.ShowTomorrow), vm.TomorrowItems,
                text["MoveToToday"], vm.MoveToTodayCommand),
            BuildFoldedList(vm, text, nameof(DashboardViewModel.LaterTitle), vm.ToggleLaterCommand,
                nameof(DashboardViewModel.HasLater), nameof(DashboardViewModel.ShowLater), vm.LaterItems,
                text["MoveToToday"], vm.MoveToTodayCommand),
            BuildCaptureCard(vm, text),
            BuildReceiptCard(vm, text),
            busy);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }

    private static void Navigate(string route)
    {
        if (Shell.Current is AppShell shell)
        {
            shell.NavigateTo(route);
        }
    }

    // ----- Header: date, greeting, progress -----

    private static View BuildHeader()
    {
        var date = Ui.Secondary(string.Empty, 13);
        date.SetBinding(Label.TextProperty, nameof(DashboardViewModel.TodayDate));
        var welcome = Ui.PageTitle(string.Empty);
        welcome.SetBinding(Label.TextProperty, nameof(DashboardViewModel.WelcomeMessage));

        var progressText = Ui.Secondary(string.Empty, 13);
        progressText.SetBinding(Label.TextProperty, nameof(DashboardViewModel.TodayProgressText));
        var progress = new ProgressBar { HeightRequest = 6 };
        progress.SetDynamicResource(ProgressBar.ProgressColorProperty, "PrimaryColor");
        progress.SetBinding(ProgressBar.ProgressProperty, nameof(DashboardViewModel.TodayProgress));
        var progressGroup = new VerticalStackLayout { Spacing = 6, Margin = new Thickness(0, 8, 0, 0), Children = { progress, progressText } };
        progressGroup.SetBinding(IsVisibleProperty,
            new Binding(nameof(DashboardViewModel.ShowTodayEmpty), converter: new InverseBoolConverter()));

        return new VerticalStackLayout
        {
            Spacing = 2,
            Padding = new Thickness(4, 0),
            Children = { date, welcome, progressGroup }
        };
    }

    // ----- Add a task -----

    private static View BuildAddCard(DashboardViewModel vm, LocalizationService text)
    {
        var title = Ui.Entry(text["AddTaskHint"], nameof(DashboardViewModel.QuickAddTitle));
        title.ReturnCommand = vm.QuickAddTodayCommand;

        var timeToggle = Ui.Small(text["SetTime"]);
        timeToggle.Command = vm.ToggleQuickAddTimeCommand;
        timeToggle.SetBinding(Button.TextProperty, new Binding(
            nameof(DashboardViewModel.QuickAddHasTime),
            converter: new ChoiceConverter(text["RemoveTime"], text["SetTime"])));

        var timePicker = new TimePicker { Format = "HH:mm", VerticalOptions = LayoutOptions.Center };
        timePicker.SetBinding(TimePicker.TimeProperty, nameof(DashboardViewModel.QuickAddTime), BindingMode.TwoWay);
        timePicker.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.QuickAddHasTime));

        var addToday = Ui.Primary(text["AddToToday"]);
        addToday.Command = vm.QuickAddTodayCommand;
        var addTomorrow = Ui.Outline(text["AddForTomorrow"]);
        addTomorrow.Command = vm.QuickAddTomorrowCommand;

        var buttons = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        buttons.Add(addToday, 0, 0);
        buttons.Add(addTomorrow, 1, 0);

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                title,
                new HorizontalStackLayout { Spacing = 8, Children = { timeToggle, timePicker } },
                buttons
            }
        });
    }

    // ----- Today's tasks -----

    private static View BuildTodayCard(DashboardViewModel vm, LocalizationService text)
    {
        var items = new VerticalStackLayout { Spacing = 0 };
        BindableLayout.SetItemsSource(items, vm.TodayItems);
        BindableLayout.SetItemTemplate(items, RowTemplate(vm.ToggleTaskCommand, text["MoveToTomorrowShort"], vm.MoveToTomorrowCommand));

        var empty = Ui.EmptyState(text["TodayEmptyTitle"], text["TodayEmptyHint"]);
        empty.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.ShowTodayEmpty));

        var doneToggle = Ui.Link(string.Empty);
        doneToggle.SetBinding(Button.TextProperty, nameof(DashboardViewModel.DoneTitle));
        doneToggle.Command = vm.ToggleDoneCommand;
        var doneItems = new VerticalStackLayout { Spacing = 0 };
        BindableLayout.SetItemsSource(doneItems, vm.DoneItems);
        BindableLayout.SetItemTemplate(doneItems, RowTemplate(vm.ToggleTaskCommand, null, null));
        doneItems.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.ShowDone));
        var doneGroup = new VerticalStackLayout { Spacing = 0, Children = { doneToggle, doneItems } };
        doneGroup.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.HasDoneItems));

        var allTasks = Ui.Link(text["AllTasks"]);
        allTasks.HorizontalOptions = LayoutOptions.End;
        allTasks.Clicked += (_, _) => Navigate(AppRoutes.Tasks);
        var header = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        var heading = Ui.Label(text["Today"], 18, true);
        heading.VerticalOptions = LayoutOptions.Center;
        header.Add(heading, 0, 0);
        header.Add(allTasks, 1, 0);

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 6,
            Children = { header, items, empty, doneGroup }
        });
    }

    // ----- Today's habits -----

    private static View BuildHabitsCard(DashboardViewModel vm, LocalizationService text)
    {
        var items = new VerticalStackLayout { Spacing = 0 };
        BindableLayout.SetItemsSource(items, vm.HabitItems);
        BindableLayout.SetItemTemplate(items, RowTemplate(vm.ToggleHabitCommand, null, null));

        var card = Ui.Card(new VerticalStackLayout
        {
            Spacing = 6,
            Children = { Ui.Label(text["TodayHabitsTitle"], 18, true), items }
        });
        card.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.HasHabits));
        return card;
    }

    // ----- Tomorrow and later, folded by default -----

    private static View BuildFoldedList(
        DashboardViewModel vm,
        LocalizationService text,
        string titleBinding,
        System.Windows.Input.ICommand toggle,
        string hasItemsBinding,
        string showBinding,
        System.Collections.IEnumerable source,
        string moveLabel,
        System.Windows.Input.ICommand move)
    {
        var header = Ui.Link(string.Empty);
        header.FontSize = 15;
        header.SetBinding(Button.TextProperty, titleBinding);
        header.Command = toggle;

        var items = new VerticalStackLayout { Spacing = 0 };
        BindableLayout.SetItemsSource(items, source);
        BindableLayout.SetItemTemplate(items, RowTemplate(vm.ToggleTaskCommand, moveLabel, move));
        items.SetBinding(IsVisibleProperty, showBinding);

        var card = Ui.Card(new VerticalStackLayout { Spacing = 0, Children = { header, items } });
        card.Padding = new Thickness(16, 8);
        card.SetBinding(IsVisibleProperty, hasItemsBinding);
        return card;
    }

    /// <summary>One list row: round tick, title with an optional small note, the time, and at most one quiet action.</summary>
    private static DataTemplate RowTemplate(
        System.Windows.Input.ICommand tick,
        string? actionLabel,
        System.Windows.Input.ICommand? action) => new(() =>
    {
        var check = Ui.Check(false);
        check.SetBinding(Button.TextProperty, nameof(BoardItem.CheckGlyph));
        check.SetBinding(Button.BackgroundColorProperty,
            new Binding(nameof(BoardItem.IsDone), converter: new ThemedChoiceConverter("PrimaryColor", null)));
        check.SetBinding(Button.BorderColorProperty,
            new Binding(nameof(BoardItem.IsDone), converter: new ThemedChoiceConverter("PrimaryColor", "TextSecondary")));
        check.Command = tick;
        check.SetBinding(Button.CommandParameterProperty, ".");
        check.SetBinding(SemanticProperties.DescriptionProperty, nameof(BoardItem.Title));

        var title = Ui.Label(string.Empty, 16);
        title.SetBinding(Label.TextProperty, nameof(BoardItem.Title));
        title.SetBinding(Label.TextDecorationsProperty, nameof(BoardItem.Decorations));
        var meta = Ui.Secondary(string.Empty, 12);
        meta.SetBinding(Label.TextProperty, nameof(BoardItem.Meta));
        meta.SetBinding(IsVisibleProperty, nameof(BoardItem.HasMeta));

        var time = Ui.Label(string.Empty, 14, true);
        time.VerticalOptions = LayoutOptions.Center;
        time.SetDynamicResource(Label.TextColorProperty, "PrimaryColor");
        time.SetBinding(Label.TextProperty, nameof(BoardItem.TimeText));
        time.SetBinding(IsVisibleProperty, nameof(BoardItem.HasTime));

        var row = new Grid
        {
            Padding = new Thickness(0, 10),
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        row.Add(check, 0, 0);
        row.Add(new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { title, meta } }, 1, 0);
        row.Add(time, 2, 0);
        if (actionLabel is not null && action is not null)
        {
            var move = Ui.Small(actionLabel);
            move.VerticalOptions = LayoutOptions.Center;
            move.Command = action;
            move.SetBinding(Button.CommandParameterProperty, ".");
            row.Add(move, 3, 0);
        }

        return new VerticalStackLayout { Spacing = 0, Children = { Ui.Hairline(), row } };
    });

    // ----- Tell Zistara -----

    private static View BuildCaptureCard(DashboardViewModel vm, LocalizationService text)
    {
        var editor = Ui.Editor(text["TellZistaraPrompt"], nameof(DashboardViewModel.QuickCaptureText));
        editor.MinimumHeightRequest = 72;
        editor.MaximumHeightRequest = 160;
        var capture = Ui.Outline(text["SaveCapture"]);
        capture.Command = vm.CaptureCommand;
        var voice = Ui.Small(text["SpeakThought"]);
        voice.HeightRequest = 46;
        voice.Command = vm.StartVoiceCommand;
        voice.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.CanUseVoice));
        var actions = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        actions.Add(capture, 0, 0);
        actions.Add(voice, 1, 0);

        var captureStatus = Ui.Secondary(string.Empty, 13);
        captureStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.CaptureStatus));
        captureStatus.SetBinding(IsVisibleProperty,
            new Binding(nameof(DashboardViewModel.CaptureStatus), converter: new NonEmptyStringConverter()));
        var voiceStatus = Ui.Secondary(string.Empty, 13);
        voiceStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.VoiceStatus));
        voiceStatus.SetBinding(IsVisibleProperty,
            new Binding(nameof(DashboardViewModel.VoiceStatus), converter: new NonEmptyStringConverter()));

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["TellZistaraTitle"], 18, true),
                Ui.Secondary(text["TellZistaraHint"], 13),
                editor,
                actions,
                captureStatus,
                voiceStatus
            }
        });
    }

    private static View BuildReceiptCard(DashboardViewModel vm, LocalizationService text)
    {
        var receiptItems = new VerticalStackLayout { Spacing = 0 };
        BindableLayout.SetItemsSource(receiptItems, vm.CaptureReceiptItems);
        BindableLayout.SetItemTemplate(receiptItems, new DataTemplate(() =>
        {
            var icon = Ui.Label(string.Empty, 16, true);
            icon.SetDynamicResource(Label.TextColorProperty, "PrimaryColor");
            icon.SetBinding(Label.TextProperty, nameof(CaptureReceiptDisplayItem.Icon));
            var title = Ui.Label(string.Empty, 15);
            title.SetBinding(Label.TextProperty, nameof(CaptureReceiptDisplayItem.Title));
            var detail = Ui.Secondary(string.Empty, 12);
            detail.SetBinding(Label.TextProperty, nameof(CaptureReceiptDisplayItem.Detail));

            var tomorrow = Ui.Small(text["MoveToTomorrow"]);
            tomorrow.Command = vm.RescheduleReceiptTomorrowCommand;
            tomorrow.SetBinding(Button.CommandParameterProperty, ".");
            tomorrow.SetBinding(IsVisibleProperty, nameof(CaptureReceiptDisplayItem.CanReschedule));
            var cancel = Ui.Small(text["NoLongerNeeded"]);
            cancel.Command = vm.CancelReceiptItemCommand;
            cancel.SetBinding(Button.CommandParameterProperty, ".");
            cancel.SetBinding(IsVisibleProperty, nameof(CaptureReceiptDisplayItem.CanCancel));

            var grid = new Grid
            {
                Padding = new Thickness(0, 10),
                ColumnSpacing = 12,
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = new GridLength(20) },
                    new ColumnDefinition { Width = GridLength.Star }
                }
            };
            grid.Add(icon, 0, 0);
            grid.Add(new VerticalStackLayout
            {
                Spacing = 4,
                Children = { title, detail, new HorizontalStackLayout { Spacing = 8, Children = { tomorrow, cancel } } }
            }, 1, 0);
            return new VerticalStackLayout { Spacing = 0, Children = { Ui.Hairline(), grid } };
        }));

        var summary = Ui.Secondary(string.Empty, 13);
        summary.SetBinding(Label.TextProperty, nameof(DashboardViewModel.CaptureReceiptSummary));
        var undo = Ui.Outline(text["UndoCaptureChanges"]);
        undo.Command = vm.UndoCaptureReceiptCommand;
        undo.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.CanUndoCaptureReceipt));

        var card = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children = { Ui.Label(text["WhatZistaraUnderstood"], 18, true), summary, receiptItems, undo }
        });
        card.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.HasCaptureReceipt));
        return card;
    }

    // ----- Gentle return after an absence -----

    private static View BuildReturnCard(DashboardViewModel vm, LocalizationService text)
    {
        var stack = new VerticalStackLayout { Spacing = 0 };
        BindableLayout.SetItemsSource(stack, vm.ReturnItems);
        BindableLayout.SetItemTemplate(stack, new DataTemplate(() =>
        {
            var title = Ui.Label(string.Empty, 15, true);
            title.SetBinding(Label.TextProperty, nameof(ReturnReviewItem.Title));
            var meta = Ui.Secondary(string.Empty, 12);
            meta.SetBinding(Label.TextProperty, nameof(ReturnReviewItem.Meta));
            var today = Ui.Small(text["ImportantToday"]);
            today.Command = vm.ReturnToTodayCommand;
            today.SetBinding(Button.CommandParameterProperty, ".");
            var later = Ui.Small(text["KeepForLater"]);
            later.Command = vm.ReturnForLaterCommand;
            later.SetBinding(Button.CommandParameterProperty, ".");
            var remove = Ui.Small(text["NoLongerNeeded"]);
            remove.Command = vm.ReturnNoLongerNeededCommand;
            remove.SetBinding(Button.CommandParameterProperty, ".");
            return new VerticalStackLayout
            {
                Spacing = 6,
                Padding = new Thickness(0, 10),
                Children =
                {
                    Ui.Hairline(),
                    title,
                    meta,
                    new HorizontalStackLayout { Spacing = 8, Children = { today, later, remove } }
                }
            };
        }));
        var finish = Ui.Outline(text["BuildOnlyToday"]);
        finish.Command = vm.FinishReturnFlowCommand;
        var card = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["WelcomeBackGentleTitle"], 18, true),
                Ui.Secondary(text["WelcomeBackGentleMessage"], 13),
                stack,
                finish
            }
        });
        card.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.ShowWelcomeBack));
        return card;
    }
}

/// <summary>Picks one of two texts from a bool.</summary>
internal sealed class ChoiceConverter(string whenTrue, string whenFalse) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? whenTrue : whenFalse;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Picks one of two themed colors from a bool. A null key means transparent.</summary>
internal sealed class ThemedChoiceConverter(string? whenTrue, string? whenFalse) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var key = value is true ? whenTrue : whenFalse;
        return key is null ? Colors.Transparent : Ui.ResourceColor(key, Colors.Gray);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
