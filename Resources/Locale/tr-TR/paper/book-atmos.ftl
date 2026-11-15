book-text-atmos-distro = Dağıtım ağı, kısaca "distro", istasyonun can damarıdır. Havayı atmosferden istasyon geneline taşımaktan sorumludur.

        İlgili borular genellikle Canlı Soluk Mavi renge boyanır, ancak onları kesin olarak tanımanın yolu, istasyondaki etkin menfezlere hangi boruların bağlı olduğunu izlemek için bir tepsi tarayıcı kullanmaktır.

        Dağıtım ağının standart gaz karışımı 20 santigrat derece, %78 azot, %22 oksijendir. Bunu bir distro borusu ya da ona bağlı herhangi bir menfez üzerinde gaz analizörü kullanarak kontrol edebilirsin. Özel durumlar özel karışımlar gerektirebilir.

        Distro basıncına karar verirken göz önünde bulundurulması gereken birkaç şey vardır. Etkin menfezler istasyonun basıncını düzenler, bu yüzden her şey düzgün çalıştığı sürece fazla yüksek distro basıncı diye bir şey yoktur.

        Daha yüksek bir distro basıncı, distro ağının gaz madencileri ile menfezler arasında bir tampon görevi görmesini sağlar ve bir uzay boşalmasından sonra istasyonu yeniden basınçlandırmak için kullanılabilecek önemli miktarda ekstra hava sağlar.

        Daha düşük bir distro basıncı, distronun uzaya açılması durumunda kaybedilen gaz miktarını azaltır; bu da distro kirlenmesiyle başa çıkmanın hızlı bir yoludur. Ayrıca menfez sorunları durumunda istasyonun aşırı basınçlanmasını yavaşlatmaya ya da önlemeye yardımcı olabilir.

        Yaygın distro basınçları 300-375 kPa aralığındadır, ancak riskler ve faydalar bilinerek başka basınçlar da kullanılabilir.

        Ağın basıncı, ona pompalayan son pompa tarafından belirlenir. Darboğazları önlemek için madenciler ile son pompa arasındaki diğer tüm pompalar maksimum hızlarına ayarlanmalı ve gereksiz cihazlar kaldırılmalıdır.

        Distro basıncını bir gaz analizörüyle doğrulayabilirsin, ancak uzay boşalmaları gibi nedenlerle oluşan yüksek talebin distronun uzun süre hedef basıncın altında kalmasına yol açabileceğini unutma. Yani basınçta bir düşüş görürsen panik yapma - geçici olabilir.
book-text-atmos-waste = Atık ağı, istasyondaki havayı kirleticilerden arındırmaktan sorumlu ana sistemdir.

        İlgili boruları Hoş Mat Kırmızı renklerinden ya da istasyondaki filtrelere hangi boruların bağlı olduğunu izlemek için bir tepsi tarayıcı kullanarak tanıyabilirsin.

        Atık ağı, atık gazları filtrelenmek ya da uzaya atılmak üzere taşımak için kullanılır. Basıncı 0 kPa'da tutmak idealdir, ancak kullanım sırasında bazen sıfır olmayan düşük bir basınçta olabilir.

        Teknisyenler atık gazları filtreleme ya da uzaya atma seçeneğine sahiptir. Uzaya atmak daha hızlı olsa da filtrelemek gazların geri dönüşüm ya da satış için yeniden kullanılmasını sağlar.

        Atık ağı, istasyondaki atmosfer sorunlarını teşhis etmek için de kullanılabilir. Yüksek seviyede bir atık gaz büyük bir sızıntıya işaret edebilirken, atık olmayan gazların varlığı bir filtre yapılandırması ya da fiziksel bağlantı sorununa işaret edebilir. Gazlar yüksek sıcaklıktaysa bu bir yangına işaret edebilir.
book-text-atmos-alarms = Hava alarmları, yerel atmosferin yönetilmesi ve izlenmesi için istasyonların her yerine yerleştirilmiştir.

            Hava alarmı arayüzü teknisyenlere bağlı sensörlerin bir listesini, okumalarını ve eşikleri ayarlama imkânını sunar. Bu eşikler hava alarmının alarm durumunu belirlemek için kullanılır. Teknisyenler arayüzü menfezler için hedef basınçları ayarlamak ve filtrelerin çalışma hızlarını ve hedef gazlarını yapılandırmak için de kullanabilir.

            Arayüz hava alarmının kontrolündeki cihazların ince ayarına izin verse de, alarmın hızlı yapılandırılması için birkaç mod da mevcuttur. Alarm durumu değiştiğinde bu modlara otomatik olarak geçilir:
            - Filtreleme: Varsayılan mod
            - Filtreleme (geniş): Filtrelerin daha geniş bir alanı temizlemesi için çalışmalarını değiştiren bir filtreleme modu
            - Doldur: Filtreleri devre dışı bırakır ve menfezleri maksimum basınçlarına ayarlar
            - Panik: Menfezleri devre dışı bırakır ve filtreleri emmeye ayarlar

            Cihazları hava alarmlarına bağlamak için bir multitool ya da ağ yapılandırıcı kullanılabilir.
book-text-atmos-vents =
    Aşağıda birkaç atmosfer cihazı için hızlı bir başvuru kılavuzu var:

                Pasif Menfezler:
                Bu menfezler güç gerektirmez, gazların bağlı oldukları boru ağına serbestçe girip çıkmasına izin verir.

                Etkin Menfezler:
                İstasyondaki en yaygın menfezlerdir. Dahili bir pompaları vardır ve güç gerektirirler. Varsayılan olarak yalnızca borulardan dışarı gaz pompalarlar ve yalnızca 101 kpa'ya kadar. Ancak bir hava alarmı kullanılarak yeniden yapılandırılabilirler. Ayrıca uzaya gaz pompalamayı önlemek için oda 1 kpa'nın altındaysa kilitlenirler.

                Hava Filtreleri:
                Bu cihazlar gazların ortamdan alınıp bağlı boru ağına aktarılmasını sağlar. Bir hava alarmına bağlandıklarında belirli gazları seçecek şekilde yapılandırılabilirler.

                Hava Enjektörleri:
                Enjektörler etkin menfezlere benzer, ancak dahili bir pompaları yoktur ve güç gerektirmezler. Yapılandırılamazlar, ancak gazları çok daha yüksek basınçlara kadar pompalamaya devam edebilirler.
