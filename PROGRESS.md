# GENESIS ilerleme

## İlk oynanabilir sürüm

- Unity 6000.6.4f1 ve GENESIS editör bağlantısı doğrulandı.
- İlk biyom, üç savunma türü, sekiz dalga ve son dalga boss tasarlandı.
- DNA, yerleştirme, birleştirme, melezleşme, çekirdek ve sonuç ekranları eklendi.
- Türkçe ve İngilizce arayüz, koleksiyon, ayarlar ve kalıcı çekirdek geliştirmesi eklendi.
- Android hedef modülü mevcut editörde bulunamadı.

Test sonuçları aşağıda güncellenecek.

## GENESIS — Aşama 2 • 19 Aralık 2026

Unity 6000.6.4f1, Renderer2D, Windows Editor ve RTX 4050 Laptop GPU üzerinde çalışıldı. Assets/Genesis/Genesis.unity sahnesi korundu. Değişiklik öncesi Assets, Packages, ProjectSettings ve iki proje notu Genesis-before.zip içine alındı.

### Ölçümler

Unity Profiler ve ProfilerRecorder ile Game View odakta, ilk dalgada üç savunma canlısıyla ölçüldü. Ana iş parçacığı, GPU, bellek ve GC için 310 karelik koşunun son 180 örneği kullanıldı. Editör ve bağlı MCP bu rakamlara dahildir. Ondalık KB ve GB kullanıldı.

| Sürüm ve hız | Ana iş parçacığı ms | GPU Frame Time ms | GC KB/kare | Toplam kullanılan GB |
| --- | ---: | ---: | ---: | ---: |
| Önce 1× | 16,63 | 15,30 | 172,3 | 3,85 |
| Önce 2× | 16,63 | 15,32 | 184,8 | 3,86 |
| Havuz ve HUD düzenlemesi 1× | 16,64 | 15,40 | 165,9 | 3,92 |
| Havuz ve HUD düzenlemesi 2× | 16,64 | 15,01 | 173,1 | 3,95 |
| Son 1× | 16,62 | 15,38 | 181,2 | 4,38 |
| Son 2× | 16,63 | 15,10 | 184,3 | 4,34 |

Ham kare kayıtlarında ilk 120 karelik odaklı örnek 16,67 ms ve p95 17,23 ms verdi. Son 120 karede 1× ortalama 16,664 ms, p95 17,218 ms ve 2× ortalama 16,665 ms, p95 17,231 ms ölçüldü. İki örnek de yaklaşık 60 FPS. Son örneklerde GenesisBattle.Update ortalama 0,033 ve 0,034 ms, EditorLoop 15,28 ve 15,25 ms sürdü. EditorLoop bekleme de içerir. Odak dışındaki ilk örnekte 99,55 ms süren karenin 99,04 ms'si EditorLoop içindeydi. MCP tek başına ölçülmedi. Kayıt kapalı, sayaçlar açık 1× tekrarında 310 kare ortalaması 16,89 ms (59,2 FPS), GPU sayacı 4,36 ms oldu. Bu farklı koşul diğer GPU süreleriyle doğrudan kıyaslanmamalı.

Görsel genişletmenin ara sürümünde 20,73 ve 19,42 ms ortalamalar ve 50,48 ve 47,13 ms p95 görüldü. Sonrasında 36 ayrı plankton nesnesi tek mesh üzerinde 48 parçacığa dönüştü. UnityStats anlık draw call sayısı eski sürümde 55, ara sürümde 83 ve 74, son sürümde 45 ve 36 oldu. Düşman sayısı ve ölçüm anı değişti. Batch sayacı ve ham GPU süresi sıfır döndü. GPU tablosu ProfilerRecorder sayacından alındı. GPU kullanım yüzdesi, overdraw oranı, oyun işleminin bağımsız belleği ve kalıcı 60 FPS doğrulanmadı. Son 1× GC ve editör belleği yükseldi. Uzun süreli cihaz profili gerekiyor.

### Uygulama ve kullanım

- Mevcut düşman havuzu korundu. Atış ve parlama efektleri 24 nesneli başlangıç havuzunu paylaşır. Öldürme ve dalga değişimleri HUD değerlerini günceller. Seçim ve ekran değişimlerinde arayüz hâlâ yeniden kuruluyor.
- Kamera HDR ve MSAA kapalı. Kullanılmayan yönlü ışık kapalı. Mevcut URP 2D ayarlarında derinlik ve opak doku kopyaları zaten kapalıydı. Ortak UI atlası, yeniden dilimlenmiş canlı atlası, sıkıştırma ve mipmap düzenlemeleri uygulandı.
- Menü bağımsız kompozisyon, özel logo ve hareketli organizmalar içerir. Kartı sürükle veya kart ile boş yuvaya sırayla dokun. Dolu canlıyı seçip eş seviyeli ikinci saf canlı ile birleştir. Üç farklı melez koleksiyonda açılır.
- Seçilen canlı için savaş boyunca 25 DNA karşılığında altı daldan biri seçilebilir. Ana menüde dallar incelenebilir ve kalıcı çekirdek seviyesi geliştirilebilir. Müzik ve efektler ayrı açılıp kapanır. Titreşim isteğe bağlıdır.
- Özgün sentezlenmiş kısa müzik döngüsü, sesler, biyolojik kanal, zarlar, saldırı geri bildirimi, boss girişi, sağlık ve dalga göstergeleri eklendi. Melezler katmanlı sprite kullanır. Animasyonlar dönüşüm, renk ve efekt tabanlıdır.

### Testler ve sınırlar

İlk koleksiyon derlemesinde eksik Rarity metodu nedeniyle iki CS0103 hatası vardı. Düzeltildi. İlk Profiler oturumu boştu ve bir kayıt kapalı denemesi Play Mode erken kapandığı için tamamlanmadı. Tekrarlar yukarıda. Son derleme ve Play Mode Console kontrolü sıfır hata verdi. Kaynak görseller taşındıktan sonra da test tekrarlandı.

VerifyColony testi gerçek savaş simülasyonunu 0,05 saniyelik adımlarla çalıştırır. Başlangıç savunmasıyla 3. dalgada yenilgi, otomatik satın alımlarla 8. dalgada 15 canla zafer görüldü. Dolu yuva, bütçe, seviye birleştirme, üç melez ve dört temsilî güvenli alanın sınır hesabı denendi. Test sırasında kayıt yazımı engellendi. Ekran görüntüleri Play Mode'dan alındı ve dıştaki editör boşlukları kırpıldı.

Her evrim etkisi ayrı ayrı sayısal olarak sınanmadı. Fiziksel dokunma, titreşim, tüm telefon oranlarında görsel yerleşim, uzun oturum, ses dengesi ve Android paket testi bekliyor. Android modülü indirilmedi. Sonraki öncelik bağımsız cihaz profili ve seçim sırasında UI oluşturma maliyetinin azaltılması.


## Yerleştirme performansı ve ekran prefabları
Önceki proje Genesis-pre-placement.zip içinde yedeklendi. Beş ekran prefabı bağlandı. Hareketli menü ve mevcut atlaslar korundu. Kayıt anahtarı ve şema değişmedi.

Unity Profiler ham ana iş parçacığı verisiyle 50, 90 ve 130. karelerde Buy üzerinden üç yerleştirme yapıldı. Önceki 1× koşusunda yerleştirme sonrası kare GC değeri 478630–537258 bayt, GenesisBattle.Update 2,400–2,830 ms ve Canvas.SendWillRenderCanvases 0,491–0,523 ms idi. Tam HUD silme ve oluşturma kaldırıldı. Sekiz yuva için hücre nesneleri, 14 düşman ve mevcut 24 efekt hazırlandı. Oyun dokusu yükleme izi görülmedi. Editörün kendi kaynak çağrıları ayrıldı.

Son 1× koşusunda 2102–2110 bayt, Update 0,096–0,127 ms, Canvas 0,111–0,418 ms. Son 2× koşusunda 254–258 bayt, Update 0,080–0,115 ms. 125 karelik ortalama ve p95 değerleri 1× için 16,68 ve 17,38 ms, 2× için 16,67 ve 17,15 ms. Önceki tekrarlar 18,92 ve 21,20 ms ortalamaya kadar çıktı. Sabit 60 FPS ve cihaz performansı doğrulanmadı.

İlk dışa aktarma denemesinde CanvasGroup başlatma hatası giderildi. Beş prefabda eksik script yok. İlk gezinme testi başlangıç ekranını bulamadı. Menüden tekrarlanan düğme testi geçti. VerifyColony kayıp, zafer ve üç melez sonucunu verdi. Son Console hata kontrolü temiz. Play Mode kapatıldı.

## Savaş dengesi ve boss düzeltmesi
Genesis-before-combat.zip değişiklik öncesi alındı. Son dalga eskiden çekirdeğe varan bossu da elenmiş sayıyordu. Boss ölümü hasar işleminde kaydediliyor. Çekirdeğe varış kalkan olsa bile yenilgi getiriyor. Boss 500 canla başlıyor, 3,8 saniyede bir uyarılı şok saldırısı yapıyor. Normal dalgalara hızlı, sürü, zırhlı ve dayanıklı düşmanlar eklendi.

Saf ve eş melez birimler 5. seviyeye kadar birleşiyor. Katmanlı görsel, hasar, menzil ve atış hızı kademeli değişiyor. Seçim menzil çemberini ve değerleri gösteriyor. DNA üst sınırı 100. Ödül düşman türüne göre değişiyor. İlk kez oynayanlar için ilk dalgadan önce yerleştirme ve inceleme adımları var. Öğretici tamamlama işareti ayrı kaydediliyor.

İlk test derlemesinde eksik UnityEngine adı düzeltildi. İlk 610 can denemesinde gelişmiş iki düzen de kaybetti. 500 canla tekrarlanan Play Mode simülasyonlarında tek savunmacı 3. dalgada, evrimsiz sekizli 8. dalgada kaybetti. Evrimli düzen 1/60 ve 1/30 saniye simülasyon adımlarında 12 canla kazandı. Boss teması, kalkan, şok, zehirle ölüm, kalan refakatçi, eşit olmayan seviye reddi, seviye 5 sınırı, melezler, öğretici aşamaları ve DNA sınırı sınandı. VerifyCombat sırasında genesis.save aynı kaldı. Son Console sorgusunda hata yoktu.

Sekiz dolu yuva ve 8. dalga ile odaklı Windows Editor kısa ölçümünde 1× ortalama 16,667 ms, p95 17,63 ms ve 2× ortalama 16,665 ms, p95 17,74 ms çıktı. Android cihaz testi yapılmadı.

## Biyomlar ve arayüz
Genesis-before-biomes.zip değişiklik öncesi yedektir. Yeni illüstrasyon üretilmedi. Ortak dokular, biyom renkleri ve düzenlenebilir rotalar kullanıldı. Volkanik Yarık boss dışı hızı %15, spor türünün hasarını %25 yükseltir. Kristal Koloni menzile 0,4 ekler ve zırhlı canını %30 artırır. Tür saldırıları, birleşme ve evrim efektleri havuzu kullanır. İstatistikler, animasyonlu örnek sayacı, keşif ipuçları ve ayrı seçim, detay, duraklatma, evrim ve sonuç prefabları eklendi.

İlk hızlı biyom geçişinde silinen CanvasGroup erişimi düzeltildi. Tekrarda sekiz ekran görüntüsü kontrol edildi. Edit Mode içinde 13 ekranın seri bağları ve scriptleri doğrulandı. VerifyCombat geçti ve kayıt aynı kaldı. VerifyBiomes içindeki otomatik geliştirme stratejisiyle sekiz dalgada sırasıyla 12, 12 ve 14 can kaldı. Son Console hata sayısı sıfır. Odak dışı Windows Editor arka planda çalışırken sekizinci dalga kısa ölçümleri Volkanik 1× ortalama 16,67 ms ve Kristal 2× 16,67 ms. Cihaz ölçümü yapılmadı.


## Sayfa sahneleri ve klasör düzeni
13 ekran prefabı (Assets/Genesis/Screens) değiştirilmeden ve ölçek/kamera geçersiz kılması olmadan `Assets/Genesis/Pages/` altında üç kategoriye ayrıldı: `01_Menu/` (`MainMenu`, `Biomes`, `Collection`, `Species`, `Evolution`, `Settings`), `02_Battles/` (`Abyssal`, `Volcanic`, `Crystal`) ve `03_Overlays/` (`Adaptation`, `Pause`, `Victory`, `Defeat`).

- Kullanılmayan Unity şablon artıkları kaldırıldı: `Assets/Welcome`, `Assets/Scenes` (SampleScene) ve `Assets/Screenshots`. URP 2D ve Input System için gerekli `Assets/Settings` korundu.
- Assets/Genesis/Scripts/Editor/GenesisPageScenes.cs yalnızca `Assets/Genesis/Pages/` altındaki sahneleri ve `Genesis.unity`'yi açılışta 2D Scene View'da sessizce çerçeveleyen `[InitializeOnLoad]` yardımcısını içerir.
- Build Settings korundu: yalnızca Assets/Genesis/Genesis.unity (buildIndex 0).
- Doğrulama: Derleme 0 hata ve 0 uyarı (yalnızca geçici MCP WebSocket bilgisi). `Genesis.unity` Play Mode geçişi, `Volcanic.unity` hiyerarşisi ve `MainMenu.unity` açılışı Console hatasız tamamlandı.


