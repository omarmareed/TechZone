# TechZone

## Local setup

1. Extract the entire archive, open TechZone.sln in Visual Studio with the .NET 8 SDK and run the TechZone HTTPS profile. The first build restores NuGet dependencies. Use https://localhost:7284/ .
2. SQLite tables, roles, demo users and the catalog are initialized on first startup. The source archive contains no customer database or private API keys.
3. For the required AI integration, use Manage User Secrets on the TechZone project. Set AI:Key to a Gemini key. Alternatively configure a lecturer-approved compatible endpoint and model. Restart the project and verify the chat. Offline search alone does not demonstrate API integration.
4. Demo customer omar@techzone.test / Shop!2027. Second customer maya@techzone.test / Shop!2027. Administrator admin@techzone.test / Admin!2027. These are localhost demo credentials only.
5. In DevTools, inspect POST /AI/Ask, its JSON payload and response. Verify that mode is AI. Simulate API failure returns 503. Browsing and checkout remain available. The provider call is made by Services/Assistant.cs on the server.
6. See Tests/README.md for automated checks. All payments are simulated. Email defaults to private previews. External SMTP is optional.

## نسخة الإضافات السبع

فك الضغط أولًا. افتح TechZone.sln ثم Ctrl + F5 أو شغّل Start.cmd. التعليمات الأساسية والحسابات تحت هذا القسم.

لنقل بيانات النسخة السابقة، أغلق تشغيل الموقعين وخذ نسخة احتياطية من ملفات TechZone.db وملحقاتها الموجودة بجانب TechZone.csproj. انسخها معًا إلى مجلد المشروع الجديد قبل أول تشغيل. تجنب استبدال قاعدة جديدة فيها بيانات تحتاجها. أول تشغيل يضيف الجداول الجديدة ويحافظ على بيانات النسخة السابقة.

### تجربة الميزات في المناقشة

1. افتح Ask Zone. اسأل عن منتج ثم أغلق الصفحة وافتحها بنفس الحساب. تظهر آخر 50 محادثة قصيرة مع بيانات المنتجات الحالية. الزائر يرى آخر 20 سؤالًا في جلسته. زر Clear history يمسح سجل المستخدم الحالي فقط.
2. اشترِ iPhone 13 Pro بحساب زبون واضغط شعار TechZone. يظهر قسم Recommended for you تحت البانر عندما تتوفر اقتراحات. يعرض حتى ثلاثة منتجات من فئات مشترياتك المدفوعة حسب الكمية ثم قرب السعر من متوسط سعر الوحدة. يستبعد الطلبات الملغاة والمنتجات التي اشتريتها والمخفية والنافدة. يعمل محليًا بدون مفتاح أو فتح المحادثة. يختفي أثناء البحث والفلترة.
3. اضغط Add to cart من بطاقة المساعد. جرّب الرفض ثم القبول. يضيف القبول قطعة واحدة بعد فحص المخزون في الخادم. عدّل الكمية من السلة.
4. بدّل لغة المحادثة من Auto إلى العربية أو עברית أو English. جرّب «لابتوب أقل من 800 دولار مع 16 جيجا رام» و«מחשב נייד עד 800 דולר עם 16 גיגה זיכרון». تبقى الأسماء والمواصفات بلغة قاعدة البيانات. يدعم البحث المحلي عبارات محددة. فعّل AI للأسئلة الحرة.
5. افتح Orders ثم Email notifications لمعاينة تأكيد الشراء وتغيير الحالة والإلغاء. الرسائل خاصة بصاحب الحساب. حسابات الاختبار التي تنتهي بـ .test تستخدم المعاينة المحلية دائمًا.
6. من Orders افتح اسم المنتج ثم Customer reviews. اختر من 1 إلى 5 واكتب تعليقًا. لكل زبون تقييم واحد قابل للتعديل لكل منتج دفع ثمنه. يظهر الاسم الأول للجمهور مع التعليق.
7. من Orders اضغط Cancel order لطلب Pending أو Processing. يرجع المخزون لكل صنف مرة واحدة. لا يمكن الإلغاء بعد الشحن أو إعادة فتح الطلب الملغى. يزول التقييم إذا لم يبقَ للمنتج شراء صالح لهذا الزبون. يحتفظ سجل الطلبات بالأصل، وتبقى إحصائية الشعبية مبنية على عمليات الدفع الناجحة حسب تعريف المشروع.

### تفعيل إرسال البريد

الوضع الافتراضي Local preview. لتفعيل الإرسال استخدم Manage User Secrets في Visual Studio. ادمج Mail وAI في نفس ملف الأسرار واضبط بيانات مزودك الذي يدعم SMTP مع STARTTLS. لا تضع أي كلمة مرور في ملفات المشروع.

