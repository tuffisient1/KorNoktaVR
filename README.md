# Kör Nokta VR

Kamyon şoförü ile bisikletlinin birbirinin kör noktalarını deneyimlediği VR trafik eğitimi.
Unity **6000.3.28f1 (Unity 6.3 LTS)**, URP, OpenXR, XR Interaction Toolkit 3.3.2.

Ana sahne: `Assets/Scenes/KorNokta_AnaSahne.unity`

---

## Çalışma düzeni (herkes)

1. Unity'yi açmadan önce GitHub Desktop'ta **Fetch origin → Pull origin**.
2. İş bitince **Commit → Push origin**.
3. **Aynı anda iki kişi ana sahneyi değiştirmesin.** Sahne dosyası birleştirilemez, birinin emeği gider.
   Kendi işinizi önce kendi test sahnenizde (ör. `Assets/Scenes/Test_Ogrenci3.unity`) ya da prefab'ta yapın,
   ana sahneye eklemeden önce grupta haber verin.
4. Herkes aynı Unity sürümünü kullansın (6000.3.28f1).

> GitHub Desktop bazen değişiklikleri göstermez ("No local changes"). **Fetch origin**'e basmak ya da uygulamayı kapatıp açmak düzeltiyor.

---

## Gözlüksüz test (klavye ve fare)

Play'e basınca sol üstte tuş rehberi çıkar (H ile gizlenir).

| Tuş | İş |
|---|---|
| W / ↑ | gaz (bisiklette pedal) |
| S / ↓ / Boşluk | fren — durmuşken basılı tutunca geri vites |
| A / D | direksiyon / gidon |
| Q / E | sol / sağ sinyal (kamyon) |
| Tab | rol değiştir (kamyon ↔ bisiklet) |
| R | senaryoyu başa al |
| F3 | kafayı koltuğa hizala |
| Fareyle sürükle | etrafa bak · orta tık: öne bak |

XR Device Simulator ile test: menüden **KorNokta → Test - XR Device Simulator ekle-kaldir**.
Simülatör açıkken Tab/R'yi simülatör kullanır; o zaman **F1** rol değiştir, **F2** başa al, **F4** direksiyon testi.
**GitHub'a göndermeden önce simülatörü aynı menüyle kaldırın.**

## VR kontrolleri

| Kontrol | İş |
|---|---|
| Grip | direksiyonu / gidonu tut (yakından elle ya da ışınla uzaktan) |
| Sağ tetik | gaz (bisiklette pedal) |
| Sol tetik | fren — durmuşken basılı tutunca geri vites |
| Sol analog çubuk sola / sağa | sol / sağ sinyal (aynı yöne tekrar: kapat) |
| Sol menü tuşu | kafayı koltuğa hizala |

---

## KorNokta menüsü (sahneyi kuran araçlar)

| Menü | Ne yapar |
|---|---|
| 2 - T kavsak ortamini kur | Yolları, kaldırımları, binaları, ağaçları, park halindeki araçları, lambaları, trafik ışıklarını **sıfırdan** kurar |
| 4 - Surus sistemini kur | XR Rig, kamyon kabini, direksiyon, gidon, sinyal, rotalar ve rol yöneticisini **sıfırdan** kurar |
| 5 - Goruntu kalitesini iyilestir | MSAA 4x, doku filtreleri |
| Gorunum - ... / Teshis - ... | Sahne kamerasını hazır açılara alır |

> ⚠️ **Menü 2 `Ortam` nesnesini, menü 4 `Kabin_Ic`, `Gidon_Tutma`, `Rotalar` ve XR Rig'i silip yeniden kurar.**
> Bunların içinde elle yaptığınız değişiklikler kaybolur. Kendi nesnelerinizi bunların **dışına** koyun
> ya da değişikliği kurulum koduna (`Assets/Editor/`) ekleyin.

Yol ölçüleri (`KorNoktaSahneKurucu.cs` başında): kaldırım 3 m | park 3.3 m | şerit 5 m | şerit 5 m | park 3.3 m | kaldırım 3 m.
Paket araçları gerçeğin ~1.4 katı olduğu için ölçüler de o oranda.

---

## Sahnede ne nerede

| Nesne | Açıklama |
|---|---|
| `Kamyon_Sistemi` | Kamyon (kökte sürüş bileşenleri) |
| `Kamyon_Sistemi/Kabin_Ic/Sofor_Koltugu` | Kamyon rolünde XR Rig buraya takılır |
| `Kamyon_Sistemi/Sag_Ayna`, `Sol_Ayna` | **Ayna yer tutucuları — Öğrenci 3** (Render Texture) |
| `Kamyon_Sistemi/Sag_KorNokta_Hacmi` | **Kör nokta hacmi — Öğrenci 2** (trigger, gövde sayılmaz) |
| `Bisikletli` | Bisiklet (kökte sürüş bileşenleri), `Bisikletci_Yeri` = XR Rig noktası |
| `Surus_Yoneticisi` | `RolYoneticisi` — rol seçimi, başa alma |
| `Rotalar` | Otomatik giden aracın rota noktaları (`Kamyon_Rota`, `Bisiklet_Rota`) |
| `Ortam` | Yollar, binalar, ağaçlar, park halindeki araçlar, lambalar, trafik ışıkları |

