using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class SettingsPage : ContentPage
{
    private readonly SettingsViewModel _vm;

    public SettingsPage(SettingsViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["Settings"];
        Ui.StylePage(this, text);

        var language = new Switch();
        language.SetBinding(Switch.IsToggledProperty, nameof(SettingsViewModel.UsePersian), BindingMode.TwoWay);
        var apply = Ui.Primary(text["Save"]);
        apply.Command = vm.ApplyLanguageCommand;

        var dark = new Switch();
        dark.SetBinding(Switch.IsToggledProperty, nameof(SettingsViewModel.DarkTheme), BindingMode.TwoWay);
        var consent = new Switch();
        consent.SetBinding(Switch.IsToggledProperty, nameof(SettingsViewModel.AiConsent), BindingMode.TwoWay);
        var diagnosticLogging = new Switch();
        diagnosticLogging.SetBinding(
            Switch.IsToggledProperty,
            nameof(SettingsViewModel.DiagnosticLoggingEnabled),
            BindingMode.TwoWay);
        var growthHaptics = new Switch();
        growthHaptics.SetBinding(
            Switch.IsToggledProperty,
            nameof(SettingsViewModel.GrowthHapticsEnabled),
            BindingMode.TwoWay);
        var growthSound = new Switch();
        growthSound.SetBinding(
            Switch.IsToggledProperty,
            nameof(SettingsViewModel.GrowthSoundEnabled),
            BindingMode.TwoWay);

        var useCapacityLimit = new Switch();
        useCapacityLimit.SetBinding(Switch.IsToggledProperty, nameof(SettingsViewModel.UseDailyCapacityLimit), BindingMode.TwoWay);

        var capacity = new Entry
        {
            Keyboard = Keyboard.Numeric,
            HorizontalTextAlignment = TextAlignment.Center,
            WidthRequest = 110
        };
        capacity.SetDynamicResource(Entry.TextColorProperty, "TextPrimary");
        capacity.SetBinding(Entry.TextProperty, nameof(SettingsViewModel.DailyAvailableMinutes), BindingMode.TwoWay);
        capacity.SetBinding(IsVisibleProperty, nameof(SettingsViewModel.UseDailyCapacityLimit));

        var useDeviceTimeZone = new Switch();
        useDeviceTimeZone.SetBinding(
            Switch.IsToggledProperty,
            nameof(SettingsViewModel.UseDeviceTimeZone),
            BindingMode.TwoWay);

        var timeZone = new Picker
        {
            Title = text["TimeZone"],
            ItemDisplayBinding = new Binding(nameof(TimeZoneChoice.DisplayName))
        };
        timeZone.SetDynamicResource(Picker.TextColorProperty, "TextPrimary");
        timeZone.SetBinding(Picker.ItemsSourceProperty, nameof(SettingsViewModel.TimeZones));
        timeZone.SetBinding(Picker.SelectedItemProperty, nameof(SettingsViewModel.SelectedTimeZone), BindingMode.TwoWay);
        timeZone.SetBinding(
            IsEnabledProperty,
            new Binding(nameof(SettingsViewModel.UseDeviceTimeZone), converter: new InverseBoolConverter()));

        var profileName = Ui.Entry(text["DisplayName"], nameof(SettingsViewModel.DisplayName));
        var accountType = Ui.Secondary(string.Empty, 12);
        accountType.SetBinding(Label.TextProperty, nameof(SettingsViewModel.AccountTypeLabel));
        var saveProfile = Ui.Primary(text["SaveProfile"]);
        saveProfile.Command = vm.SaveProfileCommand;
        var profileStatus = Ui.Secondary(string.Empty, 12);
        profileStatus.SetBinding(Label.TextProperty, nameof(SettingsViewModel.ProfileStatus));

        var aiCenter = Ui.Outline(text["PersonalAiConnection"]);
        aiCenter.Clicked += (_, _) => Navigate(AppRoutes.AiProviders);
        var lifeWheel = Ui.Outline(text["EditLifeWheel"]);
        lifeWheel.Clicked += (_, _) => Navigate(AppRoutes.LifeWheel);
        var diagnostics = Ui.Outline(text["ViewDiagnostics"]);
        diagnostics.Clicked += (_, _) => Navigate(AppRoutes.Diagnostics);
        var help = Ui.Outline(text["HelpAndGuide"]);
        help.Clicked += (_, _) => Navigate(AppRoutes.Help);
        var about = Ui.Outline(text["About"]);
        about.Clicked += (_, _) => Navigate(AppRoutes.About);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(20, 16, 20, 30),
                Spacing = 14,
                MaximumWidthRequest = 900,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing = 10,
                        Children =
                        {
                            Ui.Label(text["UserProfile"], 18, true),
                            profileName,
                            Ui.SettingRow(text["AccountType"], accountType),
                            Ui.Secondary(text["PersonalAccountOnlyNote"], 11),
                            saveProfile,
                            profileStatus
                        }
                    }),
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing = 12,
                        Children =
                        {
                            Ui.SettingRow($"{text["Language"]}: {text["Persian"]}", language),
                            apply
                        }
                    }),
                    Ui.Card(Ui.SettingRow(text["DarkTheme"], dark)),
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing = 8,
                        Children =
                        {
                            Ui.SettingRow(text["UseDailyCapacityLimit"], useCapacityLimit),
                            capacity,
                            Ui.Secondary(text["DailyCapacityOptionalNote"], 12)
                        }
                    }),
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing = 9,
                        Children =
                        {
                            Ui.SettingRow(text["UseDeviceTimeZone"], useDeviceTimeZone),
                            timeZone,
                            Ui.Secondary(text["TimeAuthorityNote"], 12)
                        }
                    }),
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing = 8,
                        Children =
                        {
                            Ui.SettingRow(text["AiConsent"], consent),
                            Ui.Secondary(text["PrivacyNote"]),
                            aiCenter
                        }
                    }),
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing = 8,
                        Children =
                        {
                            Ui.Label(text["GrowthFeedbackSettings"], 17, true),
                            Ui.SettingRow(text["GrowthHaptics"], growthHaptics),
                            Ui.SettingRow(text["GrowthSound"], growthSound),
                            Ui.Secondary(text["GrowthFeedbackGentleNote"], 11)
                        }
                    }),
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing = 8,
                        Children =
                        {
                            Ui.SettingRow(text["EnableDiagnostics"], diagnosticLogging),
                            Ui.Secondary(text["DiagnosticsPrivacyNotice"], 12),
                            diagnostics
                        }
                    }),
                    lifeWheel,
                    help,
                    about
                }
            }
        };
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
}
