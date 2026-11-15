armor-plate-break = {$plateName} paramparça oldu!
armor-plate-examine-with-plate = Takılı bir [color=yellow]{$plateName}[/color] var. Dayanıklılık: [color={$durabilityColor}]%{$percent}[/color]
armor-plate-examine-with-plate-simple = Takılı bir [color=yellow]{$plateName}[/color] var.
armor-plate-examine-no-plate = Takılı zırh plakası yok.
armor-plate-examine-no-storage = Zırh plakaları için bölme yok.
armor-plate-examinable-verb-text = Plaka özellikleri
armor-plate-examinable-verb-message = Koruma ve dayanıklılık özelliklerini incele.
armor-plate-attributes-examine = Bu zırh plakası:
armor-plate-initial-durability = [color=yellow]{ $durability }[/color] standart birim hasara dayanacak şekilde derecelendirilmiştir.
armor-plate-speed-display =
    { $deltasign ->
        [-1] {$gait} hızını [color=yellow]%{$speedPercent}[/color] artırır.
         [0] Hızını etkilemez.
         [1] {$gait} hızını [color=yellow]%{$speedPercent}[/color] azaltır.
        *[other] Bu hız değerine sahip olmamalı!
    }
armor-plate-ratios-display =
    { $deltasign ->
        [-1] [color=yellow]{$dmgType}[/color] hasarının [color=yellow]%{$ratioPercent}[/color] kadarını [color=cyan]emer[/color] ve bunu [color=yellow]x{$multiplier}[/color] dayanıklılık hasarı olarak alır.
         [0] {$dmgType} hasarından etkilenmez
         [1] [color=yellow]{$dmgType}[/color] hasarını [color=yellow]%{$ratioPercent}[/color] [color=fuchsia]artırır[/color] ve eklenen hasarı [color=yellow]x{$multiplier}[/color] dayanıklılık hasarı olarak alır.
        *[other] {$dmgType} bu emme değerine sahip olmamalı!
    }
armor-plate-stamina-value = Emilen hasarın [color=yellow]%{$multiplier}[/color] kadarını dayanıklılık hasarı olarak verir.
