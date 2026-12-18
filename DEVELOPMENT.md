# che Winter geliştirme rehberi

## Hızlı başlangıç

Windows x64 üzerinde .NET Framework 4.8 Developer Pack, Python 3.10+ ve Go 1.26+ kurun. Proje kökünde PowerShell ile çalıştırın.

```powershell
python build.py test
./dist/che-Winter-0.11-Test.exe
```

Önizleme imzasızdır. Güvenlik uyarılarını devre dışı bırakmayın. Deneme için kurucuya ihtiyaç yoktur.

## Kaynak kodu

- `app/Program.cs`, `Tray.cs` ve `WindowTracking.cs` uygulamayı, tepsi menüsünü ve hedef pencereyi yönetir.
- `app/Settings.xaml` kontrol panelinin görünümünü tanımlar. Derleme bu dosyayı uygulamaya gömer.
- `app/ComposerTracker.cs` yazı alanının sınırlarını izler. `ComposerFrost.cs` ve `IceRim.cs` buz efektini çizer.
- `app/Snow.cs`, `Sleigh.cs`, `SleighArt.cs` ve `Gifts.cs` sahnedeki efektleri içerir.
- `GiftPile.cs` dört sıralı yığını yönetir. `GiftField.cs` ve `GiftGravity.cs` pencereyi dolduran paketleri, fareyle dağıtmayı ve düşüşü yönetir. İki seçenek de Güçlü PC modunda Noel Baba açıkken kullanılabilir.
- `GiftWrapping.cs` sekiz hediye çizimini önbelleğe alır. `CandyCursor.cs` şekeri çizer. `ArrowCursor.cs` ChatGPT üzerine gelindiğinde Windows okunu geçici olarak değiştirir ve çıkışta eski kopyayı geri yükler. Bu ayar varsayılan olarak kapalıdır.
- `app/*.go` başlatıcı ve güncelleyiciyi, `setup/main.go` kurucuyu içerir.

## Dağıtım kanalları

| Komut | Sonuç |
| --- | --- |
| `python build.py test` | Güncelleme kapalı, imzasız che-Winter-0.11-Test.exe kurulum gerektirmez. Tercihleri %LOCALAPPDATA%\CheWinterPreview altında saklar. Ayrıca ayrı bir test kurucusu üretilir. Mevcut doğrudan kurulumu değiştirebildiği için ayrı test hesabı kullanın. |
| `python build.py direct` | WINTER_PUBLIC_KEY değerini gömen GitHub kurucusu |
| `python build.py store` | Yalnızca önceden derlenmiş x64 WPF uygulaması |
| `python build.py msix` | Windows SDK MakeAppx ve Pillow ile Store paketi |

Kontrol panelini yeniden açmak için tepsi simgesine çift tıklayın. Bitti düğmesi paneli gizler. Tepsi menüsündeki Çıkış uygulamayı sonlandırır. Doğrudan kurulumu Windows ayarlarından kaldırın. Tercihler %LOCALAPPDATA%\ChatGPTWinter\settings.ini içinde kalır. MSIX uygulamasında Windows dosya yönlendirmesini ve geçişte ayarların korunmasını ayrıca sınayın.

## İmzalı güncelleme

Yalnızca güvenilir yayıncı makinesinde `python -m pip install cryptography` çalıştırın. Özel anahtar şifrelenmemiştir. Erişimi sınırlı, yedekli ve bulutla eşitlenmeyen bir dizin kullanın. Aşağıdaki keygen satırı ilk sürümde yalnızca bir kez kullanılır.

```powershell
$key = Join-Path $env:LOCALAPPDATA 'che-winter-publisher.key'
python release.py keygen --key $key
$env:WINTER_PUBLIC_KEY = python release.py public --key $key
python build.py direct
# Authenticode ile kurucuyu imzaladıktan sonra özeti yenileyin.
python -c "import build. build.checksum(build.DIST / 'che-Winter-Setup.exe')"
python release.py sign --key $key --version 0.11.0 --installer dist/che-Winter-Setup.exe
$env:WINTER_INTEROP = '1'
go test -v app/manifest.go app/manifest_test.go app/interop_test.go
```

Sürüm yükseltirken app/manifest.go, app/Program.cs ve app/SettingsPanel.cs, setup/main.go ve store/AppxManifest.xml sürümlerini eşleyin. Doğrulama sonrası che-winter-releases deposunda vX.Y.Z etiketli kararlı sürüme yalnızca imzalı che-Winter-Setup.exe, SHA-256 özeti ve manifest.json eklenir. Önce ayrı bir test deposunda test anahtarı ve o depoya göre değiştirilmiş adreslerle uçtan uca doğrulama gerekir. Her ikili dağıtımla birlikte aynı sürümün eksiksiz kaynak koduna ücretsiz erişim sağlayın. İmzalama anahtarlarını paylaşmayın.

