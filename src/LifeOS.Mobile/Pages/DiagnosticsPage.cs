using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;
using Microsoft.Maui.Layouts;

namespace LifeOS.Mobile.Pages;

public sealed class DiagnosticsPage : ContentPage
{
    private readonly DiagnosticsViewModel _vm;

    public DiagnosticsPage(DiagnosticsViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["Diagnostics"];
        Ui.StylePage(this, text);

        var enabled = new Switch();
        enabled.SetBinding(
            Switch.IsToggledProperty,
            nameof(DiagnosticsViewModel.LoggingEnabled),
            BindingMode.TwoWay);

        var summary = Ui.Secondary(string.Empty, 12);
        summary.SetBinding(Label.TextProperty, nameof(DiagnosticsViewModel.Summary));

        var refresh = Ui.Outline(text["Refresh"]);
        refresh.Command = vm.RefreshCommand;
        var copy = Ui.Primary(text["CopyDiagnostics"]);
        copy.Command = vm.CopyCommand;
        var clear = Ui.Small(text["ClearDiagnostics"]);
        clear.Command = vm.ClearCommand;

        var actions = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.Start,
            AlignItems = FlexAlignItems.Center
        };
        foreach (var button in new[] { copy, refresh, clear })
        {
            button.Margin = new Thickness(0, 0, 8, 8);
            actions.Children.Add(button);
        }

        var log = new Editor
        {
            IsReadOnly = true,
            AutoSize = EditorAutoSizeOption.Disabled,
            MinimumHeightRequest = 420,
            FontFamily = "Consolas",
            FontSize = 11,
            FlowDirection = FlowDirection.LeftToRight,
            HorizontalTextAlignment = TextAlignment.Start,
            VerticalOptions = LayoutOptions.Fill
        };
        log.SetDynamicResource(Editor.TextColorProperty, "TextPrimary");
        log.SetDynamicResource(Editor.BackgroundColorProperty, "CardBackground");
        log.SetBinding(Editor.TextProperty, nameof(DiagnosticsViewModel.LogText));


        var databasePath = Ui.Secondary(string.Empty, 11);
        databasePath.FlowDirection = FlowDirection.LeftToRight;
        databasePath.SetBinding(Label.TextProperty, nameof(DiagnosticsViewModel.DatabasePath));
        var databaseSummary = Ui.Secondary(string.Empty, 11);
        databaseSummary.FlowDirection = FlowDirection.LeftToRight;
        databaseSummary.SetBinding(Label.TextProperty, nameof(DiagnosticsViewModel.DatabaseSummary));
        var copyDatabasePath = Ui.Outline(text["CopyDatabasePath"]);
        copyDatabasePath.Command = vm.CopyDatabasePathCommand;
        var backupDatabase = Ui.Primary(text["BackupDatabase"]);
        backupDatabase.Command = vm.BackupDatabaseCommand;
        var databaseActions = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.Start
        };
        foreach (var button in new[] { backupDatabase, copyDatabasePath })
        {
            button.Margin = new Thickness(0, 0, 8, 8);
            databaseActions.Children.Add(button);
        }

        var actionStatus = Ui.Secondary(string.Empty, 12);
        actionStatus.SetBinding(Label.TextProperty, nameof(DiagnosticsViewModel.ActionStatus));

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(20, 16, 20, 30),
                Spacing = 14,
                MaximumWidthRequest = 1050,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing = 10,
                        Children =
                        {
                            Ui.SettingRow(text["EnableDiagnostics"], enabled),
                            Ui.Secondary(text["DiagnosticsPrivacyNotice"], 12),
                            summary
                        }
                    }),
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing = 8,
                        Children =
                        {
                            Ui.Label(text["DatabaseInspector"], 18, true),
                            databasePath,
                            databaseActions,
                            databaseSummary
                        }
                    }),
                    actions,
                    log,
                    actionStatus,
                    Ui.ErrorLabel()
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