```json
{
  "AI": { "Key": "YOUR_GEMINI_KEY" },
  "Mail": {
    "Enabled": true,
    "Host": "smtp.example.org",
    "Port": 587,
    "From": "your-address@example.org",
    "User": "your-address@example.org",
    "Password": "YOUR_SMTP_PASSWORD"
  }
}
```

أعد التشغيل وسجّل حساب زبون ببريدك الحقيقي. الرسائل الجديدة فقط تدخل قائمة الإرسال. أبقِ التطبيق مفتوحًا أثناء الإرسال. Sent to SMTP تعني أن الخادم قبل الرسالة، ولا تؤكد وصولها لصندوق الوارد. إذا فشل الإرسال يحاول البرنامج مرتين إضافيتين. تبقى العملية الشرائية محفوظة. للاختبار المحلي راجع Tests/README.md.

# TechZone | دليل التشغيل

متجر إلكترونيات تعليمي يعمل على localhost. الواجهة بالإنجليزية والأسعار بالدولار. المدفوعات تجريبية بالكامل.

## تشغيل المشروع على Windows

1. فك ضغط الملف بالكامل في مجلد قابل للكتابة.
2. استخدم Visual Studio مع حزمة ASP.NET and web development و.NET 8 SDK.
3. افتح TechZone.sln واختر TechZone ثم Ctrl + F5. وافق على شهادة HTTPS المحلية إذا طُلبت. يحتاج الاسترجاع الأول لحزم NuGet إلى إنترنت.
4. افتح https://localhost:7284 إذا لم يفتح المتصفح. يمكن تشغيل Start.cmd من المجلد نفسه كبديل لفتح Visual Studio.
5. يتولى التطبيق إنشاء TechZone.db والجداول و30 منتجًا في 5 فئات. الصور والخط محفوظة محليًا. لا تحتاج إلى SSMS أو أوامر migrations.

| الدور | البريد | كلمة المرور |
|---|---|---|
| مدير | admin@techzone.test | Admin!2027 |
| زبون | omar@techzone.test | Shop!2027 |
| زبون آخر | maya@techzone.test | Shop!2027 |

الحسابات أعلاه للتجربة على جهازك فقط. أي حساب جديد مسجل من الموقع يأخذ دور Customer. استخدم نافذة خاصة للحساب الثاني. المدير يملك واجهة إدارة ولا يشتري من حساب الإدارة.

## تفعيل المساعد المطلوب للمناقشة

بدون إعداد الخدمة يظهر Offline catalog search، وهو بحث بقواعد محلية فقط. فعّل خدمة AI قبل المناقشة. لا تضع المفتاح في ملفات التسليم أو في المتصفح.

1. احصل على مفتاح Gemini في https://aistudio.google.com/apikey أو استخدم خدمة وافق عليها المحاضر.
2. في Solution Explorer اضغط يمين على مشروع TechZone واختر Manage User Secrets.
3. ضع في ملف الأسرار المحلي النص التالي مع استبدال القيمة بمفتاحك ثم أعد تشغيل المشروع.

```json
{
  "AI": {
    "Key": "YOUR_GEMINI_KEY"
  }
}
```

يختار الخادم نموذج Flash تلقائيًا من قائمة النماذج. لتحديد نموذج بعينه أضف الحقل Model بجوار Key باسم نموذج متاح لحسابك. ظهور AI في رأس المحادثة يعني أن إعداد الخدمة موجود. أرسل سؤالًا وتأكد أن الرد ناجح. إذا ظهرت 503 افحص المفتاح والنموذج والحصة والاتصال، وألغِ خيار Simulate API failure.

يمكن استخدام خدمة محلية معتمدة تدعم صيغة OpenAI Chat Completions. ابدأ الخدمة بنفسك، ثم استبدل إعداد AI في User Secrets بالمثال التالي بعد ضبط اسم النموذج والرابط. لا ترسل مفتاح Gemini إلى خدمة أخرى.

```json
{
  "AI": {
    "Endpoint": "http://localhost:11434/v1/chat/completions",
    "Model": "YOUR_LOCAL_MODEL",
    "UseLocalEndpoint": true,
    "Key": ""
  }
}
```

ترسل الخدمة السؤال وبيانات الكتالوج المعروض فقط. تتلقى معرّفات منتجات ونوع الطلب. يتحقق الخادم من البيانات ويعرض أسعار قاعدة البيانات ومواصفاتها. تظهر المنتجات النافدة عند الاستعلام عن مخزونها، ولا تُقترح للشراء.

## سيناريو المناقشة

