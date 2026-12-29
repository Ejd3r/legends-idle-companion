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

## İndir

**[Arkadaş sürümünü indir (v1.8, tek dosya)](https://github.com/Ejd3r/legends-idle-companion/raw/main/Arkadas-Surumu/Legends%20Idle%20Companion%20v1.8.exe)**

Tek dosya yeter, kurulum yok. Yalnız **Siteyi aç** düğmesi için yanında `Site` klasörü de gerekir. Onu da istiyorsan yeşil **Code** düğmesinden **Download ZIP**'i seç ve zip'i bir klasöre çıkar.

**Windows uyarısı:** Program imzasızdır, bu yüzden Windows ilk açılışta "bilgisayarınızı korudu" uyarısı gösterebilir. Yalnız bu sayfadan indirdiğin dosyayı aç. Kaynak kodu burada, istersen kendin de derleyebilirsin.

Ayrıntılı kılavuz: [Başlarken.txt](Başlarken.txt)

## Hangi sürüm ne yapar?

| | Arkadaş sürümü | Ana sürüm |
|---|---|---|
| Dosya | `Arkadas-Surumu\Legends Idle Companion v1.8.exe` | `Legends Idle Companion v1.8.exe` |
| Danışman, yetenek ağacı, setler, build paylaşma | Var | Var |
| İlk 15'i okuma | Profilleri sen açarsın, uygulama okur | Aynısı ya da **otomatik tarama** |
| Oyunda tıklar mı? | Yalnız isteğe bağlı kod girişinde | Otomatik taramada ve isteğe bağlı kod girişinde |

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

## Lisans ve haklar

- **Bizim kodumuz MIT lisanslıdır:** [LICENSE](LICENSE). Kullanabilir, değiştirebilir ve paylaşabilirsin.
- **MIT yalnız kodu kapsar.** Oyunun ikonları, eşya ve şampiyon görselleri, adları ve wiki metinleri kendi sahiplerine aittir. Bunlar MIT ile dağıtılmaz.
- **Uygulama resmî değildir.** Oyunun geliştiricileriyle bağlantısı yoktur.
