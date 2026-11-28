mainframe-tab-operations = Operasyonlar
mainframe-tab-warfront = Cephe

ent-RetinueCartridge = maiyet kartuşu
    .desc = Şahsen sana bağlı insanların kaydını tutar.
ent-CrateFactionArms = silah sevkiyatı
    .desc = Sektör dışından gönderilen silahlar ve mühimmat.
ent-CrateFactionOreShipment = cevher sevkiyatı
    .desc = Dışarıdaki maden sektörlerinden gelen ham cevher.

## operations tab

faction-ops-announcer = Operasyonlar
faction-ops-ui-military = Sektör dışından destek
faction-ops-ui-corporate = Şirket operasyonları
faction-ops-ui-header-supply = İkmal { $supply }/{ $cap } | Cevher { $ore }/{ $oreCap }
faction-ops-ui-underway = Sürenler
faction-ops-ui-none-underway = Süren bir şey yok.
faction-ops-ui-reports = İstihbarat
faction-ops-ui-no-reports = Henüz rapor yok. Rapor için birine sızın.
faction-ops-ui-no-reports-military = İstihbarat kadrosundan haber yok. Cephe sekmesinden bir sektöre ajan gönderin.
faction-ops-ui-log = Kayıt
faction-ops-ui-cost = Ödediğin: { $cost }
faction-ops-ui-cost-credits = { $amount } cr
faction-ops-ui-cost-supply = { $amount } ikmal
faction-ops-ui-cost-intel = hedef hakkında { $amount } istihbarat
faction-ops-ui-free = yok
faction-ops-ui-time = Süre: { $time }
faction-ops-ui-time-arms = Süre: { $time } (sandıktaki en ağır silah belirler, en fazla 6 dakika)
faction-ops-ui-chance = Başarı şansı %{ $chance } (ödünç verilen adamlar artırır)
faction-ops-ui-chance-now = başarı şansı %{ $chance }
faction-ops-ui-target = Hedef
faction-ops-ui-target-intel = { $name } (istihbarat { $intel })
faction-ops-ui-personnel = Üyelerden kendi adamlarını göndermelerini iste
faction-ops-ui-nobody = kimse
faction-ops-ui-people = { $count } kişi isteniyor
faction-ops-ui-min-level = seviye { $level }+
faction-ops-ui-reward = kişi başı { $reward } cr
faction-ops-ui-launch = Onayla
faction-ops-ui-launch-now = Şimdi başlat
faction-ops-ui-no-command = Onay için komuta yetkisi gerekir.
faction-ops-ui-no-funds = Yeterli para yok.
faction-ops-ui-cooling = Henüz tekrar hazır değil.
faction-ops-ui-cooldown = { $time } sonra tekrar hazır
faction-ops-ui-mustering = adam bekleniyor { $time }
faction-ops-ui-ordered-by = emri veren: { $leader }
faction-ops-ui-lent = adam { $count }/{ $slots }: { $names }
faction-ops-lent-entry = { $name } (sv { $level })

faction-ops-target-home = Ana istasyon
faction-ops-target-independents = Bağımsız limanlar

faction-ops-error-unknown = Bu operasyon kullanılamıyor.
faction-ops-error-no-target = Bir hedef seç.
faction-ops-error-round = Vardiya sürmüyorken olmaz.
faction-ops-error-cooldown = Henüz tekrar hazır değil.
faction-ops-error-intel = Hedef hakkında yeterli istihbarat yok.
faction-ops-error-supply = Yeterli ikmal yok.
faction-ops-error-ore = Bir sandık için stokta yeterli cevher yok.

faction-ops-blocked-allied = müttefik
faction-ops-blocked-at-war = savaşta
faction-ops-blocked-not-at-war = savaşta değil
faction-ops-blocked-no-front = vurulacak ikmal hattı yok
faction-ops-blocked-offline = vardiyada kimse yok

faction-ops-log-started = { $leader } şu operasyonu onayladı: { $operation }.
faction-ops-log-mustering = { $leader } şu operasyonu hazırlıyor ve adam istiyor: { $operation }.
faction-ops-log-lent = { $name } (sv { $level }) şu operasyona gönderildi: { $operation }.

faction-ops-notify-request = { $leader } şu operasyonu hazırlıyor: { $operation }. Seviye { $level } ve üstü adam istiyor, kişi başı { $reward } cr. PDA'ndan cevap ver.
faction-ops-notify-agent-caught = Güvenlik ofislerimizde yabancı bir ajan yakaladı. İz şuraya çıkıyor: { $faction }.
faction-ops-notify-agent-unknown = Güvenlik ofislerimizde yabancı bir ajan yakaladı. Kimin gönderdiği bilinmiyor.
faction-ops-notify-embezzled = Hazineden { $amount } cr kayıp.
faction-ops-notify-works = { $territory } bölgesinde sabotaj: tesisler yaklaşık { $minutes } dakika çalışmayacak.
faction-ops-notify-defences = { $territory } bölgesinde sabotaj: ateş kontrol ve taretler yaklaşık { $minutes } dakika devre dışı.
faction-ops-notify-supply = İkmal hatlarımız vuruldu. { $amount } ikmal kaybedildi ve yoldaki her şey gecikecek.
faction-ops-notify-assault = { $territory } bölgesine düşman indirme podları iniyor!
faction-ops-notify-sensors = { $territory } bölgesindeki sensör dizisi bölgeye karşı bir hareketlilik yakaladı. Yaklaşık { $minutes } dakika içinde sorun bekleyin.

faction-ops-result-called-off = Operasyon iptal edildi: { $operation }. Masraflar iade edildi.
faction-ops-owed-paid = Parasını ödediğin bir operasyondan { $amount } cr seni bekliyordu, hesabına yatırıldı.
faction-ops-result-trade-good = { $partner } seferi { $profit } cr kârla döndü.
faction-ops-result-trade-bad = { $partner } seferi kötü gitti. { $lost } cr kaybedildi.
faction-ops-result-intel-good = Ajanlarımız { $target } hakkında rapor verdi. Haklarındaki istihbarat artık { $intel }.
faction-ops-result-intel-bad = Ajanlarımız { $target } görevinden eli boş döndü.
faction-ops-result-embezzle-good = { $target } hazinesinden { $amount } cr çıkarıldı.
faction-ops-result-sabotage-good = { $target }: { $operation } başarılı, yaklaşık { $minutes } dakika sürecek.
faction-ops-result-sabotage-bad = { $target }: { $operation } başarısız oldu.
faction-ops-result-supply-good = { $target } { $amount } ikmal kaybetti ve sevkiyatları gecikti.
faction-ops-result-assault = { $count } kiralık silahşor { $target } bölgesine iniyor.
faction-ops-result-reinforce = { $count } takviye asker şuraya iniyor: { $target }.
faction-ops-result-personnel = { $count } asker ana istasyona iniyor.
faction-ops-result-arms = { $count } silahlık sevkiyat ana istasyona iniyor.
faction-ops-result-naval = { $count } karakol dronu { $target } bölgesinde mevzi alıyor.
faction-ops-result-funding = Hazineye { $amount } cr ulaştı.
faction-ops-result-ore = { $count } sandık cevher ana istasyona iniyor.

