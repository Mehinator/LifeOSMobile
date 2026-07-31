using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class AiProviderCenterPage : ContentPage
{
    private readonly AiProviderCenterViewModel _vm;

    public AiProviderCenterPage(AiProviderCenterViewModel vm, LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["AiProviderCenter"];
        Ui.StylePage(this, text);

        var provider = new Picker
        {
            Title = text["Provider"],
            ItemsSource = vm.ProviderNames.ToList()
        };
        provider.SetDynamicResource(Picker.TextColorProperty, "TextPrimary");
        provider.SetBinding(Picker.SelectedIndexProperty, nameof(AiProviderCenterViewModel.SelectedProviderIndex), BindingMode.TwoWay);

        var enabled = new Switch();
        enabled.SetBinding(Switch.IsToggledProperty, nameof(AiProviderCenterViewModel.IsEnabled), BindingMode.TwoWay);

        var displayName = Ui.Entry(text["DisplayName"], nameof(AiProviderCenterViewModel.DisplayName));
        var baseUrl = Ui.Entry(text["BaseUrl"], nameof(AiProviderCenterViewModel.BaseUrl));
        baseUrl.SetBinding(IsVisibleProperty, nameof(AiProviderCenterViewModel.RequiresBaseUrl));
        var model = Ui.Entry(text["Model"], nameof(AiProviderCenterViewModel.Model));

        var apiKey = new Entry
        {
            Placeholder = text["ApiKey"],
            IsPassword = true,
            ClearButtonVisibility = ClearButtonVisibility.WhileEditing
        };
        apiKey.SetDynamicResource(Entry.TextColorProperty, "TextPrimary");
        apiKey.SetDynamicResource(Entry.PlaceholderColorProperty, "TextSecondary");
        apiKey.SetBinding(Entry.TextProperty, nameof(AiProviderCenterViewModel.ApiKey), BindingMode.TwoWay);
        apiKey.SetBinding(IsVisibleProperty, nameof(AiProviderCenterViewModel.RequiresApiKey));

        var save = Ui.Primary(text["Save"]);
        save.Command = vm.SaveCommand;
        var test = Ui.Outline(text["TestConnection"]);
        test.Command = vm.TestCommand;
        var remove = Ui.Small(text["RemoveApiKey"]);
        remove.Command = vm.RemoveKeyCommand;
        remove.SetBinding(IsVisibleProperty, nameof(AiProviderCenterViewModel.RequiresApiKey));

        var status = Ui.Secondary(string.Empty, 13);
        status.SetBinding(Label.TextProperty, nameof(AiProviderCenterViewModel.ConnectionStatus));

        var content = new VerticalStackLayout
        {
            Padding = new Thickness(22, 18, 22, 30),
            Spacing = 14,
            MaximumWidthRequest = 850,
            HorizontalOptions = LayoutOptions.Center,
            Children =
            {
                Ui.Label(text["AiProviderCenter"], 27, true),
                Ui.Secondary(text["ByokDescription"], 13),
                Ui.Card(new VerticalStackLayout
                {
                    Spacing = 10,
                    Children =
                    {
                        provider,
                        Ui.SettingRow(text["Enabled"], enabled),
                        displayName,
                        baseUrl,
                        model,
                        apiKey,
                        new HorizontalStackLayout { Spacing = 8, Children = { save, test, remove } },
                        status,
                        Ui.Secondary(text["SecureStorageNotice"], 12),
                        Ui.ErrorLabel()
                    }
                })
            }
        };

        Content = new ScrollView { Content = content };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }
}
