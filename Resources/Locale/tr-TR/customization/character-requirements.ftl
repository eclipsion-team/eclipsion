character-requirement-desc = Gereksinimler:
character-job-requirement = Şu mesleklerden biri {$inverted ->
    [true] olmamalısın
    *[other] olmalısın
}: {$jobs}
character-department-requirement = Şu departmanlardan birinde {$inverted ->
    [true] olmamalısın
    *[other] olmalısın
}: {$departments}
character-antagonist-requirement = Antagonist {$inverted ->
    [true] olmamalısın
    *[other] olmalısın
}
character-mindshield-requirement = Zihin kalkanın {$inverted ->
    [true] olmamalı
    *[other] olmalı
}
character-timer-department-insufficient = [color={$departmentColor}]{$department}[/color] departmanında [color=yellow]{TOSTRING($time, "0")}[/color] dakika daha oynama süresine ihtiyacın var
character-timer-department-too-high = [color={$departmentColor}]{$department}[/color] departmanında [color=yellow]{TOSTRING($time, "0")}[/color] dakika daha az süreye ihtiyacın var
character-timer-overall-insufficient = [color=yellow]{TOSTRING($time, "0")}[/color] dakika daha oynama süresine ihtiyacın var
character-timer-overall-too-high = [color=yellow]{TOSTRING($time, "0")}[/color] dakika daha az oynama süresine ihtiyacın var
character-timer-role-insufficient = [color={$departmentColor}]{$job}[/color] olarak [color=yellow]{TOSTRING($time, "0")}[/color] dakika daha süreye ihtiyacın var
character-timer-role-too-high = [color={$departmentColor}]{$job}[/color] olarak [color=yellow]{TOSTRING($time, "0")}[/color] dakika daha az süreye ihtiyacın var
character-logic-and-requirement-listprefix = {""}
    {$indent}[color=gray]&[/color]{" "}
character-logic-and-requirement = [color=gray]Bunların[/color] [color=red]tümüne[/color] {$inverted ->
    [true] uymamalısın
    *[other] uymalısın
}: {$options}
character-logic-or-requirement-listprefix = {""}
    {$indent}[color=white]O[/color]{" "}
character-logic-or-requirement = [color=white]Bunların[/color] [color=red]en az birine[/color] {$inverted ->
    [true] uymamalısın
    *[other] uymalısın
}: {$options}
character-logic-xor-requirement-listprefix = {""}
    {$indent}[color=white]X[/color]{" "}
character-logic-xor-requirement = [color=white]Bunların[/color] [color=red]yalnızca birine[/color] {$inverted ->
    [true] uymamalısın
    *[other] uymalısın
}: {$options}
character-age-requirement-range = [color=yellow]{$min}[/color] ile [color=yellow]{$max}[/color] yaş arasında {$inverted ->
    [true] olmamalısın
    *[other] olmalısın
}
character-age-requirement-minimum-only = En az [color=yellow]{$min}[/color] yaşında {$inverted ->
    [true] olmamalısın
    *[other] olmalısın
}
character-age-requirement-maximum-only = [color=yellow]{$max}[/color] yaşından büyük {$inverted ->
    [true] olmalısın
    *[other] olmamalısın
}
character-backpack-type-requirement = Çanta olarak bir [color=brown]{$type}[/color] {$inverted ->
    [true] kullanmamalısın
    *[other] kullanmalısın
}
character-clothing-preference-requirement = Bir [color=white]{$type}[/color] {$inverted ->
    [true] giymemelisin
    *[other] giymelisin
}
character-gender-requirement = [color=white]{$gender}[/color] zamirlerine {$inverted ->
    [true] sahip olmamalısın
    *[other] sahip olmalısın
}
character-sex-requirement = [color=white]{$sex ->
    [None] cinsiyetsiz
    *[other] {$sex}
}[/color] {$inverted ->
    [true] olmamalısın
    *[other] olmalısın
}
character-species-requirement = {$species} {$inverted ->
    [true] olmamalısın
    *[other] olmalısın
}
character-height-requirement = Boyun {$min ->
    [-2147483648]{$max ->
        [2147483648]{""}
        *[other] [color={$color}]{$max}[/color]cm'den kısa
    }
    *[other]{$max ->
        [2147483648] [color={$color}]{$min}[/color]cm'den uzun
        *[other] [color={$color}]{$min}[/color] ile [color={$color}]{$max}[/color]cm arasında
    }
} {$inverted ->
    [true] olmamalı
    *[other] olmalı
}
character-width-requirement = Genişliğin {$min ->
    [-2147483648]{$max ->
        [2147483648]{""}
        *[other] [color={$color}]{$max}[/color]cm'den dar
    }
    *[other]{$max ->
        [2147483648] [color={$color}]{$min}[/color]cm'den geniş
        *[other] [color={$color}]{$min}[/color] ile [color={$color}]{$max}[/color]cm arasında
    }
} {$inverted ->
    [true] olmamalı
    *[other] olmalı
}
character-weight-requirement = Kilon {$min ->
    [-2147483648]{$max ->
        [2147483648]{""}
        *[other] [color={$color}]{$max}[/color]kg'den hafif
    }
    *[other]{$max ->
        [2147483648] [color={$color}]{$min}[/color]kg'den ağır
        *[other] [color={$color}]{$min}[/color] ile [color={$color}]{$max}[/color]kg arasında
    }
} {$inverted ->
    [true] olmamalı
    *[other] olmalı
}
character-trait-requirement = Şu özelliklerden birine {$inverted ->
    [true] sahip olmamalısın
    *[other] sahip olmalısın
}: {$traits}
character-loadout-requirement = Şu teçhizatlardan birine {$inverted ->
    [true] sahip olmamalısın
    *[other] sahip olmalısın
}: {$loadouts}
character-item-group-requirement = [color=white]{$group}[/color] grubundan {$inverted ->
    [true] {$max} ya da daha fazla
    *[other] {$max} ya da daha az
} eşyan olmalı
character-whitelist-requirement = Beyaz listede {$inverted ->
    [true] olmamalısın
    *[other] olmalısın
}
character-cvar-requirement =
    Sunucuda [color={$color}]{$cvar}[/color] değeri [color={$color}]{$value}[/color] {$inverted ->
    [true] olmamalı
    *[other] olmalı
}.