## GENESIS_Visuals entegrasyonu ve Edit Mode Görsel Galerisi
- Yedek: `Backups/Genesis-before-visuals.zip` (8,72 MB). Orijinal `GENESIS_Visuals` kaynak klasörü ve `Assets/Genesis/ArtSources` değiştirilmedi.
- Kaynak: `C:\Unity_HUB\GENESIS\GENESIS_Visuals\` (eski masaüstü konumundan taşındı) — toplam 78 dosya (74 `.png` uzantılı + 4 `.webp`; **tamamı WebP kodluydu**).
- Dönüşüm & Optimizasyon: WIC ile 78/78 gerçek PNG üretildi (`BadPNG=0`), 57 canlı görselinde kenar gürültüsü temizlendi ve %6 boşlukla kare merkezlendi, 12 VFX siyah arka plandan alpha+additive'e ayrıldı. `Assets/Genesis/Art/Runtime/` (48 aktif sprite, Android `ASTC_6x6`, 2 SpriteAtlas: `Genesis_Creatures.spriteatlasv2` ve `Genesis_VFX.spriteatlasv2`) ve `Assets/Genesis/Art/GalleryOnly/` (30 alternatif/gelecek sprite, build dışı) ayrıldı.
- Seçimler: Biyomlar `BG_Abyss_01`, `BG_Volcanic_01`, `BG_Crystal_03`; bosslar `Boss_Abyss_Leviathan`, `Boss_Volcanic`, `Boss_Crystal` (`Boss_Abyss.webp` kırmızı/volkanik olduğu için yanlış isimlendirilmiş olarak galeriye alındı).
- Yeni kodlar: `GenesisVisualCatalog.cs`, `GenesisBioAnimator.cs` (Play + Edit Mode canlı organik animasyon), `GenesisBattle.Visuals.cs` (havuzlu additive VFX, seviye haleleri, biyom düşman/boss bağlama), `GenesisGalleryVfxPreview.cs` (Edit Mode ParticleSystem önizlemesi), `Editor/GenesisVisualSetup.cs`. Mevcut denge, ekonomi, dalga ve kayıt şeması değiştirilmedi.
- Galeri: `Assets/Genesis/Gallery/GENESIS_VisualGallery.unity` — 78 düzenlenebilir prefab (`Assets/Genesis/Gallery/Prefabs/`), Edit Mode canlı animasyon ve ParticleSystem önizlemeleri; Build Settings dışı.
- Doğrulama:
  - Derleme: **0 hata, 0 uyarı**. `ValidateScreens`: OK. `SpriteAtlasImporter` modern API ve `TextureImporter` PPU (`bounds=1.00×1.00`, `packed=True`) doğrulandı.
  - `VerifyCombat()`: **BAŞARILI** (`lesson, cap, pure+hybrid tier 5, shock, breach, kill, escort OK`; Run 0: W3 Lost, Run 1: W8 Lost boss 134, Run 2/3: W8 Won hp 12).
  - `VerifyBiomes()`: **BAŞARILI** (Abisal Akıntı W8 Won 12 hp / 104 kill, Volkanik Yarık W8 Won 12 hp / 104 kill, Kristal Koloni W8 Won 14 hp / 104 kill).
  - Performans (Windows Editor Play Mode, Volkanik Yarık): Yerleştirme `BuyTime=0,154 ms`, **`BuyGC=0 B`**; 120 simülasyon+VFX adımı ort. `0,008 ms`, p95 `0,024 ms`, **`SimGC=0,0 B/tick`**, aktif `drawCalls=13`. (Eski Stage 2: 36–55 draw call, yerleştirme 254–2110 B GC.)
  - **Sınır:** Fiziksel Android cihazında test yapılmadı (Android modülü kurulu değil). Geçici doğrulama ekran görüntüleri temizlendi.


## Aşama 18 — Güvenlik, doğrulama, kayıt sürümü ve görsel uyum
- **Yerel Git:** `git init`, Unity uyumlu `.gitignore` (`Library`, `Temp`, `Logs`, `Obj`, `UserSettings`, `Backups`, `Captures`, `*.zip`, `.csproj`, vb. hariç). Başlangıç commit: `09741e9`. Uzak depo yok, push/pull/fetch yapılmadı.
- **13 Ekran Doğrulaması (`GenesisBattle.Export.cs` + `UI.cs`):** `ValidateScreens()` 13/13 ekranı ve 403 düğümü (`null`, tekrar eden düğüm, `layout` hiyerarşisi, `defaults` uzunluğu) ile 3 savaş tahtasının (`Battle`, `VolcanicRift`, `CrystalColony`) yapısal indeks/bileşen paritesini doğrular. Çalışma zamanında `Rect`/`Box`/`Label`/`Icon`/`RefreshUI` indeks kaymalarını güvenle yakalar ve loglar.
- **Kayıt Sürümü (`GenesisBattle.cs` + `Tests.cs`):** `SaveData` geriye dönük uyumlu `version = 1`, gelecek genişleme alanları (`unlockedSpeciesMask`, `extraHybridIds`), `LoadAndMigrateJson()` güvenli aralık sınırlaması ve otomatik göç eklendi. Mevcut oyuncu kayıtları korunur.
- **Bellek Optimizasyonu (`GenesisBattle.cs` + `Visuals.cs`):** `GenesisVisualCatalog` tam olduğunda `GenesisBattle.Awake()` içinde `Resources.Load("Genesis/Tissue")` ve `Resources.Load("Genesis/Abyss")` çağrıları atlanır (`backdrop = BG_Abyss_01`, `cells[0..3]` doğrudan `Genesis_Creatures` atlasından). Yedek dosyalar diskte korundu. *Not:* Diğer 10 savaş dışı prefab (`MainMenu`, `Collection`, vb.) hâlâ `Screens/Sprite00..06.asset` üzerinden eski dokulara bağlı olduğundan Unity Editor `FindObjectsOfTypeAll` bu iki dokuyu bellekte görmeye devam eder.
- **Evrim & Melez Portreleri (`UI.cs` + `Hud.cs`):** Savaş içi `Evrim`/`Adaptasyon` detay portresi seçili canlının güncel Lv1–Lv5 veya melez görselini (`UnitVisualSprite`) gösterir; yeni canlı satın alma kartları Lv1 görsellerinde korundu.
- **Edit Mode Biyom Önizlemeleri (`GenesisVisualSetup.cs`):** `Battle.prefab` → `BG_Abyss_01`, `VolcanicRift.prefab` → `BG_Volcanic_01`, `CrystalColony.prefab` → `BG_Crystal_03` (`Color.white`) olarak güncellendi. `Layout`/düğüm/GUID/klasör yapısı korundu.
- **Doğrulama:**
  - Derleme & Console: **0 hata, 0 uyarı**. Build Settings: yalnızca `Assets/Genesis/Genesis.unity` (`buildIndex 0`).
  - `ValidateScreensReport()`: `13/13 screens, 403 nodes verified (3 board parity OK)`.
  - `VerifySaveMigration()`: OK (`v0->v1`, `v1 round-trip`, boş/bozuk JSON, sınır düzeltme).
  - `VerifyPortraits()`: OK (15 saf Lv1–5, 3 melez, 3 Lv1 satın alma kartı).
  - `VerifyColony()`: `Lost wave=3 hp=0 Lost wave=8 hp=0 atlas=7` *(AGENTS.md ile uyumlu: eski otomatik strateji evrim kullanmadığı için W8'de kaybeder; birleşme, bütçe, melezler ve güvenli alan kontrolleri geçti)*.
  - `VerifyCombat()`: OK (tüm kurallar + Run 0 W3 Lost, Run 1 W8 Lost boss 134, Run 2/3 W8 Won hp 12).
  - `VerifyBiomes()`: OK (Abisal W8 Won 12 hp / 104 kill, Volkanik W8 Won 12 hp / 104 kill, Kristal W8 Won 14 hp / 104 kill).
  - Performans (Windows Editor Play Mode, Volkanik Yarık): `BuyTime = 0,077 ms`, **`BuyGC = 0 B`**, `Sim120 avg = 0,005 ms`, `p95 = 0,009 ms`, **`SimGC = 0,0 B/tick`**, **`DrawCalls = 12`**.
  - Android Build Support ve gerçek cihaz testi bu aşamada ertelendi.


## Biyom yuva yerleşimi, saldırı VFX hizalama ve Edit Mode rota/menzil Gizmos
- **Gerçek kök nedenler:**
  1. `VolcanicRift.prefab` ve `CrystalColony.prefab`, farklı rotalara sahip olmalarına rağmen `Battle.prefab`'ın eski sabit dış yuvalarını (`x = ±3,05`) paylaşıyordu. Özellikle **Volkanik Yarık Slot 0 (`-3,05, 3,55`)** başlangıç Silyum (`menzil = 2,60`) için **`2,80` birim uzaktaydı (`%0,0` ölü yuva)**.
  2. `VFX_Tesla` ve `VFX_Spore` görselleri `+45°` köşegen yönlü olmasına rağmen yanlış açıyla (`+35°` / `+45°`) döndürülüyor, Tesla yıldırım köprüsü yerine kayan mermi gibi hareket ediyordu. Çarpma patlamaları (`vfxBurst`, `vfxFrost`, `vfxVenom`) mermi varmadan `t=0`'da patlıyor ve `AdvanceEffects` duraklatma/2× hızla uyumsuz `unscaledDeltaTime` kullanıyordu.
- **Düzeltmeler:**
  - `GenesisVisualSetup.cs` (`OptimizeBiomeSockets`): 3 biyomun 8'er yuva konumu rotalara göre dengelendi; oyun dengesi korunarak (`VerifyCombat` Run 1 `Lost W8 boss=54`, Run 2/3 `Won W8 hp=14`) tüm ölü yuvalar kaldırıldı (`DEAD_SOCKETS = 0`, Volkanik Slot 0 `%0 → %38,0` Silyum kapsama).
  - `GenesisBattle.Visuals.cs` & `GenesisBattle.cs`: Tesla köprü olarak orta noktada `angle - 45°`, Spore `angle - 45°`, gecikmeli çarpma efektleri (`delay`), savaş hızına/duraklatmaya senkron `fxDt`, `Release`/`Rent` tam havuz sıfırlaması.
  - `Editor/GenesisBoardGizmos.cs`: Yalnızca Edit Mode'da (build dışı) çalışan rota yön okları, çekirdek işareti, yuva mesafe etiketleri, ölü yuva kırmızı uyarısı ve seçilen yuvada Lv1 Silyum/Spor/Vesper menzil çemberleri.
- **Doğrulama:**
  - `ValidateScreensReport()`: **`13/13 screens, 403 nodes verified (3 board parity OK)`**.
  - **`STRICT_TARGETING_72`**: **`72/72 passed`** (3 biyom × 8 yuva × 3 tür), görsel menzil çemberi farkı **`maxCircleDiff = 0,0000`**.
  - `VerifySaveMigration()` ve `VerifyPortraits()`: **OK**.
  - `VerifyCombat()`: **OK** (`0 Lost W3 hp 0 | 1 Lost W8 hp 0 boss 54 | 2/3 Won W8 hp 14`).
  - `VerifyBiomes()`: **OK** (Abisal/Volkanik/Kristal üçü de `Won W8 kills 104 hp 14 boss 0`).
  - 3 biyomdan gerçek Play Mode ekran görüntüsü alındı ve görsel olarak doğrulandı (geçici görüntüler temizlendi). Build Settings yalnızca `Genesis.unity` (`buildIndex 0`). Console: **0 hata, 0 script uyarısı**.


## GENESIS Genişleme — 6 Tür, 6 Melez, Mini-Bosslar, Yaşayan Biyomlar ve UI İkon Atlası
- **3 yeni savunma türü ve 3 yeni melez (`GenesisBattle.Roster.cs`, `GenesisSpecies.cs`, `Editor/GenesisSpeciesSetup.cs`):**
  - `Venom` (35 DNA, Zehir DoT 9/sn × 3 sn, zırhlı/mini-boss/boss +45% hasar), `Burst` (40 DNA, geniş AoE patlama 1,55, sürülere +55% hasar), `Guardian` (30 DNA, dalga başına +1 kalkan [maks. 3 global sınır], yakına +18% yığılmayan hasar aurası).
  - 6 melez tarifi (eski bitler 0..2 korundu, `HybridMaskAll = 0x3F`): `Mira` (1+2), `Lümen` (0+2), `Aster` (0+1), `BioShield` (3+5), `FrostBomb` (2+4, 1,65 alan + 1,8 sn yavaşlatma), `LifeSeed` (1+5, +25% aura + dalga +6 DNA). Tanımsız çiftler, saf+melez ve uyumsuz melez birleşmeleri reddedilir.
  - 2 dokunuşlu Geri Dönüşüm (`RecycleRefund` = taban yatırımın %65'i, kesin `< %100`), yuva yeniden kullanımı ve genişletilmiş 5 adımlı öğretici yardımcısı (`LessonHint`).
  - 15 yeni kule PNG (`Venom/Burst/Guardian` Lv1–5) ve 3 yeni melez PNG GUID korunarak `GalleryOnly/` → `Art/Runtime/` altına taşındı (`ASTC_6x6`, `PPU=max(w,h)`), `Genesis_Creatures.spriteatlasv2` yeniden paketlendi ve `Genesis.unity` içine `species[0..5]` bağlandı.
- **UI/UX & prosedürel ikon atlası (`GenesisBattle.UIUpgrade.cs`, `Editor/GenesisIconAtlasBuilder.cs`):**
  - `Assets/Genesis/Art/Runtime/UI/Genesis_Icons.png` (512×512, 4×4, 16 vektör tarzı biyo-bilimkurgu ikon) ve `Genesis_PanelFrame.png` (256×256, 9-slice organik çerçeve, border=48) sıfır dış indirme ile üretildi ve `GenesisVisualCatalog.asset`'e bağlandı.
  - Mevcut 13 prefab ve 403 `binding.nodes` sırası bozulmadan: `BuildDeckSwitcher` (`1/2 Temel` ↔ `2/2 Yeni`), `BuildRecycleButton` (ikon 15, amber 2. dokunuş nabzı), `PrepareEnhancedRange` (tam 1,0 birim yarıçaplı yarı saydam dolgu + parlak halka), `BuildModernSettings` (ikon 4/8/9/10/11, tam opak arka plan), `BuildExpandedArchive` (6×6 ızgara, kilit ikonu, tarifler, detay, tam opak arka plan) ve `BuildMenuPolish`.
- **Mini-Bosslar, yaşayan biyomlar & VFX (`GenesisBattle.MiniBoss.cs`, `GenesisBattle.Atmosphere.cs`, `GenesisBattle.Visuals.cs`, `GenesisVisualCatalog.cs`, `Editor/GenesisMiniBossAssetSetup.cs`):**
  - Dalga 4 & 6 mini-bossları (`Abisal Hidra`/`Medusa` Current Surge, `Zırhlı Kor`/`Magma Hükümdarı` Thermal Carapace, `Kristal Muhafız`/`Kristal Elit` Crystal Aegis maks. 2 kullanım + kırılma VFX). 6 mini-boss PNG GUID korunarak `Art/Runtime/Bosses/` altına taşındı.
  - Sıfır-GC biyom atmosferi (`BuildAtmosphere`/`ApplyAtmosphereBiome`/`AnimateAtmosphere`: 18 parçacık + 2 sürüklenme perdesi).
  - Tüm 6 kule ve 6 melez saldırı VFX rotaları, `PlayRecycleVfx`, `PlayBossSpawnVfx`, `PlayVictoryVfx` ve okunaklı düşman can çubuğu (`barPixel`).
- **Kayıt sürümü & hata düzeltmeleri:**
  - `SaveData` `v0->v1` göçü korundu; `hybrids` maskesi ve `StarterSpeciesMask` `0x3F` (6 bit / 6 tür) yapıldı.
  - `GenesisBattle.UIUpgrade.cs` içindeki eksik `var recycleBtn` düzeltildi; `Genesis.unity` `species[3..5]` bağlantısı (Menu 1 HTTP zaman aşımı nedeniyle eksik kalmıştı) tamamlanıp kaydedildi.
  - Ekran görüntüsü incelemesiyle bulunan iki görsel kusur giderildi: `DynamicArchive`/`DynamicSettings` arka plan opaklığı `0,96/0,97 → 1,0` (eski metin gölgesi sıfırlandı) ve düşman `Vitality`/`Life` can çubuğu keskin opak `barPixel` ile yenilendi.
- **Doğrulama (Play Mode, Windows Editor, Console 0 hata / 0 uyarı):**
  - `ValidateScreensReport()`: **`13/13 screens, 403 nodes verified (3 board parity OK)`**.
  - `GENESIS_VisualGallery.unity`: `SpriteRenderers=144, missingSprites=0, missingScripts=0`.
  - `VerifySaveMigration()`: OK (`v0->v1`, `hybrids=0x3F`, `StarterSpeciesMask=0x3F`, empty/corrupt, clamp).
  - `VerifyPortraits()`: OK (`30 pure Lv1-5, 6 hybrids, 6 Lv1 buy cards`).
  - `VerifyHybrids()`: OK (`6/6 valid, 0x3F mask, 9 invalid pairs + pure/hybrid + mismatch rejected`).
  - `VerifyRecycle()`: OK (30/30 tür/seviye `< %100`, 2-tap onay, yuva yeniden kullanımı, exploit engellendi).
  - `VerifyTargeting144()`: OK (`144/144 biome×socket×species` tam menzil çemberi & iç/dış kontrol).
  - `VerifyMiniBosses()`: OK (3 biyom × W4/W6 = 6/6 spawn/uyarı/yetenek/ölüm + Kristal Aegis 2 kullanım sınırı).
  - `VerifyColony()`: `Lost wave=3 hp=0 Lost wave=8 hp=0 atlas=7` (eski evrimsiz strateji AGENTS.md ile uyumlu).
  - `VerifyCombat()`: OK (`0 Lost W3 hp 0 | 1 Lost W8 hp 0 boss 54 | 2/3 Won W8 hp 14`).
  - `VerifyBiomes()`: OK (Abisal/Volkanik/Kristal üçü de **`Won W8 kills 104 hp 14 boss 0`**).
  - **Performans:** İlk koşu `BuyTime=0,003 ms, BuyGC=0 B, Sim120 avg=0,011 ms, p95=0,015 ms, SimGC=0,0 B/tick, DrawCalls=16`; son görsel düzeltme sonrası **`BuyTime=0,005 ms, BuyGC=0 B, Sim120 avg=0,004 ms, p95=0,010 ms, SimGC=0,0 B/tick, DrawCalls=13`**.
  - **Play Mode ekran görüntüleri (`Captures/`, `Assets/Screenshots/` yok):** `01_MainMenu.png`, `02_Battle_Abyssal_NewTowers.png`, `03_Battle_Volcanic_MiniBoss.png`, `04_Battle_Crystal_Boss.png`, `05_Collection_6x6.png`, `06_Settings_Icons.png` (6 benzersiz hash, görsel olarak doğrulandı).
  - **Sınır:** Android cihaz ölçümü ve build testi kurulu Android modülü olmadığı için ertelendi. Düşman can çubuğu gövde sallanmasıyla hafif eğiliyor (kozmetik). SpriteAtlas sıkıştırılmış kaynak doku uyarıları mevcut `ASTC_6x6` kurulumundan gelir ve çalışma zamanı hatası değildir.


## GENESIS Upgrade 2 — İlerleme, Yetenekler, Sonsuz Mod, Başarımlar, Ansiklopedi ve Ses
- **Aktif biyolojik yetenekler (`GenesisBattle.Abilities.cs`, `GenesisBattle.Polish.cs`):**
  - 4 yetenek + Biyo-Enerji çubuğu (`40/100` başlangıç): `BioPulse` (sürülere ×1,6 hasar, bosslarda %18 maks. can sınırı), `ChronoSpore` (kontrollü yavaşlatma, boss direnci, Vesper ile en güçlüsü uygulanır), `CoreShield` (global maks. 3 kalkan sınırı), `Overgrowth` (yığılmayan kısa süreli hasar/hız artışı). Duraklatma ve 2× hız uyumlu, havuzlanmış additive VFX.
- **Biyom ilerlemesi, zorluklar, Sonsuz Mod ve kalıcı gelişim (`GenesisProgressionConfig.cs`, `GenesisBattle.Progression.cs`, `GenesisBattle.Endless.cs`, `Editor/GenesisProgressionAssetSetup.cs`):**
  - Biyom kilit sırası (Abisal → Volkanik → Kristal); eski kayıtların erişimini kısıtlamamak için `legacyBiomeBypass` desteği (`v0/v1` `best >= 8` ise otomatik açık).
  - 3 zorluk seviyesi (`Normal ×1,0`, `Zor ×1,5`, `Kâbus ×2,2`): mevcut 8 dalgalı Normal mod dengesi korundu.
  - Ayrı **Sonsuz Mod (Endless)**: dinamik güçlenen dalgalar, ara mini-boss ve boss dalgaları, havuz/ekonomi üst sınırları (32/40/64), biyoma özel en iyi dalga/öldürme/süre rekorları.
  - 6 kalıcı çekirdek gelişim dalı (`GenesisProgressionConfig.asset`, toplam 26 seviye, `coreLevel` aynalama, üst sınırlar).
- **22 Başarım, hedef önceliği, savaş istatistikleri ve Biyo-Ansiklopedi (`GenesisBattle.StatsAndTargeting.cs`, `GenesisBattle.UIExpansion.cs`, `Editor/GenesisUpgrade2IconsAndScreens.cs`):**
  - Tek seferlik ödül kontrollü 22 özgün başarım (kaydırılabilir liste, bildirim tostu, ana menü ödül noktası).
  - Seçili canlı için 4 hedef önceliği (`İlk`, `Son`, `Güçlü`, `Yakın`) — yalnızca menzil içindeki düşmanları seçer, sıfır LINQ/allocation.
  - `BattleStats`: toplam hasar, tür hasarları (MVP savunmacı), öldürmeler, mini/final boss, birleşme/melez, yetenek/geri dönüşüm, DNA, süre, hasarsız çekirdek ve kişisel rekor kutlaması.
  - 6 sekmeli **Biyo-Ansiklopedi** (`Savunma 6`, `Melezler 6`, `Düşman 5`, `Mini-Boss 6`, `Bosslar 3`, `Yetenek 4`).
  - Yeni düzenlenebilir ekran prefab/sayfaları (`Achievements`, `Encyclopedia`), 8 yeni ikon (`Genesis_AbilityIcons.png`) ve `GENESIS_VisualGallery` satırı. Orijinal 13 ekran ve Build Settings (`Assets/Genesis/Genesis.unity`, indeks 0) korundu.
- **Ses ve görsel cila (`GenesisBattle.Audio.cs`, `GenesisBattle.Polish.cs`):**
  - 3 biyoma özgü prosedürel ambiyans (Abisal, Volkanik, Kristal) ve 6 kule saldırısı + 15 olay ses efekti başlangıçta önceden üretilip tekrar kullanılır. *(Dürüstlük notu: İnternet/harici indirme yasak olduğu için tüm müzik/ambiyans/SFX tamamen prosedüreldir; profesyonel harici müzik dosyası eklenmedi.)*
  - Düşman/boss can çubukları yatay kilitlendi (`KeepHealthBarHorizontal`), yenilgi için organik çekirdek çözünme VFX (`PlayDefeatDissolveVfx`) eklendi.
- **Kayıt güvenliği (`SaveData` v2):** `v0 -> v2` ve `v1 -> v2` geriye dönük uyumlu göç, `legacyBiomeBypass`, `biomeClears`, `biomeBestWaves`, `endlessBest*`, `upgradeLevels[6]`, başarım/keşif maskeleri, bozuk/boş JSON koruması.
- **Görsel inceleme ile yakalanıp düzeltilen UI hataları:**
  - `GenesisBattle.UIUpgrade.cs`: `Biyom seç` butonunun metni üzerine binen `PlayShimmer` yarı saydam kutusu kaldırıldı.
  - `GenesisBattle.UIExpansion.cs`: `BuildEnhancedEndUI` ve 4 alt panelin arka plan opaklığı `1,0` yapılarak eski prefab metin hayaletlenmesi giderildi; başarım tostu `Won/Lost` ekranlarında `y = 892` konumuna alındı.
  - `GenesisBattle.UIExpansion.cs`: **`BuildAchievementsUI` ve `BuildEncyclopediaCard` içindeki `ScrollRect` satır/kart ankrajları `(0.5, 0.5)` yerine `(0.5, 1.0)` yapıldı** (22 başarım satırının görünüm dışına kayması ve Ansiklopedi'deki üst boşluk düzeltildi).
- **Derleme düzeltmesi:** `GenesisBattle.Audio.cs` içinde `System.Math` gölgeleyen `static class Math` -> `static class AudioMath` olarak yeniden adlandırıldı.
- **Doğrulama (16/16 Play Mode testi BAŞARILI):**
  - `ValidateScreensReport()`: `15/15 screens, 409 nodes verified (3 board parity OK)`.
  - `VerifySaveMigration()`: OK (`v0->v2`, `v1->v2`, `v2 round-trip`, `legacyBiomeBypass`, `coreLevel` mirror, empty/corrupt, clamp).
  - `VerifyPortraits()`: OK (`30 pure Lv1-5, 6 hybrids, 6 Lv1 buy cards`).
  - `VerifyHybrids()`: OK (`6/6 valid, 0x3F mask, 9 invalid pairs + pure/hybrid + mismatch rejected`).
  - `VerifyRecycle()`: OK (30/30 tür/seviye `< %100`, 2-tap onay, yuva yeniden kullanımı, exploit engellendi).
  - `VerifyTargeting144()`: OK (`144/144 biome×socket×species`).
  - `VerifyMiniBosses()`: OK (6/6).
  - `VerifyAbilities()`: OK (`4 abilities, Swarm ×1,6, boss %18 cap, ChronoSpore resist, pause freeze, shield cap=3, Overgrowth non-stacking`).
  - `VerifyProgressionAndDifficulty()`: OK (kilitler + bypass, Normal `1,00f`, 6 gelişim sınırı, 22 başarım + çift ödül engeli).
  - `VerifyEndless()`: OK (18 dalga, 3 mini-boss / 3 boss, sınırlar 32/40/64, ödül 31/65/101, rekor W16).
  - `VerifyTargetPriority()`: OK (`First/Last/Strongest/Nearest` kesin menzil içi).
  - `VerifyAspectRatiosReport()`: OK (`4/4` oran: `16:9`, `18:9`, `19.5:9`, `20:9`).
  - `VerifyColony()`: `Lost wave=3 hp=0 Lost wave=8 hp=0 atlas=7` (eski evrimsiz strateji AGENTS.md ile uyumlu).
  - `VerifyCombat()`: OK (`0 Lost W3 hp 0 | 1 Lost W8 hp 0 boss 54 | 2/3 Won W8 hp 14`).
  - `VerifyBiomes()`: OK (Abisal/Volkanik/Kristal üçü de `Won W8 kills 104 hp 14 boss 0`).
  - **Performans (`MeasurePerf`):** `BuyTime=0,003 ms`, `BuyGC=0 B`, `Sim120 avg=0,012 ms`, `p95=0,013 ms`, `SimGC=0,0 B/tick`, `DrawCalls=19`.
  - **Galeri:** `GENESIS_VisualGallery.unity` -> `SpriteRenderers=152, missingSprites=0, missingScripts=0 | abilityIcons=8/8`.
  - **Ekran görüntüleri (`Captures/`, 1080×1920, görsel doğrulandı):** `07_MainMenu_Upgraded.png`, `08_Battle_Abilities.png`, `09_Biomes_Progression.png`, `10_Difficulty_Select.png`, `11_Endless_Mode.png`, `12_Core_Upgrades.png`, `13_Achievements.png`, `14_Encyclopedia.png`, `15_Results_Stats.png`.
- **Kalan / bilinen konular:**
  - Android Build Support kurulu değil; gerçek Android cihaz build ve performans testi ertelendi.
  - Console'da 0 derleme/script hatası veya uyarısı; Play Mode'da 2 adet `The referenced script (Unknown) on this Behaviour is missing!` mesajı gözlendi.
  - Mevcut müzik/SFX prosedüreldir; yayın öncesi profesyonel ses dosyaları eklenebilir.


## GENESIS_Visuals klasörünün proje köküne taşınması
- Masaüstündeki orijinal `GENESIS_Visuals` klasörü proje kökündeki `C:\Unity_HUB\GENESIS\GENESIS_Visuals` konumuna (`Assets/` dışına) güvenli şekilde taşındı.
- **Doğrulama:** 78/78 orijinal dosya (`74` `.png` + `4` `.webp`, toplam `56.314.266` bayt) kopyalama sonrası dosya bazlı SHA-256 doğrulamasından (`78/78` eşleşme, `0` uyuşmazlık) geçirildikten sonra eski masaüstü klasörü kaldırıldı ve hedef tekrar doğrulandı.
- **Unity ve Git:** `Assets/` altındaki aktif sprite, atlas, sahne ve prefab bağlantıları değiştirilmedi; eski masaüstü yolunu kullanan kod/script bulunmadı, `PROGRESS.md` güncellendi. Kaynak görsellerin yerel Git deposunu büyütmemesi için `.gitignore` dosyasına `GENESIS_Visuals/` eklendi ve `git check-ignore` / `git status` ile doğrulandı.


## Kalite ve Kullanılabilirlik Güncellemesi
- **Missing Script incelemesi:** Tüm `Assets/` prefabları, `Assets/Genesis/` altındaki `.unity`/`.prefab`/`.asset` YAML `m_Script` GUID'leri ve Edit/Play Mode'da yüklü tüm `GameObject` nesneleri tarandı (`0` eksik script bulundu). Bu oturumda Play Mode giriş/çıkışında Console **0 hata / 0 uyarı** verdi (`Editor.log`'da da kayıt yok). Önceki oturumda görülen 2 `Unknown Missing Script` mesajı yeniden üretilemedi; proje içi bir sahne/prefab/varlıktan kaynaklanmadığı doğrulandı (muhtemelen önceki domain reload/dinamik MCP `execute_code` sırasında oluşan geçici davranış kaynaklıdır).
- **Savunma ve düşman animasyonları (`GenesisBattle.cs`, `GenesisBattle.Skin.cs`):**
  - `Unit.aimDir` eklendi; saldırı öncesi kısa hazırlık (`prepT`: hafif ezilme ve geri çekilme), atışta hedefe ters yönde **geri tepme** (`0,13` birim, boşta tam `Slots[i]` konumuna dönüş) ve 6 sınıfa özel esneme/eğim eklendi.
  - Düşman hasar tepkisi iyileştirildi: hızlı parlama (`#FFDCD1`), ezilme-uzama (`+16%/-14%`) ve mikro-titreşim (boss/mini-bossta yarı genlik). `KeepHealthBarHorizontal` korundu.
