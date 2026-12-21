# che Winter · macOS önizlemesi

ChatGPT’nin Mac uygulamasına kar, buz ve hediyeler bırakan bir kızak ekler. Apple Silicon ve Intel için tek uygulama. macOS 13 veya sonrası gerekir. iPadOS’ta çalışmaz.

## Denemek için

[Hazır DMG paketini indir](https://github.com/AhmetYTK/che-winter-desktop/releases/download/v0.11.0-preview.4/che-Winter-macOS.dmg) veya Xcode kurulu bir Mac’te proje kökünden `bash macos/build.sh` çalıştır. Betik testlerden sonra `dist/che-Winter-macOS.dmg` oluşturur. Disk görüntüsünü aç, che Winter’ı Uygulamalar’a sürükle ve başlat. Ayarlar menü çubuğundaki kar tanesinde.

Her oturumda otomatik açılması için kar tanesi menüsünde **Oturum açınca başlat** seçeneğini aç. Mac onay isterse Sistem Ayarları’nda Giriş Öğeleri bölümünden izin ver.

Önizleme yerel olarak imzalanır. Apple Developer ID ve noter onayı yoktur. macOS indirilen uygulamayı engelleyebilir. Güvenlik ayarlarını kapatma.

- Kar için ChatGPT penceresini öne getir. Düşük güç modu kar sayısını ve pencere kontrol sıklığını azaltır.
- Kızağı çağırıp sohbet penceresine dön. Hediyeler kendiliğinden düşer. Kızağa tıklarsan tıklama alttaki uygulamaya da ulaşır.
- Yazı kutusundaki buzlanma deneysel. Açmak istersen Sistem Ayarları → Gizlilik ve Güvenlik → Erişilebilirlik bölümünden che Winter’a izin ver. Bu izin macOS’ta geniş kapsamlıdır. Uygulama yalnızca pencere ve denetim geometrisini bulmak için kullanır. Alan bulunamazsa çerçeve gizlenir.
- Çıkmak için kar tanesine tıkla ve Çıkış’ı seç. Kaldırırken uygulamayı silip verdiğin izni kaldırabilirsin.

Efektler yerel çalışır. Ekran görüntüsü alınmaz, mesajlar ve tuşlar kaydedilmez. Otomatik güncelleme yoktur.

## Preview 3

Güncellemeden önce her eski kar tanesi simgesinden Çıkış’ı seç. Yeni sürümü Uygulamalar’a sürüklerken eski kopyayı değiştir. Numaralı eski kopyalar varsa onları başlatma. Tek kopya koruması Preview 3 ile başlar.

İlk açılışta ayarlar görünür. ChatGPT masaüstü uygulamasında bir sohbet aç ve **ChatGPT’de karı ve kızağı dene** düğmesine bas. Bu işlem kış temasını, karı ve kızağı açar. Pencere küçükse büyüt, Dock’a indirdiysen geri getir. Ayarları kapattıktan sonra menü çubuğundaki kar tanesinden tekrar açabilirsin.

## Hediye modu

Kızak 3–5 dakikada bir görünür. Kar tanesinden **Güçlü Mac**’i seçersen ChatGPT arka planda görünürken efektler aynı hızda sürer. Pencereyi küçültünce efektler gizlenir.

- **Hediye modu** için Noel Baba’yı da aç. **4 sıra** en fazla dört sıra biriktirir. Buzlanma yazı alanını bulduğunda bu alanı boş bırakır.
- **Ekranı doldur** modunda hediyeler her geçişte birikir. Fareyi üzerlerinde gezdirerek dağıt. Tümünü temizlemek için hediye modunu kapat.
- **J şekeri** yalnızca ChatGPT öndeyken imlecin yanında görünür. Sistem imleci değişmez.

## Doğrulama

Derleme sırasında örnek AppKit penceresiyle konum, yeniden boyutlandırma, tıklama geçirgenliği ve gizleme sınanır. Gerçek ChatGPT’de ek yükleme, Enter, tam ekran, farklı ekranlar, arka plan sıralaması ve enerji tüketimi ayrıca doğrulanmalıdır.
