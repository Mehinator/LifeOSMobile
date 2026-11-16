using System.Globalization;
using LifeOS.Domain.Enums;
using LifeOS.Mobile.Services;
using Microsoft.Maui.Controls.Shapes;
using MauiEditor = Microsoft.Maui.Controls.Editor;
using MauiEntry = Microsoft.Maui.Controls.Entry;
using MauiLabel = Microsoft.Maui.Controls.Label;
using MauiPicker = Microsoft.Maui.Controls.Picker;

namespace LifeOS.Mobile.Pages;

/// <summary>
/// The small design system of the app. Pages build their UI only from these pieces, so spacing, type and color stay
/// consistent: one green accent for the main action, quiet buttons for everything else, hairlines for structure.
/// </summary>
internal static class Ui
{
    /// <summary>Widest a content column gets on a desktop window.</summary>
    public const double ContentWidth = 720;

    public static MauiLabel Label(string text, double size = 15, bool bold = false)
    {
        var control = new MauiLabel
        {
            Text = text,
            FontSize = size,
            FontFamily = bold ? Fonts.SemiBold : Fonts.Regular,
            LineBreakMode = LineBreakMode.WordWrap
        };

        control.SetDynamicResource(MauiLabel.TextColorProperty, "TextPrimary");
        return control;
    }

    public static MauiLabel Secondary(string text, double size = 13)
    {
        var control = Label(text, size);
        control.SetDynamicResource(MauiLabel.TextColorProperty, "TextSecondary");
        return control;
    }

    /// <summary>The big title at the top of a main screen.</summary>
    public static MauiLabel PageTitle(string text)
    {
        var control = Label(text, 26);
        control.FontFamily = Fonts.Bold;
        return control;
    }

    /// <summary>A small heading above a group of rows.</summary>
    public static MauiLabel SectionTitle(string text)
    {
        var control = Secondary(text, 13);
        control.FontFamily = Fonts.SemiBold;
        control.Margin = new Thickness(4, 12, 4, 0);
        return control;
    }

    /// <summary>The one main action of a screen.</summary>
    public static Button Primary(string text)
    {
        var control = new Button
        {
            Text = text,
            CornerRadius = 12,
            HeightRequest = 46,
            FontSize = 15,
            FontFamily = Fonts.SemiBold,
            Padding = new Thickness(18, 0)
        };

        control.SetDynamicResource(Button.TextColorProperty, "OnPrimary");
        control.SetDynamicResource(Button.BackgroundColorProperty, "PrimaryColor");
        return control;
    }

    /// <summary>A secondary action that sits next to a primary one.</summary>
    public static Button Outline(string text)
    {
        var control = new Button
        {
            Text = text,
            CornerRadius = 12,
            HeightRequest = 46,
            FontSize = 15,
            FontFamily = Fonts.SemiBold,
            Padding = new Thickness(16, 0),
            BackgroundColor = Colors.Transparent,
            BorderWidth = 1
        };

        control.SetDynamicResource(Button.TextColorProperty, "TextPrimary");
        control.SetDynamicResource(Button.BorderColorProperty, "BorderLine");
        return control;
    }

    /// <summary>A small, quiet action inside a row or a card.</summary>
    public static Button Small(string text)
    {
        var control = new Button
        {
            Text = text,
            CornerRadius = 10,
            HeightRequest = 36,
            MinimumHeightRequest = 36,
            Padding = new Thickness(12, 0),
            BorderWidth = 0,
            FontSize = 13
        };

        control.SetDynamicResource(Button.BackgroundColorProperty, "SurfaceSubtle");
        control.SetDynamicResource(Button.TextColorProperty, "TextPrimary");
        return control;
    }

    /// <summary>A text-only action in the accent color, for things like "show more".</summary>
    public static Button Link(string text)
    {
        var control = new Button
        {
            Text = text,
            HeightRequest = 36,
            MinimumHeightRequest = 36,
            Padding = new Thickness(6, 0),
            BorderWidth = 0,
            FontSize = 13,
            FontFamily = Fonts.SemiBold,
            BackgroundColor = Colors.Transparent,
            HorizontalOptions = LayoutOptions.Start
        };

        control.SetDynamicResource(Button.TextColorProperty, "PrimaryColor");
        return control;
    }