faction-ops-report = { $faction }: hazine { $treasury } cr, vardiyada { $members } kişi, ikmal { $supply }, süren operasyon { $operations }. Elindekiler: { $territories }.
faction-ops-report-territory = { $name } (S{ $level })
faction-ops-report-none = yok

faction-ops-trade-run = Ticaret seferi
faction-ops-trade-run-desc = Başka bir fraksiyona ya da bağımsız limanlara mal yüklü bir yük gemisi gönder. Çoğu zaman kârla döner. Ortak fraksiyon küçük bir gümrük payı alır.
faction-ops-trade-convoy = Ticaret konvoyu
faction-ops-trade-convoy-desc = Koca bir konvoy. Daha çok para girer, daha çok çıkar, kaybedecek daha çok şey olur.
faction-ops-intel = Sızma
faction-ops-intel-desc = Ajanlar başka bir fraksiyonun içine girip rapor verir: hazine, sayılar, eldeki yerler. Her başarı onlar hakkında istihbarat ekler, kirli işler de bu istihbaratı harcar. İstihbarat olmadan kimse hakkında bir şey bilinmez.
faction-ops-embezzle = Zimmete geçirme
faction-ops-embezzle-desc = İçerideki biri hazinelerinin onda birini bizimkine aktarır, en fazla 40000 cr.
faction-ops-sabotage-works = Üretimi sabote et
faction-ops-sabotage-works-desc = Bölgelerinden birindeki tesisleri bir süreliğine durdur.
faction-ops-sabotage-defences = Savunmayı sabote et
faction-ops-sabotage-defences-desc = Bölgelerinden birinde ateş kontrolü ve taretleri birkaç dakikalığına devre dışı bırak.
faction-ops-sabotage-supply = İkmal hatlarına baskın
faction-ops-sabotage-supply-desc = Askeri bir fraksiyonun sektör dışındaki ikmalini vur ve yoldaki sevkiyatlarını geciktir.
faction-ops-assault = Kiralık saldırı
faction-ops-assault-desc = Düşman bir bölgeye indirme için para öde. Yalnızca savaşta olduğumuz bir fraksiyona karşı.
faction-ops-reinforce = Takviye
faction-ops-reinforce-desc = Ana istasyonu ya da bir bölgeyi tutmak için garnizon sınırının üstüne üç asker. Her destek gibi, en yakın sektörümüz buradan ne kadar uzaksa o kadar uzun sürer.
faction-ops-personnel = Personel
faction-ops-personnel-desc = Ana istasyona iki asker gönderilir. İsteyen kişinin mangasında yer varsa onun peşine takılırlar, yoksa alınmayı beklerler.
faction-ops-arms = Silah sevkiyatı
faction-ops-arms-desc = Sektör dışından en fazla üç silah sipariş et, her biriyle iki yedek şarjör gelir. Silahlar ikmalin üstüne krediyle ödenir, ağır olanlar bir servete mal olur.
faction-ops-naval = Donanma desteği
faction-ops-naval-desc = Bölgelerimizden birinin üstüne ek karakol dronları.
faction-ops-funding = Ödenek
faction-ops-funding-desc = Asker ya da silah yerine merkezden para iste. Savaş ikmali hazine için krediye çevrilir.
faction-ops-ore = Cevher sevkiyatı
faction-ops-ore-desc = Elimizdeki maden sektörlerinden cevher getirt. Stoktaki her 30 cevher için bir sandık, en fazla iki.
faction-ops-offensive = Taarruz

territory-console-defence-sabotaged = Sabotaj yüzünden hâlâ devre dışı.

## warfront tab

