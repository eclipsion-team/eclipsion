-create-3rd-person = oluşturur
-cause-3rd-person = neden olur
-satiate-3rd-person = giderir
reagent-effect-guidebook-create-entity-reaction-effect =
    { $amount ->
        [1] bir {$entname}
        *[other] {$amount} adet {$entname}
    } oluşturur
reagent-effect-guidebook-explosion-reaction-effect =
    Bir patlamaya neden olur
reagent-effect-guidebook-emp-reaction-effect =
    Bir elektromanyetik darbeye neden olur
reagent-effect-guidebook-foam-area-reaction-effect =
    Büyük miktarda köpük oluşturur
reagent-effect-guidebook-smoke-area-reaction-effect =
    Büyük miktarda duman oluşturur
reagent-effect-guidebook-satiate-thirst =
    { $relative ->
        [1] Susuzluğu ortalama hızda giderir
        *[other] Susuzluğu ortalamanın {NATURALFIXED($relative, 3)} katı hızda giderir
    }
reagent-effect-guidebook-satiate-hunger =
    { $relative ->
        [1] Açlığı ortalama hızda giderir
        *[other] Açlığı ortalamanın {NATURALFIXED($relative, 3)} katı hızda giderir
    }
reagent-effect-guidebook-health-change =
    { $healsordeals ->
        [heals] İyileştirir:
        [deals] Hasar verir:
        *[both] Sağlığı değiştirir:
    } { $changes }
reagent-effect-guidebook-status-effect =
    { $type ->
        [add]   En az {NATURALFIXED($time, 3)} saniye boyunca birikimli olarak {LOC($key)} etkisine neden olur
        *[set]  En az {NATURALFIXED($time, 3)} saniye boyunca birikimsiz olarak {LOC($key)} etkisine neden olur
        [remove]{LOC($key)} etkisinden {NATURALFIXED($time, 3)} saniye kaldırır
    }
reagent-effect-guidebook-activate-artifact =
    Bir eseri etkinleştirmeye çalışır
reagent-effect-guidebook-set-solution-temperature-effect =
    Çözelti sıcaklığını tam olarak {NATURALFIXED($temperature, 2)}k değerine ayarlar
reagent-effect-guidebook-adjust-solution-temperature-effect =
    Çözelti { $deltasign ->
                [1] en fazla {NATURALFIXED($maxtemp, 2)}k
                *[-1] en az {NATURALFIXED($mintemp, 2)}k
            } olana kadar { $deltasign ->
                [1] çözeltiye ısı ekler
                *[-1] çözeltiden ısı çeker
            }
reagent-effect-guidebook-adjust-reagent-reagent =
    { $deltasign ->
        [1] Çözeltiye {NATURALFIXED($amount, 2)}u {$reagent} ekler
        *[-1] Çözeltiden {NATURALFIXED($amount, 2)}u {$reagent} çıkarır
    }
reagent-effect-guidebook-adjust-reagent-group =
    { $deltasign ->
        [1] Çözeltiye {$group} grubundaki reaktiflerden {NATURALFIXED($amount, 2)}u ekler
        *[-1] Çözeltiden {$group} grubundaki reaktiflerden {NATURALFIXED($amount, 2)}u çıkarır
    }
reagent-effect-guidebook-adjust-temperature =
    { $deltasign ->
        [1] İçinde bulunduğu bedene {POWERJOULES($amount)} ısı ekler
        *[-1] İçinde bulunduğu bedenden {POWERJOULES($amount)} ısı çeker
    }
reagent-effect-guidebook-chem-cause-disease =
    { $disease } hastalığına neden olur
reagent-effect-guidebook-chem-cause-random-disease =
    { $diseases } hastalıklarına neden olur
reagent-effect-guidebook-jittering =
    Titremeye neden olur
reagent-effect-guidebook-chem-clean-bloodstream =
    Kan dolaşımını diğer kimyasallardan arındırır
reagent-effect-guidebook-cure-disease =
    Hastalıkları iyileştirir
reagent-effect-guidebook-cure-eye-damage =
    { $deltasign ->
        [1] Göz hasarı verir
        *[-1] Göz hasarını iyileştirir
    }
reagent-effect-guidebook-chem-vomit =
    Kusmaya neden olur
reagent-effect-guidebook-create-gas =
    { $moles } mol { $gas } oluşturur
reagent-effect-guidebook-drunk =
    Sarhoşluğa neden olur
reagent-effect-guidebook-electrocute =
    Metabolize edeni {NATURALFIXED($time, 3)} saniye boyunca elektrik çarpar
reagent-effect-guidebook-extinguish-reaction =
    Ateşi söndürür
reagent-effect-guidebook-flammable-reaction =
    Yanıcılığı artırır
reagent-effect-guidebook-ignite =
    Metabolize edeni tutuşturur
reagent-effect-guidebook-make-sentient =
    Metabolize edeni bilinçli hâle getirir
reagent-effect-guidebook-make-polymorph =
    Metabolize edeni bir { $entityname } varlığına dönüştürür
