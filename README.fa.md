# زیستارا — سیستم‌عامل شخصی زندگی تو

> **آلفا ۱ / نسخه 0.3.0**
> ساخته‌شده توسط **مهران فراشاهی — Mehran Farashahi**

زیستارا یک سیستم شخصی Local-first برای مدیریت، شناخت و رشد زندگی است که با .NET MAUI، معماری تمیز، MVVM و SQLite ساخته شده است.

سه اصل اعتماد در زیستارا:

1. استنتاج تأییدنشده هوش مصنوعی هرگز به‌عنوان واقعیت بیان نمی‌شود.
2. ساعت و تاریخ از دستگاه و منطقه زمانی انتخاب‌شده می‌آیند، نه از حدس مدل زبانی.
3. روز ثبت‌نشده `نامشخص` است و خودکار `شکست` محسوب نمی‌شود.

نام فنی پروژه و Namespaceها فعلاً `LifeOS.*` باقی مانده‌اند، اما نام نمایشی محصول **Zistara / زیستارا** است.

## قابلیت‌های آلفا ۱

- مدیریت Task با وضعیت، اولویت، موعد، هدف مرتبط، مدت تقریبی، حداقل جلسه، قابلیت تقسیم، زمان ترجیحی و انرژی موردنیاز
- Goal و محاسبه پیشرفت براساس Taskهای متصل
- Habit با سه وضعیت روزانه صریح: `انجام شد`، `انجام نشد` و `ثبت نشده`
- ساخت برنامه روزانه با رعایت سقف زمانی تنظیم‌شده
- اضافه‌شدن گام هدف و مأموریت مربی عادت به برنامه روزانه
- Check-in صبح و مرور شب
- آگاهی از بازگشت کاربر پس از چند روز غیبت
- Brain Dump با نمایش منبع AI یا Local Fallback
- امکان تبدیل Note ثبت‌شده به حافظه خصوصی تأییدشده
- حافظه شخصی با نوع واقعیت، دامنه زمانی، حساسیت، اهمیت، اعتبار و روابط
- Life Graph تعاملی شبیه گراف ابزارهای یادداشت متصل
- Ask Zistara با Context شامل زمان قطعی، ظرفیت باقی‌مانده، Task، Goal، Habit و حافظه‌های تأییدشده
- ذخیره پیشنهاد حافظه AI فقط پس از تأیید کاربر
- پایه Habit Coach: نسخه حداقلی عادت، مأموریت روزانه، XP، Level، استمرار، بازگشت پس از وقفه و بازخورد
- گزارش هفتگی و Life Balance
- فارسی RTL و انگلیسی
- تم روشن و تاریک
- مرکز Providerهای AI برای Gemini، OpenAI، OpenRouter، Cloudflare-compatible، Ollama و APIهای سازگار با OpenAI
- ذخیره کلید در SecureStorage دستگاه؛ نه SQLite، Git یا سورس
- کارکرد آفلاین با قواعد محلی هنگام نبود Provider، خاموش بودن رضایت AI یا خطای سرویس

## مرز آلفا ۱

این نسخه یک پایه **تک‌کاربره و محلی** است و هنوز این موارد را ندارد:

- حساب کاربری و Cloud Sync
- Workspace خانوادگی یا تیمی
- اتصال تقویم و بازه‌های آزاد دقیق ساعتی
- AI مدیریت‌شده با اشتراک زیستارا
- پرداخت، رمزارز، فروش Coach Pack یا Marketplace
- آمار جامعه
- مربی کامل زبان یا بدنسازی
- Signing و انتشار Store

Backend قدیمی ASP.NET Core برای Managed AI آینده در Solution باقی مانده است؛ اما BYOK داخل اپ MAUI برای استفاده عادی نیازی به اجرای دستی Backend ندارد.

## ساختار Solution

```text
LifeOS.Domain
  موجودیت‌ها و قواعد Task، حافظه، Context، وضعیت عادت و مربی

LifeOS.Application
  Use Caseها، برنامه‌ریزی ظرفیت‌محور و قواعد اعتماد

LifeOS.Mobile.Infrastructure
  SQLite و ساعت قطعی

LifeOS.Mobile
  UI زیستارا، SecureStorage و اتصال مستقیم BYOK

LifeOS.Api / Infrastructure / Contracts
  Gateway اختیاری برای Managed AI آینده
```

## پیش‌نیاز

- .NET 10 SDK سازگار
- Workload مربوط به .NET MAUI
- Visual Studio با گزینه **.NET Multi-platform App UI development**
- Android SDK برای Android

## Build و Test

از ریشه پروژه:

```powershell
python .\scripts\static_validate.py

dotnet restore .\LifeOS.sln
dotnet build .\LifeOS.Core.slnf -c Release
dotnet test .\tests\LifeOS.Application.Tests\LifeOS.Application.Tests.csproj -c Release

dotnet build .\src\LifeOS.Mobile\LifeOS.Mobile.csproj `
  -f net10.0-windows10.0.19041.0 `
  -c Debug
```

Android:

```powershell
dotnet build .\src\LifeOS.Mobile\LifeOS.Mobile.csproj -f net10.0-android -c Debug
```

## اولین استفاده

1. در Settings زبان، تم، ظرفیت روزانه و منطقه زمانی را بررسی کن.
2. در AI Provider Center حالت Local را نگه دار یا Provider شخصی خودت را ثبت و Test کن.
3. برای استفاده از Provider خارجی، رضایت پردازش AI را در Settings روشن کن.
4. Task، Goal، Habit یا Brain Dump ثبت کن.
5. Check-in صبح را انجام بده، برنامه روز را بساز و شب نتیجه را ثبت کن.
6. برای یک Habit مربی عادت بساز.
7. حافظه‌ای ثبت یا تأیید کن و در Life Graph ببین.
8. در Ask Zistara پیشنهاد مبتنی بر داده‌های فعلی خودت بگیر.

## رفتار هوش مصنوعی

مدل به دیتابیس SQLite دسترسی مستقیم ندارد. زیستارا فقط Context محدود و مرتبط همان درخواست را می‌سازد.

- پیشنهاد حافظه تا قبل از تأیید ذخیره نمی‌شود.
- جمله «می‌خواهم زبان یاد بگیرم» به معنی مهاجرت، سفر یا کار فرض نمی‌شود.
- ساعت قطعی از `IClock` گرفته می‌شود.
- سقف ظرفیت بعد از پاسخ AI دوباره توسط کد بررسی می‌شود.
- خطای Provider باعث Local Fallback می‌شود و منبع خروجی در UI نمایش داده می‌شود.

## امنیت کلید

کلیدی که قبلاً در چت، Issue یا پیام عمومی ارسال شده باید افشاشده فرض و تعویض شود. زیستارا کلید فعال BYOK را در SecureStorage سیستم‌عامل نگه می‌دارد.

## مستندات

- `docs/ZISTARA_ALPHA1.md`
- `docs/PRODUCT_BLUEPRINT.md`
- `docs/ARCHITECTURE.md`
- `docs/DATABASE.md`
- `docs/SECURITY.md`
- `docs/PHASE1_ACCEPTANCE.md`
- `docs/BUILD_VALIDATION.md`
