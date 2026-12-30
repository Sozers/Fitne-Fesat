using System;

namespace FitneFesat.Core
{
    public enum Faction
    {
        Kasaba,
        Kumpas,
        Tarafsiz
    }

    // Sıra önemlidir: ağ üzerinden sayı olarak gider.
    public enum Role
    {
        Aga,
        Kadi,
        Subasi,
        Kabadayi,
        Hekim,
        Gozcu,
        Cengi,
        Ahali,
        Zorba,
        Fedai,
        Mufteri,
        Dervis,
        Yamyam,
        Kanli,
        Maskara
    }

    public static class RoleInfo
    {
        public static readonly Role[] All = (Role[])Enum.GetValues(typeof(Role));

        public static Faction FactionOf(Role role)
        {
            switch (role)
            {
                case Role.Zorba:
                case Role.Fedai:
                case Role.Mufteri:
                    return Faction.Kumpas;
                case Role.Dervis:
                case Role.Yamyam:
                case Role.Kanli:
                case Role.Maskara:
                    return Faction.Tarafsiz;
                default:
                    return Faction.Kasaba;
            }
        }

        public static string Name(Role role)
        {
            switch (role)
            {
                case Role.Aga: return "Ağa";
                case Role.Kadi: return "Kadı";
                case Role.Subasi: return "Subaşı";
                case Role.Kabadayi: return "Kabadayı";
                case Role.Hekim: return "Hekim";
                case Role.Gozcu: return "Gözcü";
                case Role.Cengi: return "Çengi";
                case Role.Ahali: return "Ahali";
                case Role.Zorba: return "Zorba";
                case Role.Fedai: return "Fedai";
                case Role.Mufteri: return "Müfteri";
                case Role.Dervis: return "Derviş";
                case Role.Yamyam: return "Yamyam";
                case Role.Kanli: return "Kanlı";
                case Role.Maskara: return "Maskara";
                default: return role.ToString();
            }
        }

        public static string FactionName(Faction faction)
        {
            switch (faction)
            {
                case Faction.Kasaba: return "Kasaba";
                case Faction.Kumpas: return "Kumpas";
                default: return "Tarafsız";
            }
        }

        // Görsel dosyalarının adı ve klasörü (Assets/FitneVeFesat/Portreler/<Klasör>/<Anahtar>.png).
        public static string Key(Role role)
        {
            return role.ToString();
        }

        public static string PortraitFolder(Role role)
        {
            switch (FactionOf(role))
            {
                case Faction.Kumpas: return "Kumpas";
                case Faction.Tarafsiz: return "Tarafsiz";
                default: return "Kasaba";
            }
        }

        // Subaşı'nın araştırmasında şüpheli görünen roller (sahte delil ayrıca işlenir).
        public static bool LooksSuspicious(Role role)
        {
            return role == Role.Fedai || role == Role.Mufteri || role == Role.Yamyam;
        }

        public static string Description(Role role)
        {
            switch (role)
            {
                case Role.Aga:
                    return "İlk günden sonra gündüz kimliğini açıklayabilirsin. Verdiğin oy daha fazla sayılır, ancak Hekim artık seni koruyamaz.";
                case Role.Kadi:
                    return "İlk günden sonra bir oyuncuyu gece için zindana alabilirsin. Saldırılardan korunur ve yeteneğini kullanamaz. Sorgudan sonra infaz edebilirsin. Bir Kasaba üyesini infaz edersen kalan haklarını kaybedersin.";
                case Role.Subasi:
                    return "Her gece bir oyuncuyu araştırırsın: Masum ya da Şüpheli. Zorba masum görünür; Müfteri'nin iftira attığı kişi şüpheli görünür.";
                case Role.Kabadayi:
                    return "İlk geceden sonra saldırı hakkın varsa bir oyuncuya ateş edebilirsin. Bir Kasaba üyesini öldürürsen ertesi gece vicdan azabından canına kıyarsın.";
                case Role.Hekim:
                    return "Her gece bir oyuncuyu saldırılardan korursun. Kendini koruma hakkını oda ayarları belirler. Kimliğini açıklamış Ağa'yı koruyamazsın.";
                case Role.Gozcu:
                    return "Her gece bir oyuncuyu gözetlersin ve onu ziyaret edenlerin adlarını öğrenirsin.";
                case Role.Cengi:
                    return "Her gece bir oyuncunun dikkatini dağıtırsın; o gece yeteneğini kullanamaz. Kadı'yı engelleyemezsin. Yamyam'ı ziyaret edersen seni öldürür.";
                case Role.Ahali:
                    return "Gece seçimin yok, yalnızca onay ver. Gündüz anlatılanları karşılaştır, çelişkileri bul ve şüphelendiğin kişiye oy ver.";
                case Role.Zorba:
                    return "Kumpas'ın lideri. Her gece öldürülecek kişiyi sen seçersin. Subaşı'ya masum görünürsün. Fedai yoksa saldırıyı kendin yaparsın.";
                case Role.Fedai:
                    return "Kıdemli Fedai saldırır. Zorba hedef seçmediyse kıdemli Fedai'nin seçimi geçerlidir. Yedek Fedai hedef önerir. Subaşı seni şüpheli görür.";
                case Role.Mufteri:
                    return "Her gece birine sahte delil yerleştirirsin. Subaşı o gece onu araştırırsa şüpheli görür. Son kalan Kumpas üyesi olursan saldırı yeteneği kazanırsın.";
                case Role.Dervis:
                    return "Hiçbir tarafa ait değilsin. Oyun bittiğinde hayattaysan kazanırsın.";
                case Role.Yamyam:
                    return "Her gece istediğin bir oyuncuya saldırırsın. Kimse seni engelleyemez; seni oyalamaya gelen Çengi'yi de öldürürsün. Kasaba ve Kumpas tükenince kazanırsın.";
                case Role.Kanli:
                    return "Sana bir Kasaba üyesi hedef verildi. Onu gündüz oylamasıyla idam ettirirsen kazanırsın. Hedefin başka bir yolla ölürse Maskara olursun.";
                case Role.Maskara:
                    return "Gündüz kendini şüpheli göster. Divanda idam edilirsen kazanırsın. Gece ölürsen kaybedersin.";
                default:
                    return "";
            }
        }

        public static bool IsKumpas(Role role)
        {
            return FactionOf(role) == Faction.Kumpas;
        }
    }
}
