using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class SettingsPage : ContentPage
{
    public SettingsPage(SettingsViewModel vm,LocalizationService t)
    {
        BindingContext=vm;
        Title=t["Settings"];
        Ui.StylePage(this,t);

        var language=new Switch();
        language.SetBinding(Switch.IsToggledProperty,"UsePersian",BindingMode.TwoWay);
        var apply=Ui.Primary(t["Save"]);
        apply.Command=vm.ApplyLanguageCommand;

        var dark=new Switch();
        dark.SetBinding(Switch.IsToggledProperty,"DarkTheme",BindingMode.TwoWay);
        var consent=new Switch();
        consent.SetBinding(Switch.IsToggledProperty,"AiConsent",BindingMode.TwoWay);

        Content=new ScrollView
        {
            Content=new VerticalStackLayout
            {
                Padding=18,
                Spacing=14,
                Children=
                {
                    Ui.Label(t["Settings"],28,true),
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing=12,
                        Children={SettingRow($"{t["Language"]}: {t["Persian"]}",language),apply}
                    }),
                    Ui.Card(SettingRow(t["DarkTheme"],dark)),
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing=8,
                        Children={SettingRow(t["AiConsent"],consent),Ui.Secondary(t["PrivacyNote"])}
                    })
                }
            }
        };
    }

    private static Grid SettingRow(string label,View control)
    {
        var grid=new Grid
        {
            ColumnSpacing=12,
            ColumnDefinitions=
            {
                new ColumnDefinition{Width=GridLength.Star},
                new ColumnDefinition{Width=GridLength.Auto}
            }
        };
        grid.Add(Ui.Label(label),0,0);
        grid.Add(control,1,0);
        return grid;
    }
}