warfront-ui-heading = Dış sektörler
warfront-ui-turn = Sonraki hareketlere { $time }
warfront-ui-supply = İkmal { $supply }/{ $cap } | Cevher { $ore }/{ $oreCap }
warfront-ui-income = Her tur: { $credits } cr, { $ore } cevher, { $supply } ikmal. Kredi yalnızca vardiyada biri varken gelir.
warfront-ui-score-entry = { $faction }: { $sectors } sektör, { $wins } sefer kazanıldı
warfront-ui-locked = Bulunduğun yer burası. Savaş çevresinde dönüyor.
warfront-ui-held = Sahibi: { $owner }.
warfront-ui-held-capital = Sahibi: { $owner }. Başkent.
warfront-ui-yield = Her tur { $credits } cr ve { $ore } cevher verir, ikmal değeri { $supply }
warfront-ui-defence = Savunma %{ $defence }, direnç { $hold }/{ $max }
warfront-ui-region-split = { $region }: tamamını tutan her tur { $credits } cr ve { $supply } ikmal daha alır.
warfront-ui-region-held = { $region }: tamamı { $owner } elinde, her tur { $credits } cr ve { $supply } ikmal daha.
warfront-ui-map-hint = Tekerlek: yakınlaştır, sürükle: kaydır, sağ tık: sıfırla
warfront-kind-plain = Açık sektör
warfront-kind-bank = Bankacılık merkezi: buralarda en çok parayı verir, tüccarlar ve ajanlar en çok burada kazanır
warfront-kind-barracks = Kışla: daha çok ikmal, piyade burada kurulur ve bir kışla elimizdeyken beşte bir ucuzlar
warfront-kind-institute = Enstitü: okullar, arşivler ve laboratuvarlar. Burada çalışan herkes daha hızlı öğrenir
warfront-kind-logistics = Lojistik merkezi: biri elimizdeyken dış destek ve yürüyüşteki ordular dörtte bir daha hızlı varır
warfront-kind-fortress = Kale: alması zor, içinde çalışması zor, becerene iyi öder
warfront-kind-mine = Maden kuşağı: tutana cevher verir
warfront-kind-trade = Ticaret merkezi: iyi öder, burada çalışan tüccarlar daha çok kazanır
warfront-kind-shipyard = Tersane: firkateyn filoları burada kurulur
warfront-kind-tag-fortress = kale
warfront-kind-tag-mine = maden
warfront-kind-tag-trade = ticaret
warfront-kind-tag-shipyard = tersane
warfront-kind-tag-bank = banka
warfront-kind-tag-barracks = kışla
warfront-kind-tag-plain = açık
warfront-kind-tag-institute = enstitü
warfront-kind-tag-logistics = depo
warfront-ui-unit = { $name } - %{ $strength }{ $veterancy ->
    [0] { "" }
   *[other] , kıdem { $veterancy }
}
warfront-ui-unit-detail = { $soldiers } asker{ $ships ->
    [0] { "" }
   *[other] , { $ships } gemi
} - { $equipment }
warfront-ui-total = { $units } birlik, { $soldiers } asker, { $ships } gemi
warfront-ui-empty = Burada kimse yok.
warfront-ui-pending = Bu sektöre karşı zaten bir taarruz hazırlanıyor.
warfront-ui-out-of-reach = Hiçbir ordumuz bu sektöre komşu değil.
warfront-ui-from = Saldırı çıkışı
warfront-ui-from-option = { $sector } ({ $units } birlik)
warfront-ui-attack = Taarruz emri ver ({ $supply } ikmal)
warfront-ui-attack-note = Sektördeki en zayıf birlik dışında herkes yürür, uzaklık arttıkça süre uzar. Kazanılan her savaş sektörden bir direnç düşürür, sektör sıfırda ya da savunacak kimse kalmadığında düşer ve kendi haline bırakılan her turda bir geri kazanır. Bir sektörü almak arka arkaya birkaç tur saldırı ister. Milisler kendi topraklarında daha sıkı dövüşür. Kimsenin bakmadığı bir sektöre saldırmak kumardır. Üyelerin ödünç verdiği adamlar orduyu güçlendirir.
warfront-ui-raise-heading = Birlik kur (gemiler tersane ister, kışla piyadeyi ucuzlatır, bir sektör dört birlik alır)
warfront-ui-raise-option = { $unit } - { $supply } ikmal
warfront-ui-raise = Kur
warfront-ui-battles = Muharebeler
warfront-ui-no-battles = Henüz muharebe yok.
warfront-ui-battle-row = { $turn }. tur: { $attacker } → { $sector }
    { $outcome }
warfront-ui-battle-summary = { $attacker }, { $from } üzerinden { $sector } sektörüne saldırdı; savunan: { $defender }. { $minutes } dk önce.
warfront-ui-battle-result = Saldıran için sonuç: { $outcome }. Güç { $attack }, karşısında { $defence }.
warfront-ui-battle-commanders = Saldırıda { $count } ödünç komutan vardı.
warfront-ui-battle-captured = Sektör alındı.
warfront-ui-battle-hold = Sektör dayanıyor, kalan direnç { $hold }.
warfront-ui-battle-attackers = Saldıranlar:
warfront-ui-battle-defenders = Savunanlar:
warfront-ui-battle-nobody = - kimse
warfront-ui-battle-force = - { $name }: { $before } > { $after } asker{ $ships ->
    [0] { "" }
   *[other] , { $ships } > { $shipsAfter } gemi
} ({ $equipment })

warfront-militia = yerel milis
warfront-unit-name = { $unit } No. { $number }
warfront-raised = { $sector } sektöründe birlik kuruldu: { $unit }.
warfront-log-battle = Dış sektörler: { $attacker }, { $sector } sektöründe { $defender } kuvvetlerine saldırdı. Saldıran için sonuç: { $outcome }.
warfront-result-offensive = { $sector } taarruzu: { $outcome }.
warfront-campaign-won = { $faction } dış sektörler savaşını kazandı ve { $prize } cr aldı. Cephe yeniden çiziliyor.

warfront-outcome-decisivevictory = Kesin zafer
warfront-outcome-closevictory = Kıl payı zafer
warfront-outcome-closedefeat = Kıl payı yenilgi
warfront-outcome-decisivedefeat = Kesin yenilgi

warfront-error-unknown = Böyle bir sektör yok.
warfront-error-not-ours = O sektör bizde değil.
warfront-error-bad-target = O sektöre saldırılamaz.
warfront-error-not-linked = Bu sektörler birbirine komşu değil.
warfront-error-no-units = Orada gönderilecek birlik yok.
warfront-error-no-supply = Yeterli ikmal yok.
warfront-error-no-shipyard = Gemi yapacak tersanemiz yok.
warfront-error-already-ordered = O ordu emrini zaten aldı.
warfront-unit-militia = Milis
warfront-unit-line = Hat Piyadesi
warfront-unit-grenadiers = Grenadiyeler
warfront-unit-armour = Zırhlı Tabur
warfront-unit-frigates = Firkateyn Filosu
warfront-equipment-militia = eski tüfekler, ne bulurlarsa
warfront-equipment-line = tüfekler, hafif makineli tüfekler
warfront-equipment-grenadiers = zırhlı giysiler, pompalılar, kapı patlayıcıları
warfront-equipment-armour = zırhlı araçlar, ağır toplar
warfront-equipment-frigates = firkateynler, bordalama timleri

## retinue pda program

