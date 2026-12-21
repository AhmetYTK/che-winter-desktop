# che Winter · İzinler ve gizlilik

Bu açıklama [Windows Preview 2](https://github.com/AhmetYTK/che-winter-desktop/releases/tag/v0.11.0-preview.2) ve [v0.11.0 Preview](https://github.com/AhmetYTK/che-winter-desktop/releases/tag/v0.11.0-preview) indirmeleri için geçerlidir. [English](#english)

**Sohbetler.** che Winter mesaj metinlerini, fotoğraf içeriklerini ve klavye girişlerini kaydetmez. Ekran görüntüsü almaz. Efektler cihazında çalışır. ChatGPT’nin kendi veri işleme süreçleri devam eder.

**Bağlantılar.** Bu paketlerde che Winter’a ait bir bulut hesabı, reklam, telemetri veya otomatik güncelleme yoktur. GitHub indirme isteklerini kendi politikalarına göre işler. Geliştirme rehberindeki ayrı güncelleyicili Windows sürümü etkinleştirildiğinde GitHub’a bağlanabilir.

| Sürüm | Neye erişir? | Nasıl kapatılır? |
| --- | --- | --- |
| [Chrome ve Edge](browser/extension) | Sayfa betiği chatgpt.com üzerinde çalışır. Sayfa erişimi içerik okuma ve değiştirme yetkisi verir. Mevcut kod kutuyu bulur, sayfa yapısındaki değişiklikleri izler ve efekt ekler. Tercihleri tarayıcıda yerel olarak saklar. | Uzantılar menüsünden kaldır ve sekmeyi yenile. |
| [Windows](app) | Hedefi işlem adı, pencere konumu ve gerektiğinde pencere başlığıyla tanır. Buzlanma için UI Automation kullanır. “Ekranı doldur” veya “J şekeri imleci” açıkken efekt için imlecin anlık konumunu kontrol eder. İmleç konumlarını diske kaydetmez veya göndermez. İsteğe bağlı J şekeri, fare ChatGPT üzerindeyken Windows’un ortak okunu geçici olarak değiştirir. Pencereden çıkınca eski oku geri yükler. Zorla kapatmadan sonra gerekirse Denetim Masası → Fare → İşaretçiler bölümünde kendi düzenini yeniden uygula. Tercihler ve varsa hata günlükleri yereldir. | Windows ile başlat seçeneğini kapat, tepsiden çık ve EXE’yi sil. Ayar dosyaları %LOCALAPPDATA% altında CheWinterPreview klasöründe kalabilir. |
| [Mac](macos) | İsteğe bağlı buzlanma için geniş kapsamlı Erişilebilirlik izni gerekir. Mevcut kod pencere ve denetimlerin türünü, konumunu ve boyutunu sorgular. Hediyeler ve J şekeri için imleç konumunu yerel olarak kullanır. İmleç kızaktayken fare düğmesinin durumunu kontrol eder. | Oturum açınca başlat seçeneğini kapat, uygulamadan çık ve sistem ayarlarından izni kaldır. Uygulamayı silmek yerel tercihleri her zaman temizlemez. |

[Hata bildirirken](https://github.com/AhmetYTK/che-winter-desktop/issues) herkese açık bir sayfaya yazdığını unutma. Özel konuşma, dosya, hesap bilgisi veya ham günlük paylaşma.

## English

This notice covers Windows Preview 2 and the v0.11.0 Preview downloads. Effects run locally. che Winter does not read chat text, capture screenshots, log keystrokes or send your conversations to a server. These downloads have no analytics, ads or automatic updates. GitHub handles downloads, and ChatGPT continues to process your requests under its own policies.

- **Chrome and Edge** grant page access on chatgpt.com. The script locates the composer, watches structural changes and adds effects. Preferences use local extension storage. Remove the extension and reload the tab to stop it.
- **Windows** checks process names, window geometry and, when needed, a window title. Frost uses UI Automation. The optional “Fill window” and candy cane effects check the current pointer position. It never writes positions to disk or sends them anywhere. The optional candy cane temporarily replaces the shared Windows arrow while hovering over ChatGPT and restores it on leave. If the app is forcibly terminated, reapply your pointer scheme in Control Panel → Mouse → Pointers if needed. Settings and diagnostics stay local. Disable launch at login before deleting the portable EXE.
- **Mac** uses broad Accessibility permission for optional frost. The code queries control roles and bounds and checks mouse button state over the sleigh. Gifts and the candy cane use the pointer position locally. Disable launch at login and revoke Accessibility access in System Settings when removing the app.

Desktop preferences can remain after removal. Issues are public. Please keep private chats, files, credentials and raw logs out of reports.
