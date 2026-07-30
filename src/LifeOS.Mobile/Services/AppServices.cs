using System.Globalization;
using LifeOS.Application.Abstractions;
using Microsoft.Maui.Storage;
using MauiApplication = Microsoft.Maui.Controls.Application;

namespace LifeOS.Mobile.Services;

public sealed class PreferencesSettings : IUserPrivacySettings
{
    private const string AiConsentKey="settings.ai-consent";
    private const string LanguageKey="settings.language";
    private const string ThemeKey="settings.theme";
    public bool AiProcessingAllowed { get=>Preferences.Default.Get(AiConsentKey,false); set=>Preferences.Default.Set(AiConsentKey,value); }
    public string Language
    {
        get
        {
            var systemDefault = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
                .Equals("fa", StringComparison.OrdinalIgnoreCase)
                ? "fa"
                : "en";
            return Preferences.Default.Get(LanguageKey, systemDefault);
        }
        set => Preferences.Default.Set(LanguageKey, value);
    }
    public AppTheme Theme { get=>Enum.TryParse<AppTheme>(Preferences.Default.Get(ThemeKey,"Unspecified"),out var x)?x:AppTheme.Unspecified; set=>Preferences.Default.Set(ThemeKey,value.ToString()); }
}

public sealed class LocalizationService(PreferencesSettings settings)
{
    private static readonly IReadOnlyDictionary<string,string> En=new Dictionary<string,string>
    {
        ["AppTitle"]="LifeOS AI",["AppSubtitle"]="Your personal life organizer",["PhaseOneLabel"]="Phase 1 • Local-first",
        ["Dashboard"]="Dashboard",["BrainDump"]="Brain Dump",["Tasks"]="Tasks",["Goals"]="Goals",["Habits"]="Habits",["Reports"]="Reports",["Settings"]="Settings",
        ["TodayPlan"]="Today's plan",["TopPriority"]="Top priority",["RecommendedTask"]="Recommended task",["SuggestedHabit"]="Suggested habit",["RecentEntries"]="Recent captures",["Classification"]="Classification",["GeneratePlan"]="Generate plan",["LifeBalance"]="Life Balance",["TodayHabits"]="Today's habits",["ActiveGoals"]="Active goals",["NoData"]="No data yet",["QuickStart"]="Quick start",["QuickStartHint"]="Add your first thought, task, goal, or habit to activate the dashboard.",
        ["CaptureThought"]="Capture a thought",["OpenTasks"]="Open tasks",["OpenGoals"]="Open goals",["OpenHabits"]="Open habits",
        ["PlanNotGenerated"]="Add at least one task or habit, then generate today's plan.",["AddDataBeforePlan"]="There is nothing to plan yet. Add a task or habit first.",
        ["NoPlanItems"]="No plan items yet",["NoHabitsYet"]="No habits have been added yet.",["NoGoalsYet"]="No active goals have been added yet.",["BalanceNeedsData"]="Add activity in a life area to calculate its score.",
        ["CaptureHint"]="Write anything on your mind...",["Organize"]="Organize with AI",["LocalMode"]="Works offline when AI is unavailable",["Title"]="Title",["Description"]="Description",
        ["Priority"]="Priority",["Status"]="Status",["DueDate"]="Due date",["UseDueDate"]="Set due date",["LifeArea"]="Life area",["Goal"]="Goal",["Save"]="Save",["Cancel"]="Cancel",["AddTask"]="Add task",["ShowCompleted"]="Show completed",
        ["Importance"]="Importance (1-5)",["LinkedTasks"]="Linked tasks",["TargetDate"]="Target date",["UseTargetDate"]="Set target date",["AddGoal"]="Add goal",["AddHabit"]="Add habit",["Streak"]="Streak",["Consistency"]="7-day consistency",["History"]="Last 7 days",
        ["WeeklyReview"]="Weekly review",["GenerateReview"]="Generate weekly review",["CompletedTasks"]="Completed tasks",["MissedActivities"]="Missed activities",["GoalProgress"]="Goal progress",["Observations"]="Observations",["Recommendations"]="Recommendations",
        ["Language"]="Language",["Persian"]="Persian",["English"]="English",["DarkTheme"]="Dark theme",["AiConsent"]="Allow selected data to be sent to the configured AI provider",["PrivacyNote"]="Without consent, all suggestions stay local.",
        ["Edit"]="Edit",["Delete"]="Delete",["Complete"]="Complete",["Reopen"]="Reopen",["Refresh"]="Refresh",["Pending"]="Pending",["InProgress"]="In progress",["Completed"]="Completed",
        ["Career"]="Career",["Health"]="Health",["Learning"]="Learning",["PersonalDevelopment"]="Personal development",["None"]="None",["Result"]="Created",["Error"]="Error",["ClassTask"]="Task",["ClassGoal"]="Goal",["ClassHabit"]="Habit",["ClassNote"]="Note",["Processed"]="Processed",["Failed"]="Failed"
    };
    private static readonly IReadOnlyDictionary<string,string> Fa=new Dictionary<string,string>
    {
        ["AppTitle"]="لایف‌اواس",["AppSubtitle"]="دستیار شخصی برای مدیریت زندگی",["PhaseOneLabel"]="فاز ۱ • آفلاین‌محور",
        ["Dashboard"]="داشبورد",["BrainDump"]="تخلیه ذهن",["Tasks"]="کارها",["Goals"]="اهداف",["Habits"]="عادت‌ها",["Reports"]="گزارش‌ها",["Settings"]="تنظیمات",
        ["TodayPlan"]="برنامه امروز",["TopPriority"]="اولویت اصلی",["RecommendedTask"]="کار پیشنهادی",["SuggestedHabit"]="عادت پیشنهادی",["RecentEntries"]="ورودی‌های اخیر",["Classification"]="دسته‌بندی",["GeneratePlan"]="ساخت برنامه",["LifeBalance"]="تعادل زندگی",["TodayHabits"]="عادت‌های امروز",["ActiveGoals"]="اهداف فعال",["NoData"]="هنوز داده‌ای وجود ندارد",["QuickStart"]="شروع سریع",["QuickStartHint"]="برای فعال شدن داشبورد، اولین فکر، کار، هدف یا عادت خود را ثبت کنید.",
        ["CaptureThought"]="ثبت یک فکر",["OpenTasks"]="رفتن به کارها",["OpenGoals"]="رفتن به اهداف",["OpenHabits"]="رفتن به عادت‌ها",
        ["PlanNotGenerated"]="حداقل یک کار یا عادت ثبت کنید و سپس برنامه امروز را بسازید.",["AddDataBeforePlan"]="هنوز چیزی برای برنامه‌ریزی وجود ندارد؛ ابتدا یک کار یا عادت اضافه کنید.",
        ["NoPlanItems"]="هنوز آیتمی برای برنامه وجود ندارد",["NoHabitsYet"]="هنوز عادتی ثبت نشده است.",["NoGoalsYet"]="هنوز هدف فعالی ثبت نشده است.",["BalanceNeedsData"]="برای محاسبه امتیاز، در یکی از حوزه‌های زندگی فعالیت ثبت کنید.",
        ["CaptureHint"]="هر چیزی در ذهن دارید بنویسید...",["Organize"]="دسته‌بندی و ثبت",["LocalMode"]="در نبود هوش مصنوعی، آفلاین کار می‌کند",["Title"]="عنوان",["Description"]="توضیحات",
        ["Priority"]="اولویت",["Status"]="وضعیت",["DueDate"]="موعد انجام",["UseDueDate"]="تعیین موعد",["LifeArea"]="حوزه زندگی",["Goal"]="هدف مرتبط",["Save"]="ذخیره",["Cancel"]="انصراف",["AddTask"]="افزودن کار",["ShowCompleted"]="نمایش تکمیل‌شده‌ها",
        ["Importance"]="اهمیت (۱ تا ۵)",["LinkedTasks"]="کارهای مرتبط",["TargetDate"]="تاریخ هدف",["UseTargetDate"]="تعیین تاریخ هدف",["AddGoal"]="افزودن هدف",["AddHabit"]="افزودن عادت",["Streak"]="تداوم",["Consistency"]="پیوستگی ۷ روزه",["History"]="۷ روز اخیر",
        ["WeeklyReview"]="مرور هفتگی",["GenerateReview"]="ساخت مرور هفتگی",["CompletedTasks"]="کارهای تکمیل‌شده",["MissedActivities"]="فعالیت‌های ازدست‌رفته",["GoalProgress"]="پیشرفت اهداف",["Observations"]="مشاهدات",["Recommendations"]="پیشنهادها",
        ["Language"]="زبان",["Persian"]="فارسی",["English"]="انگلیسی",["DarkTheme"]="حالت تاریک",["AiConsent"]="اجازه ارسال داده‌های انتخاب‌شده به سرویس هوش مصنوعی",["PrivacyNote"]="بدون این اجازه، تمام پیشنهادها به‌صورت محلی تولید می‌شوند.",
        ["Edit"]="ویرایش",["Delete"]="حذف",["Complete"]="تکمیل",["Reopen"]="بازگشایی",["Refresh"]="بروزرسانی",["Pending"]="در انتظار",["InProgress"]="در حال انجام",["Completed"]="تکمیل‌شده",
        ["Career"]="شغلی",["Health"]="سلامت",["Learning"]="یادگیری",["PersonalDevelopment"]="رشد فردی",["None"]="بدون حوزه",["Result"]="ایجاد شد",["Error"]="خطا",["ClassTask"]="کار",["ClassGoal"]="هدف",["ClassHabit"]="عادت",["ClassNote"]="یادداشت",["Processed"]="پردازش‌شده",["Failed"]="ناموفق"
    };
    public string Language=>settings.Language;
    public bool IsPersian=>Language.StartsWith("fa",StringComparison.OrdinalIgnoreCase);
    public FlowDirection FlowDirection=>IsPersian?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
    public string this[string key]=> (IsPersian?Fa:En).TryGetValue(key,out var value)?value:key;
    public void SetLanguage(string language)=>settings.Language=language.StartsWith("fa",StringComparison.OrdinalIgnoreCase)?"fa":"en";
}