- **Yetersiz DNA geri bildirimi (`GenesisBattle.Hud.cs`, `GenesisBattle.Audio.cs`):**
  - DNA yetersizken canlı kartı, portre ve başlık soluklaştırılır; maliyet kırmızı vurgulanır.
  - Satın alma girişiminde `WarnInsufficientDna` ile kısa yatay sarsıntı, kırmızı parlama, DNA sayacı uyarısı ve başlangıçta bir kez üretilen `SFX_Denied` sesi çalınır (`testing` modunda sessiz).
- **Buton dokunmatik tepkisi (`TouchValve.cs`):** `IPointerExitHandler` eklendi (parmak dışarı kayarsa takılı kalmaz), basılmada `0,92`, bırakmada yumuşak `1,035 → 1,0` elastik dönüş ve durulduğunda `Update()` kapatma (sıfır boşta CPU/GC).
- **Dalga başlangıç bildirimi (`GenesisBattle.UIExpansion.cs`):** Üstte `y=592`, `760×74` boyutlu, çift ince çizgili, `1,65 sn` süreli, `raycastTarget=false` (oynanışı engellemeyen), kaydırarak açılıp sönen ve `bestFit` destekli şerit bildirim.
- **Koleksiyon kilit/siluet iyileştirmesi (`GenesisBattle.UIUpgrade.cs`):** Keşfedilmemiş melezlerde koyu biyo-pod zemin, belirgin koyu siluet, ortalı altın kilit madalyonu (`LockBadge`) ve `KİLİTLİ`/`LOCKED` etiketi (grid ve detay ekranında).
- **Metin taşması/örtüşme düzeltmeleri (`GenesisBattle.Hud.cs`, `GenesisBattle.UIExpansion.cs`):** `EnergyTrack` `y=-542` ve `34 px` yüksekliğe alındı (`EnergyText` `bestFit`); savaş HUD (`resources`, `status`, `countdown`, `bossName`, kart başlık/maliyet), biyom seçimi ve sonuç ekranı başlık/istatistik alanlarına `resizeTextForBestFit` eklendi.
- **Doğrulama (Play Mode, Console 0 hata / 0 uyarı):**
  - `ValidateScreensReport()`: `15/15 screens, 409 nodes verified (3 board parity OK)`.
  - `VerifyCombat()`: OK (`0 Lost W3 | 1 Lost W8 boss 54 | 2/3 Won W8 hp 14`).
  - `VerifyBiomes()`: OK (Abisal/Volkanik/Kristal üçü de `Won W8 kills 104 hp 14 boss 0`).
  - UX kontrolleri: `SFX_Denied`, `TouchValve_IPointerExit=True`, `WaveBanner active=True raycast=False bestFit=True`, `LowDNA cardA=0,72 portA=0,78`, `Recoil_disp=0,126`, `Collection_LockedBadge=True LockedTag=True`.
  - Build Settings: yalnızca `Assets/Genesis/Genesis.unity` (`buildIndex 0`). `C:\Unity_HUB\GENESIS\GENESIS_Visuals` ve 15 ekran / galeri korundu.

## Menzil göstergesi
- Seçili savunma canlısının alanı en fazla %2,5 dolgu opaklığıyla gösterilir. Çift parlak halka yerine kalınlığı hafifçe değişen tek bir ince biyolojik çember kullanılır.
- Genesis Colony üzerindeki Range Indicator grubunda dolgu opaklığı, çizgi kalınlığı ve çizgi opaklığı Edit Mode’da ayarlanabilir. Saldırı menzili hesabı ve ekran prefabları korunur.
- Play Mode içinde ValidateScreens ve VerifyTargeting144 başarılı. Görsel çemberin yarıçapı ve merkez konumu 144 biyom, yuva ve tür kombinasyonunda doğrulandı. Düşmanlar ve kanal savaş görüntüsünde okunabilir kaldı. Console hata sorgusu boş döndü.

## Savaş kanalı çizimi
- Kristal Koloni, Abisal Akıntı ve Volkanik Yarık’ta ayrı çizgi katmanları ortak bir kanal yüzeyine dönüştürüldü. İç kıyı dar virajlarda katlanmayı önleyecek kadar daralıyor, kenarlar ve uçlar yumuşak geçişle sönüyor.
- Kanalın Edit Mode önizlemesi aynı yüzey geometrisini kullanıyor. Rota örnekleme kodu, prefab koordinatları, savunma yuvaları ve denge değerleri korundu.
- Play Mode’da üç biyomda kanal merkezi, rota, yuvalar ve üçgen yönleri doğrulandı. Üç savaş görüntüsü incelendi. Edit Mode’da üç prefabın kanal önizlemesi denetlendi. Unity Console hata sorgusu boş döndü.

## Boss girişleri
- Mini-bosslar biyom renginde tek enerji dalgası ve kısa parlamayla belirir. Final boss girişi ikinci dalga, evrim katmanı ve daha uzun belirme kullanır. Kompakt uyarı şeridi dokunmayı yakalamaz. Sarsıntı savaş durduğunda kamerayı eski konumuna getirir.
- Giriş efektleri mevcut atlas ve efekt havuzunu kullanır. Genesis Colony Inspector içindeki Boss Entrances grubundan belirme süresi ve sarsıntı şiddeti ayrı ayrı düzenlenebilir.
- Son Play Mode tekrarında üç biyomda 6 mini-boss ve 3 final boss girişi, dalga katmanı, uyarı yerleşimi, hareket, havuza dönüş ve kamera sıfırlaması doğrulandı. VerifyMiniBosses ve VerifyCombat geçti, oyuncu kaydı değişmedi. Edit Mode’da 15/15 ekran bağı doğrulandı. Console hata sorgusu boş döndü.

## Yetenek HUD tahsisleri
- Renkler, görsel referanslar ve enerji/bekleme etiketi metinleri önbelleğe alındı. Metinler gösterilen değer veya hedef değişince güncellenir. Sayaç dolguları ve hazır yetenek parlaması akıcı kalır.
- Windows Unity Editor Play Mode, Game View, dalga 2, etkin Kalkan bekleme süresi ve Krono-Spor hedeflemesi. Unity CPU Profiler ile SyncAbilityBar içindeki 240 gerçek güncelleme her hızda ayrı ölçüldü. GC değerleri yalnız işaretçinin altındaki GC.Alloc örneklerinden toplandı.
- 1× ortalama 20,99 → 9,62 µs, p95 27,30 → 16,00 µs, GC 444 → 0 bayt/güncelleme. 2× ortalama 22,21 → 9,81 µs, p95 28,60 → 16,40 µs, GC 444 → 0 bayt/güncelleme. Bunlar tüm kare veya cihaz ölçümü değildir. Mono tahsis sayacı kontrol tahsisini göstermediği için sonuçlarda kullanılmadı.
- Geçici profilleme kodu kaldırıldı. Son sürümde yetenek mekanikleri, fiyatlar, metin geçişleri, dolgu, hedef ipucu ve kayıt doğrulandı. Edit Mode ekran bağlantıları 15/15. Console hata sorgusu boş döndü.

