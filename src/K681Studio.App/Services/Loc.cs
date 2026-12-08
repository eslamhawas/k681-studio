using Microsoft.UI.Xaml;

namespace K681Studio.App.Services;

/// <summary>Lightweight runtime localization for English and Arabic.</summary>
public static class Loc
{
    public static event EventHandler? LanguageChanged;

    private static string _language = "en";
    public static string Language
    {
        get => _language;
        set
        {
            if (_language == value) return;
            _language = value;
            LanguageChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    public static bool IsArabic => _language == "ar";
    public static FlowDirection FlowDirection => IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    private static readonly Dictionary<string, (string En, string Ar)> Strings = new()
    {
        ["app.name"] = ("K681 Studio", "استوديو K681"),
        ["app.subtitle"] = ("Redragon K681MG-RGB-PRO control center", "مركز التحكم في Redragon K681MG-RGB-PRO"),
        ["nav.dashboard"] = ("Dashboard", "لوحة التحكم"),
        ["nav.lighting"] = ("Lighting", "الإضاءة"),
        ["nav.perkey"] = ("Per-key", "لكل مفتاح"),
        ["nav.keymap"] = ("Keymap", "تخطيط المفاتيح"),
        ["nav.macros"] = ("Macros", "الماكرو"),
        ["nav.knob"] = ("Knob", "المقبض"),
        ["nav.music"] = ("Music", "الموسيقى"),
        ["nav.profiles"] = ("Profiles", "الملفات"),
        ["nav.settings"] = ("Settings", "الإعدادات"),
        ["nav.about"] = ("About", "حول"),
        ["status.connected"] = ("Connected", "متصل"),
        ["status.wireless"] = ("2.4G Wireless", "لاسلكي 2.4G"),
        ["status.bluetooth"] = ("Bluetooth", "بلوتوث"),
        ["status.bluetoothShort"] = ("BT", "BT"),
        ["status.sleeping"] = ("Sleeping", "نائم"),
        ["status.reading"] = ("Reading…", "جارٍ القراءة…"),
        ["status.notLoaded"] = ("Not loaded", "غير محمّل"),
        ["status.wired"] = ("USB Wired", "USB سلكي"),
        ["status.demo"] = ("Demo mode", "وضع العرض"),
        ["status.disconnected"] = ("Disconnected", "غير متصل"),
        ["common.apply"] = ("Apply", "تطبيق"),
        ["common.save"] = ("Save", "حفظ"),
        ["common.cancel"] = ("Cancel", "إلغاء"),
        ["common.reset"] = ("Reset", "إعادة تعيين"),
        ["common.brightness"] = ("Brightness", "السطوع"),
        ["common.speed"] = ("Speed", "السرعة"),
        ["common.color"] = ("Color", "اللون"),
        ["common.effect"] = ("Effect", "التأثير"),
        ["common.battery"] = ("Battery", "البطارية"),
        ["common.firmware"] = ("Firmware", "البرنامج الثابت"),
        ["common.device"] = ("Device", "الجهاز"),
        ["common.language"] = ("Language", "اللغة"),
        ["common.theme"] = ("Theme", "المظهر"),
        ["common.startup"] = ("Start with Windows", "البدء مع ويندوز"),
        ["common.tray"] = ("Close to tray", "الإغلاق إلى شريط المهام"),
        ["common.sleep"] = ("Sleep timer", "مؤقت السكون"),
        ["common.profile"] = ("Profile", "الملف"),
        ["dashboard.title"] = ("Your keyboard, refined.", "لوحة مفاتيحك، بشكل أفضل."),
        ["dashboard.subtitle"] = ("Live status, lighting and device details at a glance.", "الحالة المباشرة والإضاءة وتفاصيل الجهاز في لمحة."),
        ["dashboard.quick"] = ("Quick lighting", "إضاءة سريعة"),
        ["dashboard.device"] = ("Device details", "تفاصيل الجهاز"),
        ["lighting.title"] = ("Lighting", "الإضاءة"),
        ["lighting.subtitle"] = ("Pick an effect, tune brightness and speed, or paint individual keys.", "اختر تأثيراً، واضبط السطوع والسرعة، أو لوّن المفاتيح فردياً."),
        ["lighting.effects"] = ("Effects", "التأثيرات"),
        ["lighting.preview"] = ("Live preview", "معاينة مباشرة"),
        ["lighting.openperkey"] = ("Open per-key editor", "فتح محرر المفاتيح"),
        ["perkey.title"] = ("Per-key painting", "تلوين لكل مفتاح"),
        ["perkey.subtitle"] = ("Select a color, then click or drag across the keyboard.", "اختر لوناً ثم انقر أو اسحب على لوحة المفاتيح."),
        ["perkey.apply"] = ("Send to keyboard", "إرسال إلى لوحة المفاتيح"),
        ["perkey.clear"] = ("Clear all", "مسح الكل"),
        ["keymap.title"] = ("Keymap", "تخطيط المفاتيح"),
        ["keymap.subtitle"] = ("Remap keys on four layers. Writing requires the USB cable.", "أعد تعيين المفاتيح على أربع طبقات. الكتابة تتطلب كابل USB."),
        ["keymap.layer"] = ("Layer", "الطبقة"),
        ["keymap.selectkey"] = ("Select a key on the keyboard", "اختر مفتاحاً على لوحة المفاتيح"),
        ["keymap.assign"] = ("Assign", "تعيين"),
        ["macros.title"] = ("Macros", "الماكرو"),
        ["macros.subtitle"] = ("Record key sequences and store them on the keyboard.", "سجّل تسلسل المفاتيح واحفظه على لوحة المفاتيح."),
        ["knob.title"] = ("Knob", "المقبض"),
        ["knob.subtitle"] = ("Press actions are remappable. Rotation is handled by the firmware.", "يمكن إعادة تعيين إجراءات الضغط. الدوران يديره البرنامج الثابت."),
        ["profiles.title"] = ("Profiles", "الملفات"),
        ["profiles.subtitle"] = ("Back up, restore and share your setup.", "انسخ إعداداتك واحتفظ بها أو شاركها."),
        ["settings.title"] = ("Settings", "الإعدادات"),
        ["settings.subtitle"] = ("Application, device and language preferences.", "تفضيلات التطبيق والجهاز واللغة."),
        ["about.title"] = ("About", "حول"),
        ["about.subtitle"] = ("An open, modern control center for the K681MG-RGB-PRO.", "مركز تحكم عصري ومفتوح لـ K681MG-RGB-PRO."),
        ["flyout.manage"] = ("Manage", "إدارة"),
        ["flyout.noProfiles"] = ("No profiles yet", "لا توجد ملفات بعد"),
        ["flyout.noProfilesHint"] = (
            "No profiles saved yet. Use Manage to create one.",
            "لا توجد ملفات محفوظة بعد. استخدم إدارة لإنشاء واحد."),
        ["flyout.media"] = ("Media mode", "وضع الوسائط"),
        ["flyout.open"] = ("Open K681 Studio", "فتح استوديو K681"),
        ["flyout.exit"] = ("Exit", "خروج"),
        ["flyout.noDevice"] = ("No device", "لا يوجد جهاز"),
        ["flyout.demo"] = ("Demo", "عرض"),
        ["flyout.offline"] = ("Offline", "غير متصل"),
        ["flyout.wirelessNote"] = (
            "2.4G applies lighting only. Connect USB for keymap, per-key colors and macros.",
            "‏2.4G يطبق الإضاءة فقط. وصّل USB لتخطيط المفاتيح والألوان والماكرو."),
        ["lighting.off"] = ("Off", "إيقاف"),
        ["lighting.next"] = ("Next", "التالي"),
        ["lighting.selfdefine"] = ("Self-define", "مخصص"),
        ["common.applied"] = ("Applied.", "تم التطبيق."),
    };

    public static string T(string key)
    {
        if (!Strings.TryGetValue(key, out var pair)) return key;
        return IsArabic ? pair.Ar : pair.En;
    }
}
