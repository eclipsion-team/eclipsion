ent-EconomicConsole = ekonomi monitörü
    .desc = Piyasa fiyatlarını ve borsa eğilimlerini izlemek için bir terminal.
ent-StockMarketCartridge = borsa kartuşu
    .desc = Hisse alıp satmak ve piyasa eğilimlerini izlemek için bir kartuş.
cmd-viewprices-desc = Takip edilen tüm malların mevcut dinamik fiyatlarını görüntüler
cmd-viewprices-help = Kullanım: {$command} [goodId] - Tüm fiyatları ya da belirli bir malı gösterir
cmd-viewprices-good-not-found = '{$goodId}' malı dinamik fiyatlandırma sisteminde bulunamadı.
cmd-viewprices-available-goods = Mevcut mallar:
cmd-viewprices-header === Dinamik Fiyatlandırma Genel Bakışı ===
cmd-viewprices-column-good-id = Mal Kimliği
cmd-viewprices-column-multiplier = Çarpan
cmd-viewprices-column-change = Değişim
cmd-viewprices-total = Takip edilen toplam mal: {$count}
cmd-forceupdateprices-desc = Tüm dinamik fiyatları hemen zorla güncelle
cmd-forceupdateprices-help = Kullanım: {$command} - Fiyatların hemen yeniden hesaplanmasını zorlar
cmd-forceupdateprices-success = Tüm fiyatlar zorla güncellendi.
cmd-resetprices-desc = Tüm dinamik fiyatları taban değere sıfırla (1.0 çarpan)
cmd-resetprices-help = Kullanım: {$command} - Tüm fiyatları sıfırlar
cmd-resetprices-success = Tüm fiyatlar taban değere sıfırlandı.
cmd-viewshuttleprices-desc = Mevcut mekik fiyatlarını görüntüler
cmd-viewshuttleprices-help = Kullanım: {$command} - Tüm mekik fiyatlarını gösterir
cmd-viewshuttleprices-header === Mekik Fiyatlandırma Genel Bakışı ===
cmd-viewshuttleprices-column-entity = Varlık Kimliği
cmd-viewshuttleprices-column-base = Taban Fiyat
cmd-viewshuttleprices-column-current = Güncel Fiyat
cmd-viewshuttleprices-column-change = Değişim
cmd-viewshuttleprices-total = Takip edilen toplam mekik: {$count}
cmd-viewshuttleprices-none = Dinamik fiyatlandırmalı mekik bulunamadı.
rat-economy-log-price-change = {$goodId} fiyatı %{$deviation} değişti (çarpan: {$multiplier})
rat-economy-log-shuttle-price-change = {$shuttleUid} mekiğinin fiyatı %{$percentChange} değişerek {$currentPrice} kredi oldu
price-monitor-window-title = Ekonomi Monitörü
price-monitor-tab-prices = Ticari Mallar
price-monitor-tab-shuttles = Mekikler
price-monitor-refresh = Yenile
price-monitor-auto-update = Otomatik Güncelle
price-monitor-good-id = Mal Kimliği
price-monitor-base-price = Taban Fiyat
price-monitor-current-price = Güncel Fiyat
price-monitor-multiplier = Çarpan
price-monitor-change = Değişim
price-monitor-shuttle-name = Mekik
cmd-setmarkettrend-desc = Belirli mallar için piyasa eğilim yönünü ayarlar
cmd-setmarkettrend-help = Kullanım: {$command} <goodId> <bullish|bearish|volatile|stable> [güç] [süre]
cmd-setmarkettrend-invalid-direction = Geçersiz eğilim yönü. Geçerli: bullish, bearish, volatile, stable
cmd-setmarkettrend-valid-directions = Geçerli yönler: bullish (fiyatlar yukarı), bearish (fiyatlar aşağı), volatile (yüksek dalgalanma), stable (düşük dalgalanma)
cmd-setmarkettrend-invalid-strength = Geçersiz güç değeri. Bir sayı olmalı (0.1-10.0)
cmd-setmarkettrend-invalid-duration = Geçersiz süre değeri. Saniye olmalı (60-3600)
cmd-setmarkettrend-success = {$goodId} için piyasa eğilimi ayarlandı: {$direction} (güç: {$strength}, süre: {$duration}sn)
cmd-crashmarket-desc = Piyasayı çökert (tüm fiyatları zorla düşür)
cmd-crashmarket-executed = Piyasa çöktü! Tüm fiyatlar önemli ölçüde düştü.
cmd-volatilemarket-desc = Piyasayı son derece oynak yap
cmd-volatilemarket-executed = Piyasa artık son derece oynak!
cmd-stabilizemarket-desc = Piyasayı istikrara kavuştur (tüm fiyatları sıfırla)
cmd-stabilizemarket-executed = Piyasa istikrara kavuştu. Tüm fiyatlar taban değere sıfırlandı.
stock-market-buy = Al
stock-market-sell = Sat
stock-market-price = Fiyat
stock-market-shares = Hisseler
stock-market-value = Değer
stock-market-trend = Eğilim
stock-market-buy-success = {$company} şirketinden {$amount} hisse {$cost} krediye alındı
stock-market-buy-fail = Hisse almak için yetersiz bakiye
stock-market-sell-success = {$company} şirketinin {$amount} hissesi {$profit} krediye satıldı
stock-market-sell-fail = Satacak yeterli hissen yok
economic-console-title = Ekonomi Monitör Konsolu
economic-console-loading = Piyasa verileri yükleniyor...
economic-console-no-data = Piyasa verisi yok
economic-console-status = {$goods} mal ve {$stocks} mekik takip ediliyor
economic-console-status-count = Takip edilen: {$count}
economic-console-search = Ara
economic-console-search-placeholder = Filtrele...
economic-console-no-results = Aramana uyan öğe yok
economic-console-more-items = ... ve {$count} öğe daha
economic-console-prices = Piyasa Fiyatları
economic-console-items = Öğeler
economic-console-shuttles = Mekikler
economic-console-stocks = Borsa
economic-console-admin = Yönetici Kontrolleri
economic-console-refresh = Yenile
economic-console-auto-update = Otomatik Güncelleme
economic-console-trend-up = YUKARI
economic-console-trend-down = AŞAĞI
economic-console-trend-stable = SABİT
economic-console-trend-volatile = OYNAK
stock-market-cartridge-name = Borsa
stock-market-cartridge-desc = Hisse alıp sat ve piyasa eğilimlerini izle
stock-market-app-title = Borsa
stock-market-portfolio = Portföy
stock-market-available = Hisseler
stock-market-owned = Sahip olunan
stock-market-amount = Miktar
stock-market-total = Toplam
stock-market-buy-btn = Al
stock-market-sell-btn = Sat
stock-market-refresh = Yenile
stock-market-no-portfolio = Henüz hiç hissen yok
stock-market-price-up = [color=lime]YUKARI[/color]
stock-market-price-down = [color=red]AŞAĞI[/color]
stock-market-balance = Bakiye: {$balance}
stock-market-qty = Adet:
stock-market-qty-all = Tümü
stock-market-tab-market = Piyasa
stock-market-tab-portfolio = Portföy
stock-market-tab-history = Geçmiş
stock-market-total-value = Toplam değer: {$value}kr
stock-market-no-holdings = Henüz hiç hissen yok
stock-market-no-trades = Bu vardiya işlem yok
stock-market-history-buy = Alındı
stock-market-history-sell = Satıldı
stock-market-toast-bought = {$amount} × {$company} {$total}kr'ye alındı
stock-market-toast-sold = {$amount} × {$company} {$total}kr'ye satıldı
stock-company-shi = SHI
stock-company-tfsc = TFCF
stock-company-dsm = Olywier Charter Holdings
stock-company-ncwl = Potato Trade Corp
stock-company-fmn = Free Merchant Nobles
stock-company-tccc = Taypan Civil Construction Company
stock-market-tab-news = Haberler
stock-market-delisted = {$shares} — bu vardiya borsadan çıkarıldı
stock-market-no-news = Piyasa sakin
stock-news-casualties = Kayıp veriyor
stock-news-merchant-war = Savaş dönemi talebi arttı
stock-news-station-lost = {$station} kaybedildi
stock-news-rebuild = {$station} için yeniden inşa sözleşmeleri
stock-news-victory = Savaşı kazandı
stock-news-contract = Sözleşme tamamlandı
stock-news-treasury-up = Hazine büyüyor
stock-news-treasury-down = Hazine eriyor
stock-news-territory-income = {$region} elde tutuluyor
stock-news-admin = Açıklanamayan piyasa hareketi
stock-war-liquidation = {$company} fraksiyonunla savaşa girdi ve pozisyonunu kapattı. {$shares} hissen {$price}kr taban fiyattan satıldı ve hesabına {$total}kr aktarıldı.
stock-market-price-now = {$price}kr
stock-market-price-now-tooltip = Bir hissenin şu anki alış ya da satış fiyatı.
stock-market-trend-row = {$window} {$change}
stock-market-trend-row-unknown = {$window} —
stock-market-trend-tooltip = Eğilim: bu hissenin son {$window} içinde nasıl hareket ettiği. Fiyatın şu anda hangi yöne gittiğini söyleyen rakam budur.
stock-market-vs-open-row = açılış {$change}
stock-market-vs-open-tooltip = Fiyatın, bu şirketin ilk açıldığı {$open}kr'ye göre durumu; işlem gördüğü tüm vardiyalar boyunca sayılır. Bu bir eğilim DEĞİLDİR — bir hisse tüm vardiya boyunca hızla yükselirken hâlâ açılış fiyatının altında görünebilir.
stock-market-pending-row = {$change} kilitlendi, {$time} kaldı
stock-market-pending-tooltip = Rauntteki olayların zaten satın aldığı ve hâlâ adım adım ödenmekte olan bir hareket. Bir tahmin değildir ve yapacağın hiçbir şey onu iptal edemez — gerçekleşecek.
stock-market-chart-tooltip = Fiyatın son {$minutes} dakikası. Düz çizgi bu şirketin açıldığı {$open}kr'dir; çizilen çizgi altındaki eğilim rakamına göre renklendirilir.
stock-market-kind-faction-tooltip = Bir fraksiyon şirketi. Hiç rastgeleliği yoktur: yalnızca raunt içinde o fraksiyona bir şey olduğunda hareket eder. Her hareketin Haberler sekmesinde bir satırı vardır.
stock-market-kind-neutral-tooltip = Tarafsız bir şirket. Kendi kendine biraz kayar ve açılış fiyatına doğru geri çekilir; fraksiyonların yarattığı kaostan kâr eder — her fraksiyon batarken saklanacak bir yer.
stock-market-owned-worth = Sahip olunan: {$shares} ({$value}kr)
stock-market-buy-tooltip = {$total}kr'ye {$amount} hisse al.
stock-market-sell-tooltip = {$amount} hisseyi {$total}kr'ye sat.
stock-market-delisted-tooltip = Bu fraksiyon bu vardiya sahada değil, bu yüzden şirketi işlem görmüyor. Hisselerin hâlâ sende ve devrediliyor — yalnızca şirket geri dönene kadar satamazsın.
stock-market-duration-seconds = {$value}sn
stock-market-duration-minutes = {$value}dk
stock-market-news-header = Fiyatlar neden hareket etti:
stock-market-news-detail = {$reason} · {$ago} önce
stock-market-tab-guide = Rehber
stock-guide-basics-title = Nasıl çalışır
stock-guide-basics-body =
    Fiyatlar her 15 saniyede bir güncellenir.

    Listelenen şirketler sabit bir piyasa değeri havuzunu aralarında paylaşır. Bir şirket ancak diğerlerinden değer alarak yükselebilir, bu yüzden tüm piyasa asla aynı anda yükselemez. Bir şey tırmanıyorsa, bedelini başka bir şey ödüyordur.