public sealed class ThemeService(PreferencesSettings settings)
{
    public bool IsDark=>settings.Theme==AppTheme.Dark;

    public void Apply(bool dark)
    {
        settings.Theme=dark?AppTheme.Dark:AppTheme.Light;
        if(MauiApplication.Current is null)return;
        MauiApplication.Current.UserAppTheme=settings.Theme;
        ApplyResources(MauiApplication.Current.Resources,dark);
    }

    public void ApplySaved()
    {
        var dark=settings.Theme==AppTheme.Dark;
        if(MauiApplication.Current is not null)
        {
            MauiApplication.Current.UserAppTheme=dark?AppTheme.Dark:AppTheme.Light;
            ApplyResources(MauiApplication.Current.Resources,dark);
        }
    }

    public void ApplyResources(ResourceDictionary resources,bool dark)
    {
        resources["PageBackground"]=dark?Color.FromArgb("#10121A"):Color.FromArgb("#F6F7FB");
        resources["CardBackground"]=dark?Color.FromArgb("#1B1E2A"):Colors.White;
        resources["TextPrimary"]=dark?Color.FromArgb("#F5F6FA"):Color.FromArgb("#202334");
        resources["TextSecondary"]=dark?Color.FromArgb("#A8ADBD"):Color.FromArgb("#6B7280");
        resources["BorderColor"]=new SolidColorBrush(dark?Color.FromArgb("#303545"):Color.FromArgb("#E5E7EB"));
        resources["PrimaryColor"]=Color.FromArgb("#6C5CE7");
        resources["SuccessColor"]=Color.FromArgb("#00B894");
        resources["DangerColor"]=Color.FromArgb("#D63031");
    }
}

public static class ApiDefaults
{
#if ANDROID
    public const string BaseUrl="http://10.0.2.2:5180/";
#else
    public const string BaseUrl="http://localhost:5180/";
#endif
}
