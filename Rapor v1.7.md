# Legends Idle Companion v1.7 raporu

29.12.2026

**v1.7.3 eki:** v1.7.2 gerçek oyunda ilk profili okudu, sonra sıradaki oyuncuya geçerken "Nesne başvurusu" hatasıyla durdu (29 Aralık 18:24, Yone). Oyun izlenerek ekran değişirken Chrome'un kısa süreli okuma hataları verdiği görüldü. Tarama artık bu hatalarda durmuyor, ekran oturunca yeniden okuyor; tek profil okunamazsa kalanlara devam ediyor. Bu durum taklit oyunda denendi. Basılabilen düğmelerin listesi değişmedi. **Kullanıcı v1.7.3 taramasını gerçek oyunda kendisi başlattı (29 Aralık 18:35, Aurelion Sol): 15 profilin 15'i sırayla, 47 saniyede okundu.** Yone taraması da 15/15 okudu (18:43). İki taramada 210 eşyanın 11'inde kalite boş geldi. 6 örnek açık oyunda incelendi: oyun bu eşya düğmelerinin kalite harfini ekran okuma arayüzüne vermiyor (alt metin, açıklama ve değer boş). Kayıtlarda artısı olmayan A, B, C ve D kaliteler hiç okunamamış, artısı olmayan S okunuyor. Uygulama tahmin yazmıyor, boş bırakıyor.

**v1.7.2 eki:** İlk 15 taraması ilk oyuncuda duruyordu. Sebep, oyunun 28 Aralık'ta oyuncu profili penceresini değiştirmesi: pencerenin adı artık oyuncunun adı değil "Profil", eşyalar da "Kuşanılmış" başlığı altında değil. Kayıtlara göre v1.6 da 28 Aralık 23:10'da aynı yerde takılmış. Bu, v1.7 raporunda fark edilip yazılmalıydı. Okuyucu yeni pencereye uyarlandı ve açık oyundan alınan gerçek bir profil kaydıyla denendi: eski okuyucu takılıyor, yenisi 7 eşyayı, seviyeyi ve Gücü okuyor. Otomatik tarama yalnız taklit oyunda denendi, gerçek oyunda çalıştırılmadı. Basılabilen düğmelerin listesi değişmedi.

**v1.7.1 eki:** Parlak renkler gözü yorduğu için Danışman'ın beyaz kartları koyu tona çevrildi. Yeşil düğmeler, kaydırma çubuğu ve pencere başlığı da yumuşatıldı. Bütün testler yeniden geçti. Koyu pencere başlığı gerçek masaüstünde gözle denenmedi. Hesaplar ve öneriler değişmedi.

## Teslim edilenler

- **Uygulama:** `outputs\Legends Idle Companion v1.7.3.exe`
- **Arkadaş sürümü:** `outputs\Arkadas-Surumu\Legends Idle Companion v1.7.3.exe` (oyunda tıklama kodu yok)
- **Kaynak kod:** `outputs\Kaynak`
- **Wiki verisi:** `outputs\Veri`
- **Eksik bilgiler:** `outputs\Veri\EKSİKLER.md`
- **Ekran görüntüleri:** `outputs\Ekranlar v1.7`
- **Yedek (değişiklikten önce):** `yedek\2026-12-29-v1.6-oncesi` (proje dosyaları ve kullanıcı kayıtları)

Eski EXE dosyaları yerinde duruyor. Hiçbiri silinmedi.

## Açmadan önce

- **Açık olan eski sürümü kapat.** İkisi aynı anda açılmaz.
- **Masaüstü kısayolu artık v1.7.3'ü açıyor.** Eski kısayolun kopyası yedek klasöründe.

## Neler eklendi

**Danışman** adında yeni bir sekme var. Dört bölümü:

1. **Benim build'im:** 7 eşyanı, kalitesini ve yükseltmesini seçersin. Top 15'ten, kendi ekipman kaydından ya da resmî setten de alabilirsin. Uyum puanı, güçlü ve zayıf yönler, "X yerine Y" önerileri, sonraki adımlar ve Top 15 karşılaştırması çıkar.
2. **Top 15 analizi:** Ortak build türleri ve her oyuncunun 7 eşyasının tek tek değerlendirmesi.
3. **Yetenek ağacı:** Hangi düğüme, hangi sırayla, kaç puan, hangi seviyede ve neden. Hep "ÖNERİ" etiketiyle.
4. **Bilgi bankası:** 19 şampiyon, ağaçları, 258 eşya, eksik ve çelişen bilgiler.

Sağ üstte **TR / PT-BR** düğmeleri var. Şampiyon, düğüm ve eşya adları resmî Portekizce wikiden gelir. Yazılar kalınlaştırıldı, soluk renkler açıldı.

