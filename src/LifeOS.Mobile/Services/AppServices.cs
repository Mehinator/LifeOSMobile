using System.Globalization;
using LifeOS.Application.Abstractions;
using Microsoft.Maui.Storage;
using MauiApplication = Microsoft.Maui.Controls.Application;

namespace LifeOS.Mobile.Services;

public sealed class PreferencesSettings : IUserPrivacySettings, IPlanningSettings, ITimeZoneSettings
{
    private const string AiConsentKey="settings.ai-consent";
    private const string LanguageKey="settings.language";
    private const string ThemeKey="settings.theme";
    private const string DailyAvailableMinutesKey="settings.daily-available-minutes";
    private const string UseDeviceTimeZoneKey="settings.use-device-time-zone";
    private const string TimeZoneIdKey="settings.time-zone-id";
    public bool AiProcessingAllowed { get=>Preferences.Default.Get(AiConsentKey,false); set=>Preferences.Default.Set(AiConsentKey,value); }
    public int DailyAvailableMinutes { get=>Math.Clamp(Preferences.Default.Get(DailyAvailableMinutesKey,90),15,720); set=>Preferences.Default.Set(DailyAvailableMinutesKey,Math.Clamp(value,15,720)); }
    public bool UseDeviceTimeZone { get=>Preferences.Default.Get(UseDeviceTimeZoneKey,true); set=>Preferences.Default.Set(UseDeviceTimeZoneKey,value); }
    public string TimeZoneId { get=>Preferences.Default.Get(TimeZoneIdKey,TimeZoneInfo.Local.Id); set=>Preferences.Default.Set(TimeZoneIdKey,string.IsNullOrWhiteSpace(value)?TimeZoneInfo.Local.Id:value); }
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
        ["AppTitle"]="Zistara",["AppSubtitle"]="Your memory, plan, and growth",["PhaseOneLabel"]="Alpha 1 • Context & Coach",
        ["Dashboard"]="Dashboard",["BrainDump"]="Brain Dump",["Tasks"]="Tasks",["Goals"]="Goals",["Habits"]="Habits",["Reports"]="Reports",["Settings"]="Settings",
        ["TodayPlan"]="Today's plan",["TopPriority"]="Top priority",["RecommendedTask"]="Recommended task",["SuggestedHabit"]="Suggested habit",["RecentEntries"]="Recent captures",["Classification"]="Classification",["GeneratePlan"]="Generate plan",["LifeBalance"]="Life Balance",["TodayHabits"]="Today's habits",["ActiveGoals"]="Active goals",["NoData"]="No data yet",["QuickStart"]="Quick start",["QuickStartHint"]="Add your first thought, task, goal, or habit to activate the dashboard.",
        ["CaptureThought"]="Capture a thought",["OpenTasks"]="Open tasks",["OpenGoals"]="Open goals",["OpenHabits"]="Open habits",
        ["PlanNotGenerated"]="Add at least one task, goal, or habit, then generate today's plan.",["AddDataBeforePlan"]="There is nothing to plan yet. Add a task, goal, or habit first.",
        ["NoPlanItems"]="No plan items yet",["NoHabitsYet"]="No habits have been added yet.",["NoGoalsYet"]="No active goals have been added yet.",["BalanceNeedsData"]="Add activity in a life area to calculate its score.",
        ["CaptureHint"]="Write anything on your mind...",["Organize"]="Organize with AI",["LocalMode"]="Works offline when AI is unavailable",["Title"]="Title",["Description"]="Description",
        ["Priority"]="Priority",["Status"]="Status",["DueDate"]="Due date",["UseDueDate"]="Set due date",["LifeArea"]="Life area",["Goal"]="Goal",["Save"]="Save",["Cancel"]="Cancel",["AddTask"]="Add task",["ShowCompleted"]="Show completed",
        ["Importance"]="Importance (1-5)",["LinkedTasks"]="Linked tasks",["TargetDate"]="Target date",["UseTargetDate"]="Set target date",["AddGoal"]="Add goal",["AddHabit"]="Add habit",["Streak"]="Streak",["Consistency"]="7-day consistency",["History"]="Last 7 days",
        ["WeeklyReview"]="Weekly review",["GenerateReview"]="Generate weekly review",["CompletedTasks"]="Completed tasks",["MissedActivities"]="Missed activities",["GoalProgress"]="Goal progress",["Observations"]="Observations",["Recommendations"]="Recommendations",
        ["Language"]="Language",["Persian"]="Persian",["English"]="English",["DarkTheme"]="Dark theme",["AiConsent"]="Allow selected data to be sent to the configured AI provider",["PrivacyNote"]="Without consent, all suggestions stay local.",
        ["Edit"]="Edit",["Delete"]="Delete",["Complete"]="Complete",["Reopen"]="Reopen",["Refresh"]="Refresh",["Pending"]="Pending",["InProgress"]="In progress",["Completed"]="Completed",["Skipped"]="Skipped",
        ["Career"]="Career",["Health"]="Health",["Learning"]="Learning",["PersonalDevelopment"]="Personal development",["None"]="None",["Result"]="Created",["Error"]="Error",["ClassTask"]="Task",["ClassGoal"]="Goal",["ClassHabit"]="Habit",["ClassNote"]="Note",["Processed"]="Processed",["Failed"]="Failed",
        ["Memory"]="Memory",["LifeGraph"]="Life Graph",["AskZistara"]="Ask Zistara",["HabitCoach"]="Habit Coach",["AiProviderCenter"]="AI Provider Center",["About"]="About",
        ["GoalStep"]="Goal step",["CoachMission"]="Coach mission",["PreferredTime"]="Preferred time",["RequiredEnergy"]="Required energy",["EstimatedMinutes"]="Estimated minutes",["MinimumSessionMinutes"]="Minimum session minutes",["CanSplit"]="Can be split",
        ["AnyTime"]="Any time",["Morning"]="Morning",["Afternoon"]="Afternoon",["Evening"]="Evening",["EnergyLow"]="Low energy",["EnergyMedium"]="Medium energy",["EnergyHigh"]="High energy",
        ["Provider"]="Provider",["DisplayName"]="Display name",["BaseUrl"]="Base URL",["Model"]="Model",["ApiKey"]="API key",["Enabled"]="Enabled",["TestConnection"]="Test connection",["RemoveApiKey"]="Remove key",
        ["ByokDescription"]="Use your own provider key. The key stays in this device's secure storage and is not written to SQLite or Git.",["SecureStorageNotice"]="Secrets are stored with .NET MAUI SecureStorage. On another device, enter the key again.",
        ["AiSettingsSaved"]="AI settings saved.",["ConnectionSuccessful"]="Connection successful",["ConnectionFailed"]="Connection failed",["ApiKeyRemoved"]="API key removed.",["LocalModeReady"]="Local mode is ready.",["TestConnectionHint"]="Save and test the provider before using AI features.",
        ["MemoryTitle"]="Memory title",["MemoryOriginalText"]="What exactly happened or what did you state?",["MemorySummary"]="Short summary",["MemoryKind"]="Memory type",["MemoryScope"]="Memory scope",["Sensitivity"]="Sensitivity",["SaveMemory"]="Save confirmed memory",["MemoryInbox"]="Memory inbox",["MemoryTrustNote"]="Explicit facts are stored as facts. AI inferences require confirmation.",
        ["OccurredDate"]="The event occurred on another date",["Expires"]="This memory expires",["RelatedMemory"]="Related memory",["Relation"]="Relationship",["Confirm"]="Confirm",
        ["MemoryKindMemory"]="Memory",["Preference"]="Preference",["Constraint"]="Constraint",["Decision"]="Decision",["Event"]="Event",["Person"]="Person",["Place"]="Place",["Skill"]="Skill",["Topic"]="Topic",
        ["Temporary"]="Temporary",["Working"]="Working",["LongTerm"]="Long-term",["Normal"]="Normal",["Private"]="Private",["Sensitive"]="Sensitive",
        ["RelatedTo"]="Related to",["Supports"]="Supports",["Blocks"]="Blocks",["CausedBy"]="Caused by",["PartOf"]="Part of",["PreferredFor"]="Preferred for",["OccurredAt"]="Occurred at",
        ["ExplicitFact"]="Explicit fact",["ImportedFact"]="Imported fact",["ObservedPattern"]="Observed pattern",["Inference"]="Unconfirmed inference",["ConfirmedInference"]="Confirmed inference",
        ["GraphHint"]="Pinch to zoom and drag to move. Orange borders mark unconfirmed inferences.",["AskAnything"]="Describe a goal, memory, problem, or ask about today's plan...",["Send"]="Send",["Clear"]="Clear",["GeneratedBy"]="Generated by",["GeneratedLocally"]="Generated locally",
        ["MemoryProposal"]="Memory proposal",["MemoryProposalNotice"]="This draft is not saved until you confirm it.",["ConfirmAndSaveMemory"]="Confirm and save",["Reject"]="Reject",["MemorySavedAfterConfirmation"]="The memory was saved after your confirmation.",
        ["ChooseHabit"]="Choose a habit",["MinimumVersion"]="Smallest useful version of this habit",["DailyMinuteBudget"]="Daily minute budget",["StartCoaching"]="Start coaching",["StartHabitCoach"]="Start a habit coach",["HabitCoachIntro"]="The coach creates one realistic daily mission, tracks recovery, and rewards real action.",
        ["ReflectionOptional"]="Optional reflection: what helped or blocked you?",["Level"]="Level",["MissionCompleted"]="Mission completed",["SkipToday"]="Skip today",["TodayMissions"]="Today's missions",
        ["BrandTagline"]="Your personal Life OS",["AboutDescription"]="Zistara is a local-first personal system for trustworthy memory, capacity-aware planning, and evidence-based coaching.",["CreatedBy"]="Created by",["TrustPrinciples"]="Trust principles",["TrustPrincipleFacts"]="• It does not present an unconfirmed inference as a fact.",["TrustPrincipleTime"]="• Time comes from the device and configured time zone, not from model guesses.",["TrustPrincipleOwnership"]="• Personal data and provider keys remain under the user's control.",
        ["DailyCapacity"]="Daily planning capacity (minutes)",["AiConnected"]="AI connected",["LocalFallback"]="Local fallback",["ContextStatus"]="Context",["WelcomeBack"]="Welcome back",
        ["UseDeviceTimeZone"]="Use device time zone",["TimeZone"]="Time zone",["TimeAuthorityNote"]="Current time always comes from the device clock and this selected time zone; the AI model never guesses it.",
        ["MorningCheckIn"]="Morning check-in",["MorningFocus"]="What matters most today?",["EnergyToday"]="Energy today",["SaveMorningCheckIn"]="Save morning check-in",["MorningSaved"]="Morning check-in saved",
        ["EveningCheckIn"]="Evening review",["EveningReflection"]="What was completed, changed, or blocked today?",["SaveEveningCheckIn"]="Save evening review",["EveningSaved"]="Evening review saved",["UnknownNotFailure"]="Unrecorded activity stays Unknown; it is not automatically marked as failed.",
        ["Skip"]="Skip",["Unknown"]="Unknown",["CompletedToday"]="Today: completed",["SkippedToday"]="Today: explicitly skipped",["UnknownToday"]="Today: not recorded",["NoResolvedDays"]="no answered days",["HabitStatusLegend"]="✓ completed   × explicitly skipped   · unknown (not a failure)",["SaveAsMemory"]="Save as confirmed memory",["CaptureSavedToMemory"]="Capture saved to your private memory."
    };
    private static readonly IReadOnlyDictionary<string,string> Fa=new Dictionary<string,string>
    {
        ["AppTitle"]="زیستارا",["AppSubtitle"]="حافظه، برنامه و رشد شخصی تو",["PhaseOneLabel"]="آلفا ۱ • زمینه و مربی",
        ["Dashboard"]="داشبورد",["BrainDump"]="تخلیه ذهن",["Tasks"]="کارها",["Goals"]="اهداف",["Habits"]="عادت‌ها",["Reports"]="گزارش‌ها",["Settings"]="تنظیمات",
        ["TodayPlan"]="برنامه امروز",["TopPriority"]="اولویت اصلی",["RecommendedTask"]="کار پیشنهادی",["SuggestedHabit"]="عادت پیشنهادی",["RecentEntries"]="ورودی‌های اخیر",["Classification"]="دسته‌بندی",["GeneratePlan"]="ساخت برنامه",["LifeBalance"]="تعادل زندگی",["TodayHabits"]="عادت‌های امروز",["ActiveGoals"]="اهداف فعال",["NoData"]="هنوز داده‌ای وجود ندارد",["QuickStart"]="شروع سریع",["QuickStartHint"]="برای فعال شدن داشبورد، اولین فکر، کار، هدف یا عادت خود را ثبت کنید.",
        ["CaptureThought"]="ثبت یک فکر",["OpenTasks"]="رفتن به کارها",["OpenGoals"]="رفتن به اهداف",["OpenHabits"]="رفتن به عادت‌ها",
        ["PlanNotGenerated"]="حداقل یک کار، هدف یا عادت ثبت کنید و سپس برنامه امروز را بسازید.",["AddDataBeforePlan"]="هنوز چیزی برای برنامه‌ریزی وجود ندارد؛ ابتدا یک کار، هدف یا عادت اضافه کنید.",
        ["NoPlanItems"]="هنوز آیتمی برای برنامه وجود ندارد",["NoHabitsYet"]="هنوز عادتی ثبت نشده است.",["NoGoalsYet"]="هنوز هدف فعالی ثبت نشده است.",["BalanceNeedsData"]="برای محاسبه امتیاز، در یکی از حوزه‌های زندگی فعالیت ثبت کنید.",
        ["CaptureHint"]="هر چیزی در ذهن دارید بنویسید...",["Organize"]="دسته‌بندی و ثبت",["LocalMode"]="در نبود هوش مصنوعی، آفلاین کار می‌کند",["Title"]="عنوان",["Description"]="توضیحات",
        ["Priority"]="اولویت",["Status"]="وضعیت",["DueDate"]="موعد انجام",["UseDueDate"]="تعیین موعد",["LifeArea"]="حوزه زندگی",["Goal"]="هدف مرتبط",["Save"]="ذخیره",["Cancel"]="انصراف",["AddTask"]="افزودن کار",["ShowCompleted"]="نمایش تکمیل‌شده‌ها",
        ["Importance"]="اهمیت (۱ تا ۵)",["LinkedTasks"]="کارهای مرتبط",["TargetDate"]="تاریخ هدف",["UseTargetDate"]="تعیین تاریخ هدف",["AddGoal"]="افزودن هدف",["AddHabit"]="افزودن عادت",["Streak"]="تداوم",["Consistency"]="پیوستگی ۷ روزه",["History"]="۷ روز اخیر",
        ["WeeklyReview"]="مرور هفتگی",["GenerateReview"]="ساخت مرور هفتگی",["CompletedTasks"]="کارهای تکمیل‌شده",["MissedActivities"]="فعالیت‌های ازدست‌رفته",["GoalProgress"]="پیشرفت اهداف",["Observations"]="مشاهدات",["Recommendations"]="پیشنهادها",
        ["Language"]="زبان",["Persian"]="فارسی",["English"]="انگلیسی",["DarkTheme"]="حالت تاریک",["AiConsent"]="اجازه ارسال داده‌های انتخاب‌شده به سرویس هوش مصنوعی",["PrivacyNote"]="بدون این اجازه، تمام پیشنهادها به‌صورت محلی تولید می‌شوند.",
        ["Edit"]="ویرایش",["Delete"]="حذف",["Complete"]="تکمیل",["Reopen"]="بازگشایی",["Refresh"]="بروزرسانی",["Pending"]="در انتظار",["InProgress"]="در حال انجام",["Completed"]="تکمیل‌شده",["Skipped"]="انجام نشد",
        ["Career"]="شغلی",["Health"]="سلامت",["Learning"]="یادگیری",["PersonalDevelopment"]="رشد فردی",["None"]="بدون حوزه",["Result"]="ایجاد شد",["Error"]="خطا",["ClassTask"]="کار",["ClassGoal"]="هدف",["ClassHabit"]="عادت",["ClassNote"]="یادداشت",["Processed"]="پردازش‌شده",["Failed"]="ناموفق",
        ["Memory"]="حافظه",["LifeGraph"]="نقشه زندگی",["AskZistara"]="گفت‌وگو با زیستارا",["HabitCoach"]="مربی عادت",["AiProviderCenter"]="مرکز ارائه‌دهندگان هوش",["About"]="درباره",
        ["GoalStep"]="گام هدف",["CoachMission"]="مأموریت مربی",["PreferredTime"]="زمان ترجیحی",["RequiredEnergy"]="انرژی موردنیاز",["EstimatedMinutes"]="مدت تقریبی به دقیقه",["MinimumSessionMinutes"]="حداقل زمان هر جلسه",["CanSplit"]="قابل تقسیم است",
        ["AnyTime"]="هر زمان",["Morning"]="صبح",["Afternoon"]="بعدازظهر",["Evening"]="شب",["EnergyLow"]="انرژی کم",["EnergyMedium"]="انرژی متوسط",["EnergyHigh"]="انرژی زیاد",
        ["Provider"]="ارائه‌دهنده",["DisplayName"]="نام نمایشی",["BaseUrl"]="آدرس پایه",["Model"]="مدل",["ApiKey"]="کلید API",["Enabled"]="فعال",["TestConnection"]="آزمایش اتصال",["RemoveApiKey"]="حذف کلید",
        ["ByokDescription"]="کلید سرویس هوش خودت را وارد کن. کلید فقط در Secure Storage همین دستگاه می‌ماند و داخل SQLite یا Git نوشته نمی‌شود.",["SecureStorageNotice"]="رمزها با SecureStorage دات‌نت MAUI نگهداری می‌شوند و در دستگاه دیگر باید دوباره وارد شوند.",
        ["AiSettingsSaved"]="تنظیمات هوش ذخیره شد.",["ConnectionSuccessful"]="اتصال موفق بود",["ConnectionFailed"]="اتصال ناموفق بود",["ApiKeyRemoved"]="کلید API حذف شد.",["LocalModeReady"]="حالت محلی آماده است.",["TestConnectionHint"]="قبل از استفاده، تنظیمات را ذخیره و اتصال را آزمایش کن.",
        ["MemoryTitle"]="عنوان حافظه",["MemoryOriginalText"]="دقیقاً چه اتفاقی افتاد یا چه چیزی گفتی؟",["MemorySummary"]="خلاصه کوتاه",["MemoryKind"]="نوع حافظه",["MemoryScope"]="دامنه حافظه",["Sensitivity"]="حساسیت",["SaveMemory"]="ذخیره حافظه تأییدشده",["MemoryInbox"]="صندوق حافظه",["MemoryTrustNote"]="واقعیت صریح به‌عنوان واقعیت ذخیره می‌شود؛ استنتاج هوش به تأیید نیاز دارد.",
        ["OccurredDate"]="اتفاق در تاریخ دیگری رخ داده",["Expires"]="این حافظه منقضی می‌شود",["RelatedMemory"]="حافظه مرتبط",["Relation"]="نوع ارتباط",["Confirm"]="تأیید",
        ["MemoryKindMemory"]="خاطره",["Preference"]="ترجیح",["Constraint"]="محدودیت",["Decision"]="تصمیم",["Event"]="رویداد",["Person"]="شخص",["Place"]="مکان",["Skill"]="مهارت",["Topic"]="موضوع",
        ["Temporary"]="موقت",["Working"]="کاری",["LongTerm"]="بلندمدت",["Normal"]="عادی",["Private"]="خصوصی",["Sensitive"]="حساس",
        ["RelatedTo"]="مرتبط با",["Supports"]="حمایت می‌کند",["Blocks"]="مانع می‌شود",["CausedBy"]="ناشی از",["PartOf"]="بخشی از",["PreferredFor"]="ترجیح برای",["OccurredAt"]="رخ‌داده در",
        ["ExplicitFact"]="واقعیت صریح",["ImportedFact"]="واقعیت واردشده",["ObservedPattern"]="الگوی مشاهده‌شده",["Inference"]="حدس تأییدنشده",["ConfirmedInference"]="استنتاج تأییدشده",
        ["GraphHint"]="برای بزرگ‌نمایی دو انگشت و برای جابه‌جایی درگ کن. کادر نارنجی یعنی حدس تأییدنشده.",["AskAnything"]="هدفت، خاطره، مشکل یا سؤال درباره برنامه امروز را بنویس...",["Send"]="ارسال",["Clear"]="پاک‌کردن",["GeneratedBy"]="تولیدشده توسط",["GeneratedLocally"]="تولیدشده در حالت محلی",
        ["MemoryProposal"]="پیشنهاد حافظه",["MemoryProposalNotice"]="این پیش‌نویس تا قبل از تأیید تو ذخیره نمی‌شود.",["ConfirmAndSaveMemory"]="تأیید و ذخیره",["Reject"]="رد",["MemorySavedAfterConfirmation"]="حافظه بعد از تأیید تو ذخیره شد.",
        ["ChooseHabit"]="یک عادت انتخاب کن",["MinimumVersion"]="کوچک‌ترین نسخه مفید این عادت",["DailyMinuteBudget"]="بودجه زمانی روزانه",["StartCoaching"]="شروع مربیگری",["StartHabitCoach"]="راه‌اندازی مربی عادت",["HabitCoachIntro"]="مربی یک مأموریت روزانه واقع‌بینانه می‌سازد، بازگشت بعد از وقفه را ثبت می‌کند و به عمل واقعی امتیاز می‌دهد.",
        ["ReflectionOptional"]="بازتاب اختیاری: چه چیزی کمک کرد یا مانع شد؟",["Level"]="سطح",["MissionCompleted"]="مأموریت انجام شد",["SkipToday"]="امروز انجام نشد",["TodayMissions"]="مأموریت‌های امروز",
        ["BrandTagline"]="سیستم‌عامل شخصی زندگی تو",["AboutDescription"]="زیستارا یک سیستم آفلاین‌محور برای حافظه قابل‌اعتماد، برنامه‌ریزی متناسب با ظرفیت و مربیگری مبتنی بر شواهد است.",["CreatedBy"]="ساخته‌شده توسط",["TrustPrinciples"]="اصول اعتماد",["TrustPrincipleFacts"]="• حدس تأییدنشده را به‌عنوان واقعیت بیان نمی‌کند.",["TrustPrincipleTime"]="• زمان از دستگاه و منطقه زمانی می‌آید، نه از حدس مدل.",["TrustPrincipleOwnership"]="• داده شخصی و کلیدهای هوش تحت کنترل کاربر می‌مانند.",
        ["DailyCapacity"]="ظرفیت برنامه‌ریزی روزانه به دقیقه",["AiConnected"]="هوش متصل است",["LocalFallback"]="حالت محلی",["ContextStatus"]="زمینه زمانی",["WelcomeBack"]="خوش برگشتی",
        ["UseDeviceTimeZone"]="استفاده از منطقه زمانی دستگاه",["TimeZone"]="منطقه زمانی",["TimeAuthorityNote"]="زمان جاری همیشه از ساعت دستگاه و منطقه زمانی انتخاب‌شده می‌آید؛ مدل هوش آن را حدس نمی‌زند.",
        ["MorningCheckIn"]="بررسی صبح",["MorningFocus"]="مهم‌ترین موضوع امروز چیست؟",["EnergyToday"]="انرژی امروز",["SaveMorningCheckIn"]="ذخیره بررسی صبح",["MorningSaved"]="بررسی صبح ذخیره شد",
        ["EveningCheckIn"]="مرور شب",["EveningReflection"]="امروز چه چیزی انجام شد، تغییر کرد یا مانع شد؟",["SaveEveningCheckIn"]="ذخیره مرور شب",["EveningSaved"]="مرور شب ذخیره شد",["UnknownNotFailure"]="فعالیت ثبت‌نشده در وضعیت نامشخص می‌ماند و خودکار شکست محسوب نمی‌شود.",
        ["Skip"]="انجام نشد",["Unknown"]="نامشخص",["CompletedToday"]="امروز: انجام شد",["SkippedToday"]="امروز: صریحاً انجام نشد",["UnknownToday"]="امروز: ثبت نشده",["NoResolvedDays"]="روز پاسخ‌داده‌شده‌ای نیست",["HabitStatusLegend"]="✓ انجام شد   × صریحاً انجام نشد   · نامشخص (شکست نیست)",["SaveAsMemory"]="ذخیره به‌عنوان حافظه تأییدشده",["CaptureSavedToMemory"]="این ورودی در حافظه خصوصی تو ذخیره شد."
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
