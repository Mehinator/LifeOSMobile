using LifeOS.Mobile.Services;

namespace LifeOS.Mobile.Pages;

public sealed class HelpPage : ContentPage
{
    public HelpPage(LocalizationService text)
    {
        Title = text["HelpAndGuide"];
        Ui.StylePage(this, text);

        var sections = text.IsPersian ? PersianSections() : EnglishSections();
        var content = new VerticalStackLayout
        {
            Padding = new Thickness(18, 12, 18, 34),
            Spacing = 12,
            MaximumWidthRequest = 980,
            HorizontalOptions = LayoutOptions.Center
        };

        content.Children.Add(Ui.Label(text["HelpAndGuide"], 26, true));
        content.Children.Add(Ui.Secondary(text["HelpIntro"], 13));

        foreach (var section in sections)
        {
            content.Children.Add(Ui.Card(new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    Ui.Label(section.Title, 18, true),
                    Ui.Label(section.Body, 13)
                }
            }));
        }

        Content = new ScrollView { Content = content };
    }

    private static IReadOnlyList<HelpSection> PersianSections() =>
    [
        new("شروع سریع",
            "۱. در تنظیمات، زبان، منطقه زمانی و اجازه استفاده از هوش را بررسی کن.\n" +
            "۲. در مرکز ارائه‌دهندگان هوش، Gemini یا سرویس دیگری را تنظیم و اتصال را آزمایش کن.\n" +
            "۳. یک هدف، کار یا عادت ثبت کن.\n" +
            "۴. از داشبورد برنامه امروز را بساز.\n" +
            "۵. شب نتیجه کارها و عادت‌ها را ثبت کن تا گزارش‌ها معنا پیدا کنند."),

        new("داشبورد",
            "خلاصه امروز، وضعیت اتصال هوش، برنامه روزانه، عادت‌ها، اهداف و بررسی صبح/شب را نمایش می‌دهد. " +
            "برنامه روزانه فقط از اطلاعاتی استفاده می‌کند که در کارها، اهداف، عادت‌ها و حافظه ثبت کرده‌ای."),

        new("گفت‌وگو با زیستارا",
            "برای سؤال درباره برنامه، هدف‌ها، کارها و خاطرات استفاده می‌شود. مکالمات همان جلسه به‌عنوان زمینه به هوش داده می‌شوند. " +
            "زیستارا نباید دلیل‌هایی مثل مهاجرت، شغل یا بیماری را بدون گفته صریح تو فرض کند. " +
            "اگر صریحاً بگویی «ذخیره کن» یا دکمه ذخیره کنار پیام خودت را بزنی، آن متن به‌عنوان واقعیت صریح ذخیره می‌شود؛ حدس‌های هوش همچنان به تأیید جداگانه نیاز دارند."),

        new("تخلیه ذهن",
            "یک جمله یا فکر آزاد بنویس. برنامه آن را به کار، هدف، عادت یا یادداشت تبدیل می‌کند. " +
            "قبل از ثبت نهایی، نتیجه را بررسی کن؛ دسته‌بندی هوش همیشه قابل اصلاح است."),

        new("کارها",
            "کار مشخص با اولویت، موعد، مدت تقریبی و امکان تقسیم ثبت کن. برای اینکه گزارش‌ها و برنامه‌ریز دقیق باشند، پس از انجام وضعیت کار را روی «تکمیل‌شده» قرار بده."),

        new("اهداف",
            "هدف جهت کلی را مشخص می‌کند. برای پیشرفت قابل‌اندازه‌گیری، کارهای کوچک را به هدف مرتبط کن. " +
            "اگر هدف هیچ کار مرتبطی نداشته باشد، زیستارا فقط می‌تواند پیشنهاد یک گام اولیه بدهد."),

        new("عادت‌ها و مربی عادت",
            "عادت را تعریف و هر روز وضعیت آن را «انجام شد»، «انجام نشد» یا «نامشخص» ثبت کن. " +
            "نامشخص به معنی شکست نیست. مربی عادت یک نسخه کوچک و مأموریت روزانه برای عادت می‌سازد."),

        new("حافظه",
            "عنوان، متن اصلی و خلاصه را وارد کن. نوع حافظه می‌تواند خاطره، ترجیح، محدودیت، تصمیم، شخص، مکان یا مهارت باشد. " +
            "حافظه موقت تاریخ انقضا دارد؛ حافظه بلندمدت برای پیشنهادهای آینده استفاده می‌شود. می‌توانی دو حافظه را با یک رابطه به هم متصل کنی."),

        new("نقشه زندگی",
            "نقشه فقط وقتی چیزی نشان می‌دهد که حداقل یک حافظه ذخیره شده باشد. هر حافظه یک گره است و رابطه میان حافظه‌ها یک خط می‌سازد. " +
            "برای ساخت گراف واقعی، هنگام ذخیره حافظه جدید یک حافظه مرتبط و نوع رابطه را انتخاب کن."),

        new("گزارش‌ها",
            "گزارش هفتگی از هفت روز اخیر ساخته می‌شود. امتیاز عملکرد از یک بازه ۲۸ روزه و معیارهای ایده‌آل ثابت ساخته می‌شود. " +
            "تا وقتی حداقل ۵ روز فعال یا ۱۰ رویداد قابل‌اندازه‌گیری و داده در چند بخش وجود نداشته باشد، امتیاز رسمی نمایش داده نمی‌شود. دکمه تولید گزارش ممکن است چند ثانیه منتظر پاسخ سرویس هوش بماند."),


        new("چرخ زندگی و امتیاز عملکرد",
            "چرخ زندگی یک ارزیابی شخصی در هشت حوزه است: سلامت، آرامش، روابط، شغل، مالی، رشد، تفریح و معنا. " +
            "امتیاز عملکرد جداست و براساس معیارهای ثابت ایده‌آل محاسبه می‌شود؛ مقایسه با کاربران دیگر در آینده به‌صورت صدک جدا نمایش داده خواهد شد."),

        new("نوع حساب‌ها",
            "در نسخه فعلی فقط «کاربر شخصی» فعال است. «ناشر بسته مربی» برای متخصصی است که در آینده بسته آموزشی یا مربی تخصصی می‌سازد و به داده خصوصی کاربران دسترسی ندارد. " +
            "«کاربر سازمانی» عضوی از مدرسه، شرکت یا باشگاه است و فقط اطلاعاتی را با سازمان به اشتراک می‌گذارد که خودش اجازه داده باشد."),

        new("گرفتن Gemini API Key",
            "۱. وارد Google AI Studio شو.\n" +
            "۲. بخش API Keys را باز کن و Create API Key را بزن.\n" +
            "۳. کلید را فقط داخل زیستارا وارد کن و در چت، Git یا فایل تنظیمات قرار نده.\n" +
            "۴. در مرکز ارائه‌دهندگان هوش، Gemini را انتخاب کن، مدل را وارد کن، ذخیره و سپس آزمایش اتصال را بزن.\n" +
            "۵. اگر 403 دیدی، محدودیت کلید، پروژه یا منطقه شبکه را بررسی کن."),

        new("OpenAI / OpenRouter / Cloudflare / Ollama",
            "برای سرویس‌های سازگار با OpenAI، Base URL، نام مدل و API Key را وارد کن. " +
            "Ollama محلی معمولاً کلید نمی‌خواهد و آدرس پیش‌فرض آن http://localhost:11434/v1 است. " +
            "Cloudflare به آدرس و مدل مخصوص حساب خودش نیاز دارد."),

        new("عیب‌یابی و لاگ",
            "لاگ تشخیصی به‌صورت پیش‌فرض خاموش است. هنگام بروز مشکل آن را روشن کن، عملیات مشکل‌دار را تکرار کن و سپس گزارش را کپی کن. " +
            "کلید API، رمز و متن کامل خاطرات داخل گزارش تشخیصی ثبت نمی‌شوند."),

        new("حریم خصوصی",
            "کلیدهای شخصی در Secure Storage دستگاه نگهداری می‌شوند. داده‌های شخصی در SQLite محلی هستند. " +
            "ارسال داده به سرویس هوش فقط وقتی انجام می‌شود که اجازه استفاده از هوش در تنظیمات روشن باشد.")
    ];

    private static IReadOnlyList<HelpSection> EnglishSections() =>
    [
        new("Quick start", "Configure language, time zone, AI consent and an AI provider. Add a goal, task or habit, generate today's plan, then record actual completion so reports can learn from real activity."),
        new("Dashboard", "Shows today's context, provider status, daily plan, habits, goals, and morning/evening check-ins."),
        new("Ask Zistara", "Use it for contextual questions. Recent turns in the current conversation are supplied to the provider. An explicit save command or the save button stores the user's own text; AI inferences still require confirmation."),
        new("Brain Dump", "Capture free-form text and review the proposed Task, Goal, Habit or Note classification."),
        new("Tasks", "Record priority, due date, estimate and splitting rules. Mark tasks complete so planning and reports use real outcomes."),
        new("Goals", "Connect concrete tasks to a goal to make progress measurable."),
        new("Habits and Habit Coach", "Resolve each day as Completed, Skipped or Unknown. Unknown is not treated as failure."),
        new("Memory", "Store explicit memories, preferences, constraints, decisions, people, places and skills. Add relationships to build the Life Graph."),
        new("Life Graph", "The graph is empty until at least one memory exists. Edges appear when memories are explicitly linked."),
        new("Reports", "Weekly reviews use the last seven days. The performance score uses a 28-day window and fixed ideal targets. An official score appears only after enough evidence exists across multiple areas."),

        new("Life Wheel and performance score", "The Life Wheel is a self-assessment across eight life domains. The performance score is separate and uses fixed ideal targets. Future community comparison will be shown as a separate percentile."),
        new("Account types", "Only Personal user is active now. Coach pack publisher is a future specialist account for publishing structured coach content without access to private user data. Organization user belongs to a school, company, or club and shares only explicitly consented progress."),

        new("Gemini API key", "Create a key in Google AI Studio, enter it only in Zistara, save it, and test the connection. Never place the key in chat, Git, or appsettings."),
        new("Other providers", "For OpenAI-compatible providers enter Base URL, model and API key. Ollama usually runs locally at http://localhost:11434/v1 without a key."),
        new("Diagnostics", "Enable diagnostic logging only while troubleshooting, reproduce the issue, then copy the report. Secrets and private content are redacted."),
        new("Privacy", "Provider keys stay in device Secure Storage and personal records stay in local SQLite. Provider calls require AI consent.")
    ];

    private sealed record HelpSection(string Title, string Body);
}
