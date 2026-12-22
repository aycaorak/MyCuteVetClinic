# Cozy Vet Clinic: Tiny Paws

2D mobil (yatay, 16:9) veteriner kliniği oyunu. **Unity 6000.6.7f1**, URP 2D, resmi **AI Navigation 2.0.16** paketi.

## Çalıştırma
1. MyCuteVet projesini Unity'de aç. Oyunun bütün dosyaları `Assets/CozyVet` klasöründedir.
2. `Assets/CozyVet/Scenes/Clinic.unity` sahnesini aç, Game penceresini **16:9** yap, Play.

## 2D AI Navigation nerede?
| Konu | Dosya |
|---|---|
| 2D yüzey: `NavMeshSurface` X ekseninde -90° döndürülür, XY düzleminde bake edilir | `ClinicNavigation.cs`, sahnede `NavMesh 2D` |
| 2D ajan: `updateRotation = false`, `updateUpAxis = false` | `AgentBody.cs` |
| Lider ajan (sahip) ve durum makinesi | `PatientAgent.cs` |
| Takipçi ajan (hayvan): ofset + `stoppingDistance` | `PetFollower.cs` |
| Sabit engeller: `BoxCollider` + `NavMeshModifier` (Not Walkable) | sahnede `Engeller` |
| Dinamik bake: gün sonunda yatak ya da koltuğun stili değişince engeli yeni boyutunu alır, `UpdateNavMesh` ile yürüme alanı yenilenir | `RoomManager.UpdateNavigation`, `ClinicNavigation.Rebake` |
| Hayvanın yataklara girip çıkması (NavMesh dışına zıplama) | `PetBed.cs`, `AgentBody.HopAndSit` |
| Ek örnek (oyunda butonu yok, testte çalışır): `NavMeshObstacle` + Carve, `NavMesh.CalculatePath` ile yol kontrolü | `DecorManager.cs` |

**Sunumda göstermek için:** oyunda Ayarlar (dişli) > "AI rotalarını göster". Mavi: yürünebilir NavMesh, sarı: sahibin rotası, pembe: hayvanın rotası.

Durumlar: `Entering > WalkingToSeat > Seated > WalkingToExam > InExam > PayingAtCounter > WaitingForTreat > Exiting`

## Tedavi mini oyunları ve kilitler
Muayenede doğru araç hayvana sürüklenince o tedavinin mini oyunu açılır. Hepsi aynı çerçeveyi (`MiniGameStage`) kullanır: **başla > etkileşim > başarı / hata tepkisi > bitiş**. Hata cezası yoktur.

| Araç | Vaka | Mini oyun adımları | Hayvanlar | Açılış | Fiyat |
|---|---|---|---|---|---|
| Cımbız | Kıymık / Yara | Cımbızı sürükle, 3 kıymığı yakala ve çek > 3 yaraya bant yapıştır | Hepsi | Baştan açık | - |
| Tarak | Tüy Bakımı | Tarağı karışık tüye sürükle, ileri geri tara; 5 parçanın her biri için tekrarla (kalan tüyde parıltı yanar) | Kedi, köpek, tavşan | Baştan açık | - |
| Ateş Ölçer | Soğuk Algınlığı | Ateş ölçeri sürükle > kemik yeşildeyken dokun > şişeye 2 kez dokun (kapak, dökme) > kaşığı ağzına götür | Hepsi | Seviye 2 | 300 |
| Röntgen | Kırık Kanat | Cihazı sürükle > kırığa dokun > alçı tepsisine dokun > toza dokun > kaşığa dokun > kaseyi kanada sürükle | Kuş | Seviye 3 | 600 |

Hayvanlar: kedi ve köpek 1. seviyede, tavşan 2. seviyede, kuş 3. seviyede gelmeye başlar. Her 4 tedavide bir seviye atlanır. Yalnız satın alınmış araçların vakaları gelir.

Tepside **asma kilit** = henüz satın alınmadı (dokununca Tedavi Rehberi açılır; Rehber gün sonunda klinik düzenlenirken de açıktır). **Soluk** = o hayvanda kullanılmıyor.

| Konu | Dosya |
|---|---|
| Ortak çerçeve, yönerge, sahne geçişi | `MiniGames/MiniGameStage.cs` |
| Dokunma ve sürükleme, aletin yerine dönmesi | `MiniGames/TouchItem.cs` |
| Oyunlar | `SplinterGame.cs`, `FeverGame.cs`, `FractureGame.cs`, `CombGame.cs` |
| Seviye, fiyat, ikon | `Data/Arac_*` dosyaları (`ToolData`) |
| Hayvanın açılma seviyesi, patideki yara yerleri | `Data/Karakter_*` dosyaları |

Yeni mini oyun: `MiniGame` sınıfından türet, `Run` içinde adımları sırayla yaz, `MiniGameStage > Games` listesine ekle.

## Gün akışı ve klinik düzenleme
1. Gün boyunca günlük hedef kadar hasta gelir. Son hasta da iyileşince gün **kendiliğinden biter** ve özet penceresi açılır.
2. "KLİNİĞİ DÜZENLE" ile düzenleme ekranına geçilir. Bir eşyaya dokununca çevresi parlar ve yanında mini menü açılır.
3. Alınmamış bir karta ilk dokunuş stili sahnede **dener**, ikinci dokunuş **satın alır**. Kapatılırsa deneme geri döner. Alınan stiller arasında geçiş ücretsizdir.
4. Oyuncu hazır olunca **GÜNÜ BAŞLAT** butonuyla ertesi güne geçer.

Her eşya ayrı değişir, stiller karıştırılabilir. Sade stiller baştan açıktır.

| Eşya | Modern | Süslü |
|---|---|---|
| Bilgisayar | 600 | 950 |
| Resepsiyon masası | 800 | 1150 |
| Tekli koltuklar (2 ayrı eşya) | 450 | 750 |
| Kanepe | 750 | 1050 |
| Kedi evi ve hayvan yatakları (3 ayrı eşya) | 180 | 280 |
| Kedi oyun ağacı | 300 | 550 |
| Su sebili | 250 | 420 |
| Duvar boyası | 450 | 700 |
| Zemin kaplaması | 600 | 850 |

Kod: `RoomManager.cs` (seçim, satın alma, parıltı), `RoomPopup.cs` ve `RoomCard.cs` (mini menü). Fiyatlar ve görseller sahnede `RoomManager > Slots` listesinde. Görseller `Art/Room` klasöründe, sahnedeki yerleri `yerler.txt` dosyasında (1600x900 piksel).

## Kod yazmadan içerik eklemek
Project penceresinde sağ tık > Create > Cozy Vet:
- **Hastalık**: ipucu, doğru araç ve hangi hayvanlarda görüldüğü. Sonra `ClinicManager > Cases` listesine ekle.
- **Karakter**: önden / yürüme / oturma / büyük görseller. Sonra `Owners` ya da `Pets` listesine ekle.

Ödüller, günlük hedef ve hasta gelme aralığı `ClinicManager` üzerindeki "Denge" bölümünde.

## Testler
Window > General > Test Runner > PlayMode > Run All. Oyunu otomatik oynar.

## Dikkat
`Cozy Vet > Sahneyi Sıfırdan Kur` menüsü sahneyi yeniden oluşturur; sahnede elle yapılan değişiklikleri siler.