Senaryo: kamyon ana yolda doğuya gider, kavşakta sağa (güneye) dönüp yan yola girer.
Bisikletli ana yolun sağ kenarından, park halindeki araçların yanından düz devam eder → klasik sağa dönüş kazası.
Kullanıcının sürmediği araç, kullanıcı hareket edince rotasında kendiliğinden yola çıkar;
otomatik kamyon dönmeden önce sinyal verir.

---

## Kod arayüzü (ekibin kullanacağı kısımlar)

Kodlar: `Assets/Scripts/Surus/` · namespace `KorNokta.Surus`

### Rol seçimi — menü (Öğrenci 4)

```csharp
using KorNokta.Surus;

RolYoneticisi.Ornek.RolSec(Rol.KamyonSoforu);   // ya da Rol.Bisikletli
RolYoneticisi.Ornek.Sifirla();                   // iki aracı da başa al
RolYoneticisi.Ornek.KoltugaHizala();             // kafayı koltuğa hizala

Rol aktif = RolYoneticisi.Ornek.AktifRol;
AracHareketi oyuncu = RolYoneticisi.Ornek.OyuncuAraci;
AracHareketi diger  = RolYoneticisi.Ornek.DigerArac;

RolYoneticisi.Ornek.RolDegisti += rol => { /* ... */ };
RolYoneticisi.Ornek.SenaryoSifirlandi += () => { /* ... */ };
```

Menü açıkken klavye test tuşlarını kapatmak için: `RolYoneticisi.Ornek.testTuslari = false;`

### Araç verisi — puanlama (Öğrenci 4), replay (Öğrenci 3)

`AracHareketi` (kamyonda `KamyonHareketi`, bisiklette `BisikletHareketi`):

| Özellik | Anlamı |
|---|---|
| `Hiz` / `HizKmh` | hız (geri giderken eksi) |
| `DireksiyonDegeri` | -1 (sol) … +1 (sağ) |
| `TekerAcisi` | ön tekerlek açısı (derece) |
| `GazDegeri`, `FrenDegeri` | 0 … 1 |
| `KatEdilenYol` | metre |
| `Duruyor`, `GeriGidiyor` | bool |

Olaylar:

```csharp
arac.EngeleCarpti += (collider, hiz) => { };     // bina, ağaç, direk, park halindeki araç
arac.AracaCarpti  += (digerArac, hiz) => { };    // kamyon ↔ bisiklet
AracHareketi.HerhangiBirAracCarpismasi += (carpan, carpilan, hiz) => { };   // tek yerden dinlemek için
```

Kamyon ve bisiklet birbirinin içinden geçmez: çarpınca ikisi de durur ve yukarıdaki olay **bir kez** tetiklenir
(1 sn içinde tekrar etmez). Replay'i bu olaya bağlayabilirsiniz.

### Sinyal — puanlama

`Kamyon_Sistemi` üzerindeki `SinyalSistemi`:

```csharp
var sinyal = kamyon.GetComponent<SinyalSistemi>();
SinyalYonu yon = sinyal.AktifYon;          // Yok / Sol / Sag
float ne_zaman = sinyal.SonAcilmaZamani;   // Time.time; dönüşten kaç sn önce verildiğini ölçmek için
sinyal.YonDegisti += y => { };
```

Sinyal, dönüş bitip direksiyon düzelince kendiliğinden kapanır.

### Otomatik sürüş — senaryo

`OtomatikSurus` (her araçta): `Baslat()`, `Durdur()`, `Sifirla()`, `hedefHizKmh`, `virajHizKmh`, `rota`.
Rota, `Rotalar` altındaki nesnenin çocuklarıdır (sırayla). Kavşakta buluşma zamanlaması için hız ve rota buradan ayarlanır.

---

## Dosyalar

| Klasör | İçerik |
|---|---|
| `Assets/Scripts/Surus/` | Sürüş, girdi (klavye / VR / otomatik), direksiyon, sinyal, rol yöneticisi, kenar karartma, titreşim |
| `Assets/Editor/` | KorNokta menüsü (sahne kurulum araçları) |
| `Assets/SimplePoly City - Low Poly Assets/`, `Assets/Models/Bicycle Models/` | Asset Store paketleri (ücretsiz). **Depo gizli kalmalı.** |
| `Assets/Samples/XR Interaction Toolkit/` | XRI Starter Assets ve XR Device Simulator |
