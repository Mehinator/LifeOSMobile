using LifeOS.Mobile.Services;
using LifeOS.Mobile.ViewModels;

namespace LifeOS.Mobile.Pages;

public sealed class ReportsPage : ContentPage
{
    private readonly ReportsViewModel _vm;
    public ReportsPage(ReportsViewModel vm,LocalizationService t)
    {
        _vm=vm;BindingContext=vm;Title=t["Reports"];Ui.StylePage(this,t);
        Label Bound(string property,double size=18){var x=Ui.Label("--",size,true);x.SetBinding(Label.TextProperty,property);return x;}
        var generate=Ui.Primary(t["GenerateReview"]);generate.Command=vm.GenerateReviewCommand;
        var observations=Ui.Label(string.Empty);observations.SetBinding(Label.TextProperty,"Observations");var recommendations=Ui.Label(string.Empty);recommendations.SetBinding(Label.TextProperty,"Recommendations");
        var reviewSource=Ui.Secondary(string.Empty,11);reviewSource.SetBinding(Label.TextProperty,"ReviewSource");
        var scoreGrid=new Grid{ColumnDefinitions={new ColumnDefinition{Width=GridLength.Star},new ColumnDefinition{Width=GridLength.Star}},RowDefinitions={new RowDefinition{Height=GridLength.Auto},new RowDefinition{Height=GridLength.Auto}}};
        scoreGrid.Add(Ui.Card(new VerticalStackLayout{Children={Ui.Secondary(t["Career"]),Bound("CareerScore")}}),0,0);scoreGrid.Add(Ui.Card(new VerticalStackLayout{Children={Ui.Secondary(t["Health"]),Bound("HealthScore")}}),1,0);scoreGrid.Add(Ui.Card(new VerticalStackLayout{Children={Ui.Secondary(t["Learning"]),Bound("LearningScore")}}),0,1);scoreGrid.Add(Ui.Card(new VerticalStackLayout{Children={Ui.Secondary(t["PersonalDevelopment"]),Bound("PersonalScore")}}),1,1);
        var weeklyMetrics=new Grid
        {
            ColumnSpacing=8,
            ColumnDefinitions=
            {
                new ColumnDefinition{Width=GridLength.Star},
                new ColumnDefinition{Width=GridLength.Star},
                new ColumnDefinition{Width=GridLength.Star}
            }
        };
        weeklyMetrics.Add(new VerticalStackLayout{Children={Ui.Secondary(t["CompletedTasks"]),Bound("CompletedTasks")}},0,0);
        weeklyMetrics.Add(new VerticalStackLayout{Children={Ui.Secondary(t["MissedActivities"]),Bound("MissedActivities")}},1,0);
        weeklyMetrics.Add(new VerticalStackLayout{Children={Ui.Secondary(t["Consistency"]),Bound("HabitConsistency")}},2,0);
        Content=new ScrollView{Content=new VerticalStackLayout{Padding=18,Spacing=12,Children={Ui.Label(t["LifeBalance"],24,true),Ui.Card(new VerticalStackLayout{Children={Ui.Secondary(t["LifeBalance"]),Bound("OverallScore",34)}}),scoreGrid,Ui.Label(t["WeeklyReview"],24,true),generate,reviewSource,Ui.Card(weeklyMetrics),Ui.Label(t["GoalProgress"],18,true),Ui.Card(Bound("GoalProgressSummary",14)),Ui.Label(t["Observations"],18,true),Ui.Card(observations),Ui.Label(t["Recommendations"],18,true),Ui.Card(recommendations),Ui.ErrorLabel()}}};
    }
    protected override async void OnAppearing(){base.OnAppearing();await _vm.LoadCommand.ExecuteAsync(null);}
}
