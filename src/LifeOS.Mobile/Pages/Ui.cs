using System.Globalization;
using LifeOS.Domain.Enums;
using LifeOS.Mobile.Services;
using Microsoft.Maui.Controls.Shapes;
using MauiEditor = Microsoft.Maui.Controls.Editor;
using MauiEntry = Microsoft.Maui.Controls.Entry;
using MauiLabel = Microsoft.Maui.Controls.Label;
using MauiPicker = Microsoft.Maui.Controls.Picker;

namespace LifeOS.Mobile.Pages;

internal static class Ui
{
    public static MauiLabel Label(string text, double size = 14, bool bold = false)
    {
        var control = new MauiLabel
        {
            Text = text,
            FontSize = size,
            FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
            LineBreakMode = LineBreakMode.WordWrap
        };

        control.SetDynamicResource(MauiLabel.TextColorProperty, "TextPrimary");
        return control;
    }

    public static MauiLabel Secondary(string text, double size = 12)
    {
        var control = Label(text, size);
        control.SetDynamicResource(MauiLabel.TextColorProperty, "TextSecondary");
        return control;
    }

    public static Button Primary(string text)
    {
        var control = new Button
        {
            Text = text,
            CornerRadius = 14,
            HeightRequest = 48,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White
        };

        control.SetDynamicResource(Button.BackgroundColorProperty, "PrimaryColor");
        return control;
    }


    public static Button Outline(string text)
    {
        var control = new Button
        {
            Text = text,
            CornerRadius = 12,
            HeightRequest = 44,
            FontAttributes = FontAttributes.Bold,
            BackgroundColor = Colors.Transparent,
            BorderWidth = 1
        };

        control.SetDynamicResource(Button.TextColorProperty, "PrimaryColor");
        control.SetDynamicResource(Button.BorderColorProperty, "PrimaryColor");
        return control;
    }

    public static Border EmptyState(string title, string description)
    {
        var titleLabel = Label(title, 16, true);
        titleLabel.HorizontalTextAlignment = TextAlignment.Center;

        var descriptionLabel = Secondary(description, 13);
        descriptionLabel.HorizontalTextAlignment = TextAlignment.Center;

        return Card(new VerticalStackLayout
        {
            Padding = new Thickness(8, 14),
            Spacing = 6,
            Children = { titleLabel, descriptionLabel }
        });
    }

    public static Button Small(string text)
    {
        var control = new Button
        {
            Text = text,
            CornerRadius = 10,
            HeightRequest = 38,
            Padding = new Thickness(12, 4),
            FontSize = 12
        };

        control.SetDynamicResource(Button.BackgroundColorProperty, "CardBackground");
        control.SetDynamicResource(Button.TextColorProperty, "TextPrimary");
        return control;
    }

    public static Border Card(View content)
    {
        var control = new Border
        {
            Content = content,
            Padding = 16,
            Margin = new Thickness(0, 5),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 18 }
        };

        control.SetDynamicResource(Border.BackgroundColorProperty, "CardBackground");
        control.SetDynamicResource(Border.StrokeProperty, "BorderColor");
        return control;
    }

    public static MauiEntry Entry(string placeholder, string binding)
    {
        var control = new MauiEntry
        {
            Placeholder = placeholder,
            ClearButtonVisibility = ClearButtonVisibility.WhileEditing
        };

        control.SetDynamicResource(MauiEntry.TextColorProperty, "TextPrimary");
        control.SetDynamicResource(MauiEntry.PlaceholderColorProperty, "TextSecondary");
        control.SetBinding(MauiEntry.TextProperty, binding, BindingMode.TwoWay);
        return control;
    }

    public static MauiEditor Editor(string placeholder, string binding)
    {
        var control = new MauiEditor
        {
            Placeholder = placeholder,
            AutoSize = EditorAutoSizeOption.TextChanges,
            MinimumHeightRequest = 80
        };

        control.SetDynamicResource(MauiEditor.TextColorProperty, "TextPrimary");
        control.SetDynamicResource(MauiEditor.PlaceholderColorProperty, "TextSecondary");
        control.SetBinding(MauiEditor.TextProperty, binding, BindingMode.TwoWay);
        return control;
    }

    public static MauiPicker Picker(string title, IEnumerable<string> items, string binding)
    {
        var control = new MauiPicker
        {
            Title = title,
            ItemsSource = items.ToList()
        };

        control.SetDynamicResource(MauiPicker.TextColorProperty, "TextPrimary");
        control.SetBinding(MauiPicker.SelectedIndexProperty, binding, BindingMode.TwoWay);
        return control;
    }

    public static MauiLabel ErrorLabel()
    {
        var control = Label(string.Empty, 12);
        control.TextColor = Color.FromArgb("#D63031");
        control.SetBinding(MauiLabel.TextProperty, "ErrorMessage");
        return control;
    }

    public static void StylePage(Page page, LocalizationService text)
    {
        page.FlowDirection = text.FlowDirection;
        page.SetDynamicResource(VisualElement.BackgroundColorProperty, "PageBackground");
    }

    public static IReadOnlyList<string> Areas(LocalizationService text, bool includeNone = false)
    {
        var items = new List<string>();
        if (includeNone)
        {
            items.Add(text["None"]);
        }

        items.AddRange([
            text["Career"],
            text["Health"],
            text["Learning"],
            text["PersonalDevelopment"]
        ]);

        return items;
    }

    public static IReadOnlyList<string> Priorities(LocalizationService text) =>
        text.IsPersian
            ? ["کم", "متوسط", "زیاد", "فوری"]
            : ["Low", "Medium", "High", "Critical"];

    public static IReadOnlyList<string> Statuses(LocalizationService text) =>
        [text["Pending"], text["InProgress"], text["Completed"]];
}


internal sealed class InverseBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is bool current && !current;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class EnumTextConverter(LocalizationService text) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is null ? string.Empty : text[value.ToString() ?? string.Empty];

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class PlanItemTypeTextConverter(LocalizationService text) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        PlanItemType.TopPriority => text["TopPriority"],
        PlanItemType.RecommendedTask => text["RecommendedTask"],
        PlanItemType.SuggestedHabit => text["SuggestedHabit"],
        _ => string.Empty
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class BrainDumpEnumTextConverter(LocalizationService text) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        BrainDumpClassification.Task => text["ClassTask"],
        BrainDumpClassification.Goal => text["ClassGoal"],
        BrainDumpClassification.Habit => text["ClassHabit"],
        BrainDumpClassification.Note => text["ClassNote"],
        BrainDumpProcessingStatus.Pending => text["Pending"],
        BrainDumpProcessingStatus.Processed => text["Processed"],
        BrainDumpProcessingStatus.Failed => text["Failed"],
        _ => string.Empty
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class TaskActionTextConverter(LocalizationService text) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is WorkItemStatus.Completed ? text["Reopen"] : text["Complete"];

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class GoalActionTextConverter(LocalizationService text) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is GoalStatus.Completed ? text["Reopen"] : text["Complete"];

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class HabitActionTextConverter(LocalizationService text) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? text["Reopen"] : text["Complete"];

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
