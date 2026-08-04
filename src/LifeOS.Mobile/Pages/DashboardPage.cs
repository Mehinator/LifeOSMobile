using System.ComponentModel;
using LifeOS.Domain.Enums;
using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;
using Microsoft.Maui.Layouts;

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

        var date = Ui.Secondary(string.Empty, 12);
        date.SetBinding(Label.TextProperty, nameof(DashboardViewModel.TodayDate));
        var welcome = Ui.Label(string.Empty, 25, true);
        welcome.SetBinding(Label.TextProperty, nameof(DashboardViewModel.WelcomeMessage));
        var aiStatus = Ui.Secondary(string.Empty, 11);
        aiStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.AiStatusText));
        var activateFreeAi = Ui.Small(text["ActivateFreeAi"]);
        activateFreeAi.Clicked += (_, _) => Navigate(AppRoutes.AiProviders);
        activateFreeAi.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.ShowFreeAiActivation));

        var returnStack = new VerticalStackLayout { Spacing = 8 };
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
            var actions = new FlexLayout
            {
                Direction = FlexDirection.Row,
                Wrap = FlexWrap.Wrap,
                Children = { today, later, remove }
            };
            foreach (var button in actions.Children.OfType<Button>())
            {
                button.Margin = new Thickness(0, 0, 6, 6);
            }
            return Ui.Card(new VerticalStackLayout
            {
                Spacing = 6,
                Children = { title, meta, actions }
            });
        }));

        var finishReturn = Ui.Outline(text["BuildOnlyToday"]);
        finishReturn.Command = vm.FinishReturnFlowCommand;
        var returnCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 9,
            Children =
            {
                Ui.Label(text["WelcomeBackGentleTitle"], 21, true),
                Ui.Secondary(text["WelcomeBackGentleMessage"], 13),
                returnStack,
                finishReturn
            }
        });
        returnCard.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.ShowWelcomeBack));

        var taskStack = new VerticalStackLayout { Spacing = 8 };
        BindableLayout.SetItemsSource(taskStack, vm.ImportantTasks);
        BindableLayout.SetItemTemplate(taskStack, new DataTemplate(() =>
        {
            var title = Ui.Label(string.Empty, 15, true);
            title.SetBinding(Label.TextProperty, nameof(TodayTaskItem.Title));
            var meta = Ui.Secondary(string.Empty, 11);
            meta.SetBinding(Label.TextProperty, nameof(TodayTaskItem.Meta));
            var ai = Ui.Secondary(text["ZistaraSuggestion"], 10);
            ai.SetBinding(IsVisibleProperty, nameof(TodayTaskItem.IsAiSuggested));
            var complete = Ui.Primary(text["DoneForToday"]);
            complete.HeightRequest = 40;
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
            grid.Add(new VerticalStackLayout { Spacing = 3, Children = { title, meta, ai } }, 0, 0);
            grid.Add(complete, 1, 0);
            return Ui.Card(grid);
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
            Spacing = 9,
            Children =
            {
                Ui.Label(text["ImportantTasksToday"], 20, true),
                Ui.Secondary(text["ImportantTasksTodayHint"], 12),
                taskStack,
                noTasks,
                suggest,
                priorityStatus
            }
        });

        var todaySummary = Ui.Secondary(string.Empty, 13);
        todaySummary.SetBinding(Label.TextProperty, nameof(DashboardViewModel.TodaySummary));
        todaySummary.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.HasTodaySummary));
        var buildSummary = Ui.Outline(text["BuildTodaySummary"]);
        buildSummary.Command = vm.BuildTodaySummaryCommand;
        var summaryCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Label(text["SimpleTodaySummary"], 18, true),
                Ui.Secondary(text["SimpleTodaySummaryHint"], 11),
                todaySummary,
                buildSummary
            }
        });

        var captureEditor = Ui.Editor(text["QuickCapturePrompt"], nameof(DashboardViewModel.QuickCaptureText));
        captureEditor.MinimumHeightRequest = 96;
        captureEditor.MaximumHeightRequest = 180;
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
                new ColumnDefinition { Width = GridLength.Star }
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
            Spacing = 9,
            Children =
            {
                Ui.Label(text["TellAnythingOnMind"], 21, true),
                Ui.Secondary(text["QuickCaptureNoFields"], 12),
                captureEditor,
                captureActions,
                captureStatus,
                voiceStatus
            }
        });

        var suggestionType = Ui.Label(string.Empty, 15, true);
        suggestionType.SetBinding(
            Label.TextProperty,
            new Binding(nameof(DashboardViewModel.SuggestionTypeText), stringFormat: $"{text["ZistaraThinksThisIs"]}: {{0}}"));
        var suggestionTitle = Ui.Label(string.Empty, 16, true);
        suggestionTitle.SetBinding(Label.TextProperty, "PendingSuggestion.Title");
        var suggestionDescription = Ui.Secondary(string.Empty, 12);
        suggestionDescription.SetBinding(Label.TextProperty, "PendingSuggestion.Description");
        var accept = Ui.Primary(text["AcceptSuggestion"]);
        accept.Command = vm.AcceptSuggestionCommand;
        var change = Ui.Outline(text["ChangeSuggestion"]);
        change.Clicked += async (_, _) => await ChangeSuggestionAsync(text);
        var ignore = Ui.Small(text["IgnoreSuggestion"]);
        ignore.Command = vm.IgnoreSuggestionCommand;
        var suggestionActions = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            Children = { accept, change, ignore }
        };
        foreach (var button in suggestionActions.Children.OfType<Button>())
        {
            button.Margin = new Thickness(0, 0, 7, 7);
        }
        var suggestionCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 7,
            Children =
            {
                suggestionType,
                suggestionTitle,
                suggestionDescription,
                suggestionActions
            }
        });
        suggestionCard.SetBinding(IsVisibleProperty, nameof(DashboardViewModel.HasPendingSuggestion));
        var suggestionStatus = Ui.Secondary(string.Empty, 12);
        suggestionStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.SuggestionStatus));

        var ask = Ui.Primary(text["AskZistara"]);
        ask.Clicked += (_, _) => Navigate(AppRoutes.AskZistara);

        _tree = new MiniGrowthTreeView();
        _tree.SetBinding(MiniGrowthTreeView.ProgressProperty, nameof(DashboardViewModel.TreeProgress));
        var treeStatus = Ui.Secondary(string.Empty, 12);
        treeStatus.HorizontalTextAlignment = TextAlignment.Center;
        treeStatus.SetBinding(Label.TextProperty, nameof(DashboardViewModel.TreeStatus));
        var treeCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                Ui.Label(text["YourGrowthTree"], 18, true),
                _tree,
                treeStatus,
                Ui.Secondary(text["TreeNeverPunishes"], 11)
            }
        });

        var secondaryActions = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.Start,
            Children =
            {
                Action(text["Tasks"], AppRoutes.Tasks),
                Action(text["Goals"], AppRoutes.Goals),
                Action(text["Habits"], AppRoutes.Habits),
                Action(text["Memory"], AppRoutes.Memory),
                Action(text["LifeGraph"], AppRoutes.LifeGraph),
                Action(text["Reports"], AppRoutes.Reports),
                Action(text["Settings"], AppRoutes.Settings)
            }
        };
        foreach (var button in secondaryActions.Children.OfType<Button>())
        {
            button.Margin = new Thickness(0, 0, 7, 7);
        }

        var busy = new ActivityIndicator();
        busy.SetDynamicResource(ActivityIndicator.ColorProperty, "PrimaryColor");
        busy.SetBinding(ActivityIndicator.IsRunningProperty, nameof(DashboardViewModel.IsBusy));
        busy.SetBinding(ActivityIndicator.IsVisibleProperty, nameof(DashboardViewModel.IsBusy));


        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(18, 16, 18, 30),
                Spacing = 12,
                MaximumWidthRequest = 820,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    date,
                    welcome,
                    aiStatus,
                    activateFreeAi,
                    returnCard,
                    tasksCard,
                    summaryCard,
                    captureCard,
                    suggestionCard,
                    suggestionStatus,
                    ask,
                    treeCard,
                    Ui.Label(text["OtherSections"], 18, true),
                    secondaryActions,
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

    private async Task ChangeSuggestionAsync(LocalizationService text)
    {
        if (_vm.PendingSuggestion is null)
        {
            return;
        }

        var task = text["ClassTask"];
        var goal = text["ClassGoal"];
        var note = text["ClassNote"];
        var memory = text["ClassMemory"];
        var concern = text["ClassConcern"];
        var habit = text["ClassHabit"];
        var selected = await DisplayActionSheet(
            text["ChooseSuggestionType"],
            text["Cancel"],
            null,
            task,
            goal,
            note,
            memory,
            concern,
            habit);
        var classification = selected switch
        {
            var x when x == task => BrainDumpClassification.Task,
            var x when x == goal => BrainDumpClassification.Goal,
            var x when x == memory => BrainDumpClassification.Memory,
            var x when x == concern => BrainDumpClassification.Concern,
            var x when x == habit => BrainDumpClassification.Habit,
            var x when x == note => BrainDumpClassification.Note,
            _ => (BrainDumpClassification?)null
        };
        if (classification.HasValue)
        {
            await _vm.AcceptSuggestionAsCommand.ExecuteAsync(classification.Value);
        }
    }

    private async void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DashboardViewModel.TreePulseToken))
        {
            await _tree.CelebrateAsync();
        }
    }

    private static Button Action(string title, string route)
    {
        var button = Ui.Small(title);
        button.Clicked += (_, _) => Navigate(route);
        return button;
    }

    private static void Navigate(string route)
    {
        if (Shell.Current is AppShell shell)
        {
            shell.NavigateTo(route);
        }
    }
}