retinue-program-name = Maiyet
retinue-ui-unavailable = Fraksiyonun maiyet tutmuyor.
retinue-ui-kind-house = Soylu hane
retinue-ui-kind-party = Parti hücresi
retinue-ui-kind-network = Ağ
retinue-ui-kind-network-tap = Aile
retinue-ui-kind-network-srm = Av hücresi
retinue-ui-kind-network-cmm = Nöbet
retinue-ui-name-placeholder = ad
retinue-ui-rename = Adlandır
retinue-ui-coffers = Kasa: { $amount } cr
retinue-ui-collect = Tahsil et
retinue-ui-roster-house = Maiyet { $count }/{ $max }
retinue-ui-roster-party = Parti üyeleri { $count }/{ $max }
retinue-ui-roster-network = Ajanlar { $count }/{ $max }
retinue-ui-roster-network-tap = Akrabalar { $count }/{ $max }
retinue-ui-roster-network-srm = Avcılar { $count }/{ $max }
retinue-ui-roster-network-cmm = Gönüllüler { $count }/{ $max }
retinue-ui-npc = { $name }, { $role }, sv { $level }
retinue-ui-npc-stats = { $xp }/{ $next } tp | silah { $weapon } zırh { $armor } teçhizat { $kit }
retinue-ui-npc-stats-max = azami seviye | silah { $weapon } zırh { $armor } teçhizat { $kit }
retinue-ui-ready = Hazır
retinue-ui-on-mission = Görevde: { $mission }
retinue-ui-back-in = dönüşe { $time }
retinue-ui-recovering = İyileşiyor, { $time }
retinue-ui-lent = Fraksiyona ödünç verildi
retinue-ui-deployed = Sektörde, seninle
retinue-ui-recall = Eve gönder
retinue-ui-summon = Çağır
retinue-ui-dismiss = Kov
retinue-ui-send = Gönder
retinue-ui-upgrade-max = { $what } azami
retinue-ui-upgrade-weapon = Silah
retinue-ui-upgrade-armor = Zırh
retinue-ui-upgrade-kit = Teçhizat
retinue-ui-recruit = İşe al
retinue-ui-requests = Fraksiyon talepleri
retinue-ui-no-requests = Yönetim kimseyi istemiyor.
retinue-ui-duties = Saha görevleri
retinue-ui-duties-hint = Fraksiyondan herkes katkı yapabilir. Ödeme katkıya göre paylaşılır.
retinue-ui-duty-reward = Paylaşılacak { $reward } cr{ $supply ->
    [0] {""}
   *[other] , { $supply } ikmal
}{ $treasury ->
    [0] {""}
   *[other] , hazineye { $treasury } cr
}. Şimdiye kadarki payın: { $mine }
retinue-ui-duty-leaves = { $time } sonra değişir
faction-duty-hunt = Düşmanları temizle
faction-duty-purge = Sektörü düşmanlardan arındır
faction-duty-capture = Bir bölge ele geçir
faction-duty-repel = Toprağımıza yapılan baskını püskürt
faction-duty-operations = Operasyonları sonuçlandır
faction-duty-trade = Ticaret malı sat
faction-duty-depot = İkmal depolarımızda yabancılara hizmet ver
faction-duty-roundend-header = [color=lightskyblue]Bu vardiyanın saha görevleri[/color]
faction-duty-roundend-faction = { $faction }: { $count } görev tamamlandı
faction-duty-roundend-top = { $name } ({ $faction }) görevlerden { $amount } cr kazandı
retinue-ui-standing = İtibar { $rank }/{ $max }, liyakat { $merit }{ $next ->
    [0] {""}
   *[other] /{ $next }
}, alım ve teçhizatta %{ $discount } indirim
retinue-log-standing = Fraksiyondaki itibarın { $rank } kademesine yükseldi.
faction-duty-paid = Görev tamamlandı: { $duty }. Payın olan { $amount } cr hesabına yatırıldı.
faction-duty-done = Görev tamamlandı: { $duty }. { $people } kişiye { $paid } cr ödendi, hazineye { $treasury } cr{ $supply ->
    [0] {""}
   *[other] , cepheye { $supply } ikmal
}.
retinue-ui-request-detail = { $leader } seviye { $level }+ istiyor, { $reward } cr ödüyor, { $slots } kişi daha gerekli
retinue-ui-request-leaves = { $time } sonra yola çıkıyor
retinue-ui-lend = Ödünç ver
retinue-ui-log = Kayıt

retinue-companion-name = { $name } ({ $house })

retinue-error-unknown = Olmadı.
retinue-error-busy = Şu an müsait değil.
retinue-error-collect = Tahsil edilecek bir şey yok ya da banka hesabın yok.
retinue-error-full = Daha fazla kişiye yer yok. En fazla iki.
retinue-error-funds = Hesabında yeterli para yok.
retinue-error-level = Bunun için yeterince tecrübeli değil.
retinue-error-maxed = Zaten en iyisi.
retinue-error-name = Kullanılabilir bir ad değil.
retinue-error-no-body = Bu kişi saha işi yapmaz.
retinue-error-deployed = Adamlarından çok fazlası zaten dışarıda.
retinue-error-squad-full = Mangan dolu, eskortlar dahil en fazla iki kişi. Önce birini gönder.
retinue-error-ground = Podlar yalnızca fraksiyonunun istasyonuna ya da tuttuğu toprağa iner.
retinue-error-not-deployed = Sektörde değil.
retinue-error-down = Geri çekilemeyecek kadar ağır yaralı.
retinue-error-request-gone = Bu talep kapandı.
retinue-error-request-level = Daha tecrübeli birini istediler.
retinue-error-request-unpaid = Hazine ödülü karşılayamıyor.

retinue-log-recruited = { $name } aramıza katıldı, görevi: { $role }.
retinue-log-mission-good = { $name } görevden döndü ({ $mission }): başarılı, { $reward } cr.
retinue-log-mission-bad = { $name } görevden döndü ({ $mission }): başarısız.
retinue-log-mission-hurt = { $name } görevden yaralı döndü ({ $mission }).
retinue-log-mission-dead = { $name } görevden dönmedi ({ $mission }).
retinue-log-lent-good = { $name } fraksiyon operasyonundan döndü, başarılı. { $reward } cr ödendi.
retinue-log-lent-bad = { $name } fraksiyon operasyonundan döndü, başarısız. { $reward } cr ödendi.
retinue-log-lent-hurt = { $name } fraksiyon operasyonundan yaralı döndü.
retinue-log-lent-dead = { $name } fraksiyon operasyonunda öldürüldü.
retinue-log-lent-called-off = { $name } döndü, fraksiyon operasyonu iptal edildi. Ödeme yapılmadı.
retinue-log-fallen = { $name } yere serildi ve dışarı taşındı. Uzun süre yok.
retinue-log-killed = { $name } öldürüldü ve artık yok.

retinue-role-field-agent = Saha ajanı
retinue-role-operative = Operatif
retinue-role-analyst = Analist
retinue-role-sleeper = Uyuyan ajan
retinue-role-commissar = Komiser
retinue-role-agitator = Ajitatör

retinue-mission-drill = Talim
retinue-mission-patrol = Devriye
retinue-mission-estate = Aidat topla
retinue-mission-escort = Konvoy eskortu
retinue-mission-raid = Karakol baskını
retinue-mission-frontline = Cephe nöbeti
retinue-mission-course = Eğitim kursu
retinue-mission-courier = Kurye seferi
retinue-mission-shadow = Hedefi gölge gibi izle
retinue-mission-market = Piyasalarda çalış
retinue-mission-infiltrate = Sızma
retinue-mission-deepcover = Derin gizlilik
retinue-mission-party-drill = Milis talimi
retinue-mission-party-patrol = İşçi devriyesi
retinue-mission-party-dues = Parti aidatı topla
retinue-mission-party-agitation = Ajitasyon
retinue-mission-party-convoy = Yardım konvoyunu koru
retinue-mission-party-purge = Sabotajcıların kökünü kazı
retinue-mission-party-front = Cephede gönüllü müfreze

