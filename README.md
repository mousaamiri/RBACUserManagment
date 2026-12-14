# RBAC User Management API

سلام به همگی، امیدوارم حالتون خوب باشه. این پروژه برای یادگیری مدیریت کاربران و کنترل دسترسی بر اساس نقش نوشته شده. نسخهٔ اولیه، یعنی تگ `v1.0.0`، احراز هویت و منطق RBAC را بدون کتابخانهٔ آماده پیاده‌سازی می‌کرد. در این نسخهٔ توسعه‌یافته از ASP.NET Core Identity برای حساب‌ها، رمز عبور و نقش‌ها استفاده می‌کنیم و مجوزهای اختصاصی برنامه را خودمان نگه می‌داریم.

برای دیدن نسخهٔ قبلی:

```powershell
git checkout v1.0.0
```

این دستور مخزن را در حالت detached روی همان تگ قرار می‌دهد. برای ادامهٔ کار از نسخهٔ قبلی، یک شاخهٔ تازه بسازید:

```powershell
git switch -c explore-v1.0.0 v1.0.0
```

## Authentication و Authorization یعنی چی؟

**Authentication (احراز هویت)** یعنی برنامه بررسی می‌کند کاربر کیست؛ در این پروژه ASP.NET Core Identity ثبت‌نام، ورود، هش‌کردن و بررسی رمز عبور را انجام می‌دهد. مسیرهای ورود Identity زیر `/auth` در دسترس هستند.

**Authorization (مجوزدهی)** یعنی بعد از شناختن کاربر، برنامه بررسی می‌کند اجازهٔ انجام درخواست را دارد یا نه. در این پروژه API ابتدا ورود کاربر را اجباری می‌کند و سپس مجوزهایی مثل `users.delete` را از زنجیرهٔ کاربر ← نقش ← مجوز در دیتابیس می‌خواند. پس داشتن حساب به‌تنهایی به معنی داشتن اجازهٔ مدیریت کاربران نیست.

ورود Identity می‌تواند کوکی یا bearer token صادر کند. bearer token داخلی Identity یک JWT استاندارد نیست؛ برای کلاینتی که JWT استاندارد لازم دارد باید احراز هویت JWT را جداگانه پیکربندی کنیم.

## فناوری‌ها و اجرا

- .NET 10 SDK
- ASP.NET Core Identity و EF Core
- Swashbuckle برای Swagger UI و مستند API
- SQLite

```powershell
dotnet run --project .\RbacUserManagement.Api
```

در اولین اجرا، پایگاه دادهٔ مستقل `rbac-identity.db` ساخته می‌شود تا فایل دیتابیس آزمایشی نسخهٔ قبلی با ساختار Identity تداخل نکند. نمونه از `EnsureCreated` برای ساخت پایگاه دادهٔ تازه استفاده می‌کند؛ برای تغییرات بعدی و محیط واقعی، Migrationهای EF Core را تنظیم کنید.

در محیط Development، Swagger UI از مسیر `/swagger` و سند OpenAPI از `/swagger/v1/swagger.json` در دسترس است. پس از ورود، bearer token را از دکمهٔ **Authorize** وارد کنید تا درخواست‌های محافظت‌شده را هم از همان صفحه اجرا کنید.

### ساخت حساب مدیر اولیه

نقش Admin و مجوزهای اولیه ساخته می‌شوند، ولی رمز عبور پیش‌فرضی در پروژه قرار نداده‌ایم. قبل از اولین اجرا، حساب مدیر را با متغیرهای محیطی تنظیم کنید:

```powershell
$env:BootstrapAdmin__Email = "admin@example.com"
$env:BootstrapAdmin__Password = "Strong-Password-2026!"
dotnet run --project .\RbacUserManagement.Api
```

نام کاربری مدیر با ایمیل برابر است. رمز را در فایل‌های پروژه یا Git ثبت نکنید. اگر این متغیرها تنظیم نشوند، می‌توانید از `/auth/register` حساب بسازید، اما آن حساب تا وقتی مدیری آن را به نقش مجاز اضافه نکند، به API مدیریتی دسترسی ندارد.

