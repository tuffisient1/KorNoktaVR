# Kör Nokta VR

Kamyon şoförü ile bisikletlinin birbirinin kör noktalarını deneyimlediği VR trafik eğitimi.
Unity 6000.3.28f1 (6.3 LTS), URP, OpenXR, XR Interaction Toolkit 3.3.2.
Ana sahne: `Assets/Scenes/KorNokta_AnaSahne.unity`

## Sürüş mekanikleri ve VR kontrolleri

**Ortam.** Sahne bir T kavşak olarak kuruldu: her yönde bir şerit ve yanında park şeridi olan ana yol, yan yol, kaldırımlar, park halindeki araçlar, yaya geçitleri, trafik ışıkları, binalar ve ağaçlar.

**Araç hareketi.** Kamyon (en fazla 50 km/s) ve bisiklet (en fazla 25 km/s) kinematik bisiklet modeliyle hareket eder. Gaz, fren, direksiyon, geri vites ve sinyal vardır. Araçlar binalara, park halindeki araçlara ve birbirine çarpınca durur.

**VR etkileşimi.** Direksiyon ve gidon kontrolcüyle tutulup çevrilir. Tutuşta ve çarpışmada titreşim, hızlanırken ve dönerken kenar karartma vardır. Rol seçilince kullanıcı koltuğa ya da bisiklet selesine hizalanır.

**Senaryo.** Kullanıcı kamyon şoförü ya da bisikletli olur, diğer araç rotasında otomatik gider. Kamyon kavşakta sağa dönerken bisikletli sağ kenardan düz devam eder.

| Kontrol | İş |
|---|---|
| Grip | Direksiyonu dış çemberinden, gidonu uçlarından tut (tek ya da iki el) |
| Sağ tetik | Gaz (bisiklette pedal) |
| Sol tetik | Fren, durunca basılı tutulursa geri vites |
| Sol analog çubuk sola / sağa | Sol / sağ sinyal |
| Sol menü tuşu | Kafayı koltuğa hizala |
| Sol Y | Duraklat / menü |

## Gözlüksüz test

| Tuş | İş |
|---|---|
| W / S | Gaz / fren |
| A / D | Direksiyon / gidon |
| Q / E | Sol / sağ sinyal |
| R | Senaryoyu başa al |
| Esc | Duraklat / menü |
| Fareyle sürükle | Etrafa bak |

## Sahnede

| Nesne | Açıklama |
|---|---|
| `Kamyon_Sistemi` | Kamyon ve kabini |
| `Bisikletli` | Bisiklet |
| `Surus_Yoneticisi` | Rol seçimi ve başa alma |
| `Rotalar` | Otomatik giden aracın rotası |
| `Ortam` | Yollar, binalar, park halindeki araçlar vb. |

Sürüş kodu `Assets/Scripts/Surus/`, sahneyi kuran araçlar `Assets/Editor/` altında ve Unity'de **KorNokta** menüsünden çalışır.
