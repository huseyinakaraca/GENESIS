# GENESIS

- Unity 6000.6.4f1, URP 2D. Editör işlemlerinde Unity MCP kullan.
- Oyun kodu Assets/Genesis altında, çalışma zamanı kaynakları Resources/Genesis altında.
- Android öncelikli, dikey 9:16 ve çevrim dışı oynanış.
- Değişikliklerden sonra Console ve Play Mode sonuçlarını kontrol et.
- Önemli ilerlemeleri PROGRESS.md dosyasına kaydet.
- Ücretli paket alma ve Higgsfield MCP kullanma.

## Aşama 2
- Sahne Assets/Genesis/Genesis.unity. Savaş simülasyonu GenesisBattle.cs içinde. Skin, Hud ve UI kısmi sınıfları görsellik ve etkileşimleri yönetir.
- ArtSources içindeki özgün dosyaları koru. Çalışma zamanında Interface ve Tissue atlaslarını kullan.
- Play Mode içinde GenesisBattle.VerifyColony() izole kayıtla savaşları ve birleşmeleri sınar, açık savaşı sıfırlar. Yalnızca test oturumunda çalıştır.
- Profiler ölçümlerini odaklı Game View ile 1× ve 2× hızda tekrarla. Sonuçlar PROGRESS.md içinde. Android cihaz ölçümü bekliyor.

## Düzenlenebilir ekranlar
- Assets/Genesis/Screens altındaki MainMenu, Battle, Collection, Evolution ve Settings prefablarını Prefab Mode içinde düzenle. Layout altındaki bağlı nesneleri silmeden RectTransform, Image ve Text değerlerini değiştir. Dinamik metinler, seçim renkleri ve dil karşılıkları çalışırken güncellenir.
- Battle içindeki Socket nesneleri, Channel ve Nucleus konumları oyun alanına aktarılır. Kanal noktaları oyun birimindedir. Son nokta çekirdeğe bağlanır.
- Genesis Colony üzerindeki GenesisBattle bileşeni ekonomi, dalga ve prefab bağlantılarını taşır. Tür değerleri Assets/Genesis/Data altında. Validate screen bindings komutuyla bağlantıları kontrol et.
- UI üretici çağrılarının sırası prefab içindeki seri bağlarla eşleşmelidir. Yerleştirmede önceden hazırlanan HUD ve hücreleri kullan.

## Savaş kuralları
- GenesisBattle.Combat.cs tür, hasar, menzil, DNA, eğitim ve boss kurallarını içerir. Bakiye sınırı ve boss değerleri Genesis Colony Inspector üzerinden ayarlanır.
- Bossun havuza dönmesi ölüm kanıtı sayılmaz. Son dalgada yalnız bossKilled doğruysa ve yaşayan düşman kalmadıysa zafer ver.
- Play Mode test oturumunda VerifyCombat() ile varsayılan sekiz dalgayı dene. Test aktif savaşı sıfırlar ve kayıt yazımını baskılar. VerifyColony() içindeki eski otomatik savunma artık evrim kullanmadığından son dalgayı kaybedebilir.

## Biyom ve ekran düzenleme
- Assets/Genesis/Screens içindeki 15 prefabı Prefab Mode veya Assets/Genesis/Pages sahneleriyle düzenle. Battle, VolcanicRift ve CrystalColony aynı HUD bağ düzenini kullanır. Rota için Channel, yuva için Socket ve varsayılan atmosfer için Biome öğelerini düzenle.
- Pages sahnesinden Play Mode açıldığında Genesis.unity çalışır; çıkışta önceki `playModeStartScene` ve açık sayfa sahnesi (`GenesisPageScenes.cs`) geri yüklenir.
- Genesis sahnesinde Genesis Colony > Genesis Battle > Optional Art Overrides alanlarına Sprite ata. Boş alanlar mevcut görselleri kullanır. Karakterleri ortalanmış, şeffaf ve tek sprite olarak içe aktar. Biyom için dikey görsel tercih et.
- CreateLayouts ilk oluşturma aracıdır. Mevcut düzenleri değiştirmek için yeniden üretme. VerifyBiomes yalnız Play Mode test oturumunda kullanılmalıdır.

## Kayıt, denge ve mobil UX doğrulamaları
- SaveData v2 (`genesis.save`, `genesis.save.sig`, `genesis.save.bak`, `genesis.save.bak.sig`) FNV-1a imzalı yedekten kurtarma ve ertelenmiş savaş içi yazım kullanır.
- Tüm `Verify*` testleri yeniden girilebilir `BeginIsolatedTest` (`testScopeDepth`) kapsamıyla çalışır; Play Mode testlerinde `VerifySaveIsolation()`, `VerifyBalanceMatrix()` ve `VerifyMobileUxAndCopy()` ile kayıt değişmezliğini, denge eğrilerini, geri tuşunu, arka plan otomatik duraklatmayı, TR/EN metin uyumunu ve asenkron ambiyansı doğrula.
- Android geri tuşu/hareketi `HandleBackNavigation()`, uygulama arka plan/odak kaybı `PauseBattleForBackground()` ile yönetilir; savaş kullanıcı onayı olmadan sürdürülmez. Biyom ambiyansı arka plan iş parçacığında (`Task.Run`) sentezlenir.
