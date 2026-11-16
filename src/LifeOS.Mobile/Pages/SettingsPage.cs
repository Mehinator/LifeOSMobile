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
        var apply = Ui.Outline(text["ApplyLanguage"]);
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

        var taskReminders = new Switch();
        taskReminders.SetBinding(
            Switch.IsToggledProperty,
            nameof(SettingsViewModel.TaskRemindersEnabled),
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
        var saveProfile = Ui.Primary(text["SaveProfile"]);
        saveProfile.Command = vm.SaveProfileCommand;
        var profileStatus = Ui.Secondary(string.Empty, 12);
        profileStatus.SetBinding(Label.TextProperty, nameof(SettingsViewModel.ProfileStatus));

        var aiCenter = Ui.Outline(text["PersonalAiConnection"]);
        aiCenter.Clicked += (_, _) => Navigate(AppRoutes.AiProviders);
        var diagnostics = Ui.Outline(text["ViewDiagnostics"]);
        diagnostics.Clicked += (_, _) => Navigate(AppRoutes.Diagnostics);
        var about = Ui.Outline(text["About"]);
        about.Clicked += (_, _) => Navigate(AppRoutes.About);

        // Grouped by what the user is trying to change. One green button at most (apply language).
        saveProfile = Ui.Outline(text["SaveProfile"]);
        saveProfile.Command = vm.SaveProfileCommand;
        profileStatus.SetBinding(IsVisibleProperty,
            new Binding(nameof(SettingsViewModel.ProfileStatus), converter: new NonEmptyStringConverter()));

        Content = Ui.Column(
            Ui.SectionTitle(text["SettingsGroupLook"]),
            Ui.Card(new VerticalStackLayout
            {
                Spacing = 12,
                Children =
                {
                    Ui.SettingRow(text["DarkTheme"], dark),
                    Ui.Hairline(),
                    Ui.SettingRow($"{text["Language"]}: {text["Persian"]}", language),
                    apply
                }
            }),
            Ui.SectionTitle(text["SettingsGroupDay"]),
            Ui.Card(new VerticalStackLayout
            {
                Spacing = 10,
                Children =
                {
                    Ui.SettingRow(text["TaskReminders"], taskReminders),
                    Ui.Secondary(text["ReminderSettingsNote"], 12),
                    Ui.Hairline(),
                    Ui.SettingRow(text["UseDailyCapacityLimit"], useCapacityLimit),
                    capacity,
                    Ui.Secondary(text["DailyCapacityOptionalNote"], 12),
                    Ui.Hairline(),
                    Ui.SettingRow(text["UseDeviceTimeZone"], useDeviceTimeZone),
                    timeZone
                }
            }),
            Ui.SectionTitle(text["SettingsGroupAi"]),
            Ui.Card(new VerticalStackLayout
            {
                Spacing = 10,
                Children =
                {
                    Ui.SettingRow(text["AiConsent"], consent),
                    Ui.Secondary(text["PrivacyNote"], 12),
                    aiCenter
                }
            }),
            Ui.SectionTitle(text["UserProfile"]),
            Ui.Card(new VerticalStackLayout
            {
                Spacing = 10,
                Children = { profileName, saveProfile, profileStatus }
            }),
            Ui.SectionTitle(text["SettingsGroupOther"]),
            Ui.Card(Ui.MoreOptions(text,
                Ui.SettingRow(text["GrowthHaptics"], growthHaptics),
                Ui.SettingRow(text["GrowthSound"], growthSound),
                Ui.Hairline(),
                Ui.SettingRow(text["EnableDiagnostics"], diagnosticLogging),
                Ui.Secondary(text["DiagnosticsPrivacyNotice"], 12),
                diagnostics,
                about)));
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