## Wikiden alınan veri

1.108 sayfa okundu. Her sayfanın adresi, okunma zamanı ve parmak izi `Veri\kaynaklar.json` dosyasında.

| Veri | Sayı |
|---|---|
| Şampiyon | 19 |
| Yetenek düğümü | 988 (her şampiyonda 52) |
| Yetenek yolu ve resmî set | 57 |
| Takılabilen eşya | 258 |
| Wikideki bütün eşya kayıtları | 434 |

## Top 15 kayıtlarında görülen build türleri

| Şampiyon | Oyuncu | Türler | Ortalama uyum |
|---|---|---|---|
| Ahri | 15 | Ani hasar 10, yakma 3, can yığan 1, isabet 1 | 84 |
| Aurelion Sol | 15 | Ani hasar 10, can yığan 3, yakma 2 | 81 |
| Irelia | 11 | Karma 3, canlı dövüşçü 2, zırh deşme 2, can çalma 2, isabet 1, can yığan 1 | 72 |
| Lulu | 15 | İsabet 8, ani hasar 7 | 80 |
| Yone | 15 | Kritik 15 | 83 |
| Zeri | 15 | Kritik 14, can yığan 1 | 87 |

Uyum puanı hasar değildir. Eşyaların şampiyona ve seçilen yola ne kadar uyduğunu sıralar.

## Neler denendi

- **Eski özellikler:** 277 eski testin 277'si geçti.
- **Danışman motoru:** 13 yeni test geçti. 399 yetenek rotasının hepsi puan, seviye ve şart kurallarına uyuyor. Bir eşyanın Top 15'te popüler olması öneriyi değiştirmiyor.
- **Ekranlar:** Eski ve yeni ekranların 10 testi iki dilde geçti. Portekizcede çevrilmemiş yazı kalmadı.
- **Arkadaş sürümü:** Kendi testleri geçti (264 eski, 13 motor, 10 ekran).
- **Gerçek uygulama:** v1.7 EXE'si kayıtlarının kopyasıyla iki dilde açıldı. Danışman ve eski sekmeler gezildi, set alındı, öneri build'e uygulandı ve kaydedildi.
- **Kayıtların:** İş bitince yedekle karşılaştırıldı, bütün dosyalar birebir aynı.
- **Puanın sağlaması:** Resmî setler ortalama 86, rastgele setler 50, başka şampiyonun setleri 65 aldı. Resmî sete dahil eşya küçük bir artı aldığı için bu tam bağımsız bir kanıt değildir.

## Neler denenemedi

- **Önerilerin oyundaki etkisi.** Hiçbir öneri oyunda ölçülmedi.
- **Otomatik tarama.** Geliştirici izni beklediği için gerçek oyunda Claude tarafından çalıştırılmadı. Gerçek oyundaki tek tam deneme kullanıcının başlattığı v1.7.3 taramasıdır.
- **Siteyi aç düğmesi.** Tarayıcı açacağı için bu sürümde gerçek pencerede basılmadı. Site dosyaları değişmedi ve Danışman'ı içermez.
- **Portekizce metinlerin ana dili Portekizce olan biri tarafından okunması.**

Deneme sırasında, görünmeyen test masaüstünde açılır liste kullanılınca pencere kapanma isteğine cevap vermedi. Aynı şey v1.6'da da oldu. Normal masaüstündeki denemede uygulama kapandı.

## Doğrulanmamış öneriler

- **Bütün "X yerine Y" önerileri.** Takmadan önce oyundaki Güç farkına bak. Uygulama hasar yüzdesi söylemez.
- **Bütün yetenek rotaları.** Oyun, başka oyuncuların puan dağılımını göstermiyor.
- **Pasif ağırlıkları.** 178 eşyanın pasifine 0–3 arası etki, resmî metin okunarak elle verildi (`Kaynak\pasif-yorum.tsv`).
- **Varsayımlar.** Okunmayan kalite A, okunmayan yükseltme +0 sayılır. Kademe için seviyenin izin verdiği en yüksek değer alınır. Mücevher ve büyü yuvası hesaba girmez.

## Wikideki çelişki

İlk puan sıfırlama bir sayfada 500.000 altın, başka bir sayfada ücretsiz yazıyor. Oyundaki düğmenin gösterdiği bedele bak.

## Dokunulmayan eski sorun

**Farm kıyası ekranı eski XP kuralını kullanıyor.** Bölge aralığının üstündeki her seviye için %2 kesiyor. Wikiye göre kural artık %5. Bu yüzden bölgenin üstündeysen ekrandaki "kalan XP" oranı yüksek görünür. XP ve farm sistemi bu işin kapsamı dışında tutulduğu için değiştirilmedi.
