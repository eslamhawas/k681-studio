const STRINGS = {
  'app.name': ['K681 Studio', 'استوديو K681'],
  'app.subtitle': ['K681MG-RGB-PRO', 'K681MG-RGB-PRO'],

  'nav.home': ['Device', 'الجهاز'],
  'nav.lighting': ['Lighting', 'الإضاءة'],
  'nav.perkey': ['Per-key', 'لكل مفتاح'],
  'nav.keymap': ['Keymap', 'تخطيط المفاتيح'],
  'nav.macros': ['Macros', 'الماكرو'],
  'nav.knob': ['Knob', 'المقبض'],
  'nav.music': ['Music', 'الموسيقى'],
  'nav.profiles': ['Profiles', 'الملفات'],
  'nav.settings': ['Settings', 'الإعدادات'],

  'status.usb': ['USB Wired', 'USB سلكي'],
  'status.wireless': ['2.4G Wireless', 'لاسلكي 2.4G'],
  'status.bluetooth': ['Bluetooth', 'بلوتوث'],
  'status.demo': ['Demo mode', 'وضع العرض'],
  'status.disconnected': ['Disconnected', 'غير متصل'],
  'status.sleeping': ['Sleeping', 'نائم'],
  'status.reading': ['Reading…', 'جارٍ القراءة…'],
  'status.notLoaded': ['Not loaded', 'غير محمّل'],
  'status.cached': ['Cached settings', 'إعدادات مخزّنة'],
  'status.demoShort': ['Demo', 'عرض'],
  'status.offline': ['Offline', 'غير متصل'],
  'status.live': ['Live', 'مباشر'],

  'topbar.profileNone': ['Using keyboard settings', 'تُستخدم إعدادات لوحة المفاتيح'],
  'home.keyboardSettings': ['Keyboard settings', 'إعدادات اللوحة'],
  'topbar.language': ['Switch language', 'تغيير اللغة'],
  'topbar.theme': ['Theme: {theme}', 'المظهر: {theme}'],
  'topbar.themeDefault': ['System', 'النظام'],
  'topbar.themeDark': ['Dark', 'داكن'],
  'topbar.themeLight': ['Light', 'فاتح'],
  'topbar.refresh': ['Refresh from keyboard', 'تحديث من لوحة المفاتيح'],
  'topbar.reconnect': ['Reconnect', 'إعادة الاتصال'],
  'topbar.profileTitle': ['Open profiles', 'فتح الملفات'],
  'topbar.booting': ['Waking the keyboard…', 'إيقاظ لوحة المفاتيح…'],

  'common.on': ['On', 'مفعّل'],
  'common.off': ['Off', 'متوقف'],
  'common.cancel': ['Cancel', 'إلغاء'],
  'common.save': ['Save', 'حفظ'],
  'common.delete': ['Delete', 'حذف'],
  'common.create': ['Create', 'إنشاء'],
  'common.apply': ['Apply', 'تطبيق'],
  'common.close': ['Close', 'إغلاق'],
  'common.ok': ['OK', 'حسناً'],
  'common.add': ['Add', 'إضافة'],
  'common.remove': ['Remove', 'إزالة'],
  'common.refresh': ['Refresh', 'تحديث'],
  'common.reconnect': ['Reconnect', 'إعادة الاتصال'],
  'common.next': ['Next', 'التالي'],
  'common.open': ['Open', 'فتح'],
  'common.manage': ['Manage', 'إدارة'],
  'common.undo': ['Undo', 'تراجع'],
  'common.redo': ['Redo', 'إعادة'],
  'common.send': ['Send', 'إرسال'],
  'common.clear': ['Clear', 'مسح'],
  'common.none': ['None', 'لا شيء'],
  'common.random': ['Random', 'عشوائي'],
  'common.brightness': ['Brightness', 'السطوع'],
  'common.speed': ['Speed', 'السرعة'],
  'common.color': ['Color', 'اللون'],
  'common.effect': ['Effect', 'التأثير'],
  'common.sleep': ['Sleep timer', 'مؤقت السكون'],
  'common.profile': ['Profile', 'الملف'],
  'common.device': ['Device', 'الجهاز'],
  'common.battery': ['Battery', 'البطارية'],
  'common.everything': ['Everything at hand.', 'كل شيء في متناول يدك.'],

  'notice.notFound': [
    'Keyboard not found. Connect the USB cable or the 2.4G receiver.',
    'لم يتم العثور على لوحة المفاتيح. وصّل كابل USB أو مستقبل 2.4G.',
  ],
  'notice.idle': [
    'Keyboard is connected over Bluetooth but idle. Press a key on it, or use Reconnect.',
    'لوحة المفاتيح متصلة عبر البلوتوث ولكنها نائمة. اضغط أي مفتاح عليها أو أعد الاتصال.',
  ],
  'notice.notLoaded': [
    'Configuration not loaded. Click Refresh to read it.',
    'لم يتم تحميل الإعدادات. اضغط تحديث لقراءتها.',
  ],
  'notice.cached': [
    'Using cached keyboard settings. Refresh to sync before changing them.',
    'تُستخدم إعدادات مخزنة مؤقتاً. اضغط تحديث للمزامنة قبل تغييرها.',
  ],
  'notice.reading': [
    'Reading the keyboard configuration…',
    'جارٍ قراءة إعدادات لوحة المفاتيح…',
  ],
  'notice.demo': [
    'Demo mode — connect a K681 to see live state.',
    'وضع العرض — وصّل K681 لرؤية الحالة المباشرة.',
  ],
  'notice.refresh': ['Refresh', 'تحديث'],
  'notice.reconnect': ['Reconnect', 'إعادة الاتصال'],

  'colors.red': ['Red', 'أحمر'],
  'colors.green': ['Green', 'أخضر'],
  'colors.blue': ['Blue', 'أزرق'],
  'colors.yellow': ['Yellow', 'أصفر'],
  'colors.pink': ['Pink', 'وردي'],
  'colors.cyan': ['Cyan', 'سماوي'],
  'colors.white': ['White', 'أبيض'],
  'colors.random': ['Random', 'عشوائي'],

  'home.title': ['Device', 'الجهاز'],
  'home.subtitle': [
    'Your keyboard at a glance, with the controls you reach for most.',
    'لوحة المفاتيح في لمحة، مع أدوات التحكم الأكثر استخداماً.',
  ],
  'home.live': ['Live keyboard', 'لوحة المفاتيح المباشرة'],
  'home.matBattery': ['Fn+Alt · battery', 'Fn+Alt · البطارية'],
  'home.quick': ['Quick controls', 'أدوات التحكم السريعة'],
  'home.lighting': ['Lighting', 'الإضاءة'],
  'home.effect': ['Effect', 'التأثير'],
  'home.nextEffect': ['Next', 'التالي'],
  'home.brightness': ['Brightness', 'السطوع'],
  'home.speed': ['Speed', 'السرعة'],
  'home.media': ['Media mode', 'وضع الوسائط'],
  'home.mediaOffHint': ['Double-press the knob to enter', 'انقر المقبض مرتين للدخول'],
  'home.mediaOnHint': ['Knob controls playback', 'المقبض يتحكم في التشغيل'],
  'home.mediaKnobLink': ['Knob settings', 'إعدادات المقبض'],
  'home.sleep': ['Sleep timer', 'مؤقت السكون'],
  'home.profile': ['Profile', 'الملف'],
  'home.saveProfile': ['Save as profile', 'حفظ كملف'],
  'home.manageProfiles': ['Manage profiles', 'إدارة الملفات'],
  'home.deepTitle': ['Go deeper', 'تعمّق أكثر'],
  'home.deepPerKey': ['Per-key painting', 'تلوين لكل مفتاح'],
  'home.deepPerKeySub': ['Paint the 126 LED slots', 'لوّن 126 خانة إضاءة'],
  'home.deepKeymap': ['Keymap', 'تخطيط المفاتيح'],
  'home.deepKeymapSub': ['Four layers, remappable', 'أربع طبقات قابلة للتعديل'],
  'home.deepMacros': ['Macros', 'الماكرو'],
  'home.deepMacrosSub': ['On-board sequences', 'تسلسلات على اللوحة'],
  'home.deepMusic': ['Music reactive', 'تفاعل الموسيقى'],
  'home.deepMusicSub': ['System audio to keys', 'صوت النظام إلى المفاتيح'],
  'home.truthTitle': ['Link truth', 'حقيقة الاتصال'],
  'home.truthLighting': ['Lighting, brightness, speed, sleep', 'الإضاءة والسطوع والسرعة والسكون'],
  'home.truthAllLinks': ['All links', 'كل الوصلات'],
  'home.truthUsbOnly': ['Per-key, keymap, macros, music', 'لكل مفتاح، التخطيط، الماكرو، الموسيقى'],
  'home.truthUsbOnlyValue': ['USB only', 'USB فقط'],
  'home.truthUsbAvailable': ['Available over USB', 'متاحة عبر USB'],
  'home.truthBattery': ['Battery level', 'مستوى البطارية'],
  'home.truthBatteryValue': ['Fn+Alt on keyboard', 'Fn+Alt على اللوحة'],
  'home.truthConfig': ['Configuration', 'الإعدادات'],
  'home.truthActiveProfile': ['Profile', 'الملف'],
  'home.lightingOff': ['Lighting is off', 'الإضاءة متوقفة'],
  'home.effectOff': ['Off', 'إيقاف'],
  'home.effectCustom': ['Self-define', 'مخصص'],
  'home.notReady': ['Not ready', 'غير جاهز'],
  'home.brightnessValue': ['{value} / 4', '{value} / 4'],

  'lighting.title': ['Lighting', 'الإضاءة'],
  'lighting.subtitle': [
    'Pick an effect, tune brightness and speed, or paint individual keys.',
    'اختر تأثيراً، واضبط السطوع والسرعة، أو لوّن المفاتيح فردياً.',
  ],
  'lighting.effects': ['Effects', 'التأثيرات'],
  'lighting.preview': ['Live preview', 'معاينة مباشرة'],
  'lighting.effectCustom': ['Self-define', 'مخصص'],
  'lighting.effectCustomDesc': ['Per-key custom colors', 'ألوان مخصصة لكل مفتاح'],
  'lighting.effectOffDesc': ['Lighting off', 'إيقاف الإضاءة'],
  'lighting.effectFirmware': ['Firmware effect {n}', 'تأثير الجهاز {n}'],
  'lighting.openPerKey': ['Open per-key editor', 'فتح محرر المفاتيح'],
  'lighting.color': ['Color', 'اللون'],
  'lighting.speedCustomHint': ['Speed is fixed for custom colors.', 'السرعة ثابتة للألوان المخصصة.'],
  'lighting.speedOffHint': ['Speed applies while an effect is on.', 'السرعة تُطبّق عند تشغيل تأثير.'],
  'lighting.customReady': ['Custom colors from the per-key editor.', 'ألوان مخصصة من محرر المفاتيح.'],
  'lighting.notReady': ['Configuration is not ready. Refresh from the top bar.', 'الإعدادات غير جاهزة. اضغط تحديث في الشريط العلوي.'],

  'perkey.title': ['Per-key painting', 'تلوين لكل مفتاح'],
  'perkey.subtitle': [
    'Select a color, then click or drag across the keyboard.',
    'اختر لوناً ثم انقر أو اسحب على لوحة المفاتيح.',
  ],
  'perkey.keyboard': ['Keyboard', 'لوحة المفاتيح'],
  'perkey.apply': ['Send to keyboard', 'إرسال إلى لوحة المفاتيح'],
  'perkey.clear': ['Clear all', 'مسح الكل'],
  'perkey.noKey': ['No key selected', 'لا يوجد مفتاح محدد'],
  'perkey.keySlot': ['{key} · slot {slot}', '{key} · الخانة {slot}'],
  'perkey.demo': ['Demo mode: colors stay local.', 'وضع العرض: لن تُكتب الألوان إلى الجهاز.'],
  'perkey.bluetooth': [
    'Bluetooth mode: preview only. Connect USB to send.',
    'وضع البلوتوث: العرض فقط. وصّل USB للإرسال.',
  ],
  'perkey.wireless': [
    '2.4G mode: preview only. Connect USB to send.',
    'وضع 2.4G: العرض فقط. وصّل USB للإرسال.',
  ],
  'perkey.ready': ['Ready to write over USB.', 'جاهز للإرسال عبر USB.'],
  'perkey.sent': ['Colors sent to the keyboard.', 'تم إرسال الألوان إلى لوحة المفاتيح.'],
  'perkey.cleared': ['All colors cleared.', 'تم مسح كل الألوان.'],
  'perkey.hintCustom': [
    'Send writes the 126-slot color table. Choose Self-define on Lighting to display it.',
    'الإرسال يكتب جدول الألوان ذا 126 خانة. اختر «مخصص» في الإضاءة لعرضه.',
  ],
  'perkey.needUsbNotice': [
    'Per-key colors need the USB cable. You can paint a local preview here.',
    'ألوان كل مفتاح تحتاج كابل USB. يمكنك الرسم هنا كمعاينة محلية.',
  ],
  'perkey.palette': ['Palette', 'اللوحة'],
  'perkey.hex': ['Hex', 'Hex'],
  'perkey.hue': ['Hue', 'التدرج'],
  'perkey.invalidHex': ['Use a hex color like #FF3B30.', 'استخدم لوناً بصيغة #FF3B30.'],
  'perkey.writing': ['Sending…', 'جارٍ الإرسال…'],
  'perkey.paintHint': ['Click a swatch, then click or drag across keys.', 'اختر لوناً ثم انقر أو اسحب على المفاتيح.'],

  'keymap.title': ['Keymap', 'تخطيط المفاتيح'],
  'keymap.subtitle': [
    'Remap keys on four layers. Writing requires the USB cable.',
    'أعد تعيين المفاتيح على أربع طبقات. الكتابة تتطلب كابل USB.',
  ],
  'keymap.keyboard': ['Keyboard', 'لوحة المفاتيح'],
  'keymap.layer': ['Layer', 'الطبقة'],
  'keymap.layerDefault': ['Default', 'الافتراضي'],
  'keymap.layerFn1': ['FN1', 'FN1'],
  'keymap.layerFn2': ['FN2', 'FN2'],
  'keymap.layerTap': ['Tap', 'نقر'],
  'keymap.selectKey': ['Select a key', 'اختر مفتاحاً'],
  'keymap.current': ['Current: {name}', 'الحالي: {name}'],
  'keymap.assign': ['Assign', 'تعيين'],
  'keymap.clear': ['Clear key', 'مسح المفتاح'],
  'keymap.category': ['Category', 'الفئة'],
  'keymap.action': ['Action', 'الإجراء'],
  'keymap.catKey': ['Keyboard key', 'مفتاح لوحة مفاتيح'],
  'keymap.catMedia': ['Media / system', 'وسائط / نظام'],
  'keymap.catCommand': ['Command', 'أمر'],
  'keymap.catBuiltin': ['Keyboard built-in', 'وظيفة داخلية'],
  'keymap.catMouse': ['Mouse button', 'زر ماوس'],
  'keymap.catMacro': ['Macro', 'ماكرو'],
  'keymap.catEmpty': ['Empty', 'فارغ'],
  'keymap.notWiredNotice': [
    'Key remapping requires the USB cable. You can inspect keys on USB or 2.4G.',
    'إعادة تعيين المفاتيح تتطلب كابل USB. يمكنك استعراض المفاتيح عبر USB أو 2.4G.',
  ],
  'keymap.bluetoothNotice': [
    'Keymap reading is unavailable over Bluetooth. Use USB or the 2.4G receiver.',
    'قراءة التخطيط غير متاحة عبر البلوتوث. استخدم USB أو مستقبل 2.4G.',
  ],
  'keymap.layerUsbNotice': [
    'Changing FN1, FN2 and Tap layers requires USB. Switch to Default to inspect the 2.4G layer.',
    'تغيير طبقات FN1 وFN2 وTap يتطلب USB. انتقل إلى الافتراضي لاستعراض طبقة 2.4G.',
  ],
  'keymap.readOnlyNotice': [
    'Read-only over this link. Connect USB to change keys.',
    'للقراءة فقط عبر هذه الوصلة. وصّل USB لتغيير المفاتيح.',
  ],
  'keymap.loading': ['Reading keymap…', 'جارٍ قراءة التخطيط…'],
  'keymap.assigned': ['Key updated.', 'تم تحديث المفتاح.'],
  'keymap.cleared': ['Key cleared.', 'تم مسح المفتاح.'],
  'keymap.notConnected': ['Connect a keyboard to read its keymap.', 'وصّل لوحة مفاتيح لقراءة تخطيطها.'],
  'keymap.paintHint': ['Click a key to inspect it, then choose its action.', 'انقر مفتاحاً لاستعراضه ثم اختر إجراءه.'],

  'macros.title': ['Macros', 'الماكرو'],
  'macros.subtitle': [
    'Compose key sequences and store them on the keyboard.',
    'ركّب تسلسلات المفاتيح واحفظها على لوحة المفاتيح.',
  ],
  'macros.list': ['Macros', 'الماكرو'],
  'macros.new': ['New', 'جديد'],
  'macros.delete': ['Delete', 'حذف'],
  'macros.editor': ['Macro editor', 'محرر الماكرو'],
  'macros.name': ['Macro name', 'اسم الماكرو'],
  'macros.steps': ['Steps', 'الخطوات'],
  'macros.noSteps': [
    'No steps yet. Add a key press or release below.',
    'لا توجد خطوات بعد. أضف ضغطة أو إفلات مفتاح أدناه.',
  ],
  'macros.addStep': ['Add step', 'إضافة خطوة'],
  'macros.key': ['Key', 'المفتاح'],
  'macros.delay': ['Delay ms', 'التأخير (مللي ثانية)'],
  'macros.press': ['Press', 'ضغط'],
  'macros.release': ['Release', 'إفلات'],
  'macros.save': ['Save to keyboard', 'حفظ على لوحة المفاتيح'],
  'macros.stored': ['Stored on keyboard', 'محفوظ على اللوحة'],
  'macros.note': [
    'After saving, bind a key to this macro slot in Keymap. The macro library lives on the keyboard, so it follows you between PCs.',
    'بعد الحفظ، اربط مفتاحاً بفتحة الماكرو هذه من صفحة تخطيط المفاتيح. مكتبة الماكرو محفوظة على لوحة المفاتيح.',
  ],
  'macros.emptyTitle': ['No macros yet', 'لا توجد ماكروات بعد'],
  'macros.emptyText': [
    'Create a macro, add press and release steps, then bind it in Keymap.',
    'أنشئ ماكرو، أضف خطوات الضغط والإفلات، ثم اربطه في تخطيط المفاتيح.',
  ],
  'macros.selectMacro': ['Select a macro to edit.', 'اختر ماكرو للتحرير.'],
  'macros.stepAdded': ['Step added (not saved yet).', 'تمت إضافة الخطوة (لم تُحفظ بعد).'],
  'macros.saved': ['Saved and verified on the keyboard.', 'تم الحفظ والتحقق من الجهاز.'],
  'macros.needUsb': ['Macro editing requires the USB cable.', 'تحرير الماكرو يتطلب كابل USB.'],
  'macros.deleteTitle': ['Delete macro?', 'حذف الماكرو؟'],
  'macros.deleteText': [
    '“{name}” will be removed from the keyboard and saved immediately.',
    'ستتم إزالة «{name}» من لوحة المفاتيح وسيتم الحفظ فوراً.',
  ],
  'macros.deleted': ['Macro deleted.', 'تم حذف الماكرو.'],
  'macros.stepsCount': ['{n} steps', '{n} خطوات'],
  'macros.refresh': ['Reload macros', 'إعادة تحميل الماكرو'],

  'knob.title': ['Knob', 'المقبض'],
  'knob.subtitle': [
    'Press actions are remappable. Rotation is handled by the firmware.',
    'يمكن إعادة تعيين إجراءات الضغط. الدوران يديره البرنامج الثابت.',
  ],
  'knob.rotary': ['K681 rotary knob', 'مقبض K681 الدوار'],
  'knob.pressMute': ['Press = mute by default', 'الضغط = كتم الصوت افتراضياً'],
  'knob.gestures': ['Knob gestures', 'إيماءات المقبض'],
  'knob.whatWorks': ['What works', 'ما يعمل'],
  'knob.whatWorksText': [
    'The knob press is matrix slot 90 and can be remapped like any other key. Rotation is executed inside the keyboard firmware and is not exposed as a remappable record on this revision.',
    'ضغطة المقبض هي الخانة 90 في المصفوفة ويمكن إعادة تعيينها مثل أي مفتاح آخر. الدوران ينفذه البرنامج الثابت للوحة المفاتيح ولا يظهر كسجل قابل لإعادة التعيين في هذا الإصدار.',
  ],
  'knob.openKeymap': ['Open keymap', 'فتح تخطيط المفاتيح'],
  'knob.doublePress': ['Double-press = media mode', 'النقر المزدوج = وضع الوسائط'],
  'knob.doublePressHint': ['Listens for knob presses only while K681 Studio is open.', 'يستمع لضغطات المقبض فقط أثناء فتح استوديو K681.'],
  'knob.singlePress': ['Single press mutes in normal mode', 'النقر المفرد يكتم الصوت في الوضع العادي'],
  'knob.autoExit': ['Auto-exit media mode', 'الخروج التلقائي من وضع الوسائط'],
  'knob.autoExitHint': [
    'When off, media mode stays active until you exit it.',
    'عند الإيقاف، يبقى وضع الوسائط مفعلاً حتى تخرج منه.',
  ],
  'knob.timeout': ['Auto-exit after (seconds)', 'الخروج التلقائي بعد (ثوانٍ)'],
  'knob.doubleWindow': ['Double-press window (ms)', 'نافذة النقر المزدوج (مللي ثانية)'],
  'knob.doubleWindowHint': [
    'Increase this if double-presses are sometimes treated as two single presses.',
    'زد هذه القيمة إذا كان النقر المزدوج يُعامل أحياناً كنقرتين منفصلتين.',
  ],
  'knob.mediaStatus': ['Media mode: {state}', 'وضع الوسائط: {state}'],
  'knob.enterMedia': ['Enter media mode', 'دخول وضع الوسائط'],
  'knob.exitMedia': ['Exit media mode', 'الخروج من وضع الوسائط'],
  'knob.restart': ['Restart watcher', 'إعادة تشغيل المراقب'],
  'knob.watcher': ['Watcher', 'المراقب'],
  'knob.active': ['Active', 'نشط'],
  'knob.inactive': ['Off', 'متوقف'],
  'knob.gestureNote': [
    'Normal: click mutes, double-click enters media mode. Media mode: click plays/pauses, turn right = next, turn left = previous, double-click exits. The watcher runs only while the app is open.',
    'الوضع العادي: النقر يكتم الصوت، والنقر المزدوج يدخل وضع الوسائط. في وضع الوسائط: النقر يشغل/يوقف، تدوير يمين = التالي، تدوير يسار = السابق، النقر المزدوج للخروج. يعمل المراقب فقط أثناء فتح التطبيق.',
  ],
  'knob.elevatedNote': [
    'Windows blocks media mode while an app running as administrator is in the foreground.',
    'يمنع ويندوز وضع الوسائط عندما يكون تطبيق يعمل كمسؤول في المقدمة.',
  ],
  'knob.restartDone': ['Watcher restarted.', 'تمت إعادة تشغيل المراقب.'],
  'knob.restartFailed': ['The watcher could not start.', 'تعذّر تشغيل المراقب.'],

  'music.title': ['Music reactive', 'تفاعل الموسيقى'],
  'music.subtitle': [
    'The keyboard dances to the system audio. USB cable required.',
    'تتفاعل لوحة المفاتيح مع صوت النظام. يتطلب كابل USB.',
  ],
  'music.preview': ['Live frames', 'إطارات مباشرة'],
  'music.style': ['Style', 'النمط'],
  'music.gain': ['Gain', 'التضخيم'],
  'music.smoothness': ['Smoothness', 'النعومة'],
  'music.accent': ['Accent color', 'لون التمييز'],
  'music.toggle': ['Music-reactive lighting', 'إضاءة تفاعل الموسيقى'],
  'music.note': [
    'WASAPI loopback + FFT. Frames are sent at roughly 20 fps. Keep K681 Studio open while music is playing.',
    'التقاط صوت النظام + تحليل FFT. تُرسل الإطارات بسرعة 20 إطاراً في الثانية تقريباً. أبقِ استوديو K681 مفتوحاً أثناء تشغيل الموسيقى.',
  ],
  'music.running': ['Running', 'قيد التشغيل'],
  'music.stopped': ['Stopped', 'متوقف'],
  'music.needUsb': ['Music-reactive lighting requires the USB cable.', 'إضاءة تفاعل الموسيقى تتطلب كابل USB.'],
  'music.defaultAccent': ['Default', 'افتراضي'],

  'profiles.title': ['Profiles', 'الملفات'],
  'profiles.subtitle': [
    'Save your lighting, keymap, per-key colors and macros, then switch from the tray.',
    'احفظ الإضاءة وتخطيط المفاتيح والألوان والماكرو، ثم بدّلها من شريط المهام.',
  ],
  'profiles.listTitle': ['Your profiles', 'ملفاتك'],
  'profiles.new': ['New from current', 'جديد من الحالي'],
  'profiles.select': ['Select a profile', 'اختر ملفاً'],
  'profiles.active': ['ACTIVE PROFILE', 'الملف النشط'],
  'profiles.activeShort': ['ACTIVE', 'نشط'],
  'profiles.apply': ['Apply profile', 'تطبيق الملف'],
  'profiles.rename': ['Rename', 'إعادة تسمية'],
  'profiles.export': ['Export', 'تصدير'],
  'profiles.import': ['Import', 'استيراد'],
  'profiles.backups': ['Backups', 'النسخ الاحتياطي'],
  'profiles.backupHint': [
    'Every device or profile write snapshots the current state first. Backups are independent of profiles.',
    'كل عملية كتابة للجهاز أو الملف تحفظ نسخة من الحالة أولاً. النسخ الاحتياطية مستقلة عن الملفات.',
  ],
  'profiles.backupNow': ['Backup now', 'نسخ الآن'],
  'profiles.openBackups': ['Open backups folder', 'فتح مجلد النسخ'],
  'profiles.wirelessNote': [
    'Lighting applies over 2.4G. Keymap, per-key colors and macros need the USB cable. The rest of the profile still applies.',
    'الإضاءة تُطبّق عبر 2.4G. تخطيط المفاتيح والألوان والماكرو تحتاج كابل USB. بقية الملف تُطبّق.',
  ],
  'profiles.emptyTitle': ['No profiles yet', 'لا توجد ملفات بعد'],
  'profiles.emptyText': [
    'Save your current lighting, colors, keymap and macros as a reusable profile.',
    'احفظ الإضاءة والألوان والتخطيط والماكرو الحالية كملف قابل لإعادة الاستخدام.',
  ],
  'profiles.summaryLighting': ['Lighting', 'الإضاءة'],
  'profiles.summaryRgb': ['Per-key colors', 'ألوان المفاتيح'],
  'profiles.summaryKeymap': ['Keymap', 'تخطيط المفاتيح'],
  'profiles.summaryMacros': ['Macros', 'الماكرو'],
  'profiles.dates': ['Created {created} · Modified {modified}', 'أُنشئ {created} · عُدّل {modified}'],
  'profiles.newTitle': ['New profile', 'ملف جديد'],
  'profiles.newDefault': ['Profile {n}', 'ملف {n}'],
  'profiles.renameTitle': ['Rename profile', 'إعادة تسمية الملف'],
  'profiles.deleteTitle': ['Delete profile?', 'حذف الملف؟'],
  'profiles.deleteText': [
    '“{name}” will be removed. Device backups are not affected.',
    'ستتم إزالة «{name}». لن تتأثر النسخ الاحتياطية للجهاز.',
  ],
  'profiles.created': ['Created {name}.', 'تم إنشاء {name}.'],
  'profiles.renamed': ['Renamed to {name}.', 'تمت إعادة التسمية إلى {name}.'],
  'profiles.deleted': ['Profile deleted.', 'تم حذف الملف.'],
  'profiles.applied': ['Applied {name}.', 'تم تطبيق {name}.'],
  'profiles.appliedPartial': [
    'Applied {name} lighting. Keymap, per-key colors and macros need the USB cable.',
    'تم تطبيق إضاءة {name}. تخطيط المفاتيح والألوان والماكرو تحتاج كابل USB.',
  ],
  'profiles.exported': ['Exported to {path}', 'تم التصدير إلى {path}'],
  'profiles.imported': ['Imported {name}.', 'تم استيراد {name}.'],
  'profiles.needDevice': ['Connect the keyboard first.', 'وصّل لوحة المفاتيح أولاً.'],
  'profiles.backupSaved': ['Snapshot saved to {path}', 'تم حفظ نسخة في {path}'],
  'profiles.backupUnavailable': ['Backup is not available in demo mode.', 'النسخ الاحتياطي غير متاح في وضع العرض.'],
  'profiles.namePlaceholder': ['Profile name', 'اسم الملف'],
  'profiles.refresh': ['Reload profiles', 'إعادة تحميل الملفات'],

  'settings.title': ['Settings', 'الإعدادات'],
  'settings.subtitle': ['Application, device and language preferences.', 'تفضيلات التطبيق والجهاز واللغة.'],
  'settings.appearance': ['Appearance', 'المظهر'],
  'settings.behavior': ['Behavior', 'السلوك'],
  'settings.device': ['Device', 'الجهاز'],
  'settings.backups': ['Backups', 'النسخ الاحتياطي'],
  'settings.about': ['About K681 Studio', 'حول استوديو K681'],
  'settings.language': ['Language', 'اللغة'],
  'settings.theme': ['Theme', 'المظهر'],
  'settings.themeSystem': ['System', 'النظام'],
  'settings.themeDark': ['Dark', 'داكن'],
  'settings.themeLight': ['Light', 'فاتح'],
  'settings.startWithWindows': ['Start with Windows', 'البدء مع ويندوز'],
  'settings.startMinimized': ['Start minimized to tray', 'البدء مصغراً في شريط المهام'],
  'settings.closeToTray': ['Close button minimizes to tray', 'زر الإغلاق يصغر إلى شريط المهام'],
  'settings.autoConnect': ['Auto-connect', 'الاتصال التلقائي'],
  'settings.model': ['Model: {model}', 'الطراز: {model}'],
  'settings.batteryDemo': ['Battery: demo mode.', 'البطارية: وضع العرض.'],
  'settings.batteryBluetooth': [
    'Battery: not reported over Bluetooth. Press a key, reconnect, or use Fn+Alt on the keyboard.',
    'البطارية: غير مُبلّغة عبر البلوتوث. اضغط مفتاحاً أو أعد الاتصال أو استخدم Fn+Alt على اللوحة.',
  ],
  'settings.batteryNone': [
    'Battery: not reported over the current link. Use Fn+Alt on the keyboard to see the level.',
    'البطارية: غير مُبلّغة عبر الوصلة الحالية. استخدم Fn+Alt على اللوحة لعرض المستوى.',
  ],
  'settings.batteryKnown': ['Battery: {percent}% (flags 0x{flags})', 'البطارية: {percent}% (flags 0x{flags})'],
  'settings.backupHint': [
    'Every write makes a read-back snapshot first. Backups live in your local app data folder.',
    'كل عملية كتابة تحفظ نسخة أولاً. توجد النسخ في مجلد بيانات التطبيق المحلي.',
  ],
  'settings.backupNow': ['Backup now', 'نسخ الآن'],
  'settings.openFolder': ['Open folder', 'فتح المجلد'],
  'settings.aboutText': [
    'Unofficial, open-source control center for the Redragon K681MG-RGB-PRO / Cyrus Pro. Not affiliated with Redragon. No firmware is modified.',
    'مركز تحكم مفتوح المصدر وغير رسمي لـ Redragon K681MG-RGB-PRO / Cyrus Pro. غير تابع لـ Redragon. لا يتم تعديل البرنامج الثابت.',
  ],
  'settings.version': ['Version {version}', 'الإصدار {version}'],
  'settings.sleepUpdated': ['Sleep timer updated.', 'تم تحديث مؤقت السكون.'],
  'settings.backupSaved': ['Snapshot saved to {path}', 'تم حفظ نسخة في {path}'],
  'settings.backupUnavailable': ['Backup is not available in demo mode.', 'النسخ الاحتياطي غير متاح في وضع العرض.'],
  'settings.dataFolder': ['Open data folder', 'فتح مجلد البيانات'],

  'flyout.profiles': ['Profiles', 'الملفات'],
  'flyout.noProfiles': ['No profiles yet', 'لا توجد ملفات بعد'],
  'flyout.noProfilesHint': ['No profiles saved yet. Use Manage to create one.', 'لا توجد ملفات محفوظة بعد. استخدم إدارة لإنشاء واحد.'],
  'flyout.lighting': ['Lighting', 'الإضاءة'],
  'flyout.effectOff': ['Off', 'إيقاف'],
  'flyout.effectCustom': ['Self-define', 'مخصص'],
  'flyout.media': ['Media mode', 'وضع الوسائط'],
  'flyout.open': ['Open K681 Studio', 'فتح استوديو K681'],
  'flyout.settings': ['Settings', 'الإعدادات'],
  'flyout.exit': ['Exit', 'خروج'],
  'flyout.manage': ['Manage', 'إدارة'],
  'flyout.demo': ['Demo', 'عرض'],
  'flyout.offline': ['Offline', 'غير متصل'],
  'flyout.sleeping': ['Sleeping', 'نائم'],
  'flyout.noDevice': ['No device', 'لا يوجد جهاز'],
  'flyout.settingsSleeping': ['Sleeping', 'نائم'],
  'flyout.wirelessNote': [
    '2.4G applies lighting only. Connect USB for keymap, per-key colors and macros.',
    '‏2.4G يطبق الإضاءة فقط. وصّل USB لتخطيط المفاتيح والألوان والماكرو.',
  ],
  'flyout.applied': ['Applied.', 'تم التطبيق.'],
};

