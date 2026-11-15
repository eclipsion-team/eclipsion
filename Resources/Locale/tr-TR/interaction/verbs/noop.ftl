interaction-LookAt-name = Bak
interaction-LookAt-description = Boşluğa bak ve onun da sana baktığını gör.
interaction-LookAt-success-self-popup = {THE($target)} hedefine bakıyorsun.
interaction-LookAt-success-target-popup = {THE($user)} sana baktığını hissediyorsun...
interaction-LookAt-success-others-popup = {THE($user)}, {THE($target)} hedefine bakıyor.
interaction-Hug-name = Sarıl
interaction-Hug-description = Günde bir sarılma, kavrayışının ötesindeki psikolojik dehşetleri uzak tutar.
interaction-Hug-success-self-popup = {THE($target)} kişisine sarılıyorsun.
interaction-Hug-success-target-popup = {THE($user)} sana sarılıyor.
interaction-Hug-success-others-popup = {THE($user)}, {THE($target)} kişisine sarılıyor.
interaction-Pet-name = Okşa
interaction-Pet-description = Stresini azaltmak için iş arkadaşını okşa.
interaction-Pet-success-self-popup = {THE($target)} kişisinin başını okşuyorsun.
interaction-Pet-success-target-popup = {THE($user)} başını okşuyor.
interaction-Pet-success-others-popup = {THE($user)}, {THE($target)} kişisini okşuyor.
interaction-PetAnimal-name = {interaction-Pet-name}
interaction-PetAnimal-description = Bir hayvanı okşa.
interaction-PetAnimal-success-self-popup = {interaction-Pet-success-self-popup}
interaction-PetAnimal-success-target-popup = {interaction-Pet-success-target-popup}
interaction-PetAnimal-success-others-popup = {interaction-Pet-success-others-popup}
interaction-KnockOn-name = Tıklat
interaction-KnockOn-description = Dikkat çekmek için hedefe tıklat.
interaction-KnockOn-success-self-popup = {THE($target)} hedefine tıklatıyorsun.
interaction-KnockOn-success-target-popup = {THE($user)} sana tıklatıyor.
interaction-KnockOn-success-others-popup = {THE($user)}, {THE($target)} hedefine tıklatıyor.
interaction-Rattle-name = Takırdat
interaction-Rattle-success-self-popup = {THE($target)} takırdatıyorsun.
interaction-Rattle-success-target-popup = {THE($user)} seni takırdatıyor.
interaction-Rattle-success-others-popup = {THE($user)}, {THE($target)} takırdatıyor.
interaction-WaveAt-name = El salla
interaction-WaveAt-description = Hedefe el salla. Elinde bir eşya tutuyorsan onu sallarsın.
interaction-WaveAt-success-self-popup = {$hasUsed ->
    [false] {THE($target)} hedefine el sallıyorsun.
    *[true] {THE($target)} hedefine {$used} sallıyorsun.
}
interaction-WaveAt-success-target-popup = {THE($user)} {$hasUsed ->
    [false] sana el sallıyor.
    *[true] sana {$used} sallıyor.
}
interaction-WaveAt-success-others-popup = {THE($user)} {$hasUsed ->
    [false] {THE($target)} hedefine el sallıyor.
    *[true] {THE($target)} hedefine {$used} sallıyor.
}
