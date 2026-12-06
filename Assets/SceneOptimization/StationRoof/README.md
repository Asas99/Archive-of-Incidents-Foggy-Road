# Benzinlik tavanının güneş engellemesi

`Station Roof Sun Occlusion` sahne nesnesi, benzinlikteki mevcut beş solid tavan küpünü güneşe doğru ışın/kutu kesişimi için kullanır. Böylece çatı altında kalan Lit yüzeyler URP'nin kamera merkezli gölge mesafesinin dışında da doğrudan güneşten korunur. Genel gölge mesafesi ve orman gölgeleri genişletilmez; ek kamera, ışık veya shadow map yoktur.

Yakındaki normal URP gölgeleri, ek ışıklar, ortam ışığı, emission ve malzeme dokuları korunur. Ek kesişim yalnızca bina sınırları içinde, ana güneş gölgesinin mesafe geçişinde/dışında hesaplanır. Güneş yönü ve gerçek tavan dönüşü/ölçeği çalışma sırasında okunur. Bu bir ekran karartma efekti veya sabit siyah renk değildir.

## Düzenleme ve geri alma

- Aktif sahne: `Assets/game prototype scene.unity`.
- `StationRoofSunOcclusion.cs` bileşenindeki `solidCeilings`, gerçek `benzinlik/Cube (1)`–`Cube (5)` nesneleridir. Mesh ve transformları değiştirilmedi.
- `receiverBounds` dünya koordinatındadır; binayı başka bir konuma taşırsanız bu sınırı da güncelleyin.
- `Materials` klasöründeki malzemeler, orijinal Lit malzemelerin doku ve ayarlarını koruyan varyantlardır. Sahne bunları kullanır; kaynak malzeme dosyaları değiştirilmez.
- Bileşeni kapatmak, kayıtlı korumalı malzemeleri kaynak malzemelerine döndürür. Yeniden açmak korumayı geri getirir. Başka bir malzemeye yapılmış bağımsız atamalar geri alınmaz.
- Oyun sırasında kaynak malzemelerle yeni bir nesne oluşturursanız `RegisterReceiver(renderer)` veya `RefreshReceivers()` çağırın. Sahne açılışında mevcut aktif/pasif renderer'lar otomatik bulunur.
- Güneş kapatıldığında, gölgesi kapatıldığında veya tavan nesnesi devre dışı bırakıldığında ilgili koruma kaldırılır.

## Sürüm ve doğrulama

`StationRoofProtectedLit.shader`, projede kurulu URP 17.0.4 Lit shader'ından türetildi. Özellik/constant-buffer düzeni korunur; doğrudan ışık yoluna `StationRoofShadow.hlsl` eklenir. `UniversalForwardOnly` ile forward gölgelendirme kullanır. URP paketi yükseltilirse bu kopya güncel Lit kaynağıyla yeniden karşılaştırılmalıdır; Packages altında değişiklik yapılmadı.

`Tools/StationRoofPermanentTrial.cs`, koruma kapalı 68.5 m / koruma açık 68.5 m / koruma kapalı 140 m durumlarını aynı kamera, 1080p ve dondurulmuş simülasyonla tekrarlar. Her aşama sonunda ayarları geri yükler; Assets dışında tutulur ve oyuna dahil olmaz.

İlk kurulum öncesi sahne yedeği ve tekrarlı görüntü/zamanlama kayıtları: `Recovery/StationRoofSunOcclusion_20261206/`.

6 Aralık 2026, RTX 3060 Laptop / 1080p editör doğrulaması:

| Açı | Eski 68.5 m | Korumalı 68.5 m | Genel 140 m |
|---|---:|---:|---:|
| Yakın dış açı | 71.0 FPS | 69.9 FPS | 65.9 FPS |
| Uzak dış açı | 69.5 FPS | 69.2 FPS | 64.5 FPS |

İç duvarda seçilen görüntü bölgelerinin ortalama parlaklığı korumalı shader ile 140 m referansı arasında 8-bit ölçekte 0.04'ten az farklıydı; eski görüntünün aşırı güneşli bölgesi giderildi. Bu, tüm ekranın piksel eşitliği veya fiziksel ışık şiddeti ölçümü değildir. Korumalı durumda batches ve işlenen üçgen sayıları eski ayarla aynı kaldı. Orman için ayrıca ABBA sıralı tekrar yapıldı; son iki örnekte medyan kare süreleri 18.405 / 18.409 ms, çizim sayıları aynıydı. CPU/editör dalgalanması mevcut; standalone build performansı henüz ölçülmedi. Shader derleme hatası yok.
