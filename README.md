# Legends Idle Companion

**Legends Idle için resmî olmayan, Türkçe ve Portekizce (PT-BR) Windows yardımcı uygulaması.**

Sürüm: **v1.7.3** · Windows 10/11 x64 · Oyunun geliştiricileriyle bağlantısı yoktur.

![Benim build'im](Ekranlar/1-benim-buildim.png)

## Ne yapar?

- **Build danışmanı:** 7 eşyanı değerlendirir, güçlü ve zayıf yönleri yazar, "X yerine Y" önerir ve nedenini açıklar.
- **Top 15 analizi:** En güçlü 15 oyuncunun ortak build türlerini gösterir.
- **Yetenek ağacı:** Hangi düğüme, hangi sırayla, kaç puan verileceğini nedeniyle yazar.
- **Bilgi bankası:** 19 şampiyon, 988 yetenek düğümü ve 258 takılabilen eşya. Kaynak: [resmî wiki](https://wiki.legendsidle.lol/).
- **Diğer ekranlar:** Gelişim kaydı, wiki setleri, build planı, farm kıyası ve eşya kıyası.

Bütün build ve yetenek sonuçları **öneridir**, oyunda ölçülmedi. Uygulama hasar yüzdesi söylemez.

## Nasıl açılır?

1. Yeşil **Code** düğmesine, sonra **Download ZIP**'e bas.
2. Zip'i bir klasöre çıkar. Zip'in içinden çalıştırma.
3. `Legends Idle Companion v1.7.3.exe` dosyasını aç. `Site` klasörü yanında kalsın.

Program imzasız olduğu için Windows uyarı gösterebilir. Ayrıntılı kılavuz: [Başlarken.txt](Başlarken.txt)

## İki sürüm var

| Sürüm | İlk 15 nasıl okunur? |
|---|---|
| `Legends Idle Companion v1.7.3.exe` | **Elle takip** ya da **otomatik tarama** |
| `Arkadas-Surumu\Legends Idle Companion v1.7.3.exe` | Yalnız elle. Oyunda tıklayan kod içinde yoktur |

> **Dikkat:** Otomatik tarama oyunda kendisi tıklar ve oyunun geliştiricileri buna henüz onay vermedi. Onay gelene kadar **Elle takip**'i kullan.

## Ekranlar

| Eşya önerisi | Yetenek ağacı |
|---|---|
| ![Eşya önerisi](Ekranlar/2-esya-onerisi.png) | ![Yetenek ağacı](Ekranlar/5-yetenek-agaci.png) |

## Kayıtların nerede?

Kayıtlar yalnız kendi bilgisayarında durur: `%LOCALAPPDATA%\LegendsIdleCompanion`. Uygulama onları hiçbir yere göndermez. İnternete yalnız resmî wiki setlerini yenilemek için bağlanır.

`Site\yerel` klasörü oyuncu adları içerir. Bu yüzden depoya eklenmez.

## Klasörler

| Klasör | İçinde ne var? |
|---|---|
| `Kaynak` | C# / WPF kaynak kodu, testler ve veri betikleri |
| `Veri` | Wikiden alınan yapılandırılmış veri, kaynak adresleri ve [eksik bilgiler](Veri/EKSİKLER.md) |
| `Site` | "Siteyi aç" düğmesinin kullandığı yerel site |
| `Arkadas-Surumu` | Oyunda tıklamayan sürüm |

Son sürümün ayrıntısı: [Rapor v1.7.md](Rapor%20v1.7.md)

## Derleme

Ek kurulum gerekmez, Windows'taki .NET Framework 4 derleyicisi yeter:

```powershell
.\Kaynak\Derle.ps1 -OutputFile "$PWD\Deneme.exe"
```

Oyunda tıklama kodu olmayan sürüm için `-Arkadas` ekle. Testlerin nasıl çalıştırılacağı [Başlarken.txt](Başlarken.txt) dosyasının sonunda yazıyor.

`WikiVeri.py` önceden indirilmiş wiki sayfalarını okur. O sayfalar depoda yoktur, sonuçları `Veri` klasöründedir.

## Haklar

Oyunun adı, eşya simgeleri ve wiki metinleri kendi sahiplerine aittir.