## مدل دسترسی

- `ApplicationUser`: حساب کاربر مبتنی بر Identity، همراه وضعیت فعال‌بودن
- `ApplicationRole`: نقش Identity، مثل Admin یا Seller
- جدول‌های Identity: اطلاعات حساب، هش رمز عبور و ارتباط کاربر با نقش
- `Permission`: مجوز مشخص برنامه، مثل `users.read`
- `RolePermission`: ارتباط نقش با مجوز

Identity مسئول مدیریت حساب و نقش است. جدول مجوز و بررسی دسترسی به مجوزهای برنامه همچنان در همین پروژه پیاده‌سازی شده‌اند؛ از کتابخانهٔ آمادهٔ RBAC استفاده نشده است.

مجوزهای اولیه:

| مجوز | کاربرد |
| --- | --- |
| `users.read` | دیدن کاربران و نقش‌ها |
| `users.create` | ساخت کاربر |
| `users.update` | ویرایش ایمیل یا فعال‌بودن کاربر |
| `users.delete` | حذف کاربر |
| `roles.manage` | ساخت نقش و مدیریت نسبت نقش‌ها و مجوزها |

## مسیرهای API

ثبت‌نام و ورود توسط Identity فراهم می‌شوند:

| روش | مسیر | کاربرد |
| --- | --- | --- |
| `POST` | `/auth/register` | ساخت حساب |
| `POST` | `/auth/login` | ورود و دریافت نشست یا bearer token |
| `POST` | `/auth/refresh` | تازه‌کردن نشست token-based |

مسیرهای مدیریتی به ورود و مجوز مناسب نیاز دارند:

| روش | مسیر | مجوز |
| --- | --- | --- |
| `GET` | `/api/users` | `users.read` |
| `POST` | `/api/users` | `users.create` |
| `PUT` | `/api/users/{id}` | `users.update` |
| `DELETE` | `/api/users/{id}` | `users.delete` |
| `PUT` | `/api/users/{id}/roles/{roleId}` | `roles.manage` |
| `DELETE` | `/api/users/{id}/roles/{roleId}` | `roles.manage` |
| `GET` | `/api/roles` | `users.read` |
| `POST` | `/api/roles` | `roles.manage` |
| `PUT` | `/api/roles/{id}/permissions/{permissionId}` | `roles.manage` |
| `GET` | `/api/permissions` | `roles.manage` |

برای مثال، بدنهٔ ثبت‌نام Identity شامل ایمیل و رمز عبور است:

```json
{
  "email": "sara@example.com",
  "password": "Strong-Password-2026!"
}
```

برای درخواست‌های API با bearer token، هدر `Authorization: Bearer <access-token>` را بفرستید. در کلاینت‌های مرورگری هم می‌توان از کوکی Identity استفاده کرد.

## ساختار پروژه

- `Domain`: کاربر و نقش Identity به‌همراه مجوزهای اختصاصی RBAC
- `Application`: بررسی مجوز کاربر از روی عضویت‌های Identity و مجوزهای نقش
- `Infrastructure`: DbContext مبتنی بر `IdentityDbContext` و تنظیمات EF Core
- `Program.cs`: ثبت Identity، مسیرهای احراز هویت و APIهای مدیریتی

## Git Flow و نسخه‌ها

شاخهٔ `main` نسخه‌های آمادهٔ انتشار را نگه می‌دارد و `develop` شاخهٔ ادغام قابلیت‌هاست. هر قابلیت در شاخهٔ `feature/<name>` ساخته و بعد از تکمیل به `develop` ادغام می‌شود. هنگام آماده‌شدن انتشار، تغییرات `develop` به `main` ادغام و با یک تگ نسخه مشخص می‌شوند.

نسخهٔ قبلیِ بدون کتابخانه در تگ `v1.0.0` نگه داشته شده است. این نسخهٔ Identity توسعهٔ همان نمونه است و مدل حساب‌ها و روش احراز هویت را به ASP.NET Core Identity منتقل می‌کند.
