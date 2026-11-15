soot-protocol-activated = İS ACİL DURUM PROTOKOLÜ ETKİN. Artık OOC, LOOC, ölü sohbeti, telsiz, PDA mesajı kullanamaz ve hiçbir şey yazamazsın. Yalnızca emoji ve emote serbest; yüksek sesle söylemeye çalıştığın her şey çok daha kibar çıkacak. Süre: { $duration }. Sebep: { $reason }
soot-protocol-deactivated = İs Acil Durum Protokolü kaldırıldı. Yeniden sohbet edebilirsin.
soot-protocol-expired = İs Acil Durum Protokolü'nün süresi doldu. Yeniden sohbet edebilirsin.
soot-protocol-blocked = İs Acil Durum Protokolü etkin: yalnızca emoji ya da emote gönderebilirsin.
soot-protocol-blocked-writing = İs Acil Durum Protokolü etkin: yalnızca emoji yazabilirsin.

soot-protocol-phrase-1 = Seni seviyorum.
soot-protocol-phrase-2 = Şapkanı beğendim.
soot-protocol-phrase-3 = Merhaba, benim adım Soot. Ben iyi bir insanım.
soot-protocol-phrase-4 = Bugün harika görünüyorsun!
soot-protocol-phrase-5 = Bence buradaki herkes harika iş çıkarıyor.
soot-protocol-phrase-6 = Sana hiç muhteşem olduğunu söyleyen oldu mu?
soot-protocol-phrase-7 = Herkese kocaman sarılmak istiyorum.
soot-protocol-phrase-8 = Ne güzel bir gün!
soot-protocol-phrase-9 = İyi ki varsın dostum.
soot-protocol-phrase-10 = Ayakkabıların çok güzel görünüyor.
soot-protocol-phrase-11 = Her zaman nazik ve kibar olacağıma söz veriyorum.
soot-protocol-phrase-12 = Adminleri çok seviyorum.
soot-protocol-phrase-13 = Arkadaşım olduğun için teşekkür ederim.
soot-protocol-phrase-14 = Çok güzel bir gülüşün var.
soot-protocol-phrase-15 = Tek istediğim herkesin mutlu olması.
soot-protocol-phrase-16 = Merhaba! Ben Soot ve yavru köpekleri çok severim.
soot-protocol-phrase-17 = Paylaşmak güzeldir!
soot-protocol-phrase-18 = Herkese kurabiye yaptım. Sevgiyle yapıldılar.
soot-protocol-phrase-19 = Hepiniz benim en iyi arkadaşlarımsınız.
soot-protocol-phrase-20 = Saç kesimini beğendim, sana çok yakışmış.
soot-protocol-phrase-21 = Harika bir vardiya dilerim!
soot-protocol-phrase-22 = Sana inanıyorum!
soot-protocol-phrase-23 = Gökkuşakları beni çok mutlu ediyor.
soot-protocol-phrase-24 = Bana sarılır mısın, lütfen?
soot-protocol-phrase-25 = Hepinizle burada olduğum için çok minnettarım.

soot-protocol-fun-1 = Teşekkür ederim!
soot-protocol-fun-2 = Evet, tabii ki.
soot-protocol-fun-3 = Sevgi yay.
soot-protocol-fun-4 = Çok teşekkür ederim.
soot-protocol-fun-5 = Tabii ki dostum!
soot-protocol-fun-6 = Nefret değil, sevgi yay.
soot-protocol-fun-7 = Evet! Kesinlikle!
soot-protocol-fun-8 = Teşekkürler adminler.
soot-protocol-fun-9 = Evet, tabii ki, neye ihtiyacın varsa.
soot-protocol-fun-10 = Herkese sevgi ve barış.
soot-protocol-fun-11 = Sevgi yay!
soot-protocol-fun-12 = Hizmetin için teşekkürler.
soot-protocol-fun-13 = Evet, tabii ki!
soot-protocol-fun-14 = Herkese sarılmaca!
soot-protocol-fun-15 = Teşekkürler, teşekkürler, teşekkürler.
soot-protocol-fun-16 = Nazik ol. Sevgi yay.

cmd-sootcontingencyprotocol-desc = Bir oyuncuyu tüm sohbet kanallarından (OOC, LOOC, ölü sohbeti, telsiz, PDA) ve yazı yazmaktan engeller, geriye yalnızca emoji ve emote kalır. Yüksek sesle söylemeye çalıştığı her şey kibar bir cümle olarak çıkar.
cmd-sootcontingencyprotocol-help = Kullanım: sootcontingencyprotocol activate <oyuncu> [dakika, 0 = kapatılana kadar] [sebep...]
    sootcontingencyprotocol deactivate <oyuncu>
    sootcontingencyprotocol status <oyuncu>
    sootcontingencyprotocol list
    sootcontingencyprotocol adminfun <oyuncu> [on|off]
cmd-sootcontingencyprotocol-player-not-found = { $player } adında bir oyuncu bulunamadı.
cmd-sootcontingencyprotocol-no-reason = belirtilmedi
cmd-sootcontingencyprotocol-permanent = kapatılana kadar
cmd-sootcontingencyprotocol-minutes = { $minutes } dakika
cmd-sootcontingencyprotocol-activated = İs Acil Durum Protokolü { $player } için etkinleştirildi ({ $duration }).
cmd-sootcontingencyprotocol-deactivated = İs Acil Durum Protokolü { $player } için kapatıldı.
cmd-sootcontingencyprotocol-not-active = { $player } İs Acil Durum Protokolü altında değil.
cmd-sootcontingencyprotocol-admin-activated = { $admin }, { $player } için İs Acil Durum Protokolü'nü etkinleştirdi ({ $duration }).
cmd-sootcontingencyprotocol-admin-deactivated = { $admin }, { $player } için İs Acil Durum Protokolü'nü kapattı.
cmd-sootcontingencyprotocol-list-empty = İs Acil Durum Protokolü altında kimse yok.
cmd-sootcontingencyprotocol-list-header = İs Acil Durum Protokolü altında { $count } oyuncu:
cmd-sootcontingencyprotocol-entry = { $player } - { $admin } tarafından, kalan: { $remaining }, sebep: { $reason }{ $adminfun ->
    [true] , adminfun açık
    *[other] {""}
}
cmd-sootcontingencyprotocol-adminfun = İs Acil Durum Protokolü adminfun, { $player } için artık { $state }.
cmd-sootcontingencyprotocol-admin-adminfun = { $admin }, { $player } için İs Acil Durum Protokolü adminfun'ı { $state } yaptı.
cmd-sootcontingencyprotocol-adminfun-not-active = { $player } İs Acil Durum Protokolü altında değil. Önce etkinleştir.
cmd-sootcontingencyprotocol-hint-mode = <activate|deactivate|status|list>
cmd-sootcontingencyprotocol-hint-activate = Oyuncuyu sustur, yalnızca emoji
cmd-sootcontingencyprotocol-hint-deactivate = Susturmayı kaldır
cmd-sootcontingencyprotocol-hint-status = Oyuncunun susturulup susturulmadığını göster
cmd-sootcontingencyprotocol-hint-list = Susturulan tüm oyuncuları listele
cmd-sootcontingencyprotocol-hint-adminfun = Susturulan oyuncu ara sıra kendiliğinden kibar şeyler söylesin
cmd-sootcontingencyprotocol-hint-adminfun-state = [on|off, boş bırakılırsa değiştirir]
cmd-sootcontingencyprotocol-hint-minutes = [dakika, 0 = kapatılana kadar]
cmd-sootcontingencyprotocol-hint-reason = [sebep]
