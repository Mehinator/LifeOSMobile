using System.ComponentModel;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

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

        var date = Ui.Secondary(string.Empty, 11);
        date.SetBinding(Label.TextProperty, nameof(DashboardViewModel.TodayDate));
        var welcome = Ui.Label(string.Empty, 25, true);
        welcome.SetBinding(Label.TextProperty, nameof(DashboardViewModel.WelcomeMessage));
        var aiStatus = Ui.Secondary(string.Empty, 10);
        aiStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.AiStatusText));
        var activateFreeAi = Ui.Small(text["ActivateFreeAi"]);
        activateFreeAi.Clicked += (_, _) => Navigate(AppRoutes.AiProviders);
        activateFreeAi.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.ShowFreeAiActivation));

        var captureEditor = Ui.Editor(text["QuickCapturePrompt"], nameof(DashboardViewModel.QuickCaptureText));
        captureEditor.MinimumHeightRequest = 88;
        captureEditor.MaximumHeightRequest = 170;
        var capture = Ui.Primary(text["SaveThoughtNow"]);
        capture.Command = vm.CaptureCommand;
        var voice = Ui.Outline(text["SpeakThought"]);
        voice.Command = vm.StartVoiceCommand;
        voice.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.CanUseVoice));
        var captureActions = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        captureActions.Add(capture, 0, 0);
        captureActions.Add(voice, 1, 0);
        var captureStatus = Ui.Secondary(string.Empty, 12);
        captureStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.CaptureStatus));
        var voiceStatus = Ui.Secondary(string.Empty, 11);
        voiceStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.VoiceStatus));
        var captureCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["QuickCaptureSimpleTitle"], 20, true),
                Ui.Secondary(text["QuickCaptureSimpleHint"], 12),
                captureEditor,
                captureActions,
                captureStatus,
                voiceStatus
            }
        });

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

        var receiptSummary = Ui.Label(string.Empty, 14, true);
        receiptSummary.SetBinding(Label.TextProperty, nameof(DashboardViewModel.CaptureReceiptSummary));
        var undoReceipt = Ui.Outline(text["UndoCaptureChanges"]);
        undoReceipt.Command = vm.UndoCaptureReceiptCommand;
        undoReceipt.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.CanUndoCaptureReceipt));
        var openCaptures = Ui.Small(text["OpenMyCaptures"]);
        openCaptures.Clicked += (_, _) => Navigate(AppRoutes.BrainDump);
        var receiptCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["WhatZistaraUnderstood"], 18, true),
                receiptSummary,
                receiptItems,
                new HorizontalStackLayout { Spacing = 8, Children = { undoReceipt, openCaptures } }
            }
        });
        receiptCard.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.HasCaptureReceipt));

        var returnStack = new VerticalStackLayout { Spacing = 7 };
        BindableLayout.SetItemsSource(returnStack, vm.ReturnItems);
        BindableLayout.SetItemTemplate(returnStack, new DataTemplate(() =>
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
        var finishReturn = Ui.Outline(text["BuildOnlyToday"]);
        finishReturn.Command = vm.FinishReturnFlowCommand;
        var returnCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["WelcomeBackGentleTitle"], 19, true),
                Ui.Secondary(text["WelcomeBackGentleMessage"], 12),
                returnStack,
                finishReturn
            }
        });
        returnCard.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.ShowWelcomeBack));

        var taskStack = new VerticalStackLayout { Spacing = 7 };
        BindableLayout.SetItemsSource(taskStack, vm.ImportantTasks);
        BindableLayout.SetItemTemplate(taskStack, new DataTemplate(() =>
        {
            var title = Ui.Label(string.Empty, 15, true);
            title.SetBinding(Label.TextProperty, nameof(TodayTaskItem.Title));
            var meta = Ui.Secondary(string.Empty, 11);
            meta.SetBinding(Label.TextProperty, nameof(TodayTaskItem.Meta));
            var complete = Ui.Primary(text["DoneForToday"]);
            complete.HeightRequest = 38;
            complete.Command = vm.CompleteImportantTaskCommand;
            complete.SetBinding(Button.CommandParameterProperty, ".");
            var grid = new Grid
            {
                ColumnSpacing = 10,
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Auto }
                }
            };
            grid.Add(new VerticalStackLayout { Spacing = 3, Children = { title, meta } }, 0, 0);
            grid.Add(complete, 1, 0);
            return Ui.StatusCard(grid);
        }));
        taskStack.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.HasImportantTasks));

        var noTasks = Ui.EmptyState(text["TodayIsOpen"], text["TodayIsOpenHint"]);
        noTasks.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(DashboardViewModel.HasImportantTasks), converter: new InverseBoolConverter()));
        var suggest = Ui.Small(text["HelpChooseToday"]);
        suggest.Command = vm.SuggestPrioritiesCommand;
        var priorityStatus = Ui.Secondary(string.Empty, 11);
        priorityStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.PriorityStatus));
        var tasksCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["ImportantTasksToday"], 19, true),
                taskStack,
                noTasks,
                suggest,
                priorityStatus
            }
        });

        var ask = Ui.Primary(text["TalkToZistara"]);
        ask.Clicked += (_, _) => Navigate(AppRoutes.AskZistara);

        _tree = new MiniGrowthTreeView
        {
            HeightRequest = 120,
            HorizontalOptions = LayoutOptions.Fill
        };
        _tree.SetBinding(MiniGrowthTreeView.ProgressProperty, nameof(DashboardViewModel.TreeProgress));
        var treeStatus = Ui.Secondary(string.Empty, 11);
        treeStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.TreeStatus));
        var treeCopy = new VerticalStackLayout
        {
            Spacing = 5,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                Ui.Label(text["YourGrowthTree"], 16, true),
                treeStatus
            }
        };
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
        treeGrid.Add(treeCopy, 1, 0);
        var treeCard = Ui.Card(treeGrid);

        var summary = Ui.Secondary(string.Empty, 12);
        summary.SetBinding(Label.TextProperty, nameof(DashboardViewModel.TodaySummary));
        summary.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.HasTodaySummary));
        var buildSummary = Ui.Small(text["BuildTodaySummary"]);
        buildSummary.Command = vm.BuildTodaySummaryCommand;
        var calmSummary = Ui.Card(new VerticalStackLayout
        {
            Spacing = 6,
            Children = { summary, buildSummary }
        });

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
                    aiStatus,
                    activateFreeAi,
                    captureCard,
                    receiptCard,
                    returnCard,
                    tasksCard,
                    ask,
                    treeCard,
                    calmSummary,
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
}