## Ana menü görsel düzeni
- Mevcut logo, biyom arka planı ve hareketli çekirdek yeniden yerleştirildi. Ana eylem belirginleştirildi. Altı düğme, simgeler, ince kenar çizgisi ve ilerleme bilgileri ortak bir konsolda toplandı.
- Başarımlar ve Ansiklopedi düğmeleri ile ödül noktası MainMenu prefabına taşındı. Prefab Mode ve MainMenu sayfa sahnesinde düzenlenebilirler. Değişiklikler ana menüyle sınırlı.
- Edit Mode ve Play Mode görüntüleri Captures/MainMenu_Premium_EditMode.png ve Captures/MainMenu_Premium.png dosyalarına kaydedildi. Altı düğmenin Türkçe ve İngilizce geçişleri çalıştı (12/12). Ekran bağları 15/15 doğrulandı ve Console’da hata/uyarı görülmedi. Oyuncu kaydı değişmedi.

## Savaş HUD görsel düzeni
- Ana menünün koyu lacivert panelleri, turkuaz ve altın vurguları savaş arayüzüne uygulandı. DNA, çekirdek canı, dalga ve Biyo-Enerji ayrı okunuyor. Üst ve alt panel mevcut sınırlarını koruyor.
- Üç savaş prefabında kartlar ve yetenek kontrolleri Edit Mode’da düzenlenebilir. Yeteneklerin dokunma alanı genişletildi. Düğme basışı sahaya hedefleme olarak gitmiyor. Bekleme süresinde maliyet yazısının yerini sayaç alıyor.
- Var olan referans ve metin önbellekleri korunuyor. VerifyAbilities geçti. Üç biyomda 12 yetenek dokunma alanı, hedefleme, deste geçişi ve sayaç görünürlüğü Play Mode’da doğrulandı. 15 ekran bağı Edit Mode’da geçti. Console’da hata veya uyarı görülmedi.
- Görüntüler Captures/Battle_Premium.png ve Captures/Battle_Premium_EditMode.png dosyalarında.

## Premium alt ekranlar
- Biyom seçimi, koleksiyon ve tür detayı, çekirdek gelişimi ve savaş içi evrim, başarımlar, ansiklopedi, ayarlar ve zafer/yenilgi ekranları ortak lacivert yüzeyler, turkuaz kontroller, altın vurgular ve daha sade tipografiyle güncellendi. Ana menü ve savaş HUD’u kapsam dışında kaldı.
- Ekran prefablarındaki Editable presentation katmanı Edit Mode’da tam yerleşimi gösterir. Konum, boyut ve tipografi çalışma zamanında yeniden kullanılır. Palet GenesisPagePresentation bileşeninde, canlı değerler ile kilit ve ödül durumları mevcut oyun kodundadır.
- Play Mode’da kampanya ve Sonsuz Mod başlatma, koleksiyon detayı ve kilitli melez, çekirdek geliştirmesi, bir kez ödül alma, altı ansiklopedi sekmesi, dil ve ses ayarları, evrim seçimi ve sonuç geçişleri doğrulandı. Oyuncu kaydı değişmedi, Console hata/uyarı sorgusu boş döndü. Edit Mode ekran bağları 15/15 doğrulandı.
- Captures altında on ekranın dikey Play Mode görüntüsü ve ansiklopedinin Edit Mode önizlemesi var. Görüntüler kilit, ödül ve sonuç durumlarını göstermek için geçici test verileriyle alındı.


## Görsel Geri Bildirim ve Atmosfer İyileştirmeleri (`main` dalı, `de431d3` üzeri)
Codex'in premium ana menü, 15 ekran, savaş HUD'u, kanal/menzil göstergesi, boss girişi ve yetenek HUD önbellek iyileştirmeleri birebir korunarak mevcut havuz (`Rent`/`Release`/`SpawnVfx`) ve mevcut görsellerle 6 bağımsız görev yerel commit'ler halinde eklendi. Hiçbir yeni görsel indirilmedi veya üretilmedi, oyun dengesi değiştirilmedi, GitHub'a push/pull/fetch yapılmadı.

1. **Düşman ölüm parçalanması ve enerji dağılımı (`b24df7c`) — `GenesisBattle.Visuals.cs`, `GenesisBattle.cs`:**
   - Inspector grubu: `Death fragmentation VFX` (`deathFragmentCount`, `deathBurstScale`, `deathDispersionRadius`).
   - Düşman rengi/biyom vurgulu `vfxDissolve` çekirdeği, additive `membrane` şok halkası, havuzlanmış eğrisel biyolojik parçacıklar (bossta +3) ve 2 yükselen enerji izi.
2. **Akıcı DNA kazanım animasyonu (`bafbeb3`) — `GenesisBattle.Visuals.cs`, `GenesisBattle.cs`, `GenesisBattle.Roster.cs`:**
   - Inspector grubu: `DNA gain VFX` (`dnaOrbCount`, `dnaOrbDuration`, `dnaOrbArc`, `dnaOrbColor`).
   - Düşman ölümü, dalga bonusu ve geri dönüştürmede kavisli altın enerji küreleri üst-sol DNA göstergesine süzülüp küçük varış parlaması üretir (`testing` modunda sessiz, havuz baskısında sıfır-GC korumalı).
3. **Çekirdek hasar tepkisi ve düşük can uyarısı (`744c6b6`) — `GenesisBattle.Visuals.cs`, `GenesisBattle.cs`, `GenesisBattle.Combat.cs`, `GenesisBattle.Skin.cs`, `GenesisBattle.Hud.cs`:**
   - Inspector grubu: `Core damage & low-HP warning` (`coreHitShake`, `coreHitFlashDuration`, `lowHpThresholdRatio`, `lowHpPulseStrength`).
   - Kalkan emiliminde camgöbeği kırılma halkası + parçacıklar; doğrudan can hasarında kızıl şok dalgası, çekirdek sıkışma tepkisi ve mevcut `UpdateEntranceShake` ile sıfırlanan mikro-sarsıntı. Düşük canda hafif kırmızı aura ve `hpFill` nabzı.
4. **Ayırt edilebilir birleşme, melezleme ve evrim animasyonları (`da7412a`) — `GenesisBattle.Visuals.cs`, `GenesisBattle.cs`, `GenesisBattle.UI.cs`:**
   - Inspector grubu: `Merge & evolution VFX` (`mergeVfxScale`, `hybridVfxScale`, `evolutionVfxScale`, `mergeTrailDuration`).
   - Saf birleşme: 2 kaynak→hedef izi + sınıf renkli yaprakçıklar (Sv.5 altın çift halka). Melez füzyon: çift renkli sarmal izler, ters dönen `vfxFusion` + 6 yörünge kıvılcımı + hafif sarsıntı. Gen evrimi: dal rengine göre içe toplanıp dışa açılan DNA parçacıkları.
5. **Dalga tamamlama geri bildirimi (`f5b5ed5`) — `GenesisBattle.Visuals.cs`, `GenesisBattle.cs`:**
   - Inspector grubu: `Wave clear VFX` (`waveClearDuration`, `waveClearScale`, `waveClearSparkCount`).
   - Çekirdekten yayılan turkuaz-altın genişleme halkası, yükselen kutlama kıvılcımları ve kompakt dokunmayı engellemeyen `ShowWaveBanner` bildirimi.
6. **Performans dostu organik biyom arka plan hareketi (son commit) — `GenesisBattle.Atmosphere.cs`, `GenesisBattle.Skin.cs`:**
   - Inspector grubu: `Biome background motion` (`bgMotionIntensity`, `bgParallaxAmplitude`, `bgBreathingAmplitude`, `bgVeilOpacityScale`).
   - Üç biyoma özgü yumuşak kayma, `1,08×` taşma payı içinde kalan nefes ölçeklemesi ve çok hafif açısal salınım; `cachedAuraSr` ile kare başı `GetComponent` kaldırıldı.

### Doğrulama (Play Mode, `Assets/Genesis/Genesis.unity`, Console 0 hata / 0 uyarı)
- `ValidateScreensReport()`: **`15/15 screens, 416 nodes verified (3 board parity OK)`**.
- `VerifyCombat()`: **OK** (`0 Lost W3 | 1 Lost W8 boss 54 | 2/3 Won W8 hp 14`).
- `VerifyBiomes()`: **OK** (Abisal / Volkanik / Kristal üçü de `Won W8 kills 104 hp 14 boss 0`).
- `VerifyAbilities()`: **OK** (`4 abilities`, sınırlar ve duraklatma uyumu).
- `MeasurePerf()`: **`BuyTime=0,053 ms, BuyGC=0 B, Sim120 avg=0,011 ms, p95=0,014 ms, SimGC=0,0 B/tick, DrawCalls=15`**.
- `Build Settings`: yalnızca `Assets/Genesis/Genesis.unity` (`buildIndex 0`).


## Prosedürel Ses Kalitesi Güncellemesi (`main` dalı, `f5d0d29` üzeri)
Mevcut premium arayüz, tüm görsel efektler ve oyun mekanikleri korunarak yalnızca yerel prosedürel ses sentezleme sistemiyle 8 görev bağımsız yerel commit'ler halinde tamamlandı *(internetten ses/paket indirilmedi, SWARM başlatılmadı, GitHub'a push/pull/fetch yapılmadı)*.

1. **6 temel savunma canlısına ayrışık saldırı sesleri (`1204aa2`) — `GenesisBattle.Audio.cs`, `GenesisBattle.cs`:** `Silyum` (yüksek voltaj FM), `Spor Zırhı` (organik pop-thump), `Vesper` (kristal çan/fısıltı), `Venom` (asit cızırtısı/kabarcık), `Burst` (derin magma gümlemesi), `Guardian` (sıcak rezonant çan akoru); gereksiz eski `Tone(0)` kaldırıldı.
2. **6 melez canlıya özgün saldırı sesleri (`3056d08`) — `GenesisBattle.Audio.cs`, `GenesisBattle.cs`:** `Mira`, `Lümen`, `Aster`, `BioShield`, `FrostBomb`, `LifeSeed` için 6 ayrı klip (`PlayUnitAttackSfx`).
3. **Zenginleştirilmiş 8 sn kesintisiz biyom ambiyansları (`6d892d7`) — `GenesisBattle.Audio.cs`:** Döngü geçiş yumuşatmalı (`ApplyLoopCrossfade`) `Ambience_Abyssal`, `Ambience_Volcanic`, `Ambience_Crystal`.
4. **Biyoma özgü mini-boss ve final boss giriş sesleri (`1483f4e`) — `GenesisBattle.Audio.cs`, `GenesisBattle.Visuals.cs`, `GenesisBattle.cs`:** 3 mini-boss (sonar / magma korna / kristal alarm) ve 3 final boss giriş klibi doğrudan `BeginBossEntrance` ile senkronlandı; çift tetikleme kaldırıldı.
5. **Görsel efektlerle senkronlu olay sesleri (`36bb33e`) — `GenesisBattle.Audio.cs`, `GenesisBattle.Visuals.cs`, `GenesisBattle.cs`, `GenesisBattle.Combat.cs`, `GenesisBattle.UI.cs`, `GenesisBattle.Roster.cs`:** Yeni `Merge`, `DnaGain`, `CoreDamage`, `WaveClear` klipleri ve yükseltilmiş `Evolution`/`HybridFusion`; gereksiz eski `Tone(1/2/3)` yığılmaları temizlendi.
6. **Premium menü, buton, zafer ve yenilgi sesleri (`209559a`) — `GenesisBattle.Audio.cs`, `GenesisBattle.cs`, `GenesisScreen.cs`:** `MenuTransition` (yumuşak geçiş), dokunsal `UiClick`, katmanlı majör-9 zafer fanfarı ve atmosferik minör yenilgi çözülmesi; `Sound()` ve `SelectView()` bağlandı.
7. **Ses havuzu, dinamik kısma ve tekrar önleme (`90db992`) — `GenesisBattle.Audio.cs`, `GenesisBattle.cs`:** Sabit 4 kanallı `attackVoices` havuzu, kayan pencereli `1/sqrt(1+n·0,65)` dinamik kısma, 5 adımlı ardışık perde çeşitlendirme, boss/zafer/yenilgi anında `TickAudio` ile yumuşak ambiyans kısma (`burst20 → fired=3`, `ducked=0,42`).
8. **Inspector ayarları (son commit) — `GenesisBattle.Audio.cs`:** `Audio mix & tuning` başlığı altında 10 canlı parametre (`masterSfxVolume`, `attackVolumeScale`, `uiVolumeScale`, `eventVolumeScale`, `attackPitchVariation`, `maxSimultaneousAttacks`, 3 biyom ambiyans seviyesi, `ambiencePitchScale`).

### Doğrulama (`Assets/Genesis/Genesis.unity`, Play Mode, Console 0 hata / 0 uyarı)
- Ses bankaları: `atk=6/6`, `hyb=6/6`, `amb=3/3`, `mb=3/3`, `fb=3/3`, `ev=23/23`, `voices=4/4`, `liveTuning=True`.
- `ValidateScreensReport()`: `15/15 screens, 416 nodes verified (3 board parity OK)`.
- `VerifyCombat()`: OK (`0 Lost W3 | 1 Lost W8 boss 54 | 2/3 Won W8 hp 14`).
- `VerifyBiomes()`: OK (Abisal / Volkanik / Kristal üçü de `Won W8 kills 104 hp 14 boss 0`).
- `VerifyAbilities()` ve `VerifyHybrids()`: OK.
- `MeasurePerf()`: **`BuyTime=0,054 ms, BuyGC=0 B, Sim120 avg=0,011 ms, p95=0,012 ms, SimGC=0,0 B/tick, DrawCalls=15`**.
- `Build Settings`: yalnızca `Assets/Genesis/Genesis.unity` (`buildIndex 0`).
- *Not:* Tüm ses ve ambiyanslar yerel olarak başlangıçta prosedürel üretilir; harici müzik/ses dosyası indirilmedi. Ayrıca ilk derlemede `GenesisBattle.cs` 1. satırında sehven yorumlanmış `//using System;` düzeltildi.

## İlk Android test APK’sı
- Unity 6000.6.4f1, Android SDK 36, NDK 27.2.12479018 ve OpenJDK 17.0.18 kullanıldı. İlk denemede açık editör Android paketleme modülünü yüklememişti. Başarı bildirimine rağmen APK çıkmadı. Editör Android hedefiyle yeniden açıldı ve ikinci derleme 0 hata, 1 uyarıyla tamamlandı.
- Yerel çıktı `Builds/Android/GENESIS-Test.apk` (41.576.386 bayt). Paket `com.DefaultCompany.GENESIS`, sürüm 1.0 (1), minimum API 26, hedef API 36. Manifest dikey, tek ABI arm64-v8a, libil2cpp.so mevcut. apksigner v2 imzası ve zipalign -P 16 kontrolü geçti. APK ve .utmp derleme ara dosyaları yerel tutuldu.
- Android hedefli Editor Play Mode testlerinde 15/15 ekran, 416 düğüm, 4/4 ekran oranı, VerifyCombat, VerifyBiomes ve VerifyAbilities geçti. Kayıt aynı kaldı. Application.targetFrameRate 60 olarak okundu. Fiziksel cihazda kurulum ve FPS ölçümü bekliyor.
- Unity, Diagnostics Data çökme raporları için hata ayıklama sembollerini önerdi. Derleme sonrasında UnityEditor.ProjectBrowser.SearchAreaBar içinde NullReferenceException kaydedildi. Geçici Editor derleme betiği kaldırıldı.

## Android fiziksel test geri bildirimi — ikinci APK
- Kamera tüm ekranı çiziyor. Biyom arka planı asimetrik güvenli alanları da kaplayacak şekilde ölçekleniyor. HUD, dokunma, sürükleme ve DNA uçuş hedefi aynı güvenli 9:16 oyun alanını kullanıyor.
- Mevcut başarım kuyruğu tek bir bildirim alanını kullanıyor. Dalga ve boss uyarıları sırasında görünürlük ve sayaç duruyor. Bildirimler arasında 0,3 saniye boşluk var.
- Ana menüde örnek ve en iyi dalga metinleri her açılışta kayıttan yazılıyor. İzole Play Mode zafer testinde sonuç ekranındaki menü düğmesi üzerinden 19 → 44 örnek ve 3 → 8 dalga Türkçe ve İngilizce doğrulandı. Oyuncunun kaydı değişmedi.
- Play Mode testleri geçti. Üç bildirimde sıra, boşluk ve uyarı sonrası devam, dört sanal ekran boyutunda asimetrik güvenli alan, üç biyomda 40 hareket örneğinde köşe kapsamı, 15 ekran bağı, dört oran, savaş, biyom ve yetenek testleri doğrulandı.
- Builds/Android/GENESIS-Test-02.apk (41.576.638 bayt), ARM64 IL2CPP, dikey. Derleme 0 hata, 1 Diagnostics Data sembol uyarısı. Önceki APK ile imza eşleşti, 16 KB hizalama geçti. İkinci APK için fiziksel cihaz testi bekliyor.

