plant-analyzer-component-no-seed = bitki bulunamadı
plant-analyzer-component-health = Sağlık:
plant-analyzer-component-age = Yaş:
plant-analyzer-component-water = Su:
plant-analyzer-component-nutrition = Besin:
plant-analyzer-component-toxins = Toksinler:
plant-analyzer-component-pests = Zararlılar:
plant-analyzer-component-weeds = Yabani otlar:
plant-analyzer-component-alive = [color=green]CANLI[color]
plant-analyzer-component-dead = [color=red]ÖLÜ[color]
plant-analyzer-component-unviable = [color=red]YAŞAYAMAZ[color]
plant-analyzer-component-mutating = [color=#00ff5f]MUTASYON GEÇİRİYOR[color]
plant-analyzer-component-kudzu = [color=red]KUDZU[color]
plant-analyzer-soil = Bu {$holder} içinde emilmemiş bir miktar [color=white]{$chemicals}[/color] var.
plant-analyzer-soil-empty = Bu {$holder} içinde emilmemiş kimyasal yok.
plant-analyzer-component-environment = Bu [color=green]{$seedName}[/color], [color=lightblue]{$kpa}kPa ± {$kpaTolerance}kPa[/color] basınçta, [color=lightsalmon]{$temp}°k ± {$tempTolerance}°k[/color] sıcaklıkta ve [color=white]{$lightLevel} ± {$lightTolerance}[/color] ışık seviyesinde bir atmosfer gerektirir.
plant-analyzer-component-environment-void = Bu [color=green]{$seedName}[/color], [color=white]{$lightLevel} ± {$lightTolerance}[/color] ışık seviyesinde [bolditalic]uzay boşluğunda[/bolditalic] yetiştirilmelidir.
plant-analyzer-component-environment-gas = Bu [color=green]{$seedName}[/color], [bold]{$gases}[/bold] içeren, [color=lightblue]{$kpa}kPa ± {$kpaTolerance}kPa[/color] basınçta, [color=lightsalmon]{$temp}°k ± {$tempTolerance}°k[/color] sıcaklıkta ve [color=white]{$lightLevel} ± {$lightTolerance}[/color] ışık seviyesinde bir atmosfer gerektirir.
plant-analyzer-produce-plural = {$thing}
plant-analyzer-output = {$yield ->
    [0]{$gasCount ->
        [0]Yaptığı tek şey su ve besin tüketmek gibi görünüyor.
        *[other]Yaptığı tek şey su ve besinleri [bold]{$gases}[/bold] gazına dönüştürmek gibi görünüyor.
    }
    *[other][color=lightgreen]{$yield} adet {$potency}[/color]{$seedless ->
        [true]{" "}ama [color=red]tohumsuz[/color]
        *[false]{$nothing}
    }{" "}çiçeği var; bu çiçekler{$gasCount ->
        [0]{$nothing}
        *[other]{" "}[bold]{$gases}[/bold] yayar ve
    }{" "}[color=#a4885c]{$produce}[/color] ürününe dönüşür.{$chemCount ->
        [0]{$nothing}
        *[other]{" "}Sapında eser miktarda [color=white]{$chemicals}[/color] var.
    }
}
plant-analyzer-potency-tiny = minicik
plant-analyzer-potency-small = küçük
plant-analyzer-potency-below-average = ortalamanın altında boyutlu
plant-analyzer-potency-average = ortalama boyutlu
plant-analyzer-potency-above-average = ortalamanın üstünde boyutlu
plant-analyzer-potency-large = epey büyük
plant-analyzer-potency-huge = kocaman
plant-analyzer-potency-gigantic = devasa
plant-analyzer-potency-ludicrous = gülünç derecede büyük
plant-analyzer-potency-immeasurable = ölçülemeyecek kadar büyük
plant-analyzer-print = Yazdır
plant-analyzer-printout-missing = Yok
plant-analyzer-printout = [color=#9FED58][head=2]Bitki Analizörü Raporu[/head][/color]{$nl
    }──────────────────────────────{$nl
    }[bullet/] Tür: {$seedName}{$nl
    }{$indent}[bullet/] Yaşayabilir: {$viable ->
        [no][color=red]Hayır[/color]
        [yes][color=green]Evet[/color]
        *[other]{LOC("plant-analyzer-printout-missing")}
    }{$nl
    }{$indent}[bullet/] Dayanıklılık: {$endurance}{$nl
    }{$indent}[bullet/] Ömür: {$lifespan}{$nl
    }{$indent}[bullet/] Ürün: [color=#a4885c]{$produce}[/color]{$nl
    }{$indent}[bullet/] Kudzu: {$kudzu ->
        [no][color=green]Hayır[/color]
        [yes][color=red]Evet[/color]
        *[other]{LOC("plant-analyzer-printout-missing")}
    }{$nl
    }[bullet/] Büyüme profili:{$nl
    }{$indent}[bullet/] Su: [color=cyan]{$water}[/color]{$nl
    }{$indent}[bullet/] Besin: [color=orange]{$nutrients}[/color]{$nl
    }{$indent}[bullet/] Toksinler: [color=yellowgreen]{$toxins}[/color]{$nl
    }{$indent}[bullet/] Zararlılar: [color=magenta]{$pests}[/color]{$nl
    }{$indent}[bullet/] Yabani otlar: [color=red]{$weeds}[/color]{$nl
    }[bullet/] Çevre profili:{$nl
    }{$indent}[bullet/] Bileşim: [bold]{$gasesIn}[/bold]{$nl
    }{$indent}[bullet/] Basınç: [color=lightblue]{$kpa}kPa ± {$kpaTolerance}kPa[/color]{$nl
    }{$indent}[bullet/] Sıcaklık: [color=lightsalmon]{$temp}°k ± {$tempTolerance}°k[/color]{$nl
    }{$indent}[bullet/] Işık: [color=gray][bold]{$lightLevel} ± {$lightTolerance}[/bold][/color]{$nl
    }[bullet/] Çiçekler: {$yield ->
        [-1]{LOC("plant-analyzer-printout-missing")}
        [0][color=red]0[/color]
        *[other][color=lightgreen]{$yield} {$potency}[/color]
    }{$nl
    }[bullet/] Tohumlar: {$seeds ->
        [no][color=red]Hayır[/color]
        [yes][color=green]Evet[/color]
        *[other]{LOC("plant-analyzer-printout-missing")}
    }{$nl
    }[bullet/] Kimyasallar: [color=gray][bold]{$chemicals}[/bold][/color]{$nl
    }[bullet/] Salınımlar: [bold]{$gasesOut}[/bold]