    /// <summary>The round tick button at the start of a task or habit row.</summary>
    public static Button Check(bool done)
    {
        var control = new Button
        {
            Text = done ? "✓" : string.Empty,
            WidthRequest = 28,
            HeightRequest = 28,
            MinimumWidthRequest = 28,
            MinimumHeightRequest = 28,
            CornerRadius = 14,
            Padding = 0,
            FontSize = 14,
            BorderWidth = 2,
            VerticalOptions = LayoutOptions.Center
        };

        control.SetDynamicResource(Button.TextColorProperty, "OnPrimary");
        control.SetDynamicResource(Button.BorderColorProperty, done ? "PrimaryColor" : "TextSecondary");
        if (done)
        {
            control.SetDynamicResource(Button.BackgroundColorProperty, "PrimaryColor");
        }
        else
        {
            control.BackgroundColor = Colors.Transparent;
        }
        return control;
    }

    /// <summary>A 1px separator between rows.</summary>
    public static BoxView Hairline()
    {
        var line = new BoxView { HeightRequest = 1 };
        line.SetDynamicResource(BoxView.ColorProperty, "BorderLine");
        return line;
    }

    /// <summary>A tappable row that opens another screen: title, one line of explanation, and a chevron.</summary>
    public static View NavRow(string title, string description, Action open, bool rightToLeft)
    {
        var chevron = Secondary(rightToLeft ? "‹" : "›", 22);
        chevron.VerticalOptions = LayoutOptions.Center;
        var grid = new Grid
        {
            Padding = new Thickness(16, 12),
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        grid.Add(new VerticalStackLayout { Spacing = 2, Children = { Label(title, 16, true), Secondary(description, 13) } }, 0, 0);
        grid.Add(chevron, 1, 0);
        // A transparent button over the whole row makes it clickable, keyboard reachable and readable by screen readers.
        var hit = new Button { BackgroundColor = Colors.Transparent, BorderWidth = 0, CornerRadius = 0 };
        hit.Clicked += (_, _) => open();
        SemanticProperties.SetDescription(hit, title);
        AutomationProperties.SetName(hit, title);
        return new Grid { Children = { grid, hit } };
    }

    public static Border EmptyState(string title, string description)
    {
        var titleLabel = Label(title, 16, true);
        titleLabel.HorizontalTextAlignment = TextAlignment.Center;

        var descriptionLabel = Secondary(description, 13);
        descriptionLabel.HorizontalTextAlignment = TextAlignment.Center;

        var card = Card(new VerticalStackLayout
        {
            Padding = new Thickness(8, 6),
            Spacing = 6,
            Children = { titleLabel, descriptionLabel }
        });
        card.StrokeThickness = 0;
        card.SetDynamicResource(Border.BackgroundColorProperty, "SurfaceSubtle");
        return card;
    }

    public static VerticalStackLayout Field(string label, View control, string? hint = null)
    {
        var layout = new VerticalStackLayout
        {
            Spacing = 6,
            Children =
            {
                Label(label, 13, true),
                control
            }
        };

        if (!string.IsNullOrWhiteSpace(hint))
        {
            layout.Children.Add(Secondary(hint, 12));
        }

        return layout;
    }

    public static Border StatusCard(View content)
    {
        var card = Card(content);
        card.Padding = new Thickness(14, 12);
        return card;
    }

    public static Grid SettingRow(string label, View control)
    {
        var grid = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        var title = Label(label);
        title.VerticalOptions = LayoutOptions.Center;
        grid.Add(title, 0, 0);
        grid.Add(control, 1, 0);
        return grid;
    }

    public static Border Card(View content)
    {
        var control = new Border
        {
            Content = content,
            Padding = 16,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 16 }
        };

        control.SetDynamicResource(Border.BackgroundColorProperty, "CardBackground");
        control.SetDynamicResource(Border.StrokeProperty, "BorderColor");
        return control;
    }

    /// <summary>The scrolling, centered content column every screen uses.</summary>
    public static ScrollView Column(params View[] children)
    {
        var stack = new VerticalStackLayout
        {
            Padding = new Thickness(16, 20, 16, 32),
            Spacing = 12,
            MaximumWidthRequest = ContentWidth,
            HorizontalOptions = LayoutOptions.Fill
        };
        foreach (var child in children)
        {
            stack.Children.Add(child);
        }
        return new ScrollView { Content = stack };
    }

