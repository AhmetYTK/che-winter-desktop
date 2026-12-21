# che Winter güvenlik rehberi

## İndirme ve izinler

- Paketleri [resmî GitHub sürümlerinden](https://github.com/AhmetYTK/che-winter-desktop/releases) indir. Başka bir depodan derlenen kopya aynı adı ve simgeyi kullanabilir.
- Windows önizlemesini çalıştırmadan önce [Sigstore imzasını doğrula](CODE_SIGNING.md). Dosyayla aynı yerden indirilen SHA-256 özeti tek başına yayıncının kimliğini doğrulamaz.
- Windows önizlemesi yönetici izni istemez. Bir kopya senden yükseltme, güvenlik duvarı istisnası veya antivirüsü kapatmanı isterse işlemi iptal et.
- Windows ile başlatmayı kullanıyorsan EXE’yi yalnızca senin yazabildiğin kişisel bir klasörde sakla. Bu seçenek mevcut kullanıcının oturum açma kaydını değiştirir.
- [Platform izinlerini incele](PRIVACY.md). Efekt için pencere tanıma bir kimlik doğrulama yöntemi değildir. Bilgisayarında yönetici yetkisini zaten ele geçirmiş birini uygulama engelleyemez.

## Güvenlik sorunu bildirimi

Açık bir issue içinde özel konuşma, erişim anahtarı, kişisel veri veya açığın nasıl kullanılacağını paylaşma.
GitHub’daki Security bölümünde **Report a vulnerability** seçeneği varsa özel bildirim gönder.
Yoksa yalnızca etkilenen sürümü ve platformu belirterek proje sahibinden özel iletişim kanalı iste.

## Sürüm hazırlama

Uygulama kaynakları, testler ve derleme adımları açıktır. Özel imzalama anahtarları, hesap erişim bilgileri ve kullanıcı verileri depoya girmez.
Windows sürümünü yayımlamadan önce [imza sürecini](CODE_SIGNING.md) izle ve taslaktaki EXE özetini Windows doğrulama kaydıyla karşılaştır.
