using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;
using Microsoft.Maui.Layouts;

namespace LifeOS.Mobile.Pages;

public sealed class AiProviderCenterPage : ContentPage
{
    private readonly AiProviderCenterViewModel _vm;

    public AiProviderCenterPage(
        AiProviderCenterViewModel vm,
        LocalizationService text)
    {
        _vm = vm;
        BindingContext = vm;
        Title = text["PersonalAiConnection"];
        Ui.StylePage(this, text);

        var provider = new Picker
        {
            Title = text["Provider"],
            ItemsSource = vm.ProviderNames.ToList()
        };
        provider.SetDynamicResource(Picker.TextColorProperty, "TextPrimary");
        provider.SetBinding(
            Picker.SelectedIndexProperty,
            nameof(AiProviderCenterViewModel.SelectedProviderIndex),
            BindingMode.TwoWay);

        var enabled = new Switch();
        enabled.SetBinding(
            Switch.IsToggledProperty,
            nameof(AiProviderCenterViewModel.IsEnabled),
            BindingMode.TwoWay);

        var displayName = Ui.Entry(text["DisplayName"], nameof(AiProviderCenterViewModel.DisplayName));
        var baseUrl = Ui.Entry(text["BaseUrl"], nameof(AiProviderCenterViewModel.BaseUrl));
        baseUrl.SetBinding(IsVisibleProperty, nameof(AiProviderCenterViewModel.RequiresBaseUrl));
        var model = Ui.Entry(text["Model"], nameof(AiProviderCenterViewModel.Model));

        var apiKey = new Entry
        {
            Placeholder = text["ApiKeyReplacementHint"],
            IsPassword = true,
            ClearButtonVisibility = ClearButtonVisibility.WhileEditing
        };
        apiKey.SetDynamicResource(Entry.TextColorProperty, "TextPrimary");
        apiKey.SetDynamicResource(Entry.PlaceholderColorProperty, "TextSecondary");
        apiKey.SetBinding(Entry.TextProperty, nameof(AiProviderCenterViewModel.ApiKey), BindingMode.TwoWay);
        apiKey.SetBinding(IsVisibleProperty, nameof(AiProviderCenterViewModel.RequiresApiKey));

        var apiKeyStatus = Ui.Secondary(string.Empty, 11);
        apiKeyStatus.SetBinding(Label.TextProperty, nameof(AiProviderCenterViewModel.ApiKeyStatus));
        apiKeyStatus.SetBinding(IsVisibleProperty, nameof(AiProviderCenterViewModel.RequiresApiKey));

        var statusDot = Ui.Label("●", 18, true);
        statusDot.TextColor = Color.FromArgb("#F59E0B");
        statusDot.Triggers.Add(new DataTrigger(typeof(Label))
        {
            Binding = new Binding(nameof(AiProviderCenterViewModel.ConnectionSucceeded)),
            Value = true,
            Setters = { new Setter { Property = Label.TextColorProperty, Value = Color.FromArgb("#00B894") } }
        });

        var status = Ui.Label(string.Empty, 13, true);
        status.SetBinding(Label.TextProperty, nameof(AiProviderCenterViewModel.ConnectionStatus));
        var failureCode = Ui.Secondary(string.Empty, 11);
        failureCode.SetBinding(
            Label.TextProperty,
            new Binding(nameof(AiProviderCenterViewModel.ConnectionFailureCode), stringFormat: $"{text["FailureCode"]}: {{0}}"));
        failureCode.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(AiProviderCenterViewModel.ConnectionFailureCode), converter: new NonEmptyStringConverter()));

        var save = Ui.Primary(text["Save"]);
        save.Command = vm.SaveCommand;
        var test = Ui.Outline(text["TestConnection"]);
        test.Command = vm.TestCommand;
        var remove = Ui.Small(text["RemoveApiKey"]);
        remove.Command = vm.RemoveKeyCommand;
        remove.SetBinding(IsVisibleProperty, nameof(AiProviderCenterViewModel.CanRemoveKey));
        var useFree = Ui.Outline(text["ReturnToFreeAi"]);
        useFree.Command = vm.UseFreeAiCommand;
        useFree.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(AiProviderCenterViewModel.IsFreeMode), converter: new InverseBoolConverter()));

        foreach (var button in new[] { save, test, remove, useFree })
        {
            button.SetBinding(
                IsEnabledProperty,
                new Binding(nameof(AiProviderCenterViewModel.IsBusy), converter: new InverseBoolConverter()));
        }

        var actions = new FlexLayout
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.Start,
            AlignItems = FlexAlignItems.Center
        };
        foreach (var button in new[] { save, test, remove, useFree })
        {
            button.Margin = new Thickness(0, 0, 8, 8);
            actions.Children.Add(button);
        }

        var busy = new ActivityIndicator();
        busy.SetDynamicResource(ActivityIndicator.ColorProperty, "PrimaryColor");
        busy.SetBinding(ActivityIndicator.IsRunningProperty, nameof(AiProviderCenterViewModel.IsBusy));
        busy.SetBinding(ActivityIndicator.IsVisibleProperty, nameof(AiProviderCenterViewModel.IsBusy));

        var statusContent = new Grid
        {
            ColumnSpacing = 10,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        statusContent.Add(statusDot, 0, 0);
        statusContent.Add(new VerticalStackLayout
        {
            Spacing = 3,
            Children = { status, failureCode }
        }, 1, 0);
        statusContent.Add(busy, 2, 0);
        var connectionCard = Ui.StatusCard(statusContent);

        var baseUrlField = Ui.Field(text["BaseUrl"], baseUrl);
        baseUrlField.SetBinding(IsVisibleProperty, nameof(AiProviderCenterViewModel.RequiresBaseUrl));
        var apiKeyField = Ui.Field(text["ApiKey"], apiKey, text["ApiKeyFieldHint"]);
        apiKeyField.SetBinding(IsVisibleProperty, nameof(AiProviderCenterViewModel.RequiresApiKey));

        var personalForm = Ui.Card(new VerticalStackLayout
        {
            Spacing = 14,
            Children =
            {
                Ui.Label(text["PersonalAiConnection"], 19, true),
                Ui.Secondary(text["PersonalAiOptional"], 12),
                Ui.Field(text["Provider"], provider),
                Ui.SettingRow(text["Enabled"], enabled),
                Ui.Field(text["DisplayName"], displayName),
                baseUrlField,
                Ui.Field(text["Model"], model),
                apiKeyField,
                apiKeyStatus,
                actions,
                Ui.Secondary(text["SecureStorageNotice"], 12),
                Ui.ErrorLabel()
            }
        });
        personalForm.SetBinding(IsVisibleProperty, nameof(AiProviderCenterViewModel.IsPersonalMode));

        var freeStatus = Ui.Label(string.Empty, 14, true);
        freeStatus.SetBinding(Label.TextProperty, nameof(AiProviderCenterViewModel.FreeAiStatus));
        var freeQuota = Ui.Secondary(string.Empty, 12);
        freeQuota.SetBinding(Label.TextProperty, nameof(AiProviderCenterViewModel.FreeAiQuotaText));
        var testFree = Ui.Outline(text["TestConnection"]);
        testFree.Command = vm.TestCommand;
        var usePersonal = Ui.Outline(text["UseMyOwnApi"]);
        usePersonal.Command = vm.UsePersonalAiCommand;
        var freeCard = Ui.Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                Ui.Label(text["FreeAiTitle"], 20, true),
                Ui.Secondary(text["FreeAiDescription"], 13),
                freeStatus,
                freeQuota,
                new HorizontalStackLayout { Spacing = 8, Children = { testFree, usePersonal } },
                Ui.Secondary(text["FreeAiPrivacyNotice"], 11)
            }
        });
        freeCard.SetBinding(IsVisibleProperty, nameof(AiProviderCenterViewModel.IsFreeMode));

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(20, 16, 20, 30),
                Spacing = 14,
                MaximumWidthRequest = 920,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    Ui.Label(text["AiAccessModes"], 25, true),
                    Ui.Secondary(text["AiAccessModesDescription"], 13),
                    connectionCard,
                    freeCard,
                    personalForm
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