    /// <summary>Hides rarely used fields behind a "More options" link so a form starts with only what is needed.</summary>
    public static View MoreOptions(LocalizationService text, params View[] children)
    {
        var hidden = new VerticalStackLayout { Spacing = 10, IsVisible = false };
        foreach (var child in children)
        {
            hidden.Children.Add(child);
        }

        var toggle = Link(text["MoreOptions"]);
        toggle.Clicked += (_, _) =>
        {
            hidden.IsVisible = !hidden.IsVisible;
            toggle.Text = hidden.IsVisible ? text["FewerOptions"] : text["MoreOptions"];
        };
        return new VerticalStackLayout { Spacing = 6, Children = { toggle, hidden } };
    }

    /// <summary>A wide main button with an optional narrower one beside it.</summary>
    public static Grid ButtonRow(Button main, Button? side = null)
    {
        var grid = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            }
        };
        grid.Add(main, 0, 0);
        if (side is not null)
        {
            grid.Add(side, 1, 0);
        }
        return grid;
    }

    /// <summary>Reads a themed color from the app resources.</summary>
    public static Color ResourceColor(string key, Color fallback) =>
        Microsoft.Maui.Controls.Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color
            ? color
            : fallback;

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
        control.SetDynamicResource(MauiLabel.TextColorProperty, "DangerColor");
        control.SetBinding(VisualElement.IsVisibleProperty, new Binding("ErrorMessage", converter: new NonEmptyStringConverter()));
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

        items.AddRange(LifeAreaCatalog.All.Select(area => LifeAreaCatalog.Title(text, area)));

        return items;
    }

    public static IReadOnlyList<string> Priorities(LocalizationService text) =>
        text.IsPersian
            ? ["کم", "متوسط", "زیاد", "فوری"]
            : ["Low", "Medium", "High", "Critical"];

    public static IReadOnlyList<string> Statuses(LocalizationService text) =>
        [text["Pending"], text["InProgress"], text["Completed"], text["Blocked"], text["Deferred"], text["Canceled"]];

    public static IReadOnlyList<string> PreferredTimes(LocalizationService text) =>
        [text["AnyTime"], text["Morning"], text["Afternoon"], text["Evening"]];

    public static IReadOnlyList<string> EnergyLevels(LocalizationService text) =>
        [text["EnergyLow"], text["EnergyMedium"], text["EnergyHigh"]];

    public static IReadOnlyList<string> HabitDirections(LocalizationService text) =>
        [text["HabitBuild"], text["HabitMaintain"], text["HabitReduce"], text["HabitQuit"]];

    public static IReadOnlyList<string> MemoryKinds(LocalizationService text) =>
        [
            text["MemoryKindMemory"], text["Preference"], text["Constraint"], text["Decision"],
            text["Event"], text["Person"], text["Place"], text["Skill"], text["Topic"],
            text["Organization"], text["Activity"], text["Habits"], text["Game"],
            text["Goals"], text["Tasks"], text["Emotion"], text["Routine"],
            text["Role"], text["LifeArea"]
        ];

    public static IReadOnlyList<string> MemoryScopes(LocalizationService text) =>
        [text["Temporary"], text["Working"], text["LongTerm"]];

    public static IReadOnlyList<string> SensitivityLevels(LocalizationService text) =>
        [text["Normal"], text["Private"], text["Sensitive"]];

    public static IReadOnlyList<string> MemoryRelations(LocalizationService text) =>
        Enum.GetValues<MemoryRelationType>().Select(value => value switch
        {
            MemoryRelationType.Supports => text["Supports"],
            MemoryRelationType.Blocks => text["Blocks"],
            MemoryRelationType.CausedBy => text["CausedBy"],
            MemoryRelationType.PartOf => text["PartOf"],
            MemoryRelationType.PreferredFor => text["PreferredFor"],
            MemoryRelationType.OccurredAt => text["OccurredAt"],
            MemoryRelationType.WorksAt => text["WorksAt"],
            MemoryRelationType.HasRole => text["HasRole"],
            MemoryRelationType.ColleagueOf => text["ColleagueOf"],
            MemoryRelationType.Plays => text["Plays"],
            MemoryRelationType.Includes => text["Includes"],
            MemoryRelationType.Causes => text["Causes"],
            MemoryRelationType.BelongsToArea => text["BelongsToArea"],
            MemoryRelationType.PartOfRoutine => text["PartOfRoutine"],
            MemoryRelationType.Prefers => text["Prefers"],
            MemoryRelationType.Affects => text["Affects"],
            MemoryRelationType.Knows => text["Knows"],
            MemoryRelationType.ParticipatedIn => text["ParticipatedIn"],
            MemoryRelationType.HasHabit => text["HasHabit"],
            MemoryRelationType.Pursues => text["Pursues"],
            MemoryRelationType.Plans => text["Plans"],
            MemoryRelationType.LivesIn => text["LivesIn"],
            _ => text["RelatedTo"]
        }).ToArray();
}