## Biyom seçiminde Başla düğmeleri
- Kampanya düğmeleri Türkçede “Başla”, İngilizcede “Start” gösteriyor. Biomes prefabının Edit Mode önizlemesindeki iki açık kartın etiketi de güncellendi.
- Play Mode’da üç biyom, üç zorluk ve iki dilde 18 etiket doğrulandı. Abisal Akıntı’da altı savaş başlangıcında seçili zorluk korundu. Ekran bağlantıları 15/15 geçti, oyuncu kaydı aynı kaldı.

## Pages ve Screens düzenleme akışı
- Pages içinde ilgili sahneyi açıp bağlı prefabın RectTransform, Image, Text veya Button bileşenini düzenle. Sayfayı kaydetmek (Ctrl+S) bu değişiklikleri Screens prefabına aktarır. Pages üzerinden Play, Genesis.unity ile başlar ve Edit Mode’a dönünce önceki başlangıç sahnesi geri yüklenir.
- Dokuz menü ve sonuç ekranında Editable presentation, melez detayında Hybrid detail, savaşta Layout ve HUD templates kullanılır. Duruma bağlı pasif şablonlar Hierarchy üzerinden seçilebilir. Şablon adları ve bağlı düğümler korunmalı. Değiştirilen etiketler canlı metni {value} ile içerebilir.
- Geçici kaydetme testinde konum, boyut, renk, yazı boyutu, metin ve sprite prefaba geçti. Duraklatma düğmesinin renk sıfırlaması ve ansiklopedi varsayılan etiket dizisi düzeltildi.
- İlk açılışta derleme sırasında geçici otomatik testin StartBattle çağrısı NullReferenceException verdi. Oyun hazır olduğunda yeniden çalıştırılan 15 ekran testi, 416 bağlantı, üç savaş HUD’u, altı ansiklopedi sekmesi, melez görünümü, düğme eylemleri, VerifyCombat, VerifyBiomes ve VerifyAbilities geçti. Oyuncu kaydı aynı kaldı.
- Geçici test ve kopyalar temizlendi. Son derlemeden sonra Pages/Achievements üzerinden Play Mode girişinde 15/15 ve 416 bağlantı tekrar doğrulandı. Play Mode ve geri dönülen Edit Mode Console sorgularında 0 hata ve 0 uyarı vardı. APK oluşturulmadı.

## Eş zamanlı başarımlar ve ödüller
- Dalga ve boss uyarıları veya ekran geçişleri başarım bildirimini duraklatır. Bildirimler sırayla gösterilir. Bekleyenler gösterim bitene kadar kayıtta tutulur ve oyun yeniden açılırsa kaldığı sıradan devam eder.
- Savaş sonucu, örnek ödülü ve yeni başarımlar tek kayıt adımında yazılır. Başarım ödülü alındığında bakiye ve alınmış bayrağı birlikte kaydedilir. Mevcut ödül değerleri ve prefab yerleşimleri korundu.
- Play Mode’da bir Kâbus zaferi aynı anda beş başarım açtı. Sonuç ekranından menüye ve Başarımlar ekranına geçiş, dalga uyarısı sırasında bekleme, kayıt yeniden yükleme, beş düğmede çift tıklama ve kayıt sonrası yeniden alma denemeleri geçti. Kampanya 55, başarımlar 210 örneği bir kez verdi. Oyuncu kaydı değişmedi ve 15 ekranın 416 bağlantısı doğrulandı.
- Builds/Android/GENESIS-Test-03.apk (41.623.936 bayt) çevrim dışı Gradle ayarıyla üretildi. Derleme 0 hata ve 1 Diagnostics Data sembol uyarısı verdi. APK imzası, 16 KB hizalama, ARM64 ve dikey ekran doğrulandı.

## Android menü oranları ve uygulama simgesi
- Menü öğeleri, Edit Mode yerleşiminden alınan konumları güvenli alandaki ek yüksekliğe dağıtıyor. Görseller ve düğmeler kendi boyutlarını koruyor. Başarımlar ve ansiklopedi kaydırma alanları uzuyor. Savaş HUD’u mevcut 9:16 oyun alanını kullanıyor.
- Play Mode’da 9:16, 9:19.5 ve 9:20 oranları asimetrik Safe Area ile Türkçe ve İngilizce simüle edildi. 15 ekran için 90 görünüm ve 416 prefab bağlantısı doğrulandı. Oyuncu kaydı aynı kaldı.
- Android Adaptive Icon için mevcut altın çekirdeğin şeffaf ön planı ve lacivert arka planı altı yoğunlukta ayarlandı. Son APK manifesti doğru simgeyi gösteriyor. Katmanlar, APK imzası, ARM64 ve 16 KB hizalama doğrulandı.
- Builds/Android/GENESIS-Test-04.apk (41.953.504 bayt) çevrim dışı derlendi. Son derleme 0 hata ve 1 Diagnostics Data sembol uyarısı verdi. Fiziksel cihaz testi bekliyor.

## Biyom kartlarının sadeleştirilmesi
- Kampanya ve Sonsuz Mod rekor satırı üç biyom kartından ve Edit Mode prefabından kaldırıldı. Tehdit ve strateji metinlerinin alanı genişletildi. Rekor verileri kayıt sisteminde korunuyor.
- Play Mode’da Türkçe ve İngilizce, açık ve kilitli kartlar olmak üzere 12 kart görünümü doğrulandı. Başla/Sonsuz Mod kontrolleri, kayıt yeniden okuması ve 15 ekranın 416 bağlantısı geçti. Oyuncu kaydı aynı kaldı.


## Bağımsız Denetim Mantık Hataları Düzeltmeleri (`main` dalı, `9c5084c` üzeri)
Mevcut kayıt şeması, 15 prefab mimarisi ve oyun dengesi korunarak denetimde tespit edilen 4 mantık hatası ayrı yerel commit'lerle düzeltildi *(APK oluşturulmadı, internet veya GitHub push/pull/fetch kullanılmadı)*.

1. **Kusursuz Çekirdek başarımı (`3c7f2f3`) — `GenesisBattle.Progression.cs`:** `IsAchievementConditionMet(4)` ve `AchievementProgress(4)` artık `hp >= maxHp` yerine `phase == Phase.Won && !stats.tookCoreDamage` koşulunu kullanır; hasar alıp iyileşen oyuncu başarımı alamaz.
2. **Sonsuz Mod başlangıcı (`8870655`) — `GenesisBattle.cs`, `GenesisBattle.Endless.cs`:** `StartBattle(bool isEndless)` aşırı yüklemesiyle `endlessMode` ve kampanya öğretici bastırma (`!isEndless`) `Place(0,0,false)` öncesinde ayarlanır; `StartEndless()` içindeki gereksiz ikinci `ResetBattleStats()` kaldırıldı ve başlangıç Silyum kullanım istatistiği (`stats.speciesUsed[0]`) korundu.
3. **Sonsuz Mod çıkış/yeniden başlatma rekoru (`7d1670e`) — `GenesisBattle.Endless.cs`, `GenesisBattle.UI.cs`:** Duraklatma ekranındaki `Yeniden başlat` ve `Ana menü` düğmelerinde `SaveEndlessRecordIfActive()` ile ulaşılan dalga/öldürme rekoru ve `Sonsuzluk X/XV` başarımları kaydedilir.
4. **Yaşam boyu istatistik güvenliği (son commit) — `GenesisBattle.StatsAndTargeting.cs`, `GenesisBattle.UI.cs`:** `FlushRunProgressBeforeExit()` eklendi ve Duraklatma ekranındaki `Yeniden başlat` / `Ana menü` çıkışlarına bağlandı; `endStatsRecorded` koruması sayesinde hiçbir ilerleme kaybolmaz veya çift sayılmaz.

### Doğrulama (`Assets/Genesis/Genesis.unity`, Play Mode, Console 0 hata / 0 uyarı, `SAVE_INTACT=True`)
- **Düzeltme 1:** `healedAfterDmg=(met:False,prog:0)`, `clean=(met:True,prog:1)`.
- **Düzeltme 2:** `endless=True`, `lesson=None`, `u0=True`, `sp0Used=True`, `lifeBit=True`, `campEndlessOff=True`.
- **Düzeltme 3 & 4:** `CaseA_Restart=True (12,3,2,1)`, `CaseB_MainMenu=True (19,4,3,3,ew0=11)`, `CaseC_WinNoDouble=True (29,6,4,4)` (çift sayım yok).
- **Regresyon:** `ValidateScreensReport` (`15/15`, `416` düğüm), `VerifySaveMigration`, `VerifyProgressionAndDifficulty`, `VerifyEndless`, `VerifyCombat` (`0 Lost W3 | 1 Lost W8 boss 54 | 2/3 Won W8 hp 14`), `VerifyBiomes` (3/3 `Won W8 kills 104 hp 14 boss 0`): **OK**.
- **Build Settings:** yalnızca `Assets/Genesis/Genesis.unity` (`buildIndex 0`).


## Kayıt Sistemi Güvenliği ve Yedekten Kurtarma (`main` dalı, `fe81045` üzeri)
Mevcut v0/v1/v2 kayıt uyumluluğu, 15 prefab mimarisi ve oyun dengesi korunarak kayıt güvenliği güçlendirildi *(APK/internet/GitHub işlemi yapılmadı)*.

1. **İmzalı yedek ve otomatik kurtarma (`GenesisBattle.cs`):**
   - `genesis.save`, `genesis.save.sig`, `genesis.save.bak`, `genesis.save.bak.sig` anahtarlarıyla deterministik FNV-1a 64-bit doğrulama (`ComputeSaveSignature`) eklendi.
   - `Persist()` yeni kaydı yazmadan önce mevcut geçerli ana kaydı yedek anahtara döndürür; ilk yazımda yedeği hemen oluşturur.
   - `LoadSaveWithRecovery()` ana kayıt bozuk, kesik veya imza uyuşmazlığındaysa geçerli yedekten kurtarır ve ana kaydı onarır; imzasız eski v0/v1 kayıtlarını sorunsuz göçürür; iki kopya da bozuksa güvenli varsayılan v2 döner.
2. **Savaş ortası senkron yazımların azaltılması (`Progression.cs`, `Roster.cs`, `UI.cs`, `UIExpansion.cs`, `GenesisBattle.cs`):**
   - `MarkEnemyDiscovered`, `MarkBossDiscovered`, `MarkHybridDiscovered`, savaş içi `Merge`/`ApplyGene` başarım kontrolleri ve savaş sırasındaki bildirim silme işlemleri `MarkSaveDirty()` ile bellekte ertelenir; disk yazımı dalga sonunda, savaş bitişinde, Duraklatma çıkışında ve `OnApplicationPause(true)` / `OnApplicationQuit()` anında yapılır.
3. **Artımlı (delta) istatistik aktarımı (`GenesisBattle.StatsAndTargeting.cs`):**
   - `FlushIncrementalRunProgress()` yalnızca önceki yazımdan beri oluşan pozitif farkları (`flushedKills/Merges/Evolutions/Recycles`) yaşam boyu sayaçlara ekler ve Sonsuz Mod rekorunu günceller; veri kaybı ve çift sayım önlenir.
4. **İzole testler (`GenesisBattle.Tests.cs`):**
   - `VerifySaveMigration()` içine bozuk ana kayıt, değiştirilmiş (imza uyuşmazlığı) ana kayıt, kesik ana kayıt, imzasız eski v0/v1 göçü ve çift bozulma senaryoları eklendi (`PlayerPrefs` dışı bellek içi).

### Doğrulama (`Assets/Genesis/Genesis.unity`, Play Mode, Console 0 hata / 0 uyarı)
- `VerifySaveMigration`: **OK** (v0→v2, v1→v2, v2 round-trip, backup recovery, tamper reject, legacy, empty/corrupt, clamp).
- `ValidateScreensReport`: **`15/15 screens, 416 nodes verified (3 board parity OK)`**.
- `VerifyProgressionAndDifficulty`, `VerifyEndless`, `VerifyCombat` (`0 Lost W3 | 1 Lost W8 boss 54 | 2/3 Won W8 hp 14`), `VerifyBiomes` (3/3 `Won W8 kills 104 hp 14 boss 0`): **OK**.
- `MeasurePerf`: **`BuyTime=0,065 ms, BuyGC=0 B, Sim120 avg=0,012 ms, p95=0,013 ms, SimGC=0,0 B/tick, DrawCalls=14`**.
- `INCR_FLUSH`: `disc=True`, `afterW1=True`, `noDoubleIdle=True`, `finalExact=True`, `DIRTY_FLAG_WORKS=True`.
- Gerçek kayıt notu: İlk test koşusunda art arda çağrılan `Verify*` testlerinin kendi `finally` bloklarında `testing=false` yapması sonucu test verisi ana kayda yazıldı; yeni yedek mekanizması gerçek oyuncu kaydını (`samples: 380, best: 8, coreLevel: 5, sound: true`) otomatik olarak `genesis.save.bak` içinde korudu. Gerçek kayıt byte-for-byte geri yüklendi (`REAL_SAVE_SIG_AND_BAK_OK=True`, `ALL_SAVE_KEYS_INTACT=True`).
- `Build Settings`: yalnızca `Assets/Genesis/Genesis.unity` (`buildIndex 0`).


## Verify Testlerinde Yeniden Girilebilir Kayıt İzolasyonu (`main` dalı, `0413859` üzeri)
İç içe veya art arda çalıştırılan `Verify*` / `MeasurePerf` testlerinin `testing = false` atayarak kayıt korumasını erken kapatması ve temizlik (`StartBattle()` / `PickRegion()`) çağrılarının `testing == false` iken çalışması kökünden düzeltildi *(APK/internet/GitHub işlemi yapılmadı)*.

1. **Yeniden girilebilir test kapsamı (`GenesisBattle.cs`):**
   - `bool testing;` kaldırılarak `int testScopeDepth;` ve salt okunur `bool testing => testScopeDepth > 0;` özelliğine geçirildi; hiçbir metot `testing = false` atayamaz.
   - `PersistIfDirty()` içine `!testing` koruması eklendi (`MarkSaveDirty`, `Persist`, `OnApplicationPause`, `OnApplicationQuit`, `CompleteLesson` korumaları korundu).
   - Sıfır-GC `readonly struct TestIsolationScope : IDisposable` ve `BeginIsolatedTest(...)` eklendi; `testScopeDepth` girişte önce artırılır, `save`, `saveDirty`, `region`, `difficulty`, `endlessMode`, `deckPage`, `phase`, `panel`, `lesson` yedeklenir ve çıkışta tüm temizlik çağrıları (`PickRegion` / `StartBattle`) `testing == true` iken tamamlandıktan sonra en son `finally` bloğunda sayaç düşürülür.
2. **Tüm testlerin taşınması (`GenesisBattle.cs`, `GenesisBattle.RegionTests.cs`, `GenesisBattle.Tests.cs`):**
   - `VerifyColony`, `VerifyBiomes`, `VerifyCombat`, `VerifySaveMigration`, `VerifyPortraits`, `VerifyHybrids`, `VerifyRecycle`, `VerifyTargeting144`, `VerifyMiniBosses`, `VerifyAbilities`, `VerifyProgressionAndDifficulty`, `VerifyEndless`, `VerifyTargetPriority` ve `MeasurePerf` (toplam 14 test) `using (BeginIsolatedTest(...))` kapsamına taşındı.
3. **Kayıt izolasyonu doğrulaması (`VerifySaveIsolation` — `GenesisBattle.Tests.cs`):**
   - 5 `PlayerPrefs` anahtarını (`genesis.save`, `genesis.save.sig`, `genesis.save.bak`, `genesis.save.bak.sig`, `genesis.lesson.defense`) `SavePrefsSnapshot` ile birebir karşılaştırır; 14 ardışık test, dış kapsam içinde 12 iç içe test + 3 seviyeli kapsam, iç testler bittikten sonra tüm yazma yolları (`MarkSaveDirty`, `Persist`, `PersistIfDirty`, `CompleteLesson`, `CheckBattleAchievements(true)`, `ClaimAchievement`, `OnApplicationPause(true)`, `OnApplicationQuit`, `Finish(true)`) ve istisna geri sarma testleri geçildi.

### Doğrulama (`Assets/Genesis/Genesis.unity`, Play Mode, Console 0 hata / 0 uyarı)
- `VerifySaveIsolation()`: **`VerifySaveIsolation OK (14 seq, 12 nested + depth-2 + all write paths blocked, exception unwind OK, 5/5 PlayerPrefs byte-identical)`**.
- `ValidateScreensReport()`: **`15/15 screens, 416 nodes verified (3 board parity OK)`**.
- `MeasurePerf()`: **`BuyTime=0,001 ms, BuyGC=0 B, Sim120 avg=0,005 ms, p95=0,013 ms, SimGC=0,0 B/tick, DrawCalls=14`**.
- **Gerçek kayıt:** Test öncesi/sonrası ve Play Mode çıkışı sonrası **`ALL_5_KEYS_IDENTICAL=True`**, **`SIG_OK=True BAK_OK=True`** (`ver=2, samples=380, best=8, coreLevel=5, sound=True, totalWins=2, totalKills=1336`).
- `Build Settings`: yalnızca `Assets/Genesis/Genesis.unity` (`buildIndex 0`).


