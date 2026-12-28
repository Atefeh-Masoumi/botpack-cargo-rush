# راهنمای اجرا و انتشار در گوگل پلی روی لپ‌تاپ خانه

این پروژه طوری ساخته شده که **بدون هیچ خطای کامپایل یا پکیج گمشده‌ای** بلافاصله در **Unity 2022.3 LTS** یا **Unity 6** باز می‌شود.

---

## گام ۱: باز کردن پروژه و ساخت خودکار Scene
1. پروژه را از GitHub کلون یا Pull کنید:
   ```bash
   git clone https://github.com/Atefeh-Masoumi/botpack-cargo-rush.git
   ```
2. در **Unity Hub** روی **Add → Add project from disk** کلیک کنید و پوشه پروژه را انتخاب کنید.
3. بعد از باز شدن Unity، از منوی بالای صفحه بزنید:
   **`BotPack → Auto-Setup Full Game Scene`**
   - این ابزار به‌صورت خودکار یک Scene کامل شامل دوربین ایزومتریک، پس‌زمینه گرادینت استودیویی، HUD مدرن، نوار Fever، اسکله ۵+۱، صف ۳ ستونه کانتینرها، نوار بوسترها، مودال‌های برد/باخت و شبیه‌ساز تبلیغات می‌سازد و در `Assets/Scenes/MainGame.unity` ذخیره می‌کند.
4. دکمه **Play** را بزنید و بازی را تست کنید! (در حالت **Simulator** با رزولوشن `1080×2340` یا `1080×1920` بهترین نما را دارد.)

---

## گام ۲: طراحی مراحل جدید با Level Editor اختصاصی
از منوی بالا بزنید: **`BotPack → Pixel Level Editor`**
- رنگ را انتخاب کنید و روی گرید کلیک/درگ کنید تا مجسمه پیکسلی جدید بکشید.
- تعداد `Linked Pairs`، `Mystery`، `Ice Ratio` و `VIP` را تنظیم کنید.
- روی **Save Level JSON** بزنید؛ فایل جدید مستقیم در `Assets/Resources/Levels/` ذخیره می‌شود و بدون دست زدن به کد وارد بازی خواهد شد!

---

## گام ۳: اتصال واقعی Google AdMob + UMP + Firebase
در حالت پیش‌فرض، پروژه با حالت **Mock** کار می‌کند تا خطای کامپایل نداشته باشید. برای فعال‌سازی تبلیغات واقعی:
1. پکیج **`Google Mobile Ads Unity Plugin`** را ایمپورت کنید (شامل **UMP SDK** برای GDPR کاربران اروپایی).
2. پکیج‌های **`Firebase Analytics`**, **`Firebase Crashlytics`** و **`Firebase Remote Config`** را ایمپورت کنید و فایل `google-services.json` را در `Assets/` بگذارید.
3. در `Project Settings → Player → Scripting Define Symbols` این مقادیر را اضافه کنید:
   - `BOTPACK_ADMOB` (برای فعال‌سازی AdMob واقعی)
   - `BOTPACK_FIREBASE` (برای فعال‌سازی Firebase واقعی)
4. شناسه **App ID** و **Ad Unit IDs** خود را در فایل `Assets/Scripts/Monetization/AdService.cs` قرار دهید *(در طول تست فقط از Test Unit IDهای رسمی گوگل استفاده کنید!)*.

---

## گام ۴: تنظیمات خروجی Google Play (AAB)
1. **File → Build Settings → Android → Switch Platform**
2. در **Player Settings**:
   - Orientation: **Portrait**
   - Scripting Backend: **IL2CPP**
   - Target Architectures: **ARMv7 + ARM64**
   - Target API Level: **Android 16 (API level 36)**
   - Package Name: مثلاً `com.yourstudio.botpackcargorush`
3. یک **Keystore** جدید بسازید و رمز/فایل آن را در جای امن پشتیبان‌گیری کنید *(این فایل را هرگز داخل Git پوش نکنید — در `.gitignore` محافظت شده است)*.
4. تیک **Build App Bundle (Google Play)** را بزنید و خروجی `.aab` بگیرید.

---

## گام ۵: پیشنهادهای ارتقای گرافیک (بعد از تست MVP)
در حال حاضر بازی با اسپرایت‌های رویه‌ای باکیفیت بالا (Generated High-DPI Isometric Sprites) اجرا می‌شود. برای رسیدن به کیفیت استودیویی نهایی می‌توانید:
- اسپرایت‌های دلخواهتان را در **Figma / Illustrator / Aseprite** طراحی کنید و در `Assets/Sprites/` جایگزین کنید.
- فونت انگلیسی/فارسی برند خودتان (مثل **Fredoka** یا **Nunito** برای انگلیسی و **Vazirmatn** برای فارسی) را به جای فونت پیش‌فرض در `UIStyleHelper.cs` قرار دهید.
- در صورت نیاز به تبلیغات بیشتر در مقیاس بزرگ، `AdService.cs` را به **AppLovin MAX** یا **Unity LevelPlay** متصل کنید.
