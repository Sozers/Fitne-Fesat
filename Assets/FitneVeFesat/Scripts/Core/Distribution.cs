using System;
using System.Collections.Generic;
using System.Linq;

namespace FitneFesat.Core
{
    // Oyuncu sayısına göre taraf sayıları ve rastgele rol seçimi: TASARIM.md 8. bölüm.
    public static class Distribution
    {
        public static bool TryGetCounts(int players, out int kasaba, out int kumpas, out int tarafsiz)
        {
            switch (players)
            {
                case 3: kasaba = 2; kumpas = 1; tarafsiz = 0; return true;
                case 4: kasaba = 3; kumpas = 1; tarafsiz = 0; return true;
                case 5: kasaba = 4; kumpas = 1; tarafsiz = 0; return true;
                case 6: kasaba = 4; kumpas = 2; tarafsiz = 0; return true;
                case 7: kasaba = 5; kumpas = 2; tarafsiz = 0; return true;
                case 8: kasaba = 5; kumpas = 2; tarafsiz = 1; return true;
                case 9: kasaba = 6; kumpas = 2; tarafsiz = 1; return true;
                case 10: kasaba = 6; kumpas = 3; tarafsiz = 1; return true;
                case 11: kasaba = 7; kumpas = 3; tarafsiz = 1; return true;
                case 12: kasaba = 8; kumpas = 3; tarafsiz = 1; return true;
                case 13: kasaba = 8; kumpas = 3; tarafsiz = 2; return true;
                case 14: kasaba = 9; kumpas = 3; tarafsiz = 2; return true;
                case 15: kasaba = 10; kumpas = 3; tarafsiz = 2; return true;
                default: kasaba = kumpas = tarafsiz = 0; return false;
            }
        }

        static readonly Role[] KasabaSpecials =
        {
            Role.Aga, Role.Kadi, Role.Kabadayi, Role.Hekim, Role.Gozcu, Role.Cengi
        };

        static readonly Role[] Neutrals = { Role.Dervis, Role.Yamyam, Role.Kanli, Role.Maskara };

        // Rolleri seçer (sırasız). Oyunculara dağıtmak için ayrıca karıştırılır.
        // Oda ayarlarında kapatılan roller çıkmaz. Kapatılan tarafsızların yeri Kasaba'ya geçer.
        public static List<Role> Draw(int players, Random rng, RoomSettings settings = null)
        {
            if (!TryGetCounts(players, out int kasaba, out int kumpas, out int tarafsiz))
                throw new ArgumentOutOfRangeException(nameof(players), "Oyuncu sayısı 3 ile 15 arasında olmalı.");
            if (settings != null && settings.IsSimple)
            {
                int k = SimpleKillers(players, settings.killers);
                var simple = Enumerable.Repeat(Role.Fedai, k).ToList();
                simple.AddRange(Enumerable.Repeat(Role.Ahali, players - k));
                return simple;
            }
            bool On(Role r) => settings == null || settings.IsOn(r);

            var neutrals = Neutrals.Where(On).ToList();
            if (neutrals.Count < tarafsiz)
            {
                kasaba += tarafsiz - neutrals.Count;
                tarafsiz = neutrals.Count;
            }

            var roles = new List<Role>();

            // Kasaba: Subaşı her oyunda; kalan yerler 6 özel rol ile Ahali arasından.
            roles.Add(Role.Subasi);
            var specials = KasabaSpecials.Where(On).ToList();
            for (int i = 1; i < kasaba; i++)
            {
                int pick = rng.Next(specials.Count + 1);
                if (pick == specials.Count)
                {
                    roles.Add(Role.Ahali);
                }
                else
                {
                    roles.Add(specials[pick]);
                    specials.RemoveAt(pick);
                }
            }

            // Kumpas: Zorba ve Müfteri birer kez, Fedai tekrarlanabilir; en az bir saldırgan.
            bool zorbaUsed = false, mufteriUsed = false, hasAttacker = false;
            for (int i = 0; i < kumpas; i++)
            {
                bool lastSlot = i == kumpas - 1;
                var options = new List<Role>();
                if (!zorbaUsed && On(Role.Zorba)) options.Add(Role.Zorba);
                options.Add(Role.Fedai);
                if (!mufteriUsed && On(Role.Mufteri) && !(lastSlot && !hasAttacker)) options.Add(Role.Mufteri);

                Role r = options[rng.Next(options.Count)];
                if (r == Role.Zorba) zorbaUsed = true;
                if (r == Role.Mufteri) mufteriUsed = true;
                if (r != Role.Mufteri) hasAttacker = true;
                roles.Add(r);
            }

            // Tarafsız: açık rollerden birbirinden farklı.
            Shuffle(neutrals, rng);
            roles.AddRange(neutrals.Take(tarafsiz));

            return roles;
        }

        // Basit modda katil sayısı: ayar 0 ise taraf tablosundaki Kumpas sayısı. Katiller hiçbir zaman
        // oyuncuların yarısına ulaşmaz (5–6 kişide en çok 2).
        public static int SimpleKillers(int players, int setting)
        {
            TryGetCounts(players, out _, out int kumpas, out _);
            int k = setting > 0 ? setting : kumpas;
            return Math.Max(1, Math.Min(k, (players - 1) / 2));
        }

        public static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