reagent-effect-guidebook-modify-bleed-amount =
    { $deltasign ->
        [1] Kanamayı başlatır
        *[-1] Kanamayı azaltır
    }
reagent-effect-guidebook-modify-blood-level =
    { $deltasign ->
        [1] Kan seviyesini artırır
        *[-1] Kan seviyesini düşürür
    }
reagent-effect-guidebook-paralyze =
    Metabolize edeni en az {NATURALFIXED($time, 3)} saniye boyunca felç eder
reagent-effect-guidebook-movespeed-modifier =
    Hareket hızını en az {NATURALFIXED($time, 3)} saniye boyunca {NATURALFIXED($walkspeed, 3)}x değiştirir
reagent-effect-guidebook-reset-narcolepsy =
    Narkolepsiyi geçici olarak uzak tutar
reagent-effect-guidebook-wash-cream-pie-reaction =
    Yüzdeki kremalı turtayı temizler
reagent-effect-guidebook-cure-zombie-infection =
    Süregelen bir zombi enfeksiyonunu iyileştirir
reagent-effect-guidebook-cause-zombie-infection =
    Bir bireye zombi enfeksiyonu bulaştırır
reagent-effect-guidebook-innoculate-zombie-infection =
    Süregelen bir zombi enfeksiyonunu iyileştirir ve gelecekteki enfeksiyonlara karşı bağışıklık sağlar
reagent-effect-guidebook-reduce-rotting =
    {NATURALFIXED($time, 3)} saniyelik çürümeyi geri yeniler
reagent-effect-guidebook-missing =
    Henüz kimse bu etkiyi yazmadığı için bilinmeyen bir etkiye neden olur
reagent-effect-guidebook-change-glimmer-reaction-effect =
    Parıltı sayısını {$count} puan değiştirir
reagent-effect-guidebook-chem-remove-psionic =
    Psionik güçleri kaldırır
reagent-effect-guidebook-chem-reroll-psionic =
    Farklı bir psionik güç edinme şansı verir
reagent-effect-guidebook-add-moodlet =
    Ruh hâlini {$amount}
    { $timeout ->
        [0] süresiz olarak
        *[other] {$timeout} saniye boyunca
    } değiştirir
reagent-effect-guidebook-remove-moodlet =
    {$name} ruh hâli etkisini kaldırır.
reagent-effect-guidebook-purge-moodlets =
    Kalıcı olmayan tüm etkin ruh hâli etkilerini kaldırır.
reagent-effect-guidebook-plant-diethylamine =
    Bitkinin ömrünü ve/veya temel sağlığını her biri için %10 ihtimalle artırır
reagent-effect-guidebook-plant-robust-harvest =
    Bitkinin gücünü en fazla {$limit} olacak şekilde {$increase} artırır. Güç {$seedlesstreshold} değerine ulaştığında bitkinin tohumlarını kaybetmesine neden olur. Gücü {$limit} üzerine çıkarmaya çalışmak %10 ihtimalle verimde düşüşe neden olabilir
reagent-effect-guidebook-plant-seeds-add =
    Bitkinin tohumlarını geri kazandırır
reagent-effect-guidebook-plant-seeds-remove =
    Bitkinin tohumlarını kaldırır
reagent-effect-guidebook-stamina-change =
    { $deltasign ->
        [-1] Dayanıklılığı {$amount} puan artırır
        *[1] Dayanıklılığı {$amount} puan azaltır
    }
reagent-effect-guidebook-add-to-chemicals =
    { $deltasign ->
        [1] Çözeltiye {NATURALFIXED($amount, 2)}u {$reagent} ekler
        *[-1] Çözeltiden {NATURALFIXED($amount, 2)}u {$reagent} çıkarır
    }
reagent-effect-guidebook-chem-restorereroll-psionic =
    Zihin açan reaktiflerden fayda sağlama yeteneğini geri kazandırır
reagent-effect-guidebook-crit-modifier =
    { $deltasign ->
        [-1] Kritik eşiği {$amount} puan düşürür
       *[1] Kritik eşiği {$amount} puan yükseltir
    }
reagent-effect-guidebook-add-to-solution-reaction =
    Üretilen reaktifi çözeltiye ekler
reagent-effect-guidebook-area-reaction =
    {NATURALFIXED($duration, 3)} saniye süren bir duman ya da köpük bulutu oluşturur
reagent-effect-guidebook-deal-stamina-damage =
    { $immediate ->
        [true] Anında{" "}
        *[false] {""}
    }{NATURALFIXED($amount, 2)} { $deltasign ->
        [1] dayanıklılık hasarı verir
        *[-1] dayanıklılık hasarı iyileştirir
    }
reagent-effect-guidebook-plant-attribute =
    Bitkinin [color={$colorName}]{$attribute}[/color] değerini {$amount} ayarlar
reagent-effect-guidebook-plant-cryoxadone =
    Bitkiyi gençleştirerek yaşını azaltır
reagent-effect-guidebook-plant-phalanximine =
    Ölü bir bitkinin tohumlarına yaşama yeteneğini geri kazandırır
