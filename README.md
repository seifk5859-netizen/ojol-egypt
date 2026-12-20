# دليفري مصر — Egyptian Delivery Life

> لعبة توصيل مصرية أصلية: إنت كابتن دليفري في مدينة شعبية، تبدأ بموتوسيكل صيني قديم وموبايل بسيط وأوضة إيجار، وتكبر طلب ورا طلب.
>
> An original Egyptian delivery-life game: you are a delivery rider in a shaabi city, starting with an old motorbike, a basic phone and a rented room, building your life one order at a time.

**الحالة / Status:** مرحلة 9 (Phase 9) — لعبة قابلة للعب كاملة الحلقة: شغل، مدينة، قصة، أحداث، تخصيص، حفظ. / Playable full loop: jobs, city, story, events, customization, saves.
**المحرك / Engine:** Unity **6000.3.31f1 LTS** · **المشهد / Scene:** `Assets/Scenes/Main.unity`
**التصميم / Design:** [`DESIGN.md`](DESIGN.md) · **صفحة المتجر / Store listing (Arabic):** [`docs/STORE_LISTING_AR.md`](docs/STORE_LISTING_AR.md)

> اللعبة أصلية بالكامل ومستوحاة من نوع ألعاب حياة التوصيل فقط — لا أصول ولا أسماء ولا نصوص منسوخة من أي لعبة أخرى.
> Fully original, inspired only by the delivery-life genre — no copied assets, names, UI or text.

---

## إيه اللعبة؟ / What is it?

افتح تطبيق «وصّلها» على موبايلك، شوف الطلبات القريبة وصافي الربح قبل ما تقبل، اركب الموتوسيكل، استلم ووصّل، واكسب فلوس وخبرة وتقييم. اصرف على البنزين والأكل والتصليح، طوّر الموتوسيكل والبيت واللبس، اتعرّف على أهل الحتة، وخلّص فصول القصة والمهام اليومية والأحداث الموسمية.

Open the fictional «وصّلها» phone app, see nearby offers with **net profit shown before you accept**, ride out, pick up and deliver, and earn cash, XP and rating. Spend on fuel, food and repairs; upgrade your bike, house and outfit; get to know the neighbourhood; finish story chapters, daily quests and seasonal events.

الاقتصاد مصمم ضد الطحن (anti-grind): أجر سخي، وقت توصيل بهامش كبير، التأخير بيقلل الأجر مش بيلغي الطلب عند الباب، ورفض أي طلب من غير عقوبة.
The economy is deliberately anti-grind: generous pay, timers with a big buffer, late delivery reduces pay instead of cancelling at the doorstep, and declining an offer costs nothing.

---

## المميزات (حتى مرحلة 9) / Features (as of Phase 9)

### الشغل / Jobs — 17 نوع طلب / 17 job types
أكل، راكب، طرد، بقالة/سوبر ماركت، صيدلية، مستندات، ورد، مساعدة نقل أثاث، أنبوبة غاز، مياه، عزومة/فرح (متعدد الوقفات)، راكب VIP (بيفتح بالمستوى/التقييم)، مشاوير، فطار/إفطار، توصيلة مدرسة، حيوان للبيطري، وتوصيلة بطارية (jump-start).

Food, passenger, parcel, grocery, pharmacy, documents, flowers, furniture help, gas cylinder, water, wedding/party catering (multi-stop), VIP passenger (level/rating gated), errands, iftar, school run, pet-to-vet, and jump-start.

- عروض على الموبايل فيها الأجر والصافي التقريبي والمسافة قبل القبول، وخريطة مصغرة وعلامة GPS.
- معدّلات على الطلب: ذروة غدا (12–15) وعشا (19–23)، وردية ليل، مطر، زبون دائم، حاجة قابلة للكسر/راحة راكب (درجة عناية)، تغيير عنوان أو إكرامية موعودة في نص الطلب، انتظار تجهيز، ووقفة إضافية.
- Phone offers show pay, estimated net and distance before accepting, with minimap + GPS marker. Modifiers include lunch/dinner rush, night shift, rain bonus, regular customers, fragile/passenger care score, mid-job address change or promised tip, pickup wait, and extra stops.