## warfront intel

faction-ops-infiltrate = Sektöre sızma
warfront-ui-unknown = Bu sektör hakkında istihbarat yok. Burada ne durduğunu bilmemiz için önce ajanların içeri girmesi gerekir.
warfront-ui-intel-turns = Rapor { $turns } tur daha geçerli.
warfront-ui-defence-unknown = Savunma %{ $defence }, direnç bilinmiyor
warfront-ui-infiltrate = Sız ({ $supply } ikmal, %{ $chance }, { $time })
warfront-ui-infiltrate-note = Her başarı bir parça daha getirir: önce kimin bayrağı olduğu ve ne tür bir yer olduğu, sonra savunma ve direnç, sonra birlik sayısı, en son tam savaş düzeni. Parçalar { $turns } tur geçerli kalır. Hatlarımızdan uzaklaştıkça süre uzar. Kalelere, bir fraksiyonun kendi ana bölgesine ve hele başkentine sızmak çok zordur. Yakalanırlarsa sektörün sahibi haberdar olur. Üyelerin ödünç verdiği adamlar başarı şansını artırır.
warfront-ui-infiltrating = Ajanlar yolda.
warfront-ui-battle-result-hidden = Saldıran için sonuç: { $outcome }.
warfront-ui-battle-hidden = Bizden kimse orada değildi, ayrıntı yok.
warfront-error-already-infiltrating = Ajanlar zaten oraya gidiyor.
warfront-error-no-room = Hiçbir sektörümüzde bir birliğe daha yer yok.
warfront-notify-agents-caught = { $sector } sektöründe ajanlar yakalandı. İz şuraya çıkıyor: { $faction }.
warfront-notify-agents-unknown = { $sector } sektöründe ajanlar yakalandı. Kimin gönderdiği bilinmiyor.
warfront-result-infiltrate-good = Ajanlarımız { $sector } sektörünün içinde: tablonun { $level }/{ $top } parçası artık elimizde. Önümüzdeki { $turns } tur rapor gelecek.
warfront-result-infiltrate-bad = Ajanlarımız { $sector } sektöründen hiç rapor vermedi.
warfront-report-sector = { $sector }: sahibi { $owner }, { $units } birlik, { $soldiers } asker, { $ships } gemi, direnç { $hold }/{ $max }.

## missions out on the map

warfront-ui-distance = Taypan'dan { $hops } sıçrama uzakta
retinue-ui-site-option = { $sector } ({ $kind }, { $owner }, { $hops } sıçrama)
retinue-ui-mission-detail = { $time }, %{ $chance }, { $xp } tp, { $reward } cr
retinue-ui-no-site = Şu an haritada bu göreve uyan bir yer yok.
retinue-mission-at = { $mission }, { $sector }
retinue-error-site = Bu görev orada yapılamaz.
retinue-log-scouted = { $name }, { $sector } hakkında rapor getirdi.

## outer map places

warfront-ui-headquarters-of = Genel merkez: { $owner }.
warfront-ui-headquarters = Savaşın dışında, kendi hatlarının ucunda. Ne üzerine ne de içinden ordu geçer. Ajanları hatlar boyunca yola çıkar ve oradan ağ kurar.
warfront-sector-crescent = Taypan

## warfront fog, intel pieces and the map legend
warfront-ui-overview = Genel durum
warfront-ui-selected = Seçili sektör
warfront-ui-selected-name = Seçili: { $sector }
warfront-ui-select-hint = Burada görmek için haritada bir sektöre tıkla.
warfront-ui-orders = Emirler
warfront-ui-intel = İstihbarat: { $level }/{ $max } parça
warfront-ui-intel-next-1 = Sonraki parça: burada kimin bayrağı var ve ne tür bir yer.
warfront-ui-intel-next-2 = Sonraki parça: savunması ve direnci.
warfront-ui-intel-next-3 = Sonraki parça: burada kaç birlik var.
warfront-ui-intel-next-4 = Sonraki parça: tam savaş düzeni, her birlik ve gücü.
warfront-ui-fog = Sis içinde. Burada kimin bayrağı olduğunu ya da ne bulunduğunu bilen yok. Ajan gönder.
warfront-ui-unit-count = Burada { $units } birlik var, ne oldukları henüz bilinmiyor.
warfront-owner-unknown = bilinmiyor
warfront-legend-show = Açıklama
warfront-legend-title = Açıklama (gizlemek için tıkla)
warfront-legend-crescent = Taypan, roundun oynandığı yer
warfront-legend-fog = sis içinde, hiçbir şey bilinmiyor
warfront-legend-units = konuşlu birlik sayısı (en fazla 4), ? = sayılmadı
warfront-legend-hold = kalan direnç, sıfırda düşer
warfront-legend-pending = yoldaki taarruzumuz
warfront-legend-agents = yoldaki ajanlarımız
warfront-legend-attack = son iki turdaki saldırı, kalın = ele geçirildi
warfront-legend-march = yürüyen ordumuz
warfront-report-sector-flag = { $sector }: { $owner } elinde, { $kind }. ({ $level }/{ $top }. parça)
warfront-report-sector-works = { $sector }: { $owner } elinde, { $kind }, direnç { $hold }/{ $max }. ({ $level }/{ $top }. parça)
warfront-report-sector-count = { $sector }: { $owner } elinde, { $kind }, direnç { $hold }/{ $max }, { $units } birlik. ({ $level }/{ $top }. parça)