stock-guide-row-title = Bir satırı okumak
stock-guide-row-body =
    327kr — bir hissenin şu anki fiyatı.

    5dk ▲%2.1 — eğilim. Fiyatın son beş dakikada nasıl hareket ettiği. İşlem yaparken bakılacak rakam budur.

    açılış ▼%6.5 — fiyatın, şirketin ilk açıldığı fiyata göre durumu. Vardiyalar arasında sıfırlanmaz. Bir eğilim değildir: tüm vardiya hızla tırmanan bir hisse hâlâ açılış ▼%6.5 gösterebilir.

    "kilitlendi" — rauntteki olayların zaten satın aldığı ve henüz tamamen gerçekleşmemiş bir hareket. Bir tahmin değildir. Gerçekleşecek ve satır ne kadar süresi kaldığını söyler.
stock-guide-faction-title = Fraksiyon şirketleri
stock-guide-faction-body =
    SHI, TFCF, Olywier Charter Holdings ve Potato Trade Corp'un hiçbir rastgeleliği yoktur. Asla kendi kendilerine hareket etmezler.

    Yalnızca o fraksiyona bir şey olduğunda hareket ederler: insanlarının ölmesi, istasyonlarından birinin kaybedilmesi, hazinesinin büyümesi ya da erimesi, bir sözleşmenin tamamlanması, savaşın kazanılması. Bunların her biri Haberler sekmesine bir satır yazar, böylece bir fiyatın neden hareket ettiğini her zaman tam olarak öğrenebilirsin.

    Bu vardiya sahada olmayan bir fraksiyon borsadan çıkarılır. Fiyatı donar, alınıp satılamaz ve toparlanmaz.
