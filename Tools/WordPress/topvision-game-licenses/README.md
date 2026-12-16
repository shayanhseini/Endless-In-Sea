# TopVision Game Licenses

افزونه‌ی مستقل WordPress برای صدور و اعتبارسنجی مجوز بازی‌های وب TopVision؛ بدون WooCommerce و بدون ساخت حساب WordPress برای خریدار.

## نصب

1. پوشه را ZIP کنید یا فایل آماده‌ی `topvision-game-licenses.zip` را از بخش Plugins > Add Plugin > Upload Plugin نصب کنید.
2. افزونه را فعال کنید.
3. از منوی **Game Licenses** یک مجوز بسازید.
4. `Customer ID` و `License Key` فقط هنگام ساخت به‌صورت کامل نمایش داده می‌شوند؛ آن‌ها را امن برای خریدار ارسال کنید.

## API

`POST /wp-json/topvision-license/v1/validate`

```json
{
  "customerId": "TV-...",
  "licenseKey": "TVL-...",
  "productSlug": "endless-flying",
  "deviceId": "شناسه‌ی پایدار مرورگر"
}
```

کلید خام در دیتابیس ذخیره نمی‌شود. افزونه محدودیت تعداد دستگاه، انقضا، تعلیق/لغو و rate limit پایه را اعمال می‌کند.

