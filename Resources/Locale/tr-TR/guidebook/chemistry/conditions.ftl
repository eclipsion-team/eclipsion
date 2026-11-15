reagent-effect-condition-guidebook-total-damage =
    { $max ->
        [2147483648] toplam hasar en az {NATURALFIXED($min, 2)} olduğunda
        *[other] { $min ->
                    [0] toplam hasar en fazla {NATURALFIXED($max, 2)} olduğunda
                    *[other] toplam hasar {NATURALFIXED($min, 2)} ile {NATURALFIXED($max, 2)} arasında olduğunda
                 }
    }
reagent-effect-condition-guidebook-total-hunger =
    { $max ->
        [2147483648] hedefin toplam açlığı en az {NATURALFIXED($min, 2)} olduğunda
        *[other] { $min ->
                    [0] hedefin toplam açlığı en fazla {NATURALFIXED($max, 2)} olduğunda
                    *[other] hedefin toplam açlığı {NATURALFIXED($min, 2)} ile {NATURALFIXED($max, 2)} arasında olduğunda
                 }
    }
reagent-effect-condition-guidebook-reagent-threshold =
    { $max ->
        [2147483648] en az {NATURALFIXED($min, 2)}u {$reagent} olduğunda
        *[other] { $min ->
                    [0] en fazla {NATURALFIXED($max, 2)}u {$reagent} olduğunda
                    *[other] {NATURALFIXED($min, 2)}u ile {NATURALFIXED($max, 2)}u arasında {$reagent} olduğunda
                 }
    }
reagent-effect-condition-guidebook-mob-state-condition =
    canlı { $state } durumdayken
reagent-effect-condition-guidebook-job-condition =
    hedefin mesleği { $job } olduğunda
reagent-effect-condition-guidebook-solution-temperature =
    çözeltinin sıcaklığı { $max ->
            [2147483648] en az {NATURALFIXED($min, 2)}k
            *[other] { $min ->
                        [0] en fazla {NATURALFIXED($max, 2)}k
                        *[other] {NATURALFIXED($min, 2)}k ile {NATURALFIXED($max, 2)}k arasında
                     }
    } olduğunda
reagent-effect-condition-guidebook-body-temperature =
    vücut sıcaklığı { $max ->
            [2147483648] en az {NATURALFIXED($min, 2)}k
            *[other] { $min ->
                        [0] en fazla {NATURALFIXED($max, 2)}k
                        *[other] {NATURALFIXED($min, 2)}k ile {NATURALFIXED($max, 2)}k arasında
                     }
    } olduğunda
reagent-effect-condition-guidebook-organ-type =
    metabolize eden organ { $shouldhave ->
                                [true] bir {$name} organı olduğunda
                                *[false] bir {$name} organı olmadığında
                           }
reagent-effect-condition-guidebook-has-tag =
    hedef { $invert ->
                 [true] {$tag} etiketine sahip olmadığında
                 *[false] {$tag} etiketine sahip olduğunda
                }
reagent-effect-condition-guidebook-blood-reagent-threshold =
    { $max ->
        [2147483648] en az {NATURALFIXED($min, 2)}u {$reagent} olduğunda
        *[other] { $min ->
                    [0] en fazla {NATURALFIXED($max, 2)}u {$reagent} olduğunda
                    *[other] {NATURALFIXED($min, 2)}u ile {NATURALFIXED($max, 2)}u arasında {$reagent} olduğunda
                 }
    }
reagent-effect-condition-guidebook-this-reagent = bu reaktif