### المدينة / City — 4 أحياء ومعالم / 4 districts & landmarks
مدينة إجرائية (procedural) بأربعة أحياء: **شعبي، سوق، على النيل (riverside)، وجديد** — عمارات ببلكونات وتكييفات وخزانات مياه وأطباق دش وغسيل منشور وأبراج حمام، ومحلات أرضية بيافطات عربية، وحواري، وإشارات مرور، وميكروباصات وتوكتوك وتاكسي ونقل وبك أب وعربيات شرطة، ومشاة على الأرصفة.

A procedural city with four districts — **shaabi, market, riverside and new** — balconies, AC units, roof water tanks, satellite dishes, laundry lines and pigeon coops, ground shops with Arabic signage, alleys, traffic lights, microbuses, tuk-tuks, taxis, trucks, pickups and police cars, and sidewalk pedestrians.

- **الجامع:** قبة ومئذنة وحوش بسور وبوابة.
- **الكورنيش والنيل:** ممشى وسور ونخل وفلوكات بتتهز والبر التاني وكوبري مشاة فوق مصب الترعة.
- **الترعة الشرقية والكوبري:** كوبري طريق مقوّس ينفع يتركب عليه بالموتوسيكل، وهويس وحقول وبوص.
- **السوق:** مظلات مخططة مائلة وفوانيس وخضار وعربيات يد وركن قهوة وقماش تظليل وبوابات دخول.
- **Mosque** (dome, minaret, walled courtyard), **corniche/Nile** (promenade, railing, palms, bobbing feluccas, far bank, canal-mouth footbridge), **east canal + arched rideable road bridge** (sluice, fields, reeds), and an **expanded market** (striped sloped awnings, lanterns, produce, handcarts, ahwa corner, shade cloth, entrance arches).

### القصة والشخصيات / Story & NPCs
قصة من **10 فصول** بالعامية المصرية على لسان شخصيات واقفة في أماكن حقيقية في المدينة، وكل فصل بيفتح بعدد طلبات ويدفع فلوس وخبرة أول مرة: الحاج محمود (القهوة)، عم حسن (البقّال)، أستاذة منى (الصيدلانية)، الأسطى رمضان (الميكانيكي)، الحاجة أم كريم (الكشري)، الشيخ عبد الرحمن (الجامع)، كابتن سيد (سواق الميكروباص)، عم فؤاد (بتاع الشاي على الكورنيش)، نادية (محل الموبايلات)، أستاذ وليد (مدير «وصّلها»).

A **10-chapter** Egyptian-dialect story told by NPCs standing at real city spots; each chapter unlocks by jobs done and pays cash + XP on first completion (ahwa owner, grocer, pharmacist, mechanic, koshary cook, mosque sheikh, microbus driver, corniche tea seller, mobile-shop owner, and the «وصّلها» manager). Plus a rotating daily quest (8 kinds) and a weekly target.

### أماكن تدخلها / Walk-in interiors & services
خمس أوض تدخلها على رجليك: **بيتك، محل الكشري، القهوة، الصيدلية، الورشة** (شاي/قهوة ودواء بيجددوا الطاقة، وتصليح الورشة بنص التمن لما تدخل بنفسك). وخدمات سريعة عند علامات في الشارع: بنزينة، ورشة، مطعم، بيت (نوم)، محل هدوم، وسمسار بيوت.

Five walk-in rooms — **home, koshary shop, ahwa, pharmacy, workshop** (tea/coffee and medicine restore stamina; walking into the workshop halves repair price) — plus instant street services: petrol station, repair, food, rest/sleep, clothes shop and house broker.

### أحداث موسمية / Seasonal events
حدث بيلف حسب يوم اللعبة، وكل حدث فيه لعبة مصغرة بنقاط تفتيش (checkpoint) بوقت سخي ومكافأة فلوس وخبرة ومن غير عقوبة على الفشل:

- **رمضان:** حبال فوانيس فوق الشوارع الرئيسية — نوّر 8 فوانيس.
- **فرح:** زفة مزينة بتلف حوالين البلوك — عدّي من 6 بوابات قصاصات ملونة.
- **زحمة السوق:** اجمع 10 صناديق منوّرة حوالين شارع السوق.