faction-ops-ui-personnel-closed = { $arrow } Üyelerden ajan iste
faction-ops-ui-personnel-set = { $arrow } Ajanlar: { $count } kişi, { $invited } kişi adıyla davetli
faction-ops-ui-personnel-hint = Üyeler PDA'larındaki Maiyet programından cevap verir. Operasyon onları en fazla 5 dakika bekler, ya da Yolda listesinden erken başlatabilirsin.
faction-ops-ui-invite-heading = Adıyla davet et (mesaj gider):
faction-ops-ui-invite-none = Vardiyada bizden başka kimse yok.
faction-ops-ui-member = { $name } - en iyi seviye { $level }, { $free } boşta
faction-ops-ui-member-busy = { $name } - şu an boşta kimse yok
faction-ops-ui-invited = davetli: { $names }
faction-ops-ui-invite = Davet et
faction-ops-error-invite = Bizimle vardiyada değil ya da zaten davet edildi.
faction-ops-notify-invite = { $leader } SENDEN { $operation } için birini istiyor: seviye { $level }+, kişi başı { $reward } kr. PDA'ndaki Maiyet programını aç ve birini ödünç ver.
faction-ops-popup-invite = Fraksiyonun adamlarından birini istiyor. PDA'na bak.
retinue-ui-request-invited = { $leader } seni adınla davet etti
faction-ops-ui-flow = Verilen operasyonlar önce burada bekler (adam istendiyse toplanma), sonra yola çıkar. Sonuç sağdaki Raporlar'a düşer ve fraksiyon telsizinden duyurulur.
faction-ops-deliver-trade = Alacağın: sefer dönünce { $price } cr sermaye için { $low }-{ $high } cr, ödeyene geri. Kötü giderse sermayenin sadece bir kısmı döner.
faction-ops-deliver-intel = Alacağın: o fraksiyon hakkında 1 istihbarat (bazen 2) ve hazinesi, üyeleri, toprakları üzerine bir rapor. Kirli operasyonlar bu istihbaratı harcar. Başarısız olursa ajanları kimin gönderdiğini öğrenebilirler.
faction-ops-deliver-embezzle = Alacağın: hazinelerinin onda biri, en fazla { $amount } cr, doğrudan bizim hazineye.
faction-ops-deliver-sabotageworks = Alacağın: o bölgedeki üretim { $amount } dakika durur.
faction-ops-deliver-sabotagedefences = Alacağın: o bölgedeki taretler ve atış kontrolü { $amount } dakika kapanır.
faction-ops-deliver-sabotagesupply = Alacağın: o fraksiyon en fazla { $amount } ikmal kaybeder, yoldaki her şeyi 5 dakika gecikir.
faction-ops-deliver-assault = Alacağın: o bölgeye iniş kapsülleriyle { $amount } paralı asker.
faction-ops-deliver-reinforce = Alacağın: ana istasyondaki mainframe yanına ya da seçilen bölgeye iniş kapsülleriyle { $amount } asker.
faction-ops-deliver-arms = Alacağın: ana istasyondaki mainframe yanına, seçilen silahlarla ({ $guns }) ve yedek şarjörleriyle bir sandık.
faction-ops-deliver-personnel = Alacağın: ana istasyondaki mainframe yanına kapsülle { $amount } asker. Sipariş verene katılırlar.
faction-ops-deliver-naval = Alacağın: seçilen bölgenin üstünde { $amount } devriye dronu.
faction-ops-deliver-funding = Alacağın: hazineye { $amount } cr.
faction-ops-deliver-offensive = Sonuç: savaş cephe haritasında olur.
faction-ops-deliver-oreshipment = Alacağın: ana istasyondaki mainframe yanına { $crates } cevher sandığı, stoktaki her 30 cevher için bir tane, en fazla { $amount }.
faction-ops-deliver-infiltrate = Sonuç: o sektör hakkında bir parça daha istihbarat, Raporlar'a bak.
warfront-ui-turn-short = sonraki tur { $time }
warfront-ui-overview-of = { $faction } harp odası
warfront-ui-supply-bar = İkmal
warfront-ui-ore-bar = Cevher
warfront-ui-income-short = Her tur: +{ $credits } kr, +{ $ore } cevher, +{ $supply } ikmal
warfront-ui-income-note = Kredi yalnızca bizden biri vardiyadayken gelir. İkmal birlik, taarruz ve dışarıdan destek için harcanır.
warfront-ui-score-short = { $sectors } sektör, { $wins } zafer
warfront-ui-score-note = Her tarafın tuttuğu sektörler ve kazandığı seferler. Sektörü kalmayan taraf seferi kaybeder.
warfront-ui-network-bar = Ağ
warfront-ui-network-income = Ağlarımız turda { $credits } kr sızdırıyor.
warfront-ui-network-note = Ajanlar karargâhımızdan hatları boyunca yola çıkar. Başarılı her sızma geride bir ağ bırakır (en fazla { $max }) ve sonraki sektörlere oradan ulaşılır. Ağlar sektörlerini gözler ve ticaretinden biraz sızdırır.
warfront-ui-owner-unknown = bayrak bilinmiyor
warfront-ui-capital = başkent
warfront-ui-jumps = { $hops } atlama uzakta
warfront-ui-fog-short = Sis içinde. Ajan gönder.
warfront-ui-yield-short = Turda { $credits } kr, { $ore } cevher, { $supply } ikmal verir
warfront-ui-region-short = Bölge { $region }, tamamı: { $owner }
warfront-ui-intel-label = İstihbarat
warfront-ui-intel-turns-short = { $turns } tur daha geçerli
warfront-ui-intel-network = ağımız burada
warfront-ui-units-show = Birlikler
warfront-ui-units-hide = Gizle
warfront-ui-out-of-network = Menzil dışı. Ajanlarımız yalnızca karargâhın ya da bir ağımızın yanındaki sektörlere gidebilir.
warfront-ui-infiltrate-short = Sız ({ $cost })
warfront-ui-attack-short = Saldır ({ $supply } ikmal)
warfront-ui-raise-title = Birlik kur
warfront-ui-battles-show = Göster
warfront-ui-battles-hide = Gizle
warfront-ui-battles-count = Savaşlar ({ $count })
warfront-ui-battle-losses = Saldıranlar { $attackers }. Savunanlar { $defenders }.
warfront-ui-battle-side = { $units } birlikte { $before } > { $after } asker
warfront-error-out-of-network = Ajanlarımız henüz oraya ulaşamaz.
warfront-move-mustering = { $name }: adam bekleniyor, { $time }
warfront-move-underway = { $name }: { $time } kaldı
warfront-legend-front = iki taraf arası cephe hattı
warfront-legend-support = yoldaki desteğimiz
warfront-legend-caravan = kervanımız
warfront-legend-network = ajan ağımız
warfront-ui-infiltrate-odds = Başarı şansı %{ $chance }, süre { $time }
warfront-ui-units-note = Birlik tek bir asker değil, bütün bir kıtadır: milis yaklaşık 30 asker, hat piyadesi 35, grenadiyer 30, zırhlı 20 mürettebat, fırkateyn 15 mürettebat ve 3 gemi. Yüzde, birliğin ne kadarının ayakta olduğudur. Bir sektöre en fazla { $max } birlik sığar.
faction-ops-error-invite-leader = Sadece operasyonu veren kişi adam davet edebilir.

