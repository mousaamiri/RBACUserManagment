# RBAC User Management API

یک نمونهٔ آموزشی ساده با ASP.NET Core و EF Core برای مدیریت کاربران، نقش‌ها و مجوزها. بررسی دسترسی‌ها در خود پروژه نوشته شده و از کتابخانهٔ آمادهٔ RBAC استفاده نشده است.

## پیش‌نیازها و اجرا

- .NET 10 SDK

```powershell
dotnet run --project .\RbacUserManagement.Api
```

در اولین اجرا، پایگاه دادهٔ SQLite با نام `rbac.db` ساخته می‌شود و اطلاعات نمونهٔ اولیه ثبت می‌شوند. نشانی ریشهٔ API وضعیت اجرا را برمی‌گرداند.

## مدل دسترسی

- `User`: حساب کاربری
- `Role`: نقش کاربر، مانند Admin یا Seller
- `Permission`: مجوز مشخص، مانند `users.read`
- `UserRole`: ارتباط چندبه‌چند کاربر و نقش
- `RolePermission`: ارتباط چندبه‌چند نقش و مجوز

هر درخواست مدیریتی باید شناسهٔ کاربر درخواست‌دهنده را در سرآیند `X-Demo-UserId` بفرستد. سپس برنامه مجوز لازم را از زنجیرهٔ کاربر ← نقش ← مجوز در پایگاه داده پیدا می‌کند. برای شروع، کاربر نمونه با شناسهٔ `1` نقش Admin دارد و تمام مجوزهای نمونه را گرفته است.

این شناسه فقط راه ورود آزمایشی برای یادگیری جریان مجوزدهی است و هویت را احراز نمی‌کند؛ در نتیجه برای انتشار واقعی امن نیست. در نسخهٔ واقعی باید احراز هویت معتبر (برای نمونه JWT یا کوکی امن)، هش رمز عبور، HTTPS، مدیریت خطا و مهاجرت پایگاه داده اضافه شود.

## مجوزهای اولیه

| مجوز | کاربرد |
| --- | --- |
| `users.read` | دیدن فهرست کاربران و نقش‌ها |
| `users.create` | ساخت کاربر |
| `users.update` | ویرایش ایمیل یا فعال‌بودن کاربر |
| `users.delete` | حذف کاربر |
| `roles.manage` | ساخت نقش، نسبت‌دادن نقش به کاربر و مدیریت مجوزهای نقش |

## مسیرهای API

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

برای درخواست‌های مدیریتی نمونه، سرآیند `X-Demo-UserId: 1` را بفرستید. برای نمونه، بدنهٔ ساخت کاربر چنین است:

```json
{
  "userName": "sara",
  "email": "sara@example.com"
}
```

## ساختار پروژه

- `Domain`: موجودیت‌ها و ارتباط‌های اصلی
- `Application`: بررسی دستی مجوزها
- `Infrastructure`: پیکربندی EF Core و SQLite
- `Program.cs`: ثبت سرویس‌ها و مسیرهای API

## Git Flow

شاخهٔ `main` برای نسخه‌های آمادهٔ انتشار و `develop` برای ادغام کارهای روزمره است. هر قابلیت در شاخه‌ای با الگوی `feature/<name>` ساخته می‌شود و پس از بازبینی در `develop` ادغام می‌شود. نسخهٔ آماده از `release/<version>` به `main` می‌رود و اصلاح فوری با `hotfix/<name>` آغاز و سپس به هر دو شاخهٔ `main` و `develop` ادغام می‌شود. این گردش کار با شاخه‌های استاندارد Git اجرا می‌شود و به افزونهٔ Git Flow وابسته نیست.
