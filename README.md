# Cozy Vet Clinic: Tiny Paws

Unity ile yapılmış 2D, yatay (16:9) bir mobil veteriner kliniği oyunu. Sahipler hayvanlarıyla kliniğe gelir, oyuncu doğru aracı seçip mini oyunlarla tedavi eder, gün sonunda kazandığı patilerle kliniği düzenler.

![Bekleme salonu](Gorseller/bekleme.jpg)

## Nasıl açılır?
1. Depoyu indir (**Code > Download ZIP**) ya da klonla.
2. Unity Hub'da **Add > Add project from disk** ile klasörü seç. Unity sürümü: **6000.6.7f1**.
3. `Assets/CozyVet/Scenes/Clinic.unity` sahnesini aç.
4. Game penceresini **16:9** yap ve **Play**'e bas.

İlk açılışta Unity dosyaları içe aktardığı için biraz beklemek gerekir.

## 2D AI Navigation
Projede resmi **AI Navigation 2.0.16** paketi 2D düzlemde kullanılır.

- Sahip, NavMesh üzerinde koltuğa, muayene odasına, kasaya ve çıkışa yürür. Hayvanı onu takip eder.
- Klinik eşyaları engeldir, karakterler çevrelerinden dolaşır.
- **Dinamik NavMesh:** Gün sonunda yatak ya da koltuğun stili değişince yürüme alanı oyun sırasında yeniden hesaplanır.

Oyunda **Ayarlar (dişli) > AI rotalarını göster** ile yürüme alanı ve rotalar görülebilir:

![AI rotaları](Gorseller/ai_rota.jpg)

*Mavi: yürünebilir alan, sarı: sahibin rotası, pembe: hayvanın rotası. Görüntü otomatik testten alındı: ortadaki ek koltuk, sonradan konan bir engelin yürüme alanını değiştirdiğini gösterir, oyunun normal akışında yoktur.*

## Oyundan görüntüler
| Muayene | Tüy tarama |
|---|---|
| ![Muayene](Gorseller/muayene.jpg) | ![Tüy tarama](Gorseller/tarama.jpg) |

| Klinik düzenleme | Tedavi Rehberi |
|---|---|
| ![Klinik düzenleme](Gorseller/duzenleme.jpg) | ![Tedavi Rehberi](Gorseller/rehber.jpg) |

## Klasörler
| Klasör | İçerik |
|---|---|
| `Assets/CozyVet/Scenes` | Oyun sahnesi |
| `Assets/CozyVet/Scripts` | Oyun kodları |
| `Assets/CozyVet/Data` | Karakter, araç ve hastalık verileri |
| `Assets/CozyVet/Tests` | Otomatik oyun testleri (Test Runner > PlayMode) |

Kodların, navigasyonun ve mini oyunların ayrıntılı açıklaması: [Assets/CozyVet/README.md](Assets/CozyVet/README.md)