A rotating daily event with a checkpoint mini-game (generous timer, cash + XP reward, failure never punishes): **Ramadan** lantern strings (light 8 lanterns), **Wedding** decorated convoy (ride through 6 confetti gates), and **Market rush** (grab 10 glowing crates).

### تطوير وتخصيص / Upgrades & customization
- **5 مستويات موتوسيكل و4 مستويات بيت**، والتطوير باين بعينك: رف ومرايات، بربريز، لمسات دهبي وأنوار، شريط نيون تحت الموتوسيكل؛ والبيت بيزيد عفش ودهان وتكييف وتلفزيون وزرع ويافطة أحلى.
- **دهان الموتوسيكل:** 10 ألوان. **لبس السواق:** 6 أطقم (قميص وبنطلون وخوذة). التخصيص مجاني وبيتحفظ.
- **5 bike tiers and 4 house tiers, visibly upgraded** (rack/mirrors → windshield → gold trim/lights → neon underglow; home gains furniture/paint/AC/TV/plants and a nicer facade sign). **10 bike paints** and **6 outfit presets**, free and persisted.

### وضع التصوير / Photo mode
كاميرا حرة بتلف حوالين اللاعب (سحب للتدوير، عجلة/قرص/أزرار للزوم)، و6 فلاتر: طبيعي، دافي، بارد، سيبيا، غروب، ليلي. الصورة بتتحفظ PNG في مجلد `Screenshots` داخل بيانات اللعبة على الجهاز.

Free orbit camera (drag to orbit, scroll/pinch/buttons to zoom) with 6 filters — natural, warm, cold, sepia, sunset, night. Captures save as PNG under `Screenshots` in the app's persistent data path.

### بروفايل وإنجازات وترتيب / Profile, achievements & leaderboard
شاشة بروفايل بإحصائياتك، و**19 إنجاز** بمكافآت (أول طلب، 50 طلب، أول ألف جنيه، 50 كم، 100 كم/س، سواقة في المطر، تقييم 5 نجوم…)، وجدول ترتيب **محلي** ضد سواقين منافسين مصريين خياليين بتعديهم كل ما طلباتك تزيد.

Profile stats, **19 rewarded achievements** (first job, 50 jobs, first 1,000 EGP, 50 km, 100 km/h, rain riding, 5-star rating…), and a **local** leaderboard against fictional Egyptian rival riders you overtake as your job count grows.

### الحفظ / Save slots
**3 خانات حفظ** محلية (التبديل بيحفظ الحالي ويحمّل التاني)، وتصدير/استيراد JSON عن طريق النسخ واللصق — جاهز للسحابة مستقبلًا، لكن مفيش سيرفر سحابي حاليًا. الحفظ ذري (atomic) عشان قطع اللعبة فجأة ما يبوّظش الملف.

**3 local save slots** (switching saves current, loads the other) plus JSON export/import via clipboard — cloud-ready payload, but no cloud server yet. Writes are atomic so a sudden kill can't corrupt the save.

### إتاحة / Accessibility
نص كبير، ألوان آمنة لعمى الألوان (لعلامات اللعبة)، تقليل الوميض، وحجم واجهة قابل للتعديل — وكلها بتتحفظ.

Big text, colourblind-safe markers, reduce flashing, and adjustable UI scale — all persisted.

### طقس وشرطة وليل ونهار / Weather, police & day cycle
- **طقس** بيتبدل ببطء: صافي، غائم، مطر، تراب — وبيأثر على تماسك الطريق (المطر والرمل بيزحلقوا) وعلى الإضاءة والضباب.
- **شرطة مرور خفيفة:** المخالفة بتتحسب بس لو عربية شرطة قريبة وشايفاك (سرعة أو كسر إشارة حمرا). أول مرة تحذير، والتكرار غرامة صغيرة بسقف فلوسك (عمرك ما تنزل تحت الصفر)، والتحذير بيتنسي بعد دقيقتين سواقة نضيفة.
- **يوم كامل في 12 دقيقة** حقيقية، بذروة طلبات الغدا والعشا ووردية ليل بأجر أعلى، وليل مقروء بأنوار شوارع دافية مش ضلمة سودا.
- **Weather** cycles slowly (clear/cloudy/rain/dust) and affects road grip, light and fog. **Light-touch police** only count offences a nearby line-of-sight car can see (speeding/red light): warning first, then a small fine capped at your cash, forgiven after two clean minutes. A **full day in 12 real minutes** with lunch/dinner rush and a better-paid night shift; nights stay readable with warm street lamps.

