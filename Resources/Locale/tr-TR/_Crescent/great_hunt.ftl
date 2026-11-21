great-altar-capture-begin-self = Büyük Sunak'ın önünde diz çöküp ayine başlıyorsun. Tereddüt etme.
great-altar-capture-begin-others = { $faction ->
    [TAP] Paktlı bir soydaş Büyük Sunak'ta diz çöküp kadim ayine başlıyor!
    [SRM] Bir Milis avcısı Büyük Sunak'ta diz çöküp dua etmeye başlıyor!
   *[other] { $faction } Büyük Sunak'ı ele geçiriyor!
}
great-altar-captured = { $faction ->
    [TAP] Sunak dört aileye yanıt veriyor. Üzerinde yeşil ateş uyanıyor.
    [SRM] Sunak Aziz'e yanıt veriyor. Üzerinde soluk mavi ateş uyanıyor.
   *[other] { $faction } Büyük Sunak'ı ele geçirdi!
}
great-altar-already-working = Zaten ayinin derinliklerindesin.
great-altar-already-yours = Sunak zaten senin halkına yanıt veriyor.
great-altar-not-allowed = Sunak dokunuşuna soğuk. Sana yanıt vermiyor.
great-altar-locked = Av bitti. Sunak sessizliğe gömüldü.
great-altar-grace = Gelgit sunağı hâlâ uykuda tutuyor — ele geçirilebilmesine { $seconds } saniye var.
great-altar-examine-unclaimed = [color=gray]Sunak uyuyor. Henüz kimse onu ele geçirmedi.[/color]
great-altar-examine-held = { $faction ->
    [TAP] [color=#9FED58]Üzerinde yeşil ateş yanıyor. Sunak Pakt'ın elinde.[/color]
    [SRM] [color=#3A7BFF]Üzerinde mavi ateş yanıyor. Sunak Aziz'in Milisleri'nin elinde.[/color]
   *[other] [color=yellow]{ $faction } elinde.[/color]
}
great-altar-examine-remaining = [color=orange]Av onların olana kadar { $time }.[/color]
great-altar-examine-capturing = [color=orange]{ $faction } tarafından biri şu anda ayini gerçekleştiriyor.[/color]
great-altar-examine-grace = [color=gray]Gelgit sunağı hâlâ uykuda tutuyor — ele geçirilebilmesine { $seconds } saniye var.[/color]
great-altar-examine-hint = Halkın adına ele geçirmek için diz çök ve ayini { $seconds } saniye sürdür.
great-altar-chant-tap-1 = İlk kervanları karanlıktan çıkaran Büyük Ana, çocuğunu duy.
great-altar-chant-tap-2 = Her yolu ve her aileyi kucaklayan sen, gözlerini bu sunağa aç.
great-altar-chant-tap-3 = Büyük Ana, çocukların eve döndü. Bu yeri yeniden kollarına al.
great-altar-chant-tap-4 = Uzun gecede bizi koruduğun gibi, bu sunağı da avcıların ateşinden koru.
great-altar-chant-tap-5 = Büyük Ana uyandı. Bu sunak onundur ve biz de onunuz.
great-altar-chant-srm-1 = Aziz, bu kirletilmiş sunağa bak. Onu arındırmaya geldim.
great-altar-chant-srm-2 = Bir veba yıldızların etrafını sardı. Bu yerden temizlensin.
great-altar-chant-srm-3 = Çürümüşlüğü yak, sapkınlığı yak. Bu sunak yeniden temizlensin.
great-altar-chant-srm-4 = Vebanın dokunduğu her yıldız arındırılacak. Buradan başlıyoruz.
great-altar-chant-srm-5 = Arındı. Veba kovuldu. Bu sunak Aziz'e aittir.
great-hunt-altar-captured = { $viewer ->
    [TAP] { $faction ->
        [TAP] { $previous ->
            [SRM] BÜYÜK AV — Avcıların ilahileri sustu! Büyük Sunak'ı Milislerden söküp aldık; onların soluk ateşinin yandığı yerde artık yeşil ateş yanıyor. Onu { $minutes } dakika tutun, Ana'nın çocukları, ve av bizimdir.
           *[other] BÜYÜK AV — Kadim yollar boyunca davullar çalıyor. Dört aile Büyük Sunak'ı ele geçirdi. Onu { $minutes } dakika tutun ve av bizimdir.
        }
       *[other] { $previous ->
            [TAP] BÜYÜK AV — Avcılar Büyük Sunak'ı kirletti! Ateşimiz söndürüldü ve onların ilahileri Ana'nın taşının üzerinde yükseliyor. { $minutes } dakika geçmeden geri alın, yoksa kadim sözler bozulur.
           *[other] BÜYÜK AV — Aziz'in Milisleri Büyük Sunak'ı kutsadı. { $minutes } dakika geçmeden onu ellerinden söküp alın, yoksa av kaybedilir.
        }
    }
    [SRM] { $faction ->
        [SRM] { $previous ->
            [TAP] BÜYÜK AV — Sapkınların ateşi söndürüldü! Büyük Sunak'ı Pakt'tan zorla aldık ve yeniden kutsadık. Onu { $minutes } dakika tutun, müminler, ve Av Aziz'in adıyla sona ersin.
           *[other] BÜYÜK AV — Gözetmen'in borusu çalıyor. Büyük Sunak'ı kutsadık. Onu { $minutes } dakika tutun ve Av Aziz'in adıyla sona ersin.
        }
       *[other] { $previous ->
            [SRM] BÜYÜK AV — Sapkınlar Büyük Sunak'ı elimizden aldı! Sahte Ana'larının ateşi kutsanmış taşın üzerinde yanıyor. { $minutes } dakika geçmeden onları arındırın, yoksa Av kaybedilir.
           *[other] BÜYÜK AV — Pakt Büyük Sunak'ı ele geçirdi. { $minutes } dakika geçmeden onları oradan arındırın, yoksa Av kaybedilir.
        }
    }
   *[other] BÜYÜK AV — { $faction } Büyük Sunak'ı ele geçirdi. Avı kazanmak için onu { $minutes } dakika tutun.
}
great-hunt-altar-warning = { $viewer ->
    [TAP] { $faction ->
        [TAP] BÜYÜK AV — Büyük Sunak'ta hâlâ yeşil ateş yanıyor. { $minutes } dakika daha ve av bizimdir. Sıkı tutunun, soydaşlar.
       *[other] BÜYÜK AV — Milislerin ilahileri hâlâ Büyük Sunak'ın üzerinde yükseliyor. { $minutes } dakika içinde kadim sözler bozulur. Geri alın onu!
    }
    [SRM] { $faction ->
        [SRM] BÜYÜK AV — Aziz'in ateşi hâlâ Büyük Sunak'ta yanıyor. { $minutes } dakika daha ve Av kazanılır. Hattı tutun, müminler.
       *[other] BÜYÜK AV — Sapkınlar hâlâ Büyük Sunak'ı elinde tutuyor. { $minutes } dakika içinde Av kaybedilir. Arındırın onları!
    }
   *[other] BÜYÜK AV — { $faction } hâlâ Büyük Sunak'ı elinde tutuyor. Av onların olmadan önce { $minutes } dakika kaldı.
}
great-hunt-victory-tap = { $viewer ->
    [TAP] TAP ZAFERİ — Büyük Sunak yeşil yanıyor ve dört aileye yanıt veriyor. Milisler dağılıp karanlığa saçılıyor. Yollar açık kalıyor, kadim sözler tutuluyor ve Büyük Av bizim.
    [SRM] YENİLGİ — Büyük Sunak sapkınların yeşil ateşiyle yanıyor. Milisler dağılıp karanlığa saçılıyor. Büyük Av kaybedildi.
   *[other] TAP ZAFERİ — Pakt Büyük Sunak'ı elinde tutuyor. Büyük Av sona erdi.
}
great-hunt-victory-srm = { $viewer ->
    [SRM] MİLİS ZAFERİ — Büyük Sunak, Aziz'in adıyla kutsanmış olarak mavi yanıyor. Pakt'ın kervanları sahadan kaçıyor ve müminlerin ilahileri salonları dolduruyor. Büyük Av kazanıldı.
    [TAP] YENİLGİ — Büyük Sunak avcıların soluk ateşiyle yanıyor. Kervanlarımız sahadan kaçıyor. Büyük Av kaybedildi.
   *[other] MİLİS ZAFERİ — Milisler Büyük Sunak'ı elinde tutuyor. Büyük Av sona erdi.
}
great-hunt-victory-generic = { $viewer ->
    [TAP] { $faction ->
        [TAP] ZAFER — Dört aile Büyük Sunak'ı elinde tutuyor. Büyük Av bizim.
       *[other] YENİLGİ — { $faction } Büyük Sunak'ı elinde tutuyor. Büyük Av kaybedildi.
    }
    [SRM] { $faction ->
        [SRM] ZAFER — Müminler Büyük Sunak'ı elinde tutuyor. Büyük Av kazanıldı.
       *[other] YENİLGİ — { $faction } Büyük Sunak'ı elinde tutuyor. Büyük Av kaybedildi.
    }
   *[other] { $faction } ZAFERİ — { $faction } Büyük Sunak'ı elinde tutuyor. Büyük Av sona erdi.
}
great-hunt-round-end = { $faction ->
    [TAP] Dört aile Büyük Sunak'ı elinde tutuyor. Pakt Büyük Av'ı kazandı.
    [SRM] Büyük Sunak, Aziz'in adıyla kutsandı. Milisler Büyük Av'ı kazandı.
   *[other] { $faction } Büyük Av'ı kazandı.
}
great-hunt-summary-winner = { $faction ->
    [TAP] [color=#9FED58]Taypani-Atyria Paktı Büyük Sunak'ı elinde tuttu ve Büyük Av'ı kazandı.[/color]
    [SRM] [color=#3A7BFF]Aziz'in Milisleri Büyük Sunak'ı elinde tuttu ve Büyük Av'ı kazandı.[/color]
   *[other] [color=gold]{ $faction } Büyük Sunak'ı elinde tuttu ve Büyük Av'ı kazandı.[/color]
}
great-hunt-summary-none = [color=gray]Kimse Büyük Sunak'ı yeterince uzun tutamadı. Sunak uyuyor ve Büyük Av galipsiz sona eriyor.[/color]
great-hunt-announcement-sender = Büyük Av
great-hunt-barrier-name = Gelgit Kalkanı
great-hunt-grace-start = { $viewer ->
    [TAP] ŞİDDETLİ GELGİT TESPİT EDİLDİ — Ana'nın peçesi çocuklarının etrafında kapanıyor. Acil durum kalkanları her gemiyi çevre içinde tutuyor ve Büyük Sunak dalganın altında uyuyor. Tahmini gelgit geçiş süresi: <{ $time }>... Kervanları ve kılıçları hazırlayın. Gelgit kırıldığında avcılar sunak için gelecek.
    [SRM] ŞİDDETLİ GELGİT TESPİT EDİLDİ — Acil durum kalkanları müminleri ve gemilerini çevre içinde tutuyor ve kirletilmiş Büyük Sunak dalganın altında uyuyor. Tahmini gelgit geçiş süresi: <{ $time }>... Silahlanın, Avcılar. Gelgit kırıldığında Av başlar.
   *[other] ŞİDDETLİ GELGİT TESPİT EDİLDİ — Acil durum kalkanları kaldırıldı. Tüm gemiler kalkan çevresi içinde kilitli ve Büyük Sunak dalganın altında uykuda. Tahmini gelgit geçiş süresi: <{ $time }>... Av, gelgit kırıldığında başlar.
}
great-hunt-grace-warning = Gelgitin geçmesine <{ $time }>.
great-hunt-grace-countdown = GELGİT <{ $time }> İÇİNDE GEÇİYOR...
great-hunt-grace-over = { $viewer ->
    [TAP] GELGİT GEÇTİ. Kalkanlar indi ve Büyük Sunak Dualar Salonu'nda uyandı. Gidin, Ana'nın çocukları - bizim olanı geri alın.
    [SRM] GELGİT GEÇTİ. Kalkanlar indi ve Büyük Sunak Dualar Salonu'nda uyandı. AV BAŞLADI. Onu Aziz'in adıyla arındırın.
   *[other] GELGİT GEÇTİ. Acil durum kalkanları devre dışı bırakıldı ve Büyük Sunak Dualar Salonu'nda uyandı. AV BAŞLADI.
}