internal sealed class NonEmptyStringConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string text && !string.IsNullOrWhiteSpace(text);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class ChatBubbleAlignmentConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? LayoutOptions.End : LayoutOptions.Start;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class ChatBubbleColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is true)
        {
            return Ui.ResourceColor("PrimaryColor", Colors.SeaGreen);
        }

        return Microsoft.Maui.Controls.Application.Current?.Resources.TryGetValue("CardBackground", out var color) == true
            ? color
            : Color.FromArgb("#1B1E2A");
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class ChatTextColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is true)
        {
            return Ui.ResourceColor("OnPrimary", Colors.White);
        }

        return Microsoft.Maui.Controls.Application.Current?.Resources.TryGetValue("TextPrimary", out var color) == true
            ? color
            : Colors.White;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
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
        PlanItemType.GoalStep => text["GoalStep"],
        PlanItemType.CoachMission => text["CoachMission"],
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
        BrainDumpClassification.Memory => text["ClassMemory"],
        BrainDumpClassification.Concern => text["ClassConcern"],
        BrainDumpProcessingStatus.Pending => text["Pending"],
        BrainDumpProcessingStatus.Suggested => text["Suggested"],
        BrainDumpProcessingStatus.Processed => text["Processed"],
        BrainDumpProcessingStatus.Ignored => text["Ignored"],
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


internal sealed class HabitPrimaryActionTextConverter(LocalizationService text) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not LifeOS.Application.Models.HabitDayStatus item)
        {
            return text["Complete"];
        }
        if (item.CompletedToday)
        {
            return text["Reopen"];
        }
        return item.Habit.IsReductionHabit ? text["HabitSuccessToday"] : text["Complete"];
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class HabitSecondaryActionTextConverter(LocalizationService text) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is LifeOS.Application.Models.HabitDayStatus item && item.Habit.IsReductionHabit
            ? text["HabitSlipToday"]
            : text["Skip"];

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class HabitDirectionTextConverter(LocalizationService text) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        HabitDirection.Maintain => text["HabitMaintain"],
        HabitDirection.Reduce => text["HabitReduce"],
        HabitDirection.Quit => text["HabitQuit"],
        _ => text["HabitBuild"]
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class LifeAreaTextConverter(LocalizationService text) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is LifeArea area ? LifeAreaCatalog.Title(text, area) : text["None"];

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class HabitResolutionTextConverter(LocalizationService text) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        ActivityResolution.Completed => text["CompletedToday"],
        ActivityResolution.Skipped => text["SkippedToday"],
        _ => text["UnknownToday"]
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class NullableConsistencyTextConverter(LocalizationService text) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is decimal number
            ? $"{text["Consistency"]}: {number:0.#}%"
            : $"{text["Consistency"]}: {text["NoResolvedDays"]}";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class TaskCheckGlyphConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is WorkItemStatus.Completed ? "✓" : string.Empty;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class TaskTextDecorationConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is WorkItemStatus.Completed ? TextDecorations.Strikethrough : TextDecorations.None;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}


internal sealed class ScheduledTimeConverter(Func<DateTimeOffset, string> format) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is DateTimeOffset utc ? format(utc) : string.Empty;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

internal sealed class IntDoubleConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int number ? (double)number : 0d;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is double number ? (int)Math.Round(number) : 0;
}