stock-guide-neutral-title = Tarafsız şirketler
stock-guide-neutral-body =
    Free Merchant Nobles ve Taypan Civil Construction kendi kendilerine kayar ve zamanla açılış fiyatlarına doğru geri çekilirler.

    Ayrıca savaştan beslenirler: Tüccarlar kayıplardan, Taypan ise yeniden inşa edilmesi gereken istasyonlardan kazanır. Her fraksiyon aynı anda batarken saklandığın yer onlardır.
stock-guide-asymmetry-title = Yükselmek yavaş, düşmek hızlı
stock-guide-asymmetry-body =
    Her yukarı yönlü itiş gücünün %70'iyle, her aşağı yönlü itiş ise %120'siyle gerçekleşir. Aynı büyüklükteki bir olay fiyatı yukarıdan çok aşağı oynatır.

    Kazanan bir pozisyonu tutmak emek ister, kendiliğinden ilerlemez.
stock-guide-persistence-title = Fiyatlar devreder
stock-guide-persistence-body =
    Raunt sıfırlandığında piyasa sıfırlanmaz. Üç vardiya boyunca kaybeden bir fraksiyon dördüncüsüne ucuz başlar.

    Bu vardiya işlem gören bir şirket, raunt değişiminde açılış fiyatına olan farkın %20'sini kapatır. Borsadan çıkarılmış bir şirket kapatmaz — tam olarak çöktüğü fiyattan geri döner. Oynayarak toparlanırsın.
