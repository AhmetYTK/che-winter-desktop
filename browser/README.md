# che Winter · Chrome ve Edge

Bu önizleme yalnızca masaüstünde **https://chatgpt.com/** adresinde çalışır. Ayrı bir uygulama kurman gerekmez.

1. Eklenti ZIP’ini bir klasöre çıkar veya bu depodaki `browser/extension` klasörünü kullan.
2. Chrome’da `chrome://extensions`, Edge’de `edge://extensions` adresini aç.
3. Geliştirici modunu açıp **Paketlenmemiş öğe yükle** seçeneğiyle `manifest.json` bulunan klasörü seç.
4. ChatGPT sekmesini yenile. Tarayıcının uzantılar menüsünden che Winter’ı açarak efektleri ayarla.

Kızağa tıklayınca hediyeler düşer. Sekmeyi arka plana aldığında efektler durur. Tarayıcı eklentisi ve masaüstü uygulaması ayarlarını ayrı tutar.

Ayarlar tarayıcıda saklanır. Eklenti sohbet metnini okumaz ve sunucuya veri göndermez. ChatGPT’nin sayfa yapısı değişirse buzlanma görünmeyebilir.

## Test

Python ve Playwright kurulu bir ortamda `python -m playwright install chromium` ve ardından proje kökünden `python browser/test.py` çalıştır. Edge için `BROWSER` ortam değişkenini `msedge` yap. Test, ağ isteklerini yerel örnek sayfayla yanıtlar.