## Oyun Dengesi İyileştirmesi (`main` dalı, `12c2f4e` üzeri, 5 bağımsız commit)
Tüm denge değerleri Inspector (`GenesisBattle` ve `Assets/Genesis/Data/*.asset`) üzerinden düzenlenebilir tutularak 6 denge maddesi 5 bağımsız yerel commit'te uygulandı ve doğrulandı *(SWARM, APK, internet veya GitHub işlemi yapılmadı; kayıt sistemi, 15 prefab/416 düğüm ve mevcut görseller korundu)*.

1. **Mini-boss çift zorluk çarpanı düzeltildi (`a99f041`) — `GenesisBattle.MiniBoss.cs`, `GenesisBattle.cs`:**
   - `Spawn()` içinde mini-boss canı artık hem `DifficultyMiniBossScale()` hem `DifficultyHpScale()` ile çarpılmıyor; yalnızca `DifficultyMiniBossScale()` uygulanır (Kristal kalkan maksimumu da yeni `e.max` değerine göre hesaplanır).
   - Tüm mini-boss can, süre, bekleme ve yetenek değerleri `[Header("Mini-boss tuning")]` altına taşındı.
2. **Normal / Zor / Kâbus zorluk eğrileri ayrıştırıldı (`814d752`) — `GenesisProgressionConfig.cs`, `GenesisProgressionConfig.asset`, `Genesis.unity`, `Progression.cs`, `Combat.cs`, `MiniBoss.cs`, `GenesisBattle.cs`:**
   - `DifficultyDef` genişletildi (`bossHpScale`, `spawnRateScale`, `extraWaveEnemies`, `abilityCooldownScale`, `eliteStrainShift`) ve `Genesis.unity` içinde `progressionConfig` bağlandı.
   - `ChooseStrain()` içinde `shift == 0` için `Swarm` önceliği korundu (Normal birebir aynı: `0 Lost W3 | 1 Lost W8 boss 54 | 2/3 Won W8 hp 14`).
3. **Kalıcı geliştirme güç artışı ve Metabolizma/DNA kapasitesi uyumu (`8d723ae`) — `GenesisProgressionConfig.cs`, `GenesisProgressionConfig.asset`, `Progression.cs`, `Combat.cs`:**
   - 6 dalın `maxLevel` dizisi `{5, 5, 3, 5, 5, 3}` korundu (SaveData v2 uyumlu); toplam maliyet 1935 örnek seviyesine taşındı, `GeneticEfficiency` (+%5 enerji, -%3,5 CD, taban `0,75`), `Adaptation` (+%3 hasar, +0,04 menzil), `Regeneration` (`regenWaveInterval = 3` dalga) yumuşatıldı.
   - `Metabolism` seviye başına `+4` başlangıç DNA ve `+8` DNA kapasitesi (`secondaryPerLevelValue`) verir; `Cap = Max(reserveLimit + MetabolismCapBonus(), startingDna + StartingDnaBonus())` ile başlangıç DNA hiçbir seviyede kırpılmaz (`L0: 65/100 → L5: 85/140`).
4. **6 temel canlı, 6 melez ve 4 aktif yetenek dengesi (`1ceeeaf`) — `Venom.asset`, `Burst.asset`, `Guardian.asset`, `Roster.cs`, `Abilities.cs`, `UIUpgrade.cs`, `UIExpansion.cs`:**
   - `Cilia`, `Spore`, `Vesper` korundu. `Venom` (`poisonDps: 6,5`, `bonusVsHeavy: 1,35`), `Burst` (`damage: 21`, `interval: 1,5`, `splash: 1,6`, `bonusVsSwarm: 1,6`), `Guardian` (`cost: 35`, `damage: 5,5`, `allyDamageAura: 0,14`, `auraRadius: 3,2`).
   - Zehir ve aura seviye ölçeklemesi (`poisonTierStep: 0,45`, `guardianAuraTierStep: 0,02`), melez değerleri (`miraPoisonDuration: 1,8`, `bioShieldPoisonDps: 7,5`, `lifeSeedAuraBonus: 0,22`) ve yetenek parametreleri (`baseAbilityEnergyRegen: 2,6`, `abilityEnergyPerKill: 1,6`, `abilityCosts: {32, 26, 40, 48}`, `abilityBaseCooldowns: {15, 16, 24, 26}`, `overgrowthDuration: 5,0`) Inspector'a açıldı; UI açıklamaları canlı alanlardan okunur.
5. **Kampanya/Sonsuz eğrileri, Zor/Kâbus kalibrasyonu ve çoklu biyom matrisi (son commit) — `GenesisProgressionConfig.cs`, `GenesisProgressionConfig.asset`, `Roster.cs`, `Combat.cs`, `Endless.cs`, `GenesisBattle.cs`, `Tests.cs`:**
   - İlk kalibrasyon denemesinde `NM_MAX_STRAT` 3/3 biyomda `30/30 HP` ile aşırı rahat kazandığı için: Zor (`hp 1,45`, `speed 1,14`, `mb 1,55`, `boss 1,65`, `shock 0,82`, `spawn 0,88`, `extra 2`, `cd 0,85`, `reward 1,60`) ve Kâbus (`hp 2,15`, `speed 1,24`, `mb 2,35`, `boss 2,85`, `shock 0,65`, `spawn 0,78`, `extra 3`, `cd 0,72`, `reward 2,40`) yükseltildi; dalga sonu pasif birim kalkanı `maxPassiveWaveShield = 1` ile sınırlandı.
   - Kampanya biyom boss ölçeği `{1,00, 1,08, 1,16}` ve Sonsuz Mod eğrisi (`endlessHpLinear: 0,11`, `endlessHpQuad: 0,0085`, `endlessSpeedCap: 1,60`, `endlessBaseSpeedWaveCap: 10`, her 3 dalgada `+2` maks `+12` bonus gelir) eklendi.

### Çoklu Biyom / Zorluk / Geliştirme Doğrulama Matrisi (`VerifyBalanceMatrix`, Play Mode)
- `MB_SINGLE=OK` (3 biyom × 3 zorluk × Dalga 4/6 tek çarpan) | `META_CAP=OK (L0:65/100 → L5:85/140)`
- **Normal (Lv0, erişilebilir):** `r0: Won W8 hp14 p3` | `r1: Won W8 hp14 p3` | `r2: Won W8 hp14 p3`
- **Zor (Lv0, saf Lv1 spam):** `r0: Lost W7 hp0` | `r1: Lost W8 hp0 b891` | `r2: Lost W8 hp0 b948`
- **Zor (Orta Lv2, melez + yetenek):** `r0: Won W8 hp24 p2` | `r1: Won W8 hp24 p2` | `r2: Won W8 hp24 p2`
- **Kâbus (Lv0, stratejik):** `r0: Lost W5 hp0` | `r1: Lost W8 hp0 p5 b497` | `r2: Lost W8 hp0 p5 b888` (**0/3**)
- **Kâbus (Orta Lv2, stratejik):** `r0: Lost W8 hp0 p5 b606` | `r1: Won W8 hp11 p4` | `r2: Won W8 hp18 p7` (**2/3**)
- **Kâbus (Maks Lv5/3, stratejik):** `r0: Won W8 hp28 p5` | `r1: Won W8 hp30 p3` | `r2: Won W8 hp26 p6` (**3/3, 3–6 şok dalgası**)
- **Sonsuz (Orta Lv3, melez + yetenek):** `r0: Lost W15 k299` | `r1: Lost W17 k358` | `r2: Lost W16 k337`

### Regresyon ve Kayıt Güvenliği (`Assets/Genesis/Genesis.unity`, Console 0 hata / 0 uyarı)
- `VerifySaveIsolation()`: **`OK (14 seq, 12 nested + depth-2 + all write paths blocked, exception unwind OK, 5/5 PlayerPrefs byte-identical)`**.
- `ValidateScreensReport()`: **`15/15 screens, 416 nodes verified (3 board parity OK)`**.
- `MeasurePerf()`: **`BuyTime=0,001 ms, BuyGC=0 B, Sim120 avg=0,005 ms, p95=0,012 ms, SimGC=0,0 B/tick, DrawCalls=14`**.
- **Gerçek kayıt (çıkış sonrası):** **`ALL_5_KEYS_IDENTICAL=True`**, **`SIG_OK=True BAK_OK=True`** (`ver=2, samples=380, best=8, coreLevel=5, sound=True, totalWins=2, totalKills=1336`).
- `Build Settings`: yalnızca `Assets/Genesis/Genesis.unity` (`buildIndex 0`).


## Mobil Performans Optimizasyonu (`main` dalı, `78a6a69` üzeri, 4 bağımsız commit)
Görsel kalite, ses kalitesi, oyun dengesi, 15 ekranın düzenlenebilirliği (`416` düğüm) ve kayıt sistemi korunarak 4 bağımsız yerel commit oluşturuldu *(APK, internet veya GitHub işlemi yapılmadı)*.

1. **Kullanılmayan eski sesler ve tembel biyom ambiyansı (`6bcb7d3`) — `GenesisBattle.cs`, `GenesisBattle.Hud.cs`, `GenesisBattle.Audio.cs`:**
   - Ölü `BuildAmbience()` (`Pelagic ambience`, 690 KB), `ping` (`Nucleus chime`), `MakeSounds()` / `Signal 0..3`, `Tone(int)`, `SynthMiniBossWarn()` (63 KB), `SynthFinalBossRoar()` (100 KB) ve çift `ApplyVisualCatalog()` çağrısı kaldırıldı.
   - `MiniBossWarn` ve `BossRoar` olayları doğrudan biyoma özgü giriş kliplerine yönlendirildi; Android/iOS titreşim desteği `PlaySfx()` içine taşındı.
   - Biyom ambiyansları `GetOrSynthBiomeAmbience()` ile yalnızca ilgili biyoma girildiğinde üretilip önbelleğe alınır.
2. **Eski doku ve atlas denetimi / import optimizasyonu (`7b83781`) — `Resources/Genesis/*.png.meta`:**
   - GUID denetiminde `Resources/Genesis` altındaki 4 dokunun (`Abyss`, `Tissue`, `Nucleus`, `Interface`) tamamının `Sprite00..09` ve 15 ekran prefabı tarafından kullanıldığı, `Art/Runtime` altındaki 2 adaptif simge dosyasının ise `ProjectSettings` tarafından kullanıldığı doğrulandı; aktif hiçbir kaynak silinmedi.
   - `Interface.png` (`1024×1024`) mipmap'leri kapatıldı (`11 → 1`); Android ASTC geçersiz kılmaları eklendi (`Interface`/`Nucleus`: `ASTC_4x4`, `Abyss`/`Tissue`: `ASTC_6x6`, `Abyss` UV uyumu için `2048` korundu).