İstemci yalnızca açıkken ve çevrimiçi olduğunda 24 saatte en fazla bir kez https://github.com/AhmetYTK/che-winter-releases/releases/latest/download/manifest.json adresini denetler. Sürüm, Ed25519 imzası, sabit sürüm adresi, boyut ve SHA-256 kontrol edilir. Anahtar değişikliği mevcut anahtarla imzalı geçiş sürümü gerektirir. v0.10 kullanıcıları ilk güvenilir kurucuyu elle yüklemelidir. Eski update-feed.json artık okunmaz.

## Microsoft Store

Partner Center'dan Identity Name, Publisher ve PublisherDisplayName değerlerini sırasıyla STORE_NAME, STORE_PUBLISHER ve STORE_DISPLAY ortam değişkenlerine girin. `python -m pip install Pillow` sonrasında `python build.py msix` kullanın. Paket yalnızca Winter.exe, simgeler ve manifest içerir. Güncellemeleri Store yönetir. runFullTrust gerekçesi Win32 pencere konumu, WPF saydam katman, tepsi ve isteğe bağlı UI Automation erişimidir. Bu iznin onayı, marka ve ürün adı uygunluğu, imzalı kurulum, WACK, güncel Store ilkeleri, kaldırma ve sürüm yükseltme testleri bekliyor.

Mağaza açıklama taslağı — ChatGPT masaüstü penceresine ayarlanabilir kar, buzlu kenarlar ve hediyeler bırakan bir kızak ekleyin. Düşük güç modunu seçin veya efektleri tepsi menüsünden duraklatın. ChatGPT masaüstü uygulaması ayrıca gerekir.

Gizlilik taslağı — Efektler yerel çalışır. Hedefi bulmak için işlem adı ve gerektiğinde pencere başlığı kontrol edilir. Deneysel buzlanma erişilebilirlik ağacından denetim türü, kimlik, etkinlik, görünürlük ve sınırları okur. Sohbet metni, ekran görüntüsü veya tuş kaydı alınmaz. Tercihler ve hata günlükleri yereldir. Telemetri yoktur. Doğrudan sürümde isteğe bağlı güncelleme denetimi GitHub'a IP adresi ve istemci sürümünü iletir. Store sürümünde bu istek yoktur. Gönderim için yayımlanmış gizlilik URL'si, destek bağlantısı, ekran görüntüleri ve yaş derecelendirmesi gereklidir.

## Ölçüm

Actions akışı yalıtılmış Windows sunucusunda panel ve boşta çalışma kontrolü için hazırlanmıştır. Gerçek PC'de Görev Yöneticisi'nden WPF sürecinin PID değerini alın. Örnek komut `./scripts/Measure-Winter.ps1 -ProcessId 1234 -Seconds 60 -Scenario eco -Output eco.csv`. CPU toplam mantıksal işlemci kapasitesine göre hesaplanır. RAM çalışma kümesi ve özel bellek olarak MiB cinsinden, GPU en yoğun süreç motoru olarak kaydedilir. Eksik GPU sayacı boş kalır. DWM, ChatGPT ve kısa süreli güncelleme süreci bu ölçüme dahil değildir. Her cihazda aynı çözünürlükte boşta, normal, düşük güç, güçlü PC, arka plan, kızak, küçültülmüş ve kapalı hedef senaryolarını ayrı kaydedin. İşletim sistemi, DPI, CPU ve GPU modelini rapora ekleyin.

## Testler

`go test app/manifest.go app/manifest_test.go` güncelleme bildirimini doğrular. Windows iş akışı altı örnek yazı alanında büyüme, küçülme, ekler ve arka plan takibini sınar. Ayrıca paneli, efekt katmanını, başlatıcıyı ve geçici kimlikle MSIX paketlemeyi kontrol eder.

### Gerçek cihazda sürüm öncesi kontrol

- Yeni sohbet (ortalanmış kutu), mevcut sohbet (alttaki kutu), gönderme ve otomatik küçülme. Enter/Shift+Enter, çok satırlı metin, yapıştırma.
- Tek/çoklu görsel ve dosya ekleme, ek kaldırma, yükleme önizlemesi. cevap akışı, yeni sohbete geçiş, sohbet geçmişi/arama/modal pencereler.
- Maksimize, yeniden boyutlandır, pencereyi taşı, 100/125/150/200% ölçek, farklı DPI monitöre taşı, minimize/geri getir. açık ve koyu tema.
- Ön plan/arka plan, güçlü PC ve düşük güç, tema/buzlanma kapatma, ChatGPT kapatma/açma. Kutu görünmüyorsa efekt de görünmemeli. Yanlış pozisyon kabul edilmez.
- Güncelleme kanalı: çevrimdışı başlangıç, yeniden bağlantı, aynı gün yeniden açma, bir sonraki 24 saat, geçersiz imza/hash, eski sürüm, yarıda kesilen indirme, hazırlama hatası, otomatik güncelleme kapalı, başarıyla yeniden açılma ve ayar korunması.