let current = 'en';

export function getLanguage() { return current; }
export function isRtl() { return current === 'ar'; }

export function setLanguage(lang) {
  current = lang === 'ar' ? 'ar' : 'en';
  document.documentElement.lang = current;
  document.documentElement.dir = current === 'ar' ? 'rtl' : 'ltr';
}

export function t(key, vars) {
  const pair = STRINGS[key];
  let text = pair ? (current === 'ar' ? pair[1] : pair[0]) : key;
  if (vars) {
    for (const [name, value] of Object.entries(vars)) {
      text = text.replaceAll(`{${name}}`, String(value ?? ''));
    }
  }
  return text;
}

export function applyI18n(root = document) {
  root.querySelectorAll('[data-i18n]').forEach((el) => {
    el.textContent = t(el.getAttribute('data-i18n'));
  });
  root.querySelectorAll('[data-i18n-title]').forEach((el) => {
    const text = t(el.getAttribute('data-i18n-title'));
    el.setAttribute('aria-label', text);
    el.setAttribute('title', text);
  });
  root.querySelectorAll('[data-i18n-placeholder]').forEach((el) => {
    el.setAttribute('placeholder', t(el.getAttribute('data-i18n-placeholder')));
  });
}

export function setText(el, key, vars) {
  if (!el) return;
  el.textContent = t(key, vars);
  el.setAttribute('data-i18n', key);
}

export function formatDate(iso) {
  try {
    const date = new Date(iso);
    return new Intl.DateTimeFormat(current === 'ar' ? 'ar-EG' : 'en-US', {
      year: 'numeric', month: 'short', day: 'numeric',
    }).format(date);
  } catch {
    return String(iso ?? '');
  }
}

export function colorLabel(index) {
  const keys = ['colors.red', 'colors.green', 'colors.blue', 'colors.yellow', 'colors.pink', 'colors.cyan', 'colors.white', 'colors.random'];
  return t(keys[index] ?? 'colors.random');
}
