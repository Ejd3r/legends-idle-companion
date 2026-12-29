# Legends Idle Companion

**Legends Idle için resmî olmayan, Türkçe ve Portekizce (PT-BR) Windows yardımcı uygulaması.**

Sürüm: **v1.8** · Windows 10/11 x64 · Ücretsiz · Oyunun geliştiricileriyle bağlantısı yoktur.

![Benim build'im](Ekranlar/1-benim-buildim.png)

## Ne yapar?

- **Build danışmanı:** 7 eşyanı değerlendirir, güçlü ve zayıf yönleri yazar, "X yerine Y" önerir ve nedenini açıklar.
- **İkonlu yetenek ağacı:** Hangi düğüme, hangi sırayla, kaç puan verileceğini gösterir. 19 şampiyon.
- **İlk 15:** En güçlü 15 oyuncunun eşyaları, ortak dizilimleri ve tahmini yetenek yolları.
- **Ne değişti:** İki gün arasında kim neyi bırakıp neye geçti?
- **Build paylaşma:** Kısa bir kod ya da resim. İçinde oyuncu adı olmaz.
- **Bilgi bankası, wiki setleri ve eşya kıyası.** Kaynak: [resmî wiki](https://wiki.legendsidle.lol/).

Bütün build ve yetenek sonuçları **öneridir**, oyunda ölçülmedi. Uygulama hasar yüzdesi söylemez.

## Nasıl açılır?

1. Yeşil **Code** düğmesine, sonra **Download ZIP**'e bas.
2. Zip'i bir klasöre çıkar. Zip'in içinden çalıştırma.
3. `Legends Idle Companion v1.8.exe` dosyasını aç. `Site` klasörü yanında kalsın.

Program imzasız olduğu için Windows uyarı gösterebilir. Ayrıntılı kılavuz: [Başlarken.txt](Başlarken.txt)

## İki sürüm var

| Sürüm | İlk 15 nasıl okunur? |
|---|---|
| `Legends Idle Companion v1.8.exe` | **Elle takip** ya da **otomatik tarama** |
| `Arkadas-Surumu\Legends Idle Companion v1.8.exe` | Yalnız elle. Tarama kodu içinde yoktur |

> **Dikkat:** Otomatik tarama oyunda kendisi tıklar ve oyunun geliştiricileri buna henüz onay vermedi. Onay gelene kadar **Elle takip**'i kullan.

## Oyunda ne zaman tıklar?

Kendiliğinden hiçbir zaman. Yalnız şu iki durumda, sen başlatınca:

1. **İlk 15'i tara** (yalnız ana sürümde): Sıralama ekranında gezer.
2. **Destek ol > Kodu benim için gir** (iki sürümde de): Önce hangi düğmelere basacağını yazar ve onayını ister. Onaylarsan Ayarlar > Hesap > Arkadaşlarını davet et yolundan davet kodunu yazar ve bir kez **Kullan**'a basar. Hesap silme, sıfırlama ve çıkış düğmelerine basması kodda yasaktır. Hesap bilgisi almaz.

Davet kodu zorunlu değildir. Kodu kullanırsan uygulamayı yapan da oyunda ödül kazanır, kartta açıkça yazar. Kodu elle girmek için adım adım rehber de var.

## Ekranlar

| Yetenek ağacı | Ne değişti |
|---|---|
| ![Yetenek ağacı](Ekranlar/2-yetenek-agaci.png) | ![Ne değişti](Ekranlar/4-ne-degisti.png) |

| Build resmi | Português |
|---|---|
| ![Build resmi](Ekranlar/3-build-karti.png) | ![Português](Ekranlar/5-portugues-arvore.png) |

Resimlerdeki oyuncular örnektir, gerçek değildir.

## Kayıtların nerede?

Kayıtlar yalnız kendi bilgisayarında durur: `%LOCALAPPDATA%\LegendsIdleCompanion`. Uygulama onları hiçbir yere göndermez. İnternete yalnız resmî wiki setlerini yenilemek için bağlanır.

`Site\yerel` klasörü oyuncu adları içerir. Bu yüzden depoya eklenmez.

## Klasörler

| Klasör | İçinde ne var? |
|---|---|
| `Kaynak` | C# / WPF kaynak kodu, testler ve veri betikleri |
| `Veri` | Wikiden alınan yapılandırılmış veri, kaynak adresleri ve [eksik bilgiler](Veri/EKSİKLER.md) |
| `Site` | "Siteyi aç" düğmesinin kullandığı yerel site |
| `Arkadas-Surumu` | İlk 15'i taramayan sürüm |

Sürüm geçmişi: [Değişiklikler.txt](Değişiklikler.txt)

## Derleme

Ek kurulum gerekmez, Windows'taki .NET Framework 4 derleyicisi yeter:

```powershell
.\Kaynak\Derle.ps1 -OutputFile "$PWD\Deneme.exe"
```

Tarama kodu olmayan sürüm için `-Arkadas` ekle. Testlerin nasıl çalıştırılacağı [Başlarken.txt](Başlarken.txt) dosyasının sonunda yazıyor.

`WikiVeri.py` önceden indirilmiş wiki sayfalarını okur. O sayfalar depoda yoktur, sonuçları `Veri` klasöründedir.

## Haklar

Oyunun adı, eşya simgeleri ve wiki metinleri kendi sahiplerine aittir.
