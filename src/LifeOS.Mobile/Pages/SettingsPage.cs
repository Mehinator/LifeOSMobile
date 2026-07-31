using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class SettingsPage : ContentPage
{
    public SettingsPage(SettingsViewModel vm, LocalizationService text)
    {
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

        var capacity = new Entry
        {
            Keyboard = Keyboard.Numeric,
            HorizontalTextAlignment = TextAlignment.Center,
            WidthRequest = 110
        };
        capacity.SetDynamicResource(Entry.TextColorProperty, "TextPrimary");
        capacity.SetBinding(Entry.TextProperty, nameof(SettingsViewModel.DailyAvailableMinutes), BindingMode.TwoWay);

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

        var aiCenter = Ui.Outline(text["AiProviderCenter"]);
        aiCenter.Clicked += (_, _) => Navigate(AppRoutes.AiProviders);
        var about = Ui.Outline(text["About"]);
        about.Clicked += (_, _) => Navigate(AppRoutes.About);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 18,
                Spacing = 14,
                MaximumWidthRequest = 850,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    Ui.Label(text["Settings"], 28, true),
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
                    Ui.Card(Ui.SettingRow(text["DailyCapacity"], capacity)),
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
                    about
                }
            }
        };
    }

    private static void Navigate(string route)
    {
        if (Shell.Current is AppShell shell)
        {
            shell.NavigateTo(route);
        }
    }
}