### شرح وإعدادات وجودة / Tutorial, settings & quality
- شرح بداية بالعربي من **7 خطوات** أول مرة، ينفع يتخطى ويتعاد من الإعدادات.
- قائمة إيقاف/إعدادات: مستوى الموسيقى والمؤثرات، حساسية الكاميرا، وإعادة الشرح.
- جودة رسوميات **منخفضة/متوسطة/عالية** (ظلال، دقة عرض، مسافة رسم، تنعيم حواف) كسقف، وفوقها تكييف ديناميكي للدقة لو الفريمات نزلت. الهدف 60 فريم على موبايل متوسط ومتقلش عن 30 — ده هدف تصميم، مش قياس على جهاز حقيقي لسه (شوف «حدود معروفة»).
- **7-step** first-run Arabic tutorial (skippable, replayable from settings). Pause/settings for music/SFX volume and camera sensitivity. **Low/Medium/High** graphics presets (shadows, resolution scale, cull distance, AA) as a ceiling with dynamic resolution scaling underneath; 60 fps on a mid phone (never below 30) is the design target, not yet a real-device measurement (see Known limits).

### صوت / Audio
موسيقى ومؤثرات مولّدة برمجيًا (synthesized): صوت موتور بيتبع السرعة والبنزين، كلاكسات مرور مكانية، أجواء سوق وهدوء حوالين الجامع، وأصوات واجهة للقبول والرفض وتنبيه الطلبات.

Synthesized music and SFX: engine pitch follows speed and throttle, spatial traffic horns, market ambience and a quiet zone around the mosque, UI accept/decline/offer-ping sounds.

---

## التحكم / Controls

### كيبورد وماوس / Keyboard & mouse

| الزر / Key | الفعل / Action |
|---|---|
| `W` / `↑` | بنزين (أو مشي لقدام) / Throttle (or walk forward) |
| `S` / `↓` | فرملة خفيفة/رجوع / Reverse (or walk back) |
| `A` `D` / `←` `→` | توجيه / مشي جانبي / Steer / strafe |
| `Space` | فرامل / Brake (also advances story dialogue) |
| `Shift` | جري على رجليك / Run on foot |
| `F` | انزل / اركب الموتوسيكل / Mount / dismount |
| `E` | تفاعل: باب، كاونتر، شخصية قصة / Interact: door, counter, story NPC |
| `Enter` | السطر اللي بعده في الحوار / Next dialogue line |
| `Esc` / `P` | إيقاف وإعدادات / Pause & settings |
| `Esc` / `C` | خروج من وضع التصوير / Exit photo mode |
| زر الماوس اليمين + سحب / Right mouse + drag | تدوير الكاميرا / Orbit camera |
| عجلة الماوس (في التصوير) / Scroll (photo mode) | زوم / Zoom |

> ملحوظة: التفاعل بـ `E` ينفع كمان بالوقوف مكانك ثانية ونص جنب الباب أو الشخصية (مريح للمس).
> Note: `E` interactions also trigger by standing still for 1.5s next to the door/NPC (touch-friendly dwell).

### لمس / Touch (on-screen buttons)

- **بنزين ▲** و**رجوع ▼** على اليمين، **◀ ▶** للتوجيه و**فرامل** على الشمال، و**📣** كلاكس، و**انزل/اركب**.
- أزرار واجهة: **📱 طلبات** (الموبايل)، **⚙ إعدادات**، **👤 بروفايل**، **🎨 تخصيص**، **📸 تصوير**، **💾 حفظ**.
- في وضع التصوير: اسحب للتدوير وقرص (pinch) أو أزرار `+ / −` للزوم.
- **Throttle/reverse** on the right, **steer ◀ ▶** and **brake** on the left, horn and mount/dismount buttons, plus phone/settings/profile/customize/photo/save buttons. Photo mode: drag to orbit, pinch or `+ / −` to zoom. Touch buttons also work with the mouse.

