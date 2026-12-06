# Benzinlik etkileşimleri

- `E` veya sol tık, hedeflenen kapağı/çekmeceyi açıp kapatır. Mevcut oyuncu etkileşim mesafesi ve duvar engellemesi kullanılır.
- İki tekerlekli konteynerin kapakları gövdelerinden ayrıldı; yakın/uzak LOD seviyelerinde aynı menteşeyi izler. Önceden mevcut ayrı konteyner kapağının da hedef/engel bağlantısı tamamlandı.
- `counter/Drawer slide` altındaki mevcut çekmece 0.8 metre ileri/geri kayar. Hareket hızı Inspector'daki `slideMetresPerSecond` ile ayarlanır. `TwoSidedDoor` bileşeninde `MotionMode.Sliding`, normal kapılarda varsayılan `Hinged` kullanılır.
- Cold Drinks dolabının mevcut `Vintage_Door_Frame` modeli, `Cold Drinks left door hinge` altına bağlandı. Dolabın orijinal gövde mesh'i ve rafları korunur.
- `Station wall clock/Clock hands` altındaki `StationAnalogClock` saati 10:10'dan başlatır. `gameSecondsPerRealSecond = 60`: gerçek 1 saniye = oyun içinde 1 dakika. Değeri 1 yaparsanız gerçek zaman hızında ilerler. Hareket oyun duraklatıldığında durur.

`Tools/ValidateStationInteractions.cs`, gerçek sahnede E ile açma, sol tıkla kapatma, hareketin tamamlanması ve saatin ilerlemesi/gün içi dönüşünü kontrol eder. Sonuçlar ve görsel kontroller `Recovery/StationInteractions_20261206` içinde tutulur. Bu araç Assets dışında olduğundan oyuna dahil edilmez.

Kaynak FBX dosyaları değiştirilmedi. Üretilen gövde/kapak mesh'leri `Meshes` klasöründedir; kurulum öncesi sahne yedeği inceleme kayıtlarıyla birlikte saklandı.
