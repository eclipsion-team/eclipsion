reagent-effect-condition-guidebook-stamina-damage-threshold =
    { $max ->
        [2147483648] hedefin en az {NATURALFIXED($min, 2)} dayanıklılık hasarı varsa
        *[other] { $min ->
                    [0] hedefin en fazla {NATURALFIXED($max, 2)} dayanıklılık hasarı varsa
                    *[other] hedefin {NATURALFIXED($min, 2)} ile {NATURALFIXED($max, 2)} arasında dayanıklılık hasarı varsa
                 }
    }
reagent-effect-condition-guidebook-unique-bloodstream-chem-threshold =
    { $max ->
        [2147483648] en az {$min} reaktif varsa
        [1] { $min ->
               [0] en fazla {$max} reaktif varsa
               *[other] {$min} ile {$max} arasında reaktif varsa
            }
        *[other] { $min ->
                    [-1] en fazla {$max} reaktif varsa
                    *[other] {$min} ile {$max} arasında reaktif varsa
                 }
    }
reagent-effect-condition-guidebook-typed-damage-threshold =
    hedefin { $inverse ->
        [true] en fazla
        *[false] en az
    } { $changes } hasarı varsa
