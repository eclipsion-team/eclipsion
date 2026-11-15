guidebook-reagent-effect-description =
    {$chance ->
        [1] { $effect }
        *[other] { NATURALPERCENT($chance, 2) } ihtimalle: { $effect }
    }{ $conditionCount ->
        [0] .
        *[other] {" "}({ $conditions }).
    }
guidebook-reagent-name = [bold][color={$color}]{CAPITALIZE($name)}[/color][/bold]
guidebook-reagent-recipes-header = Tarif
guidebook-reagent-recipes-reagent-display = [bold]{$reagent}[/bold] \[{$ratio}\]
guidebook-reagent-sources-header = Kaynaklar
guidebook-reagent-sources-ent-wrapper = [bold]{$name}[/bold] \[1\]
guidebook-reagent-sources-gas-wrapper = [bold]{$name} (gaz)[/bold] \[1\]
guidebook-reagent-effects-header = Etkiler
guidebook-reagent-effects-metabolism-group-rate = [bold]{$group}[/bold] [color=gray](saniyede {$rate} birim)[/color]
guidebook-reagent-physical-description = [italic]{$description} görünüyor.[/italic]
guidebook-reagent-recipes-mix-info = {$minTemp ->
    [0] {$hasMax ->
            [true] {NATURALFIXED($maxTemp, 2)}K altında {CAPITALIZE($verb)}
            *[false] {CAPITALIZE($verb)}
        }
    *[other] {$hasMax ->
            [true] {NATURALFIXED($minTemp, 2)}K ile {NATURALFIXED($maxTemp, 2)}K arasında {CAPITALIZE($verb)}
            *[false] {NATURALFIXED($minTemp, 2)}K üstünde {CAPITALIZE($verb)}
        }
}
