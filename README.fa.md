# LifeOS AI — فاز اول

> نسخه فعلی بسته: **0.2.0**


این مخزن نسخه اولیه قابل توسعه LifeOS AI است؛ یک اپلیکیشن مدیریت زندگی با رویکرد Offline-first که با .NET MAUI، ASP.NET Core Web API، SQLite، Clean Architecture و MVVM طراحی شده است.

فقط قابلیت‌های فاز اول پیاده‌سازی شده‌اند. قابلیت‌هایی مانند حساب کاربری، Cloud Sync، حافظه بلندمدت AI، تقویم، مالی، Voice و Wearable عمداً در کد اجرایی وجود ندارند.

## قابلیت‌های موجود

- ثبت سریع Brain Dump و دسته‌بندی خودکار به Task، Goal، Habit یا Note
- عملکرد آفلاین با موتور Rule-based هنگام قطع بودن API یا غیرفعال بودن رضایت AI
- ایجاد، ویرایش، حذف نرم، اولویت، موعد و سه وضعیت برای کارها
- ایجاد هدف و محاسبه خودکار پیشرفت براساس کارهای متصل
- ثبت روزانه عادت، تاریخچه هفت‌روزه، درصد استمرار و Streak
- برنامه روزانه شامل سه اولویت اصلی، دو کار پیشنهادی و دو عادت پیشنهادی
- مرور هفتگی شامل کارهای تکمیل‌شده، پیشرفت اهداف، استمرار عادت و فعالیت‌های ازدست‌رفته
- امتیاز تعادل زندگی برای شغل، سلامت، یادگیری و رشد فردی
- فارسی RTL و انگلیسی
- تم روشن و تاریک
- ذخیره کامل داده‌های کاربر در SQLite موبایل
- API مستقل AI با Provider قابل تعویض، Rate Limiting و Fallback محلی

## پیش‌نیازها

- .NET 10 SDK
- Workload مربوط به .NET MAUI
- Android SDK برای Android
- Windows App SDK برای Windows
- macOS و Xcode برای iOS

برای Windows، workload **.NET Multi-platform App UI development** را از Visual Studio Installer نصب کنید. این بسته `global.json` فعال ندارد و نسخه‌های NuGet مستقیماً داخل فایل‌های پروژه ثبت شده‌اند تا Restore در مسیرها و سیستم‌های مختلف پایدار باشد.

## رفع خودکار خطاهای Build در Windows

پس از نصب workload **.NET Multi-platform App UI development** از Visual Studio Installer، Visual Studio را ببندید و اجرا کنید:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\scripts\build-windows.ps1
```

برای Build اندروید:

```powershell
.\scripts\build-android.ps1
```

این نسخه در Windows هدف iOS را Build نمی‌کند؛ iOS فقط روی macOS فعال می‌شود. پیام `maui-tizen` به معنی Target بودن Tizen در پروژه نیست و معمولاً از نصب ناقص یا ناسازگار workload ناشی می‌شود.

## بررسی Core پروژه

در Windows PowerShell:

```powershell
./scripts/validate-core.ps1
```

در Linux یا macOS:

```bash
./scripts/validate-core.sh
```

این اسکریپت‌ها پروژه‌های Domain، Application، Infrastructure، API و Test را Restore، Build و Test می‌کنند. پروژه MAUI به‌دلیل نیاز به workloadهای پلتفرم در Solution Filter اصلی CI قرار نگرفته است.

## اجرای API

```bash
dotnet run --project src/LifeOS.Api
```

آدرس Health Check:

```text
http://localhost:5180/api/v1/health
```

سند OpenAPI در محیط Development:

```text
http://localhost:5180/openapi/v1.json
```

## اجرای برنامه MAUI

Android:

```bash
dotnet build src/LifeOS.Mobile/LifeOS.Mobile.csproj -f net10.0-android
```

Windows:

```bash
dotnet build src/LifeOS.Mobile/LifeOS.Mobile.csproj -f net10.0-windows10.0.19041.0
```

iOS روی macOS:

```bash
dotnet build src/LifeOS.Mobile/LifeOS.Mobile.csproj -f net10.0-ios
```

Android Emulator برای اتصال به API سیستم میزبان از `http://10.0.2.2:5180/` استفاده می‌کند. برای دستگاه واقعی باید مقدار `ApiDefaults.BaseUrl` در فایل زیر به یک آدرس HTTPS قابل دسترسی تغییر کند:

```text
src/LifeOS.Mobile/Services/AppServices.cs
```

## فعال‌سازی Gemini

نسخه 0.2.0 از Gemini به‌عنوان Provider اصلی استفاده می‌کند. کلید نباید داخل سورس یا `appsettings.json` قرار گیرد.

در Windows از ریشه پروژه اجرا کنید:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\scripts\configure-gemini.ps1
```

سپس API و برنامه Windows را با یک دستور اجرا کنید:

```powershell
.\scripts\run-development.ps1
```

این اسکریپت ابتدا API محلی را روی `http://localhost:5180` اجرا می‌کند و پس از آماده‌شدن API، برنامه MAUI را بالا می‌آورد. برای استفاده از Gemini باید در صفحه Settings گزینه اجازه پردازش AI نیز فعال باشد.

وضعیت Provider بدون نمایش کلید از این مسیر قابل بررسی است:

```text
http://localhost:5180/api/v1/ai/status
```

جزئیات امنیت و راه‌اندازی در `docs/GEMINI_SETUP.md` قرار دارد.

## فعال‌سازی OpenAI به‌عنوان Provider دوم

API بدون کلید هم با Provider محلی کار می‌کند. برای فعال‌سازی OpenAI:

```bash
dotnet user-secrets set "OpenAI:Enabled" "true" --project src/LifeOS.Api
dotnet user-secrets set "OpenAI:ApiKey" "YOUR_KEY" --project src/LifeOS.Api
dotnet user-secrets set "OpenAI:Model" "YOUR_SUPPORTED_MODEL" --project src/LifeOS.Api
```

کاربر نیز باید در صفحه Settings اجازه پردازش AI را فعال کند. کلید Provider داخل اپلیکیشن موبایل ذخیره نمی‌شود.

## نکات مهم قبل از انتشار

- HTTP بدون رمز فقط برای توسعه محلی Android فعال شده است.
- پیش از انتشار باید API روی HTTPS قرار گیرد.
- پیش از عمومی کردن API و اتصال Provider پولی، Authentication اضافه شود.
- Signing، تست دستگاه واقعی، Accessibility QA و ارزیابی هزینه Promptها هنوز مرحله انتشار محصول هستند.

جزئیات بیشتر:

- `docs/ARCHITECTURE.md`
- `docs/DATABASE.md`
- `docs/API.md`
- `docs/PHASE1_ACCEPTANCE.md`
- `docs/BUILD_VALIDATION.md`


## رفع خطای Workload در Windows

برای تشخیص و Build بدون نصب خودکار Workload اجرا کنید:

```powershell
.\scripts\diagnose-build-windows.ps1 -Target Android
```

راهنمای کامل در `docs/MAUI_WORKLOAD_FIX.md` قرار دارد.

## نکته سازگاری SDK و Workload

نسخه توزیعی عمداً فایل فعال `global.json` ندارد. قفل‌کردن `workloadVersion` به یک نسخه مشخص می‌تواند روی سیستم دیگری باعث خطای SDK Resolver شود. فایل `global.json.example` فقط برای قفل اختیاری SDK ارائه شده و نباید بدون هماهنگی محیط CI/Development شامل `workloadVersion` شود.

## ترتیب Providerهای هوش مصنوعی

1. Gemini
2. OpenAI در صورت پیکربندی جداگانه
3. Rule-based local fallback

اگر Backend اجرا نباشد، کلید تنظیم نشده باشد یا سرویس خارجی خطا بدهد، مدیریت Task/Goal/Habit از کار نمی‌افتد و پیشنهادها به حالت محلی برمی‌گردند.

## اجرای اولیه

در Windows منوی کناری همیشه نمایش داده می‌شود. کار را از «تخلیه ذهن»، «کارها»، «اهداف» یا «عادت‌ها» شروع کنید. داشبورد عمداً برای داده خالی برنامه جعلی تولید نمی‌کند و بعد از ثبت حداقل یک کار یا عادت فعال می‌شود.