1. كزائر افتح Ask Zone. من F12 افتح Network ثم Fetch/XHR. جرّب الأسئلة التالية.
   - Laptop under $800 with 16 GB RAM
   - Compare iPhone 13 Pro and Galaxy S10
   - How much is the Lenovo Yoga 920?
   - Is the Oppo K1 in stock?
   - What is the battery capacity of the MacBook Pro 14?
   - Laptop under $5
2. افتح Ask واشرح POST إلى /AI/Ask وJSON في Payload وResponse وHTTP 200. اتصال الخادم الخارجي من Services/Assistant.cs ولا يظهر مفتاحه في Network. فعّل Simulate API failure لتحصل على 503، ثم تابع التصفح والشراء.
3. افتح صفحتي منتجين لإظهار Recently viewed باستخدام Session. سجّل الدخول وراقب Cookie الحساب. اعرض GET للكتالوج وPOST لإضافة منتج.
4. غيّر كمية السلة ثم Checkout. جرّب Decline payment ثم Approve payment. راجع الطلب والمخزون. جرّب Buy now لشراء منتج مستقل دون تفريغ السلة.
5. من حساب المدير افتح Dashboard، وغيّر حالة الطلب إلى Shipped، ثم راجعها من حساب الزبون. افتح /Admin من حساب زبون لإظهار رفض الوصول. افتح /Cart/Orders/1 بحساب آخر لإظهار أن الطلب خاص بمالكه.
6. أضف منتجًا باستخدام صورة من /images/78.webp أو رابط HTTPS. افحص تغير العدد. أخفه، ثم أعد إظهاره. جرّب خصمًا أطول من سبعة أيام. السعر الفعلي يعتمد على توقيت جهاز الخادم. الخصومات التجريبية تنتهي بعد أسبوع من بداية يوم إنشاء القاعدة.
7. ادخل بحسابين إلى Buy now لمنتج Huawei MateBook X Pro بمخزون قطعة واحدة. أكّد العمليتين. ستنجح واحدة فقط. ترتيب Popularity يجمع كميات الطلبات المدفوعة من كل حالات التوصيل.

## أين تجد الكود؟

| الملف | الوظيفة |
|---|---|
| Program.cs | MVC وIdentity وSession وHTTPS |
| Data/ShopDb.cs | جداول EF Core وعلاقاتها والفهارس |
| Data/Seed.cs وData/catalog.txt | بيانات التهيئة عند أول تشغيل فقط |
| Models/Store.cs | الحقول وقواعد التحقق والأسعار |
| ViewModels/Pages.cs | بيانات صفحات المتجر |
| Controllers/ShopController.cs | التصفية والبحث والترتيب |
| Controllers/CartController.cs | السلة، التأكيد، المعاملة، سجل الطلبات |
| Controllers/AdminController.cs | المنتجات والفئات والخصومات والعملاء والطلبات |
| Controllers/AccountController.cs | تسجيل الحسابات والدخول والخروج |
| Controllers/AIController.cs وServices/Assistant.cs | المحادثة والتحقق من المعرّفات |
| Views/Shared | صفحات Razor ومكونات الواجهة |
| wwwroot | الصور والتصميم وJavaScript |

تستخدم قاعدة SQLite فهرسًا فريدًا على CheckoutId. يحمل رمز التأكيد المحمي هوية المشتري والكمية والأسعار وموعد انتهاء بعد 20 دقيقة. يعيد السيرفر التحقق من الأسعار والكميات داخل معاملة واحدة ويخصم المخزون بتحديث مشروط. إذا تغيرت البيانات يطلب مراجعة السلة. تحتفظ OrderItem بسعر واسم المنتج وقت الشراء. إزالته من المتجر لا تحذف طلباته السابقة.

## إعادة التجربة

أوقف البرنامج قبل نسخ بياناتك. لاستعادة بيانات البداية احتفظ بنسخة من ملفات TechZone.db وملفاتها الجانبية خارج مجلد المشروع ثم انقل الأصل إلى مجلد آخر وأعد التشغيل. لا تستخدم قاعدة عملك لتشغيل الاختبارات.

راجع Tests/README.md للاختبارات. المشروع مخصص للتشغيل المحلي فقط. عند التسليم استبعد ملفات قاعدة تجربتك ومفاتيحك وbin وobj و.vs.

## مصادر الأصول

صور العرض من https://dummyjson.com/products وتُحفظ محليًا برقم المنتج من https://cdn.dummyjson.com/product-images/ . الأسعار والمخزون والتكوينات أمثلة تعليمية. خط Manrope من Google Fonts بترخيص SIL Open Font License المرفق في wwwroot/OFL.txt. إعداد واجهة Gemini من https://ai.google.dev/gemini-api/docs/openai .