stock-guide-liquidation-title = Savaş tasfiyesi
stock-guide-liquidation-body =
    Fraksiyonu seninkiyle savaşa giren bir şirketin hisselerini tutuyorsan, pozisyonun senin yerine taban fiyattan — şirketin açılış fiyatının %25'i — kapatılır.

    Bu, hisselerin açık piyasadaki değerinin çok altındadır. Tasfiye edilmek bir çıkış değil, bir kayıptır.
cmd-stockmarket-desc = Sektör borsasını incele ve kontrol et.
cmd-stockmarket-help = Kullanım: {$command} <list | reset | freeze | clearportfolios | shock <şirket> <yüzde> [tik]>
cmd-stockmarket-reset = Piyasa açılış hisselerine sıfırlandı.
cmd-stockmarket-frozen = Piyasa donduruldu. Çözülene kadar fiyatlar hareket etmeyecek.
cmd-stockmarket-unfrozen = Piyasa yeniden çalışıyor.
cmd-stockmarket-portfolios-cleared = Kayıtlı tüm oyuncu varlıkları temizlendi.
cmd-stockmarket-unknown-company = Böyle bir şirket yok: {$id}
cmd-stockmarket-hint-subcommand = <alt komut>
cmd-stockmarket-hint-company = <şirket kimliği>
