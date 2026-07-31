using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.Pages;

public sealed class AboutPage : ContentPage
{
    public AboutPage(LocalizationService text)
    {
        Title = text["About"];
        Ui.StylePage(this, text);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(28),
                Spacing = 14,
                MaximumWidthRequest = 720,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    Ui.Label("Zistara", 38, true),
                    Ui.Label(text["BrandTagline"], 18, true),
                    Ui.Secondary(text["AboutDescription"], 14),
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing = 6,
                        Children =
                        {
                            Ui.Label(text["CreatedBy"], 13, true),
                            Ui.Label("Mehran Farashahi — مهران فراشاهی", 19, true),
                            Ui.Secondary("Founder & Product Vision", 12),
                            Ui.Secondary("Copyright © 2026 Mehran Farashahi", 11)
                        }
                    }),
                    Ui.Card(new VerticalStackLayout
                    {
                        Spacing = 7,
                        Children =
                        {
                            Ui.Label(text["TrustPrinciples"], 17, true),
                            Ui.Secondary(text["TrustPrincipleFacts"], 13),
                            Ui.Secondary(text["TrustPrincipleTime"], 13),
                            Ui.Secondary(text["TrustPrincipleOwnership"], 13)
                        }
                    }),
                    Ui.Secondary("Zistara Alpha 1 • Context & Coach Foundation", 11)
                }
            }
        };
    }
}
