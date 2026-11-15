objectives-round-end-result = {$count ->
    [one] Bir {$agent} vardı.
    *[other] {$count} {$agent} vardı.
}
objectives-round-end-result-in-custody = {$count} {$agent} içinden {$custody} tanesi gözaltındaydı.
objectives-player-user-named = [color=White]{$name}[/color] ([color=gray]{$user}[/color])
objectives-player-named = [color=White]{$name}[/color]
objectives-no-objectives = {$custody}{$title} bir {$agent} idi.
objectives-with-objectives = {$custody}{$title}, şu hedeflere sahip bir {$agent} idi:
objectives-objective-success = {$objective} | [color={$markupColor}]Başarılı![/color]
objectives-objective-fail = {$objective} | [color={$markupColor}]Başarısız![/color] (%{$progress})
objectives-in-custody = [bold][color=red]| GÖZALTINDA | [/color][/bold]