warfront-ship-name = { $ship } #{ $number }
warfront-ship-laid-down = { $ship }, { $sector } tersanesinde kızağa kondu.
warfront-error-no-yard = Gemiler yalnızca başkentimizde ya da elimizdeki bir tersane sektöründe yapılır.
warfront-error-unknown-ship = Tersanelerimiz bu gövdeyi yapmıyor.
warfront-error-slips-full = Bütün kızaklar dolu, bir geminin denize inmesini bekle.
warfront-ui-ship-count = Yörüngede { $ships } savaş gemisi var, ne oldukları henüz bilinmiyor.
warfront-ui-fleet = Filo: { $ships }/{ $max } gemi, güç { $power }
warfront-ui-fleet-note = Bir sektöre saldırıldığında önce filolar çarpışır. Yörüngeyi kaybeden çekilir: püskürtülen saldırgan kimseyi indiremez, püskürtülen savunan inişi durduramaz. Gemiler kara birliklerini de taşır: gemisiz yalnızca 2 birlik saldırıya geçebilir, her orta gemi 1, her büyük gemi 2 birlik daha taşır.
warfront-ui-ship = { $name } - %{ $strength }{ $veterancy ->
    [0] { "" }
   *[other] , kıdem { $veterancy }
}
warfront-ui-ship-detail = Filo gücü { $power }, saldırıya { $transport } birlik daha taşır, Taypan'a getirilince { $crew } kişi biner.
warfront-ui-deploy = Taypan'a getir
warfront-ui-deploy-note = Bu gemiyi cepheden çek ve seçeceğin mürettebatla roundun oynandığı sektöre getir.
warfront-ui-yards-title = Tersaneler
warfront-ui-yards-note = Savaş gemileri başkentimizde ya da elimizdeki bir tersane sektöründe kızağa konur. Bol ikmal ve cevher harcar, büyük gövdeler bunun bir buçuk katını; boyuna göre 1-3 turda biter. Amiral gemisi 6 turda biter ve bir tarafın uçan ya da kızakta olan tek bir amiral gemisi olabilir. Aynı anda üç gemi kızakta olabilir, düşen tersane üzerindekini kaybeder.
warfront-ui-slip = { $sector } tersanesinde { $ship }: { $turns } tur kaldı
warfront-ui-no-yard = Gemi yapacak başkentimiz ya da tersanemiz yok.
warfront-ui-hull-option = { $ship } - { $supply } ikmal, { $ore } cevher, { $turns } tur
warfront-error-flagship = Zaten uçan ya da kızakta bir amiral gemimiz var. Aynı anda yalnızca bir tane olabilir.
warfront-ui-hull-option-flagship = { $ship } (amiral gemisi) - { $supply } ikmal, { $ore } cevher, { $turns } tur
warfront-ui-yard-option = { $sector } tersanesi
warfront-ui-build = Kızağa koy
warfront-ui-space-won = Filo savaşı kazanıldı ({ $defenders } gemiye karşı { $attackers } gemimiz), çıkarma yapıldı.
warfront-ui-space-lost = Filo savaşı kaybedildi ({ $defenders } gemiye karşı { $attackers } gemi), kimse inemedi.
warfront-ui-space-won-hidden = Saldıran filo yörüngede kazandı.
warfront-ui-space-lost-hidden = Saldıran filo püskürtüldü, çıkarma olmadı.
warfront-legend-ships = yörüngedeki savaş gemileri

faction-ops-ship-deployment = Savaş gemisini Taypan'a getir
faction-ops-deliver-shipdeployment = Varış: gemi FTL'den ana istasyona yanaşmış olarak çıkar, mürettebat dümen başında.
faction-ops-result-ship = { $ship }, { $count } kişiyle ana istasyonda FTL'den çıktı. { $leader } komutayı almaya çağrıldı.
warfront-error-no-ship = O gemi artık sektörlerimizin üstünde değil.
warfront-error-crew = Gemideki her koltuğa bir asker rolü ve kademe seçilmeli.
warfront-error-no-crew = O sektörde mürettebat çıkaracak kadar asker yok.
warfront-ui-deploy-heading = { $ship } mürettebatı: { $seats } kişi. İlk koltuk sana kaptan olarak önerilir, kalanlar hayaletlere, kimsenin almadığı kişiler NPC olarak senin peşinden gelir.
warfront-ui-seat-captain = { $number }. koltuk, kaptan ({ $price } kr)
warfront-ui-seat-crew = { $number }. koltuk, mürettebat ({ $price } kr)
warfront-ui-deploy-cost = Mürettebat { $price } kr, buradaki { $soldiers } askerden { $seats } kişi
warfront-ui-deploy-cost-note = Gemi cepheden kalıcı olarak ayrılır. Mürettebat bu sektördeki askerlerden çıkar, teçhizat krediyle ödenir. Kıdemliler ağır hardsuit giyer, elitler kendi tarafının en iyi hardsuitini ve bir vibro bıçak taşır.
warfront-ui-deploy-send = Gönder
warfront-ui-deploy-cancel = Vazgeç
warfront-error-warship-limit = Bu raunt Taypan'a daha fazla savaş gemisi getirilemez.
warfront-ui-deploy-limit = Bu raunt savaş gemisi: { $max } hakkın { $left } tanesi kaldı
warfront-ui-deploy-limit-note = Bir taraf bir rauntta Taypan'a { $max } savaş gemisi getirebilir, yolda olanlar da sayılır. Biri yola çıkınca sonraki { $minutes } dakika bekler.
warfront-ui-deploy-wait = Sonraki savaş gemisi { $time } sonra yola çıkabilir.
warfront-legend-warship = Taypan'a gelen savaş gemimiz
ship-crew-tier-standard = Standart
ship-crew-tier-veteran = Kıdemli
ship-crew-tier-elite = Elit
warship-crew-role-name = { $ship } mürettebatı
warship-crew-role-desc = { $name }, dış savaştan yeni gelen { $ship } savaş gemisinde. Kaptanı takip et.
warship-crew-role-rules = Fraksiyonunun savaş gemisinde mürettebatsın. Tarafına hizmet et ve gemiyi yöneteni dinle.
warship-command-title = Savaş gemin geldi
warship-command-text = { $ship } ana istasyona yanaştı. { $name } olarak komutayı almak ister misin?
warship-command-note = Kendi karakterin olduğu yerde uyur. "Bedenine dön" eylemi seni geri getirir, kaptan ölürse de orada uyanırsın. Hayır dersen koltuk hayaletlere gider.
warship-command-accept = Komutayı al
warship-command-deny = Şimdi değil
warship-command-taken = Komuta sende. Kimsenin almadığı mürettebat senin peşinden gelecek.
warship-command-back = Kendi bedeninde uyanıyorsun.
warship-command-no-body = Kendi bedenin artık yok, dönecek yer kalmadı.