3. **`GenesisScreen` kök klon sızıntısı ve yinelenen UI katmanları (`1969427`) — `GenesisScreen.cs`, `GenesisBattle.UI.cs`, `GenesisBattle.Biomes.cs`, `GenesisBattle.Endless.cs`:**
   - `activeScreenRoot` ve `cachedBattleRoot` izlemesiyle menü geçişlerinde ve biyom/dil değişimlerinde tüm ekran klonu eksiksiz yok edilir.
   - `FinishPremiumPage()` içinde çalışma zamanı klonunda gizlenen eski `binding.nodes` kopyaları yok edilir (prefab varlığına dokunulmaz). *(Not: `GenesisScreen` bileşeni doğrudan `Layout` üzerinde olduğundan `premiumPageRoot` koruma düzeltmesi Commit 4'te `GenesisBattle.UI.cs` içinde tamamlandı.)*
4. **HUD metin/renk önbelleklemesi ve son kıyaslama (son commit) — `GenesisBattle.Hud.cs`, `GenesisBattle.UIExpansion.cs`, `GenesisBattle.Skin.cs`, `GenesisBattle.UI.cs`:**
   - `SetGraphicColor()` ve `SetTextIfChanged()` ile değişmeyen `toast`, `resources`, `status`, `countdown`, `battleCoreValue`, `bossName`, `hpFill`, `waveFill`, `bossFill`, yetenek düğmeleri, `cachedAuraSr` ve kart renkleri kare başına yeniden çizim tetiklemez; `menuAchDot` yalnızca maske değiştiğinde (`achievementUnlockedMask & ~achievementClaimedMask`) güncellenir.

### Optimizasyon Öncesi / Sonrası Karşılaştırma (`Assets/Genesis/Genesis.unity`, Windows Editor Play Mode)
| Ölçüm | Önce (`78a6a69`) | Sonra | Değişim |
|---|---:|---:|---:|
| Başlangıç ses klibi sayısı | `49` | `39` | **`-10` klip (`-%20,4`)** |
| Başlangıç ses belleği | `4.830,3 KB` | `2.454,3 KB` | **`-2.376,0 KB` (`-%49,2`)** |
| Kaçınılan başlangıç ses sentezi CPU | `87,4 ms` | `0 ms` (tembel/kaldırıldı) | **`-87,4 ms`** |
| Oyun dokuları belleği (`76` doku) | `92,20 MB` | `84,11 MB` | **`-8,10 MB` (`-%8,8`)** |
| 4 `Resources/Genesis` dokusu | `28.548 KB` (`Interface mips=11`) | `20.258 KB` (`mips=1`, ASTC) | **`-8.290 KB` (`-%29,0`)** |
| 8 ekran geçişi sonrası `frame` çocuğu | `4 → 13` (sızıntı) | `3` (`1` aktif) | **`-%76,9` (sızıntı giderildi)** |
| Toplam UI `Graphic` (pasif dahil) | `985` | `41` | **`-%95,8`** |
| `UpdateHUD` (değişimsiz çağrı) | `0,002 ms / 0,0 B` | `0,001 ms / 0,0 B` | **`-%50` CPU** |
| `TickHud+Exp` | `0,002 ms/f, 0,0 B/f` | `0,002 ms/f, 0,0 B/f` | Sabit (sıfır 60 FPS kirlenme) |
| `MeasurePerf` | `Buy 0,051 ms / 0 B`, `Sim 0,064 ms / 0 B` | `Buy 0,051 ms / 0 B`, `Sim 0,069 ms / 0 B` | `0 B` GC korundu |
| `DrawCalls` (`MeasurePerf`) | `8–14` | `14` | Aynı aralıkta |

*Not: `UnityAlloc`/`GCHeap` değerleri Editor Play Mode genel anlık görüntüsüdür; fiziksel Android cihazda VRAM/açılış/FPS ölçümü ayrıca beklenmektedir.*

### Doğrulama (Play Mode, Console 0 hata / 0 uyarı)
- **Canlı UI doğrulaması (`11` görünüm):** `Menu=32, Biomes=56, Settings=36, Collection=82, Upgrade=81, Ach=228, Enc=61, Pause=8, Won=39, Lost=39, Battle=60` (hepsi canlı).
- **`VerifyBalanceMatrix()`:** `MB_SINGLE=OK | META_CAP=OK | NORMAL_L0 3/3 Won | HARD_L0_NAIVE 3/3 Lost | HARD_MID_STRAT 3/3 Won | NM_L0_STRAT 3/3 Lost | NM_MAX_STRAT 3/3 Won | ENDLESS_MID W16–W17`.
- **`VerifySaveIsolation()`:** **`OK (14 seq, 12 nested + depth-2 + all write paths blocked, exception unwind OK, 5/5 PlayerPrefs byte-identical)`**.
- **`ValidateScreensReport()`:** **`15/15 screens, 416 nodes verified (3 board parity OK)`**.
- **Gerçek kayıt (çıkış sonrası):** **`ALL_5_KEYS_IDENTICAL=True`**, **`SIG_OK=True BAK_OK=True`** (`ver=2, samples=380, best=8, coreLevel=5, sound=True, totalWins=2, totalKills=1336`).
- `Build Settings`: yalnızca `Assets/Genesis/Genesis.unity` (`buildIndex 0`).


## Son Mobil UX İyileştirmeleri ve Dokümantasyon Güncellemesi (`main` dalı, `94aa2e7` üzeri, 3 commit)
Mevcut tasarım, kayıtlar, oyun dengesi ve performans optimizasyonları korunarak 6 mobil UX maddesi tamamlandı *(APK, internet veya GitHub işlemi yapılmadı)*.

1. **Android geri tuşu, arka plan otomatik duraklatma ve tekil yetenek uyarıları (`9fe900b`) — `GenesisBattle.cs`, `GenesisBattle.Abilities.cs`, `GenesisBattle.UIExpansion.cs`:**
   - `HandleBackNavigation()`: `genes` → savaş, koleksiyon detay → ızgara, alt paneller → ana menü, savaşta aktif hedefleme/seçim iptali veya Duraklatma, Duraklatma → devam, sonuç → ana menü, ana menüde 2 sn çift dokunma çıkış bildirimi (cihazda `Application.Quit()`).
   - `PauseBattleForBackground()`: `OnApplicationPause(true)` ve cihazda `OnApplicationFocus(false)` sırasında ilerlemeyi kaydeder, aktif hedeflemeyi temizler ve savaşı `Paused` durumuna alır; `OnApplicationPause(false)` savaşı kullanıcı onayı olmadan sürdürmez.
   - `PressBattleAbility()` içindeki çift uyarı ve yanlış `UiClick` sesi kaldırıldı; `NotifyAbilityUnavailable()` tek kaynak olarak `SfxEvent.Denied` ve kısa TR/EN ileti (`Beklemede (X sn)`, `Yetersiz enerji (Y)`, `Çekirdek kalkanı dolu`) verir. Hedefleme iptali sessiz ve hatasızdır.
2. **Edit Mode sayfa dönüşü, TR/EN metin uyumu ve asenkron ambiyans (`f8a3a71`) — `GenesisPageScenes.cs`, `UIExpansion.cs`, `Roster.cs`, `UI.cs`, `Audio.cs`, `GenesisBattle.cs`:**
   - `GenesisPageScenes`: `Pages/` sahnesinden Play Mode'a girildiğinde `SavedPageScene` kaydedilir; çıkışta `playModeStartScene` ile birlikte önceki sayfa sahnesi yeniden açılıp 2D kadrajlanır (`MainMenu.unity → play → Genesis.unity → stop → MainMenu.unity, isDirty=False, startScene=null`).
   - Biyom zorluk çarpanları (`×1.0`, `×1.6`, `×2.4`), `SpeciesNote`, `HybridNote` ve `Archive` Mira/Aster notları güncel denge ve Inspector değerlerinden dinamik biçimlendirilir.
   - `BuildBiomeAmbienceSamples(int)` saf C# (`System.Math`, hızlı çarpım üsleri) ile `Task.Run` üzerinden ana iş parçacığını bloklamadan sentezlenir; sessiz başlangıçta üretim atlanır, `TickAudio` içinde yüklenir (`0,022 ms` kuyruğa alma, `1,056 ms` yükleme vs önceki `42,1 ms` senkron takılma).
3. **Doğrulama testi ve dokümantasyon (`GenesisBattle.Tests.cs`, `AGENTS.md`, `README.md`, `PROGRESS.md`):**
   - `VerifyMobileUxAndCopy()` eklendi; `AGENTS.md`, `README.md` ve `PROGRESS.md` güncel 15 ekran, kayıt güvenliği, denge, performans ve mobil UX akışlarıyla güncellendi.

### Doğrulama (`Assets/Genesis/Genesis.unity`, Play Mode, Console 0 hata / 0 uyarı)
- **`VerifyMobileUxAndCopy()`:** **`OK (back 7/7, auto-pause OK, unified ability warns OK, TR/EN copy 100% synced, asyncAmb enqueue=0,022ms upload=1,056ms)`**.
- **`VerifyBalanceMatrix()`:** `MB_SINGLE=OK | META_CAP=OK | NORMAL_L0 3/3 Won | HARD_L0_NAIVE 3/3 Lost | HARD_MID_STRAT 3/3 Won | NM_L0_STRAT 3/3 Lost | NM_MAX_STRAT 3/3 Won | ENDLESS_MID W16–W17`.
- **`VerifySaveIsolation()`:** **`OK (14 seq, 12 nested + depth-2 + all write paths blocked, exception unwind OK, 5/5 PlayerPrefs byte-identical)`**.
- **`ValidateScreensReport()`:** **`15/15 screens, 416 nodes verified (3 board parity OK)`**.
- **`MeasurePerf()`:** **`BuyTime=0,000 ms, BuyGC=0 B, Sim120 avg=0,004 ms, p95=0,012 ms, SimGC=0,0 B/tick, DrawCalls=14`**.
- **Çıkış sonrası:** `active=Assets/Genesis/Pages/01_Menu/MainMenu.unity`, **`SIG_OK=True BAK_OK=True`**, `Console 0/0`, `Build Settings`: yalnızca `Assets/Genesis/Genesis.unity` (`buildIndex 0`).


## Yayın Öncesi Son Hazırlıklar ve `GENESIS-Test-05.apk` (`main` dalı, `c9bab5e` üzeri)
Mevcut görsel tasarım, oyun dengesi, paket kimliği (`com.DefaultCompany.GENESIS`), yayın imzası ve oyuncu kayıtları korunarak yayın öncesi son kontroller, temiz APK derlemesi ve fiziksel cihaz duman testi tamamlandı *(GitHub push/release yapılmadı, yeni mekanik eklenmedi)*.

### 1. Diagnostics Data / Debug Symbols uyarısının kök nedeni ve çözümü
- **İlk deneme:** `c9bab5e` commit'inde `ProjectSettings/UnityConnectSettings.asset` ve `ProjectSettings/ProjectSettings.asset` diskte kapatılmış ancak açık Unity Editor bellek içi nesnelerini güncellemediği için ilk `GENESIS-Test-05.apk` (`38.871.114` bayt) derlemesinde uyarı sürdü.
- **Kesin çözüm:** `SerializedObject` ile bellek içi değerler (`UnityConnectSettings`: `m_Enabled`, `InsightsSettings.m_EngineDiagnosticsEnabled`, `UnityAnalyticsSettings.m_InitializeOnStartup`, `UnityAdsSettings.m_InitializeOnStartup`; `ProjectSettings`: `submitAnalytics`) `False` yapılıp `AssetDatabase.SaveAssets()` ile kaydedildi.
- **Sonuç:** İkinci `GENESIS-Test-05.apk` derlemesi **0 hata ve 0 uyarı** ile tamamlandı (`Diagnostics Data / Debug Symbols` uyarısı tamamen kalktı). Derleme sonrası geçici `UniversalRP.asset`, `UniversalRenderPipelineGlobalSettings.asset`, `ProjectSettings.asset` (`preloadedAssets`/`m_SubKind`) ve satır sonu farkları temizlendi (`HEAD` içindeki tüm çevrim dışı bayraklar `0`).

### 2. Play Mode ve Safe Area Doğrulamaları (`Assets/Genesis/Genesis.unity`, Console 0/0)
- **Build Settings:** yalnızca `Assets/Genesis/Genesis.unity` (`buildIndex 0`).
- **Safe Area `Viewport(Rect)`:** `1080×1920`, `1080×2280`, `1220×2520` (asimetrik çentik/nav), `1536×2048` → **4/4 OK**.
- **`ValidateScreensReport()`:** **`15/15 screens, 416 nodes verified (3 board parity OK)`**.
- **`VerifySaveIsolation()`:** **`OK (14 seq, 12 nested + depth-2 + all write paths blocked, exception unwind OK, 5/5 PlayerPrefs byte-identical)`**.
- **`VerifyBalanceMatrix()`:** `MB_SINGLE=OK | META_CAP=OK (L0:65/100→L5:85/140) | NORMAL_L0 3/3 Won | HARD_L0_NAIVE 3/3 Lost | HARD_MID_STRAT 3/3 Won | NM_L0_STRAT 0/3 | NM_MID_STRAT 2/3 | NM_MAX_STRAT 3/3 Won | ENDLESS_MID W16–W17`.
- **`VerifyMobileUxAndCopy()`:** **`OK (back 7/7, auto-pause OK, unified ability warns OK, TR/EN copy 100% synced, asyncAmb enqueue=0,168ms upload=1,078ms)`**.
- **`MeasurePerf()`:** **`BuyTime=0,000 ms, BuyGC=0 B, Sim120 avg=0,005 ms, p95=0,013 ms, SimGC=0,0 B/tick, DrawCalls=14`**.
- **Gerçek kayıt:** `ALL_5_KEYS_IDENTICAL=True`, `SIG_OK=True BAK_OK=True` (`ver=2, samples=380, best=8, coreLevel=5, sound=True, totalWins=2, totalKills=1336`).

### 3. `GENESIS-Test-05.apk` Doğrulama Özeti
- **Konum:** `Builds/Android/GENESIS-Test-05.apk` (`Development Build` kapalı, `Debug Symbols: Disabled`).
- **Boyut:** **`38.067.302` bayt** (`GENESIS-Test-04.apk` `41.953.504` bayta göre **`-3.886.202` bayt / `-%9,3`**; önceki Diagnostics açık `Test-05` `38.871.114` bayta göre **`-803.812` bayt**).
- **Yapılandırma:** `package='com.DefaultCompany.GENESIS'`, `versionName='1.0'`, `versionCode='1'`, `minSdkVersion='26'`, `targetSdkVersion='36'`, tek ABI `arm64-v8a` (`libil2cpp.so` `50.682.448` bayt, `armeabi-v7a`/`x86` yok).
- **İmza ve hizalama:** `apksigner` **v2 geçerli** (`Android Debug`, SHA-256 `cdfc5487...55ae1cde5`, Test-04 ile aynı), `zipalign -c -P 16 4` **geçti** (`exit=0`).
- **Derleme:** `Build Finished, Result: Success.` (**0 hata, 0 uyarı**, `129,5 sn`). *Not:* Birleştirilmiş manifestte `android.permission.INTERNET` izni hâlâ mevcut (Unity varsayılanı).

### 4. Fiziksel Android Cihaz Duman Testi (`FEKJSCXKFMVKRO9H` / `Xiaomi 2406APNFAG`)
- **Cihaz:** `degas_tr`, Android `16` (API `36`), `arm64-v8a`, `1220×2712`, `11.314 MB RAM`, `4 big / 4 little` çekirdek.
- **Kurulum:** `adb install -r` → **`Success`** (mevcut cihaz verisi korundu, `lastUpdateTime=2026-12-20 20:08:33`).
- **Başlatma ve yaşam döngüsü:** PID `11980` başarıyla açıldı (`GameActivity 4.4.0`, `Build type 'Release'`, `il2cpp`, `arm64-v8a`, `Stripping Enabled`). Çökme/istisna (`FATAL EXCEPTION`/`AndroidRuntime`/`CRASH`): **0**. Beklenen zararsız Unity 6 günlüğü: `ClassNotFoundException: com.google.android.play.core.assetpacks.AssetPackManager` (Play Asset Delivery çevrim dışı APK'da yok).
- **Bellek (`dumpsys meminfo`, duraklatılmış/arka plan):** `TOTAL PSS: 320.004 KB` (`~312,5 MB`), `TOTAL RSS: 460.338 KB`, `Native Heap: 46.984 KB`, `Dalvik Heap: 2.964 KB`, `Graphics: 111.402 KB`.
- **Dürüst sınır:** Cihaz kilitli/uyku modunda (`mWakefulness=Dozing`, `isKeyguardShowing=true`) olduğu için `APP_CMD_PAUSE`/`TERM_WINDOW`/`STOP`/`SAVE_STATE` hemen tetiklendi (`Total frames rendered: 0`; `logcat` içinde `APP_CMD_LOW_MEMORY(10)` da görüldü). Kilit açılmadığı için **ekran görüntüsü, dokunmatik giriş, Safe Area görsel kontrolü, ses, geri tuşu ve sürekli FPS/ısınma testleri bu oturumda cihazda yapılamadı**.

### 5. GitHub Öncesi Denetim
- **Gizli anahtar / kimlik bilgisi taraması (`Assets/Genesis/Scripts/*.cs`):** **0 eşleşme**.
- **`.gitignore`:** `Library/`, `Temp/`, `Obj/`, `Build/`, `Builds/`, `Logs/`, `UserSettings/`, `Captures/`, `GENESIS_Visuals/`, `.utmp/`, `*.apk`, `*.aab`, `*.keystore`, `*.jks`, `*.zip` hariç tutuluyor.
- **Lisans dosyası:** `LICENSE` / `LICENSE.md` **eksik** (yayın/GitHub öncesi karar bekliyor).
- **Büyük izlenen dosyalar (`> 2 MB`):** `GalleryOnly/Biomes/BG_*.png` (~28,3 MB), `Runtime/Biomes/BG_*.png` (~13,4 MB), `ArtSources/Cells.png` (2,27 MB), `Resources/Genesis/Nucleus.png` (2,52 MB), `Assets/Settings/Lit2DSceneTemplate.scenetemplate` (3,94 MB).
- **Yayın öncesi kullanıcı onayı bekleyenler:** kalıcı paket kimliği (`com.DefaultCompany.GENESIS` yerine), release keystore & `.aab`, `LICENSE`, gizlilik politikası / mağaza görselleri, GitHub push/release ve isteğe bağlı `INTERNET` izni sadeleştirmesi.


## Responsive UI Düzeltmeleri, Arka Plan Uyumu, Adaptif Simge ve `GENESIS-Test-06.apk` (`main` dalı, `ae43568` üzeri)
Gerçek Xiaomi (`1220×2712`) cihaz testinde tespit edilen kayma, boşluk, koyu dikdörtgen arka plan ve koyu simge sorunları kökünden düzeltildi *(oyun mekanikleri, denge, kayıtlar ve özgün hücre/görsel varlıkları korundu; GitHub push yapılmadı)*.

### 1. Grup tabanlı responsive yerleşim ve alt menü arka planları
- **Kök neden:** `GenesisBattle.UI.cs` içindeki `ApplyMenuHeight()` her alt nesnenin Y konumunu birbirinden bağımsız kaydırıyordu (`pos.y += clamp(y/1920, -0.5, 0.5) * extra`). Uzun ekranlarda Ana Menü konsolu `Biyom seç` ve istatistiklerden farklı hızda kayıyor, Biyomlar/Evrim/Ayarlar kartları gereksiz açılıyordu. Ayrıca 9 alt menüde `1080×1920` koyu `Backdrop` katmanı (`RGBA(0.025, 0.066, 0.100, 0.910)`) çentik/navigasyon alanlarında keskin sınır oluşturuyordu.
- **Düzeltmeler:**
  - `GenesisBattle.UI.cs`: `MenuZone` (`Center`, `Top`, `Bottom`, `Hero`, `Viewport`, `FullscreenScrim`) ve `MenuLayoutMode` ile ilişkili öğeler tek blok halinde hareket ettirilir (Ana Menü konsolu tamamen tek blok; Biyomlar/Evrim/Ayarlar/Koleksiyon kart blokları sabit). `Pause` ve `Adaptation` karartmaları fiziksel tam ekranı (`sw/scale + 16 × sh/scale + 16`, `-frame.anchoredPosition`) kaplar; 9 alt menüde `Backdrop` görüntüsü kapatıldı.
  - `GenesisBattle.Skin.cs`: `world` yalnız `Battle`/`Paused` durumunda aktif (`Victory`/`Defeat` temiz arka planlı); `MenuUI` yedek koordinatları yeni konsol düzeniyle eşitlendi.
  - `GenesisPagePresentation.cs` & `GenesisScreen.cs`: varsayılan `backdrop` şeffaf; serbest metinlere ince `Outline`/`Shadow` eklendi; `ApplyDesign()` özel `fontSize` düzenlemesi yoksa C# tarafındaki `resizeTextForBestFit` ayarını artık ezmiyor (`Achievements` EN `Desc` taşması giderildi).
  - `GenesisBattle.UIUpgrade.cs` & `GenesisBattle.UIExpansion.cs`: `Biomes` (`340 / -42 / -424`, `h=356`, `gap=26`, `Back=-820`), `Evolution` (`384 / -6 / -396`, `h=364`, `gap=26`, `Back=-820`), `Settings` (`436 / 204 / -28 / -260`, `gap=70`, `Back=-810`), tüm TR/EN etiketlere `bestFit` ve `TickAchievementToast` için Safe Area Y ayarı eklendi.
  - **Düzenlenebilir prefablar (`Assets/Genesis/Screens/*.prefab`):** `MainMenu.prefab` konsol içi dikey hizası ve 9 `GenesisPagePresentation` prefabının `backdrop`/önizleme değerleri `binding.nodes` sırasına dokunmadan eşitlendi (`15/15`, `416` düğüm).

### 2. Android Adaptif Uygulama Simgesi
- `Assets/Genesis/Art/Runtime/UI/GenesisAdaptiveForeground.png` (altın çekirdek hücre, güvenli bölge `%59,3`) **değiştirilmedi**.
- `Assets/Genesis/Art/Runtime/UI/GenesisAdaptiveBackground.png` (`432×432`, GUID `a22ed81d8d3809c45997e2375eac0421` korundu) siyaha yakın `#040F1C` yerine yumuşak biyolojik turkuaz radyal geçiş (`#2EC8BA → #179698 → #0B5662`) ile yenilendi.

### 3. Doğrulama (`Assets/Genesis/Genesis.unity`, Play Mode, Console 0 hata / 0 uyarı)
- **160 kontrollü responsive denetim** (15 ekran / 16 durum × 5 oran [`9:16`, `9:19.5`, `9:20`, `9:21`, Xiaomi `1220×2712`] × TR/EN): **`CHECKS=160 ISSUES=0`**, **`PREFS_IDENTICAL=True`**.
  - `MainMenu@Xiaomi`: `topPad=43 botPad=58` (tüm 11 konsol öğesi `Surface` içinde).
  - `Biomes@Xiaomi`: `h=356/356/356`, `gaps=26/26`.
  - `Evolution@Xiaomi`: `h=364/364/364`, `gaps=26/26`.
  - `Settings@Xiaomi`: `h=162`, `gaps=70/70/70`.
- **`ValidateScreensReport()`:** `15/15 screens, 416 nodes verified (3 board parity OK)`.
- **`VerifyMobileUxAndCopy()`:** `OK (back 7/7, auto-pause OK, unified ability warns OK, TR/EN copy 100% synced, asyncAmb enqueue=0,025ms upload=1,121ms)`.
- **`VerifySaveIsolation()`:** `OK (14 seq, 12 nested + depth-2 + all write paths blocked, exception unwind OK, 5/5 PlayerPrefs byte-identical)`.
- **`VerifyAspectRatiosReport()`:** `4/4 safe centered zero-overflow`.
- **`VerifyBalanceMatrix()`:** `MB_SINGLE=OK | META_CAP=OK | NORMAL_L0 3/3 Won | HARD_L0_NAIVE 3/3 Lost | HARD_MID_STRAT 3/3 Won | NM_L0_STRAT 0/3 | NM_MID_STRAT 2/3 | NM_MAX_STRAT 3/3 Won | ENDLESS_MID W16–W17`.
- **`MeasurePerf()`:** `BuyTime=0,000ms, BuyGC=0B, Sim120 avg=0,005ms, p95=0,011ms, SimGC=0,0B/tick, DrawCalls=15`.
- **Gerçek Editor kaydı:** `samples=380`, `version=2` sağlam.

### 4. `GENESIS-Test-06.apk` ve Fiziksel Xiaomi (`2406APNFAG`, Android 16) Testi
- **APK:** `Builds/Android/GENESIS-Test-06.apk` (`38.186.550` bayt, `50,5 sn`, `Build Finished, Result: Success.`, `Diagnostics Data` uyarısı yok).
- **Doğrulama:** `apksigner` **v2 geçerli** (SHA-256 `cdfc5487...55ae1cde5`), `zipalign -c -P 16 4` **exit `0`**, `com.DefaultCompany.GENESIS` `1.0 (1)`, `minSdkVersion='26'`, `targetSdkVersion='36'`, `arm64-v8a` / `libil2cpp.so` (`50.687.792` bayt), adaptif simge `res/Qu.xml`.
- **Cihaz kurulumu ve çalışma:** `adb install -r` **`Success`** (cihaz kaydı korundu: `209 örnek`, `En iyi dalga 8`). PID `15802` açıldı, `FATAL EXCEPTION` / `CRASH`: **0** (`TOTAL PSS: 319.182 KB` ilk açılış, `408.477 KB` aktif dönüş). `logcat`'te bilinen zararsız `Bloom` shader strip bilgisi ve Play Asset Delivery yokluğu (`AssetPackManager`) mesajı mevcut.
- **Gerçek cihaz ekran görüntüleri (`Captures/`):**
  - `Device_Test06_MainMenu.png`: dengeli konsol, `Biyom seç` içeride, kenardan kenara kesintisiz arka plan.
  - `Device_Test06_Biomes.png`: koyu dikdörtgen çerçeve yok, 3 eşit kart, düzenli boşluk, `Geri` güvenli alanda.
  - `Device_Test06_Launcher.png`: yumuşak turkuaz adaptif simge, kırpılma ve siyah zemin yok.
- **Sınır:** Xiaomi HyperOS güvenlik politikası `adb shell input tap/keyevent` (`INJECT_EVENTS`) çağrılarını engellediği için diğer alt ekranların (`Evrim`, `Ayarlar`, `Koleksiyon`, `Başarımlar`, `Ansiklopedi`, `Savaş`, `Duraklatma`, `Adaptasyon`, `Zafer/Yenilgi`) gerçek cihaz görüntüleri otomasyonla alınamadı; bu ekranlar 160 kontrollü Play Mode denetiminde doğrulandı.

## Xiaomi oranında üç menünün yerleşimi
- Ayarlar kartları genişletildi, satır içi ikon, başlık, açıklama ve durum etiketleri dengelendi. Geri düğmesi ayar grubuna yaklaştırıldı.
- Biyoarşiv kartları eşit aralıklarla genişletildi. Biyom kartları ve zorluk şeridi aynı genişliğe getirildi, açıklamalara daha fazla yer ayrıldı. Konum ve yazı değerleri mevcut düzenlenebilir prefablar üzerinden uygulanıyor.
- Unity Play Mode’da 1220×2712 ve asimetrik Safe Area ile yalnızca bu üç ekranın TR/EN görünümleri doğrulandı. Kart ölçüleri, Safe Area sınırları, ilgili etiketler ve oyuncu kaydının değişmediği kontrol edildi. Altı görünüm geçti. Console sorgusunda hata veya uyarı yoktu.

## Android son mobil yerleşim ve Test-08
- Savaş HUD’u uzun ekranlarda güvenli alanın üst ve alt kenarlarına yaklaşarak görünür savaş alanını genişletiyor. Dünya ölçeği, rota ve menzil değerleri aynı. Dokunma sınırları HUD konumlarını izliyor.
- Ana menüde logo ve çekirdeğin uzun ekran yerleşimi, duraklatma düğmeleri ve Ayarlar ile Biyomlar prefablarının kart boşlukları düzenlendi. Adaptive Icon arka planı siyah. Altın çekirdek ön planı mevcut görseli kullanıyor.
- Başarım ödülü sonrası liste yeniden oluşturulurken kaydırma konumu korunuyor. 1080×1920 ve Xiaomi 1220×2712 ölçülerinde üç biyom HUD’u, ilgili menüler, TR/EN, dokunmatik koordinat dönüşümü ve çift ödül engeli Play Mode’da geçti.
- Builds/Android/GENESIS-Test-08.apk (38.082.158 bayt) tek çevrim dışı derlemede 0 hata ve 0 uyarıyla oluşturuldu. İmza ve 16 KB hizalama geçti. ADB ile mevcut Xiaomi 14T kurulumuna veriyi koruyan güncelleme yapıldı ve oyun ön planda doğrulandı.

## Son okunabilirlik düzenlemeleri ve Test-09
- Dekoratif başlık çizgileri kaldırıldı. Biyoarşiv alt metni kaldırıldı ve Melezler bölümü sadeleştirildi. 12 canlıya sade TR/EN açıklamalar, oluşturma bilgisi ve daha büyük detay öğeleri eklendi. Eski detay eşlemesinin dördüncü canlıda verdiği dizi hatası düzeltildi.
- Çekirdek gelişimi kartları ve dinamik örnek/seviye bilgisi büyütüldü. Başarımlar başlığı, altı ansiklopedi kategorisi, Ayarlar ve Biyomlar okunabilirlik için düzenlendi. Biyom numaraları ve rozetler görünümden kaldırıldı.
- Üç savaş ekranında HUD ile harita aralığı ayarlandı. Biyo-enerji ve dört düzenlenebilir yetenek etiketi büyütüldü. Rota, menzil, maliyet ve dünya-dokunma dönüşümü korundu.
- Unity Play Mode’da 9:16 ve Xiaomi 1220×2712 oranlarında TR/EN, 12 detay, altı ansiklopedi kategorisi, üç savaş HUD’u, çift ödül engeli ve başarım kaydırma konumu doğrulandı. 15 ekranın 416 bağı geçti. Oyuncu kaydı değişmedi.
- Builds/Android/GENESIS-Test-09.apk (38.082.446 bayt) tek çevrim dışı derlemede 0 hata ve 0 uyarıyla hazırlandı.

## Biyomlar ve Biyoansiklopedi mobil yerleşimi
- Biyom başlığı ve açıklaması yukarı alınıp büyütüldü. Zorluk seçicisinin ve kart düğmelerinin dokunma alanı genişletildi. Tehdit açıklamalarındaki parantezli yüzdeler doğal TR/EN ifadelerle değiştirildi.
- Biyoansiklopedi başlığı korunarak altı kategori düğmesi ve bilgi kartlarının yazıları büyütüldü. Yerleşimler mevcut prefablar üzerinden düzenlenebilir.
- Play Mode’da iki ekranın 9:16 ve Xiaomi 1220×2712 oranlarında TR/EN sekiz görünümü doğrulandı. Altı kategori düğmesi çalıştı ve sekmeler kaydırma alanına taşmadı.

## GENESIS açılış ekranı ve Test-10
- Unity açılış ekranı ve logosu kapatıldı. Mevcut GENESIS logosu ve altın çekirdek siyah zemin üzerinde, Safe Area merkezinde iki saniye gösteriliyor. Ardından ana menü açılıyor.
- Unity Play Mode testinde arka plan, mevcut görseller, zamanlayıcı, ana menüye geçiş ve oyuncu kaydının korunması doğrulandı.
- Builds/Android/GENESIS-Test-10.apk (38.003.680 bayt) çevrim dışı derlendi. Derleme 0 hata ve 0 uyarıyla bitti. APK imzası doğrulandı ve Xiaomi 14T üzerinde mevcut kurulumun üstüne ADB ile yüklendi.

## Savaşta kart yerleştirme ipucu
- Genel sürükleme/dokunma yazısı üç savaş prefabından ve TR/EN çalışma zamanı metinlerinden kaldırıldı. Eğitimde kart seçme ve seçilen kartı boş yuvaya yerleştirme adımları korunuyor.
- Unity Play Mode’da üç biyom ve iki dilde kart düğmesi, yuva ekran koordinatları ve yerleştirme çağrısı doğrulandı. Altı senaryoda canlı yerleşti ve DNA düşüldü. Yapay fare olayıyla uçtan uca giriş doğrulanamadı.

## Nihai Portföy Sürümü, Lisans/Hijyen Denetimi ve `GENESIS-v1.0.apk` (`main` dalı, `e4c0ea2` üzeri)
Özellik geliştirme tamamlandı; yeni özellik eklenmeden, oyun tasarımı, paket kimliği (`com.DefaultCompany.GENESIS`) ve imzalama ayarları korunarak portföy sürümü denetimi ve tekil APK derlemesi tamamlandı *(telefona yüklenmedi, internet ve GitHub push/pull/fetch yapılmadı)*.

### 1. Git ve Depo Hijyeni Denetimi
- **Aktif commit:** `e4c0ea2` (`fix(ui): remove the idle battle placement prompt`) — `d8dfa36` (`GENESIS-Test-10.apk`) commit'inin 1 adım ilerisi. `GenesisPagePresentation.cs` yalnızca LF/CRLF durum farkı gösteriyor (blob SHA `3086e26bcca0ff43c2dd71715bd31de8a5ae77b4` HEAD ile birebir aynı).
- **Gizli anahtar / kimlik bilgisi taraması:** İzlenen metin dosyalarında **0 eşleşme** (yalnız Unity `com.unity.learn.iet-framework/Settings.json` içinde 2 adet yanlış pozitif `PublicKeyToken`).
- **`.gitignore`:** `Library/`, `Temp/`, `Obj/`, `Builds/`, `Logs/`, `UserSettings/`, `Backups/`, `Captures/`, `GENESIS_Visuals/`, `.utmp/`, `*.apk`, `*.aab`, `*.keystore`, `*.jks`, `*.zip` dışlanıyor. İzlenen `.apk`, `.aab`, `.keystore`, `.jks`, `.zip`, `.log`, `.csproj` veya `.sln` dosyası yok.
- **Büyük dosyalar (`> 2 MB`):** `676` izlenen dosya (`138,33 MB`, `.git` = `131,38 MB`). `12` dosya `> 2 MB` (`GalleryOnly/Biomes/BG_*.png` ~`27,92 MB`, `Runtime/Biomes/BG_*.png` ~`12,74 MB`, `Lit2DSceneTemplate.scenetemplate` `3,76 MB`, `Resources/Genesis/Nucleus.png` `2,40 MB`, `ArtSources/Cells.png` `2,17 MB`). Yerel `Builds/Android/` altında eski `GENESIS-Test*.apk` ve `*_BackUpThisFolder_ButDontShipItWithYourGame` klasörleri var (gitignored).

### 2. Lisans Denetimi
- **Kök `LICENSE` dosyası:** **Yok** (yayın öncesi proje sahibi tarafından seçilip eklenmeli).
- **Unity paketleri (`com.unity.*`):** `Library/PackageCache` içindeki resmi paketler **Unity Companion License** kapsamında.
- **Üçüncü parti editör paketi (`com.coplaydev.unity-mcp` `10.3.0`, git `#main`):** Yalnız Editor aracıdır, APK'ya girmez. Alt klasör önbelleğinde gömülü `LICENSE` dosyası yok (`package.json` `https://github.com/CoplayDev/unity-mcp/blob/main/LICENSE` adresini gösteriyor; çevrim dışı doğrulanamadı).
- **Görsel ve ses varlıkları:** `Assets/Genesis/Art/` görselleri Gemini ile üretilmiş `GENESIS_Visuals/` (78 dosya, gitignored) kaynağından türetildi (yapay zekâ üretimi görsellerde lisans/telif koşulları **belirsiz**; `README.md` içinde açıkça belirtildi). `ArtSources/` ve `Resources/Genesis/` dosyaları için depoda ayrı lisans/kaynak beyanı yok (**belirsiz**). Prosedürel UI ikonları, adaptif simge arka planı ve sesler yerelde üretildi; yazı tipi Unity yerleşik `LegacyRuntime.ttf`.

### 3. `GENESIS-v1.0.apk` Derleme ve Doğrulama
- **Çıktı:** `Builds/Android/GENESIS-v1.0.apk` (`38.003.948` bayt / ~`36,24 MB`; `GENESIS-Test-10.apk` `38.003.680` bayta göre `+268` bayt).
- **Derleme:** `Build Finished, Result: Success.` (`39,9 sn`, **0 hata, 0 uyarı**, `Diagnostics Data` uyarısı yok). `Android`, `ARM64`, `IL2CPP`, `Development Build` kapalı, `Debug Symbols: Disabled`, `UnityConnectSettings` / `submitAnalytics` kapalı.
- **İmza ve hizalama:** `apksigner` **v2 geçerli** (`Android Debug`, SHA-256 `cdfc5487...55ae1cde5`), `zipalign -c -P 16 4` **exit `0`**, `com.DefaultCompany.GENESIS` `1.0 (1)`, `minSdkVersion='26'`, `targetSdkVersion='36'`, tek ABI `arm64-v8a` (`libil2cpp.so` `50.748.064` bayt), adaptif simge `res/Qu.xml`.
- **Cihaz yüklemesi:** İstenildiği gibi **telefona yüklenmedi**. Derleme sonrası oluşan geçici `UniversalRP.asset`, `UniversalRenderPipelineGlobalSettings.asset` ve `ProjectSettings.asset` farkları geri alındı.

### 4. Proje Temizliği ve VS Code Yerel Düzeni
- **Kaldırılan eski/geçici çıktılar (17 öğe, `2.679.219.197` bayt / `2.555,1 MB` / `~2,50 GB` kazanıldı):**
  - `Builds/Android/` içindeki 11 eski test APK'sı (`GENESIS-Test.apk`, `GENESIS-Test-02.apk` … `GENESIS-Test-10.apk` ve `GENESIS-Test-04-PreIconCheck.apk`) — toplam `437.250.706` bayt.
  - `Builds/Android/` içindeki 4 eski IL2CPP yedek klasörü (`GENESIS-Test*_BackUpThisFolder_ButDontShipItWithYourGame`) — toplam `2.241.289.220` bayt.
  - Kökteki geçici artıklar: `PlayPreview.png` (`679.233` bayt) ve `build/` (`38` bayt, yalnız `unity---stop-build.log`) — toplam `679.271` bayt.
- **Korunanlar:** `Builds/Android/GENESIS-v1.0.apk` (`38.003.948` bayt), `Assets/`, `Packages/`, `ProjectSettings/`, `Library/`, `Backups/`, `GENESIS_Visuals/`, `Captures/`, `docs/`, `.git/` ve oyuncu kayıtları (`samples=380`, `version=2`).
- **VS Code düzeni:** `.gitignore` dosyasına `.vscode/` eklendi. Yerel `.vscode/settings.json` içinde `files.exclude` ile yok sayılan geçici klasörler ve otomatik üretilen `.meta`/`.csproj`/`.sln`/`.slnx` dosyaları gizlendi (`git check-ignore` ile doğrulandı; Git'e eklenmedi).

## Nihai GitHub Portföy Sürümü (`v1.0`, `b154bd4` üzeri)
- **MIT Lisansı (`LICENSE`):** `Copyright (c) 2026 Hüseyin Arif Karaca` başlığıyla yalnız özgün oyun kaynak kodları (`Assets/Genesis/Scripts/`) için eklendi. Görseller, yapay zekâ üretimi varlıklar, Aşama 1/2 çizimleri ve üçüncü parti / Unity paketleri otomatik olarak MIT kapsamına alınmadı; `README.md` içinde açıkça ayrıştırıldı.
- **GitHub yayını ve sürüm etiketi:** Mevcut gizli (Private) `origin` (`https://github.com/huseyinakaraca/GENESIS.git`) üzerine `main` dalı ve açıklamalı `v1.0` etiketi gönderilecek (`Builds/Android/GENESIS-v1.0.apk` Git geçmişine eklenmez; `gh` CLI kurulu olmadığından Release eki web arayüzünden yüklenebilir).
