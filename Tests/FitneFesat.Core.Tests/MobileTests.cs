using System;
using FitneFesat.Core;
using FitneFesat.Game;
using FitneFesat.Net;
using NUnit.Framework;

namespace FitneFesat.Core.Tests
{
    public class MobileTests
    {
        sealed class Provider : IEndAdProvider
        {
            public int checks, shows;
            public bool ready = true;
            public bool fail;
            public bool CanShow { get { checks++; return ready; } }
            public void Show() { shows++; if (fail) throw new InvalidOperationException(); }
        }

        static PlayerView Result() => new PlayerView { phase = (int)Phase.GameOver, over = true, outcome = Outcome.Draw };

        [Test]
        public void Lobide_ve_oyun_surerken_reklam_saglayicisina_dokunulmaz()
        {
            var ads = new EndOfGameAds();
            var p = new Provider();
            ads.OnResult(null, p);
            foreach (Phase phase in Enum.GetValues(typeof(Phase)))
                if (phase != Phase.GameOver) ads.OnResult(new PlayerView { phase = (int)phase, over = true, outcome = Outcome.Town }, p);
            ads.OnResult(new PlayerView { phase = (int)Phase.GameOver, over = true }, p);
            ads.OnResult(new PlayerView { phase = (int)Phase.GameOver, outcome = Outcome.Town }, p);
            Assert.AreEqual(0, p.checks);
            Assert.AreEqual(0, p.shows);
        }

        [Test]
        public void Sonuc_ekrani_her_oyun_icin_tek_gosterim_yapar()
        {
            var ads = new EndOfGameAds();
            var p = new Provider();
            ads.OnResult(Result(), p);
            ads.OnResult(Result(), p);
            Assert.AreEqual(1, p.shows);
            ads.Reset();
            ads.OnResult(Result(), p);
            Assert.AreEqual(2, p.shows);
        }

        [Test]
        public void Reklam_izinli_ve_hazir_degilse_gecikmeli_gosterilmez()
        {
            var ads = new EndOfGameAds();
            var p = new Provider { ready = false };
            ads.OnResult(Result(), p);
            p.ready = true;
            ads.OnResult(Result(), p);
            Assert.AreEqual(0, p.shows);
            ads.Reset();
            Assert.DoesNotThrow(() => ads.OnResult(Result(), null));
            ads.Reset();
            p.fail = true;
            Assert.DoesNotThrow(() => ads.OnResult(Result(), p));
            Assert.AreEqual(1, p.shows);
        }

        [TestCase("192.168.43.1", 47778)]
        [TestCase(" 192.168.43.1:47779 ", 47779)]
        [TestCase("192.168.43.1:47787", 47787)]
        public void Elle_katilma_sunucunun_actigi_portu_kullanir(string input, int expected)
        {
            Assert.True(RoomAddress.Parse(input, out string address, out int port));
            Assert.AreEqual("192.168.43.1", address);
            Assert.AreEqual(expected, port);
        }

        [TestCase("10.0.0.2:47779\tİpek odası", true)]
        [TestCase("192.168.1.2:47778\tÇınar odası (2)", true)]
        [TestCase("10.0.0.2:47778\t", false)]
        [TestCase("127.0.0.1:47778\tYerel", false)]
        [TestCase("0.0.0.0:47778\tOda", false)]
        [TestCase("255.255.255.255:47778\tOda", false)]
        [TestCase("10.0.0.2:47788\tOda", false)]
        [TestCase("10.0.0.2:80\tOda", false)]
        [TestCase("10.0.0.2\tOda", false)]
        [TestCase("10.0.0.2\tOda: 2", false)]
        [TestCase("10.0.0.2:47778\tOda\tBaşka", false)]
        [TestCase("bozuk", false)]
        public void Telefon_kesfi_gecerli_oda_kayitlarini_ayiklar(string line, bool expected)
        {
            Assert.AreEqual(expected, RoomAddress.ReadService(line, out var ip, out var port, out var name));
            if (expected) Assert.AreEqual(line, ip + ":" + port + "\t" + name);
        }
    }
}