## arms shipment picks

faction-ops-ui-arms-order = Sipariş ({ $count }/{ $max })
faction-ops-ui-arms-line = { $caliber }, { $ammo } yedek şarjör, { $price } cr
faction-ops-error-arms-none = Sevkiyat için en az bir silah seç.
faction-ops-error-arms-many = Bir sevkiyatta en fazla üç silah.

## personal operations on the retinue pda program

retinue-ui-tab-roster = Maiyet
retinue-ui-tab-personal = Kişisel op.
retinue-ui-personal = Kişisel operasyonlar
retinue-ui-personal-hint = Kendi adamların kendi işin için, vardiyadaki herkese karşı, dost ya da düşman. Zor ve tehlikeli: yakalanırlarsa hedef duyar ve adını öğrenebilir. Hedef hakkında dosya varsa her şey kolaylaşır.
retinue-ui-personal-option = { $operation } (sv { $level }+)
retinue-ui-personal-needs = Seviye { $level }{ $rank ->
    [0] {""}
   *[other] , itibar { $rank }
} gerekir. { $price } cr tutar, { $time } sürer.
retinue-ui-personal-who = Hedef
retinue-ui-personal-by = Ajan
retinue-ui-personal-target = { $name } ({ $faction }), koruma { $guard }
retinue-ui-personal-target-filed = { $target }, dosyalı
retinue-ui-personal-nobody = Adamlarından kimse boşta değil.
retinue-ui-personal-no-targets = Peşine düşülecek kimse yok.
retinue-ui-personal-chance = Şans %{ $chance }, yakalanırsa yaralanma %{ $risk }, adını ele verme %{ $exposure }.
retinue-ui-personal-send = Gönder
retinue-ui-personal-cooldown = Tekrar { $time } sonra
retinue-ui-personal-underway = Süren
retinue-ui-personal-away = { $name }: { $operation }
retinue-ui-personal-against = { $operation }: { $target }
retinue-ui-personal-files = Dosyalar
retinue-ui-personal-file-left = { $time } geçerli

retinue-personal-dossier = Dosya
retinue-personal-dossier-desc = Bir süre izle: parası, adamları, nerede olduğu. Sonraki bir saat ona karşı diğer tüm operasyonlar kolaylaşır.
retinue-personal-smear = Karalama
retinue-personal-smear-desc = Doğru kulaklara dedikodu. Hedef fraksiyonundaki itibarının dörtte birini kaybeder.
retinue-personal-theft = Hesap soygunu
retinue-personal-theft-desc = Banka hesabına gir ve onda birini al, en fazla 20000 cr. Para senin kasana gelir.
retinue-personal-assassination = Suikast
retinue-personal-assassination-desc = Yavaş bir zehir. Bir sıhhiyeci ona dylovene vermezse birkaç dakikada öldürür.

retinue-error-personal-rank = Fraksiyondaki itibarın bunun için çok düşük.
retinue-error-personal-round = Sadece vardiya sürerken.
retinue-error-personal-cooldown = Bunu az önce sipariş ettin.
retinue-error-personal-target = O kişi ortalarda yok.
retinue-error-personal-shielded = Biri az önce bunu denedi, tetikte.
retinue-error-personal-no-account = Girilecek bir hesabı yok.
retinue-error-personal-no-standing = Mahvedilecek bir itibarı yok.

retinue-log-personal-cold = { $name } izini kaybetti: { $target }. { $operation } iptal, para kasaya döndü.
retinue-log-personal-bad = { $name } yakalandı ({ $operation }, hedef { $target }) ama kaçtı.
retinue-log-personal-hurt = { $name } yakalandı ({ $operation }, hedef { $target }) ve yaralı döndü.
retinue-log-personal-dead = { $name } yakalandı ({ $operation }, hedef { $target }) ve geri dönmedi.
retinue-log-personal-dossier = { $name } izledi, hedef { $target }: { $faction }, bankada { $balance } cr, kendi adamı { $people } (en iyisi sv { $level }), son görüldüğü yer { $place }.
retinue-log-personal-theft = { $name } hesaba girdi, hedef { $target }: kasada { $amount } cr.
retinue-log-personal-theft-empty = { $name } hesaba girdi, hedef { $target }, ama alınacak bir şey yoktu.
retinue-log-personal-smear = { $name } karalama yaptı, hedef { $target }: { $loss } liyakat gitti.
retinue-log-personal-poison = { $name } zehri verdi, hedef { $target }.
retinue-log-standing-lost = Fraksiyondaki itibarın { $rank } seviyesine düştü.
retinue-log-roster-cut = { $name } ücretini alıp ayrıldı, artık sadece iki kişi hizmet edebilir. İşe alma parası kasaya döndü.

retinue-personal-open-space = açık uzay
retinue-personal-no-faction = fraksiyonsuz
retinue-personal-exposed = Arkasında kimin olduğu kulağına geldi: { $name }.
retinue-personal-caught-dossier = Birinin seni izlediğini fark ettin.
retinue-personal-caught-theft = Biri banka hesabına girmeye çalışırken yakalandı.
retinue-personal-caught-smear = Biri senin hakkında yalan yayıyordu. Tutmadı.
retinue-personal-caught-assassination = Bir suikastçı peşine düştü ve durduruldu.
retinue-personal-victim-theft = Hesabından başkası tarafından { $amount } cr çekildi.
retinue-personal-victim-smear = Hakkında dedikodular dolaşıyor. Fraksiyonunda { $loss } liyakat kaybettin.
retinue-personal-victim-poison = Boynunda keskin bir sızı. Dudakların uyuşuyor.

reagent-name-tetrodotoxin = tetrodotoksin
reagent-desc-tetrodotoxin = Bir sinir zehri. Yavaştır ama tedavi edilmezse öldürür.
reagent-effect-tetrodotoxin-numb = Parmakların uyuşuyor.
