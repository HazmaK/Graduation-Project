# Gece özeti — 26→27 Kasım 2026

Sen uyurken yapılanlar. **Hiçbir şey commit edilmedi.** Bütün değişiklikler `main` çalışma kopyasında duruyor.

## 1. Araf Faz 1b: bitti ve doğrulandı
- **NavMesh:** Araf'ta çalışma anında üretiliyor. Araf'a giriş kararmasında bir kez oluşuyor; düşmanlar labirentte gerçek yol buluyor.
- **Devriyeler:** girişte koridorlarda 2 devriye var. Her mühürde 2, 3 ve 3 devriye daha ekleniyor; aynı anda en fazla 12 devriye canlı kalabiliyor.
- **Geri dönüş dalgası:** her mühürde, mühür odasından portala giden yolda 3, 4 ve 5 Ghoul pusuya yatıyor. Kapılar kilitlenmiyor. Oyuncu 22 m'ye yaklaşınca saldırıyorlar. Bu menzil bilinçli seçildi: Ghoul, oyuncu 24 m'den uzaktaysa takibi bırakıyor.
- **Ölçümler:** dalga sayıları 3/4/5 tam çıktı, devriye sayısı 12'yi hiç geçmedi. Dalga düşmanları yaklaşıp saldırıyor. Kaçışta can 100'e dönüyor. Kare başına bellek ayırma 0 B.
- **Kanıt:** `production/qa/evidence/araf-p1b-01..09.png`.
- **Açık gözlem:** kovalayan Ghoul'ların yaklaşık yarısı oyuncunun 3–8 m yakınında birkaç saniye bekliyor. Büyük ihtimalle mevcut "aynı anda saldırma hakkı" sınırından, ama kanıtlanmadı.

## 2. Labirent oda hatası düzeltildi
Eski üreteç 2000 seed'in **930'unda** 7 yerine daha az oda üretiyordu. Artık hep 7 oda çıkıyor. Zaten dolu çıkan seed'lerin düzeni birebir aynı kaldı. 3 farklı seed ile Play Mode'da kontrol edildi.

## 3. Kart açıklamaları düzeltildi
Oyunda 9 kartın açıklaması gerçek kart verisinden farklı sayılar gösteriyordu. Örneğin Kan Borcu açıklamada +%35 diyordu, gerçekte +%30. Açıklamalar `Card_*.asset` verisine göre düzeltildi. `StringTableTests` 15/15, metin sığma testi 3/3.

## 4. Builder düzeltmesi (dün akşamdan)
`RetroFPS/Build Araf Scene + RunDirector` artık `RunDirector.prefab` dosyasını baştan üretmiyor, senin eklediğin `RunRecordRecorder` korunuyor. Builder hâlâ `LiberationSans SDF - Fallback.asset` dosyasını değiştiriyor; o dosyayı geri al.

## 5. Araf Faz 2: plan + 2a (saf C#)
- **Plan:** `production/araf-phase2-plan.md`. Merkez labirent, 3 kanat, ada zincirleri. Zıplama ve dash mesafeleri koddan hesaplandı.
- **2a yapıldı:** merkez + 3 kanat + ada zinciri düzenini üreten saf C# kodu ve testleri. Henüz oyunda kullanılmıyor, sahneye dokunmuyor. 300 seed'de bütün boşluklar 2–3,5 m aralığında, adım başına yükselme ≤ 0,8 m, hiçbir şey çakışmıyor. Unity'de 7/7 test geçti.

## Senin kararını bekleyenler
1. **Faz 2 değerleri:** bölümler 7×7, merkezde 2 oda, kanatlarda 3 oda; kanat yükseklikleri +2,4 / −3,2 / +4,0 m. Bunlar uygun mu?
2. **Dash boşluğu:** her kanatta en fazla 1 tane, isteğe bağlı bir dash boşluğu olsun mu?
3. **Faz 2b'ye başlayayım mı?** Sahne geometrisi, adalar ve düşme sistemi.
4. **Commit:** Faz 1a, Faz 1b, gece düzeltmeleri ve navigasyon işi commit edilmeyi bekliyor. Nasıl bölelim?

## Bilinen, dokunulmayanlar
- `PauseStringTableTests` içindeki "Ğ" glifi testi, font atlasının durumuna göre bazen düşüyor.
- Penitent'te kare başına yaklaşık 91 B bellek ayırma var; navigasyon oturumundan önce de vardı.
- Bir hook, oturum loglarını yanlışlıkla `Tests/EditMode/production/` içine yazmış. Takip edilmeyen dosyalar, silmek sana kalmış.
- İşaret sesi için klip yok, şu an yer tutucu.
