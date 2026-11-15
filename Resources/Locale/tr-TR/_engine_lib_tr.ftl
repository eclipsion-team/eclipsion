zzzz-the = { $ent }
zzzz-subject-pronoun = { GENDER($ent) ->
    [epicene] onlar
   *[other] o
   }
zzzz-object-pronoun = { GENDER($ent) ->
    [epicene] onları
   *[other] onu
   }
zzzz-dat-object = { GENDER($ent) ->
    [epicene] onlara
   *[other] ona
   }
zzzz-genitive = { GENDER($ent) ->
    [epicene] onların
   *[other] onun
   }
zzzz-possessive-pronoun = { GENDER($ent) ->
    [epicene] onlarınki
   *[other] onunki
   }
zzzz-possessive-adjective = { GENDER($ent) ->
    [epicene] onların
   *[other] onun
   }
zzzz-reflexive-pronoun = { GENDER($ent) ->
    [epicene] kendileri
   *[other] kendisi
   }
zzzz-conjugate-be = {""}
zzzz-conjugate-have = {""}
zzzz-conjugate-basic = { GENDER($ent) ->
    [epicene] { $first }
   *[other] { $second }
   }
