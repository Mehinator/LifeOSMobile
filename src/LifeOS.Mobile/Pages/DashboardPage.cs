using System.ComponentModel;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

/// <summary>
/// The Today screen: what to do today, what is waiting tomorrow, and one box to say anything.
/// </summary>
public sealed class DashboardPage : ContentPage
{
    private readonly DashboardViewModel _vm;
    private readonly MiniGrowthTreeView _tree;

    public DashboardPage(
        DashboardViewModel vm,
        LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["Today"];
        Ui.StylePage(this, text);

        var date = Ui.Secondary(string.Empty, 12);
        date.SetBinding(Label.TextProperty, nameof(DashboardViewModel.TodayDate));
        var welcome = Ui.Label(string.Empty, 22, true);
        welcome.SetBinding(Label.TextProperty, nameof(DashboardViewModel.WelcomeMessage));

        var todayCard = BuildTodayCard(vm, text);
        var captureCard = BuildCaptureCard(vm, text);
        var receiptCard = BuildReceiptCard(vm, text);
        var returnCard = BuildReturnCard(vm, text);

        var tomorrowCard = BuildCollapsibleList(
            vm,
            text,
            nameof(DashboardViewModel.TomorrowTitle),
            vm.ToggleTomorrowCommand,
            nameof(DashboardViewModel.HasTomorrow),
            nameof(DashboardViewModel.ShowTomorrow),
            vm.TomorrowItems,
            moveToToday: true,
            moveToTomorrow: false);
        var laterCard = BuildCollapsibleList(
            vm,
            text,
            nameof(DashboardViewModel.LaterTitle),
            vm.ToggleLaterCommand,
            nameof(DashboardViewModel.HasLater),
            nameof(DashboardViewModel.ShowLater),
            vm.LaterItems,
            moveToToday: true,
            moveToTomorrow: true);

        var ask = Ui.Primary(text["TalkToZistara"]);
        ask.Clicked += (_, _) => Navigate(AppRoutes.AskZistara);
        var allTasks = Ui.Outline(text["AllTasks"]);
        allTasks.Clicked += (_, _) => Navigate(AppRoutes.Tasks);
        var navigation = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star }
            }
        };
        navigation.Add(ask, 0, 0);
        navigation.Add(allTasks, 1, 0);

        _tree = new MiniGrowthTreeView
        {
            HeightRequest = 100,
            HorizontalOptions = LayoutOptions.Fill
        };
        _tree.SetBinding(MiniGrowthTreeView.ProgressProperty, nameof(DashboardViewModel.TreeProgress));
        var treeStatus = Ui.Secondary(string.Empty, 11);
        treeStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.TreeStatus));
        var treeGrid = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
            }
        };
        treeGrid.Add(_tree, 0, 0);
        treeGrid.Add(new VerticalStackLayout
        {
            Spacing = 5,
            VerticalOptions = LayoutOptions.Center,
            Children = { Ui.Label(text["YourGrowthTree"], 15, true), treeStatus }
        }, 1, 0);
        var treeCard = Ui.Card(treeGrid);

        var aiStatus = Ui.Secondary(string.Empty, 10);
        aiStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.AiStatusText));

        var busy = new ActivityIndicator();
        busy.SetDynamicResource(ActivityIndicator.ColorProperty, "PrimaryColor");
        busy.SetBinding(ActivityIndicator.IsRunningProperty, nameof(DashboardViewModel.IsBusy));
        busy.SetBinding(ActivityIndicator.IsVisibleProperty, nameof(DashboardViewModel.IsBusy));

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(18, 16, 18, 30),
                Spacing = 11,
                MaximumWidthRequest = 760,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    date,
                    welcome,
                    returnCard,
                    todayCard,
                    captureCard,
                    receiptCard,
                    tomorrowCard,
                    laterCard,
                    navigation,
                    treeCard,
                    aiStatus,
                    busy,
                    Ui.ErrorLabel()
                }
            }
        };

        _vm.PropertyChanged += OnViewModelPropertyChanged;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }

    private async void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DashboardViewModel.TreePulseToken))
        {
            await _tree.CelebrateAsync();
        }
    }

    private static void Navigate(string route)
    {
        if (Shell.Current is AppShell shell)
        {
            shell.NavigateTo(route);
        }
    }

    // ----- Today -----

    private static View BuildTodayCard(DashboardViewModel vm, LocalizationService text)
    {
        var header = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        header.Add(Ui.Label(text["Today"], 22, true), 0, 0);
        var progress = Ui.Secondary(string.Empty, 12);
        progress.VerticalOptions = LayoutOptions.Center;
        progress.SetBinding(Label.TextProperty, nameof(DashboardViewModel.TodayProgressText));
        header.Add(progress, 1, 0);

        var items = new VerticalStackLayout { Spacing = 7 };
        BindableLayout.SetItemsSource(items, vm.TodayItems);
        BindableLayout.SetItemTemplate(items, ItemTemplate(vm, text, moveToToday: false, moveToTomorrow: true));

        var empty = Ui.EmptyState(text["TodayIsOpen"], text["TodayIsOpenHint"]);
        empty.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.ShowTodayEmpty));

        var doneToggle = Ui.Small(string.Empty);
        doneToggle.SetBinding(Button.TextProperty, nameof(DashboardViewModel.DoneTitle));
        doneToggle.Command = vm.ToggleDoneCommand;
        var doneItems = new VerticalStackLayout { Spacing = 7 };
        BindableLayout.SetItemsSource(doneItems, vm.DoneItems);
        BindableLayout.SetItemTemplate(doneItems, ItemTemplate(vm, text, moveToToday: false, moveToTomorrow: false));
        doneItems.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.ShowDone));
        var doneGroup = new VerticalStackLayout { Spacing = 7, Children = { doneToggle, doneItems } };
        doneGroup.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.HasDoneItems));

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                header,
                BuildQuickAdd(vm, text),
                items,
                empty,
                doneGroup
            }
        });
    }

    private static View BuildQuickAdd(DashboardViewModel vm, LocalizationService text)
    {
        var title = Ui.Entry(text["QuickAddPlaceholder"], nameof(DashboardViewModel.QuickAddTitle));

        var timeToggle = Ui.Small(text["SetTimeToggle"]);
        timeToggle.Command = vm.ToggleQuickAddTimeCommand;

        var timePicker = new TimePicker();
        timePicker.SetDynamicResource(TimePicker.TextColorProperty, "TextPrimary");
        timePicker.SetBinding(TimePicker.TimeProperty, nameof(DashboardViewModel.QuickAddTime), BindingMode.TwoWay);
        timePicker.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.QuickAddHasTime));

        var addToday = Ui.Primary(text["AddForToday"]);
        addToday.Command = vm.QuickAddTodayCommand;
        var addTomorrow = Ui.Outline(text["AddForTomorrow"]);
        addTomorrow.Command = vm.QuickAddTomorrowCommand;

        var titleRow = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        titleRow.Add(title, 0, 0);
        titleRow.Add(timeToggle, 1, 0);

        var buttons = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star }
            }
        };
        buttons.Add(addToday, 0, 0);
        buttons.Add(addTomorrow, 1, 0);

        return new VerticalStackLayout { Spacing = 8, Children = { titleRow, timePicker, buttons } };
    }

    private static DataTemplate ItemTemplate(
        DashboardViewModel vm,
        LocalizationService text,
        bool moveToToday,
        bool moveToTomorrow) => new(() =>
    {
        var check = Ui.Small("☐");
        check.FontSize = 22;
        check.WidthRequest = 52;
        check.VerticalOptions = LayoutOptions.Start;
        check.SetBinding(Button.TextProperty, nameof(BoardItem.CheckGlyph));
        check.Command = vm.ToggleTaskCommand;
        check.SetBinding(Button.CommandParameterProperty, ".");

        var title = Ui.Label(string.Empty, 15, true);
        title.SetBinding(Label.TextProperty, nameof(BoardItem.Title));
        title.SetBinding(Label.TextDecorationsProperty, nameof(BoardItem.Decorations));

        var meta = Ui.Secondary(string.Empty, 11);
        meta.SetBinding(Label.TextProperty, nameof(BoardItem.Meta));
        meta.SetBinding(IsVisibleProperty, nameof(BoardItem.HasMeta));

        var texts = new VerticalStackLayout { Spacing = 3, Children = { title, meta } };
        if (moveToToday || moveToTomorrow)
        {
            var actions = new HorizontalStackLayout { Spacing = 6 };
            if (moveToToday)
            {
                var today = Ui.Small(text["MoveToToday"]);
                today.Command = vm.MoveToTodayCommand;
                today.SetBinding(Button.CommandParameterProperty, ".");
                actions.Children.Add(today);
            }
            if (moveToTomorrow)
            {
                var tomorrow = Ui.Small(text["MoveToTomorrowShort"]);
                tomorrow.Command = vm.MoveToTomorrowCommand;
                tomorrow.SetBinding(Button.CommandParameterProperty, ".");
                actions.Children.Add(tomorrow);
            }
            texts.Children.Add(actions);
        }

        var time = Ui.Label(string.Empty, 14, true);
        time.VerticalOptions = LayoutOptions.Start;
        time.SetDynamicResource(Label.TextColorProperty, "PrimaryColor");
        time.SetBinding(Label.TextProperty, nameof(BoardItem.TimeText));
        time.SetBinding(IsVisibleProperty, nameof(BoardItem.HasTime));

        var row = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        row.Add(check, 0, 0);
        row.Add(texts, 1, 0);
        row.Add(time, 2, 0);
        return Ui.StatusCard(row);
    });

    private static View BuildCollapsibleList(
        DashboardViewModel vm,
        LocalizationService text,
        string titleBinding,
        System.Windows.Input.ICommand toggle,
        string hasItemsBinding,
        string showBinding,
        System.Collections.IEnumerable source,
        bool moveToToday,
        bool moveToTomorrow)
    {
        var header = Ui.Small(string.Empty);
        header.FontSize = 14;
        header.SetBinding(Button.TextProperty, titleBinding);
        header.Command = toggle;

        var items = new VerticalStackLayout { Spacing = 7 };
        BindableLayout.SetItemsSource(items, source);
        BindableLayout.SetItemTemplate(items, ItemTemplate(vm, text, moveToToday, moveToTomorrow));
        items.SetBinding(IsVisibleProperty, showBinding);

        var card = Ui.Card(new VerticalStackLayout { Spacing = 8, Children = { header, items } });
        card.SetBinding(IsVisibleProperty, hasItemsBinding);
        return card;
    }

    // ----- Say anything -----

    private static View BuildCaptureCard(DashboardViewModel vm, LocalizationService text)
    {
        var editor = Ui.Editor(text["QuickCapturePrompt"], nameof(DashboardViewModel.QuickCaptureText));
        editor.MinimumHeightRequest = 80;
        editor.MaximumHeightRequest = 160;
        var capture = Ui.Primary(text["SaveThoughtNow"]);
        capture.Command = vm.CaptureCommand;
        var voice = Ui.Outline(text["SpeakThought"]);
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
        var captureStatus = Ui.Secondary(string.Empty, 12);
        captureStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.CaptureStatus));
        var voiceStatus = Ui.Secondary(string.Empty, 11);
        voiceStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.VoiceStatus));

        return Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["QuickCaptureSimpleTitle"], 18, true),
                Ui.Secondary(text["QuickCaptureSimpleHint"], 12),
                editor,
                actions,
                captureStatus,
                voiceStatus
            }
        });
    }

    private static View BuildReceiptCard(DashboardViewModel vm, LocalizationService text)
    {
        var receiptItems = new VerticalStackLayout { Spacing = 7 };
        BindableLayout.SetItemsSource(receiptItems, vm.CaptureReceiptItems);
        BindableLayout.SetItemTemplate(receiptItems, new DataTemplate(() =>
        {
            var icon = Ui.Label(string.Empty, 20, true);
            icon.SetBinding(Label.TextProperty, nameof(CaptureReceiptDisplayItem.Icon));
            var title = Ui.Label(string.Empty, 14, true);
            title.SetBinding(Label.TextProperty, nameof(CaptureReceiptDisplayItem.Title));
            var detail = Ui.Secondary(string.Empty, 11);
            detail.SetBinding(Label.TextProperty, nameof(CaptureReceiptDisplayItem.Detail));

            var tomorrow = Ui.Small(text["MoveToTomorrow"]);
            tomorrow.Command = vm.RescheduleReceiptTomorrowCommand;
            tomorrow.SetBinding(Button.CommandParameterProperty, ".");
            tomorrow.SetBinding(IsVisibleProperty, nameof(CaptureReceiptDisplayItem.CanReschedule));
            var cancel = Ui.Small(text["NoLongerNeeded"]);
            cancel.Command = vm.CancelReceiptItemCommand;
            cancel.SetBinding(Button.CommandParameterProperty, ".");
            cancel.SetBinding(IsVisibleProperty, nameof(CaptureReceiptDisplayItem.CanCancel));
            var actions = new HorizontalStackLayout { Spacing = 7, Children = { tomorrow, cancel } };

            var grid = new Grid
            {
                ColumnSpacing = 10,
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Star }
                }
            };
            grid.Add(icon, 0, 0);
            grid.Add(new VerticalStackLayout { Spacing = 3, Children = { title, detail, actions } }, 1, 0);
            return Ui.StatusCard(grid);
        }));

        var summary = Ui.Label(string.Empty, 14, true);
        summary.SetBinding(Label.TextProperty, nameof(DashboardViewModel.CaptureReceiptSummary));
        var undo = Ui.Outline(text["UndoCaptureChanges"]);
        undo.Command = vm.UndoCaptureReceiptCommand;
        undo.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.CanUndoCaptureReceipt));
        var openCaptures = Ui.Small(text["OpenMyCaptures"]);
        openCaptures.Clicked += (_, _) => Navigate(AppRoutes.BrainDump);

        var card = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["WhatZistaraUnderstood"], 18, true),
                summary,
                receiptItems,
                new HorizontalStackLayout { Spacing = 8, Children = { undo, openCaptures } }
            }
        });
        card.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.HasCaptureReceipt));
        return card;
    }

    // ----- Gentle return after an absence -----

    private static View BuildReturnCard(DashboardViewModel vm, LocalizationService text)
    {
        var stack = new VerticalStackLayout { Spacing = 7 };
        BindableLayout.SetItemsSource(stack, vm.ReturnItems);
        BindableLayout.SetItemTemplate(stack, new DataTemplate(() =>
        {
            var title = Ui.Label(string.Empty, 14, true);
            title.SetBinding(Label.TextProperty, nameof(ReturnReviewItem.Title));
            var meta = Ui.Secondary(string.Empty, 11);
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
            return Ui.StatusCard(new VerticalStackLayout
            {
                Spacing = 5,
                Children =
                {
                    title,
                    meta,
                    new HorizontalStackLayout { Spacing = 6, Children = { today, later, remove } }
                }
            });
        }));
        var finish = Ui.Outline(text["BuildOnlyToday"]);
        finish.Command = vm.FinishReturnFlowCommand;
        var card = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["WelcomeBackGentleTitle"], 19, true),
                Ui.Secondary(text["WelcomeBackGentleMessage"], 12),
                stack,
                finish
            }
        });
        card.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.ShowWelcomeBack));
        return card;
    }
}