---

## التشغيل والبناء / How to open & build

### فتح المشروع / Open the project
1. ثبّت **Unity 6000.3.31f1 LTS** (نفس نسخة المشروع في `ProjectSettings/ProjectVersion.txt`) من Unity Hub، وفعّل ترخيص Unity بتاعك.
2. افتح مجلد المشروع ده في Unity Hub (**Add → Add project from disk**).
3. افتح المشهد **`Assets/Scenes/Main.unity`** ودوس **Play**.
4. المشهد نفسه فاضي تقريبًا: فيه GameObject واحد عليه مكوّن **`Bootstrap`** (`Assets/Scripts/Core/Bootstrap.cs`) وهو اللي بيبني المدينة واللاعب والموتوسيكل والمرور والمشاة والواجهة وقت التشغيل. لو المشهد اتمسح، تقدر تعيد بناءه من قائمة **OjolEgypt → Build Main Scene** في المحرر.

1. Install **Unity 6000.3.31f1 LTS** (the project's version in `ProjectSettings/ProjectVersion.txt`) via Unity Hub and activate your own Unity licence.
2. Open this folder in Unity Hub (**Add → Add project from disk**).
3. Open **`Assets/Scenes/Main.unity`** and press **Play**.
4. The scene is nearly empty by design: one GameObject with the **`Bootstrap`** component (`Assets/Scripts/Core/Bootstrap.cs`) builds the city, player, bike, traffic, pedestrians and UI at runtime. If the scene is ever lost, rebuild it via the editor menu **OjolEgypt → Build Main Scene**.

الحزم المستخدمة (`Packages/manifest.json`): uGUI، TextMeshPro، Input System، ووحدات Unity الأساسية (فيزياء، صوت، أنيميشن، جسيمات، تحويل صور). مفيش حزم خارجية تانية.
Packages (`Packages/manifest.json`): uGUI, TextMeshPro, Input System, and built-in Unity modules (physics, audio, animation, particles, image conversion). No other third-party packages.

### بناء APK محليًا / Build an APK locally
من Unity: **File → Build Profiles / Build Settings → Android → Build** (المشهد `Main.unity` هو مشهد البناء). هتحتاج Android Build Support (SDK/NDK/OpenJDK) مثبّتة مع نفس نسخة المحرر من Unity Hub.

In Unity: **File → Build Profiles / Build Settings → Android → Build** (`Main.unity` is the build scene). You need Android Build Support (SDK/NDK/OpenJDK) installed for the same editor version via Unity Hub.

### بناء APK عبر GitHub Actions / APK via GitHub Actions
فيه workflow جاهز: [`.github/workflows/build-android.yml`](.github/workflows/build-android.yml) بيبني APK أندرويد بـ `game-ci/unity-builder` ويرفعه كـ artifact اسمه `OjolEgypt-APK`.

- التشغيل **يدوي بس** (`workflow_dispatch`): من تبويب **Actions** في GitHub اختار **Build Android APK → Run workflow**. مش بيشتغل تلقائيًا مع كل push.
- قبل أول تشغيل، **صاحب الريبو** لازم يضيف 3 أسرار في **Settings → Secrets and variables → Actions**:
  - `UNITY_LICENSE` — محتوى ملف ترخيص Unity (`.ulf`) بتاعه.
  - `UNITY_EMAIL` — إيميل حساب Unity.
  - `UNITY_PASSWORD` — باسورد حساب Unity.
- **ممنوع منعًا باتًا** تحط أي بيانات اعتماد (ترخيص/إيميل/باسورد) في الكود أو في أي ملف داخل الريبو — الأسرار مكانها إعدادات GitHub بس، وصاحب الريبو هو اللي بيحطها بنفسه.

A ready workflow, [`.github/workflows/build-android.yml`](.github/workflows/build-android.yml), builds an Android APK with `game-ci/unity-builder` and uploads it as the `OjolEgypt-APK` artifact.

- **Manual only** (`workflow_dispatch`): GitHub **Actions** tab → **Build Android APK → Run workflow**. It never runs automatically on push.
- Before the first run, the **repo owner** must add three secrets under **Settings → Secrets and variables → Actions**: `UNITY_LICENSE` (contents of their Unity `.ulf` licence file), `UNITY_EMAIL`, and `UNITY_PASSWORD`.
- **Never commit credentials** (licence/email/password) to code or any file in the repo — secrets live only in GitHub settings and are set by the owner personally.

---

## هيكل المشروع / Project structure

```text
ojol-egypt/
├── Assets/
│   ├── Scenes/Main.unity        # مشهد البناء الوحيد (Bootstrap) / sole build scene
│   ├── Scripts/                 # 40 سكربت C# / 40 C# scripts
│   │   ├── Core/                # Bootstrap, GameManager, SaveSystem, PerformanceManager
│   │   ├── City/                # CityGenerator (مدينة + معالم + أماكن) / city, landmarks, places
│   │   ├── Jobs/                # JobSystem, JobMarker (17 نوع طلب) / 17 job types
│   │   ├── Economy/             # EconomySystem (اقتصاد ضد الطحن) / anti-grind economy
│   │   ├── Player/              # PlayerController, RiderAnimator
│   │   ├── Vehicle/             # MotorbikeController
│   │   ├── AI/                  # TrafficAI, PedestrianAI + variants
│   │   ├── Systems/             # قصة، أحداث، شرطة، تخصيص، تصوير، إنجازات، داخلي…
│   │   │                        # story, events, police, customization, photo, achievements, interiors…
│   │   ├── UI/                  # HUD, PhoneUI, Minimap, Tutorial, Settings, Profile, SaveSlots, ArabicShaper
│   │   └── World/               # DayCycle, WeatherSystem
│   ├── Editor/                  # BuildScene + اختبارات مراحل / scene builder + phase play tests
│   ├── Resources/               # موديلات FBX وأصوات وخطوط وواجهة بتتحمّل وقت التشغيل
│   │                            # runtime-loaded FBX models, audio, fonts, UI
│   └── Art/ Audio/ Materials/ Models/ Prefabs/   # أصول فنية / art assets
├── ArtSource/                   # ملفات Blender المصدرية وسكربتات البناء / .blend sources + build scripts
├── tools/                       # توليد الصوت وفن الواجهة (Python) / audio & UI-art generators
├── docs/                        # صفحة متجر + صور / store listing + art preview
├── .github/workflows/           # بناء APK يدوي / manual APK workflow
├── Packages/ ProjectSettings/   # إعدادات Unity / Unity config
└── DESIGN.md                    # وثيقة التصميم / design document
```

أغلب اللعبة بتتبنى وقت التشغيل من الكود (مدينة إجرائية وواجهة برمجية)، والموديلات الجاهزة قليلة وموجودة في `Assets/Resources/Models/` (موتوسيكل، سواق، ميكروباص، توكتوك، 3 محلات).
Most of the game is built at runtime from code (procedural city, code-built UI); the few authored models live in `Assets/Resources/Models/` (bike, rider, microbus, tuk-tuk, 3 shops).

---

## حدود معروفة (بصراحة) / Known limits (honestly)

- **جرافيك بسيط مقصود:** ستايل low-poly بأشكال بدائية (primitives) وموديلات Blender قليلة. دي مش لعبة واقعية ولا قريبة منها، والتفاصيل مرسومة بالألوان والأشكال مش بخامات عالية الدقة.
- **مدينة واحدة:** خريطة واحدة بأربعة أحياء، من غير مدن أو خرائط إضافية لسه، والداخلي أوض منفصلة بتنتقل لها من الباب (مش دخول سلس من الشارع).
- **أوفلاين بالكامل:** مفيش لعب جماعي ولا حسابات ولا سيرفرات. جدول الترتيب محلي ضد منافسين خياليين، و«النسخ الاحتياطي السحابي» حاليًا تصدير/استيراد JSON يدوي بس.
- **مفيش إعلانات مدمجة:** مفيش SDK إعلانات في المشروع أصلًا، فمفيش إعلانات إجبارية. أي مكافأة اختيارية مستقبلية لازم تفضل اختيارية.
- **الأداء على موبايل حقيقي لسه ما اتقاسش:** اختبارات المراحل شغالة في وضع batchmode على كمبيوتر، وهدف 60 فريم على موبايل متوسط هدف تصميم. الـ APK عبر GitHub Actions مش هيتبني غير لما صاحب الريبو يحط أسرار Unity بنفسه.
- **العربي بحل مخصص:** النص العربي بيترسم بمشكّل (shaper) مكتوب في المشروع لواجهة Unity القديمة، والتشكيل (tashkeel) بيتشال، والإيموجي بيتحول لرموز نصية أو بيتحذف لو الخط معندوش رسمه.
- **ذكاء اصطناعي بسيط:** المرور والمشاة بيتبعوا مسارات وقواعد بسيطة (فرملة ولف في التقاطعات وتفادي)، مش محاكاة مرور كاملة.
- **منصة واحدة مستهدفة:** أندرويد هو الهدف؛ مفيش إعداد بناء iOS في المشروع حاليًا.

- **Deliberately simple graphics:** stylized low-poly primitives plus a few Blender models. Not realistic and not trying to be; detail comes from colour and shape, not high-res textures.
- **One city:** a single map with four districts, no extra cities/maps yet, and interiors are separate rooms reached through a door teleport (no seamless street-to-room entry).
- **Fully offline:** no multiplayer, accounts or servers. The leaderboard is local against fictional rivals, and "cloud backup" is manual JSON export/import only.
- **No ads integrated:** there is no ads SDK in the project at all, so no forced ads. Any future optional rewarded bonus must stay optional.
- **Real-device performance not yet measured:** phase play tests run in batchmode on a PC; 60 fps on a mid phone is a design target. The GitHub Actions APK will not build until the repo owner sets the Unity secrets personally.
- **Custom Arabic text handling:** Arabic is rendered by an in-project shaper for legacy Unity UI; diacritics (tashkeel) are stripped and emoji are mapped to text symbols or dropped when the font lacks them.
- **Simple AI:** traffic and pedestrians follow lanes and simple rules (braking, intersection turns, fleeing fast bikes), not a full traffic simulation.
- **One target platform:** Android is the target; there is no iOS build setup in the project currently.

---

## تاريخ المراحل / Phase history

ملخص من سجل Git — التفاصيل الكاملة في `git log`:
Summary from the Git history — full detail in `git log`:

| المرحلة / Phase | اللي اتعمل / What landed |
|---|---|
| 1 | تصميم + أنظمة أساسية: مدينة، فيزياء موتوسيكل، مرور/مشاة، شغل، اقتصاد، واجهة، أداء |
| 2 | فن Blender (موتوسيكل/سواق/ميكروباص/توكتوك/محلات)، واجهة، صوت مولّد |
| 3 | ترخيص Unity، دمج الموديلات، مشهد Main، اختبار لعب ولقطة |
| 4 | أحياء وسوق وأماكن موسعة، HUD/موبايل/خريطة/لمس/صوت، مهام، تقسيم المدينة وتجميع الشبكات |
| 5 | تشكيل عربي وخط، طقس، شرطة، إنجازات، داخلي يدخل، تنوع عربيات ومشاة، أنيميشن سواق |
| 6 | تفاصيل مدينة وإشارات وكاميرا، 5 أنواع شغل جديدة ومهام وإعادة توازن، إصلاحات وأداء |
| 7A | معالم: جامع، كورنيش/نيل، ترعة وكوبري، سوق موسع |
| 7B | شرح بداية عربي، إعدادات/إيقاف، جودة رسوميات منخفضة/متوسطة/عالية |
| 7C | تنوع مشاة وعربيات، تلميع صوت، تحقق توازن ضد الطحن، صيد أخطاء |
| 8 | قصة 10 فصول وشخصيات، داخلي قهوة/صيدلية/ورشة، دهان ولبس، وضع تصوير، بروفايل/إنجازات/ترتيب محلي |
| 9 | أحداث رمضان/فرح/سوق بألعاب مصغرة، 4 أنواع شغل جديدة، تطوير باين للموتوسيكل والبيت، 3 خانات حفظ وتصدير/استيراد، إتاحة |

