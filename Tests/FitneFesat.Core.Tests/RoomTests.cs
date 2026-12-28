using System;
using System.IO;
using FitneFesat.Game;
using FitneFesat.Net;
using NUnit.Framework;

namespace FitneFesat.Core.Tests
{
    public class RoomTests
    {
        RoomSeats room;

        [SetUp]
        public void NewRoom() => room = new RoomSeats();

        RoomSeats.Seat Enter(int connection, string name, string ticket = "", bool playing = false)
            => room.Join(connection, new Hello { name = name, ticket = ticket }, playing, 15, out _, out _);

        [Test]
        public void Ad_tek_basina_kopan_oyuncunun_rolunu_acmaz()
        {
            var first = Enter(1, "Ece");
            var second = Enter(2, "Ece");
            first.PlayerId = 3;
            second.PlayerId = 4;
            Assert.AreEqual("Ece 2", second.Name);
            Assert.AreNotEqual(first.Ticket, second.Ticket);
            room.Disconnect(1, true);
            room.Disconnect(2, true);
            Assert.IsNull(Enter(3, "Ece", playing: true));
            Assert.IsNull(Enter(4, second.Name, first.Ticket, true));
            Assert.IsFalse(second.Connected);
            var returning = Enter(5, second.Name, second.Ticket, true);
            Assert.AreEqual(4, returning.PlayerId);
            Assert.AreSame(second, returning);
            Assert.IsFalse(first.Connected);
            Assert.AreEqual(2, room.All.Count);
        }

        [Test]
        public void Geciken_eski_baglanti_yeni_baglantiyi_kapatmaz()
        {
            var first = Enter(1, "Can");
            var hello = new Hello { name = "Can", ticket = first.Ticket };
            var seat = room.Join(2, hello, true, 15, out int old, out _);
            Assert.AreEqual(1, old);
            Assert.IsFalse(room.Disconnect(old, true));
            Assert.IsTrue(seat.Connected);
            Assert.AreEqual(2, seat.ConnId);
            Assert.AreEqual(1, room.All.Count);
        }

        [Test]
        public void Ev_sahibi_yetkisi_oyuncu_biletiyle_alinamaz()
        {
            var first = room.Join(1, new Hello { name = "Bora", token = room.HostToken }, false, 15, out _, out _);
            Assert.IsTrue(first.IsHost);
            room.Disconnect(1, true);
            Assert.IsNull(Enter(3, first.Name, first.Ticket, true));
            Assert.IsFalse(first.Connected);
        }

        [Test]
        public void Dolu_odada_ikinci_kayit_ve_fazla_oyuncu_alinmaz()
        {
            for (int i = 1; i <= 15; i++)
            {
                var seat = Enter(i, "1234567890123456");
                Assert.LessOrEqual(seat.Name.Length, 16);
            }
            Assert.IsNull(Enter(16, "Fazla"));
            Assert.IsTrue(room.Disconnect(15, false));
            Assert.IsNull(Enter(1, "Aynı bağlantı"));
            Assert.IsNotNull(Enter(16, "Yeni"));
            Assert.AreEqual(15, room.All.Count);
        }

        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        public void Eski_protokol_lobiye_giremez(int version)
        {
            Assert.IsNull(room.Join(1, new Hello { name = "Mert", version = version }, false, 15, out _, out var error));
            StringAssert.Contains("sürümü", error);
            Assert.IsEmpty(room.All);
        }

        [TestCase(" ")]
        [TestCase("Ali|Veli")]
        [TestCase("<b>Ali</b>")]
        [TestCase("Ad\nSoyad")]
        public void Oda_kaydini_ve_yazi_bicimini_bozan_adlar_alinmaz(string name)
        {
            Assert.IsNull(Enter(1, name));
            Assert.IsEmpty(room.All);
        }

        [Test]
        public void Uygulama_yeniden_acildiginda_bilet_yalniz_ayni_oda_ve_ada_verilir()
        {
            var dir = Directory.CreateTempSubdirectory("fitnefesat-");
            try
            {
                var seat = Enter(1, "Yağmur");
                var device = new ReturnTicket(dir.FullName);
                Assert.IsFalse(device.HasTicket);
                device.Save("10.0.0.4:47779", seat.Name, seat.Ticket);
                room.Disconnect(1, true);
                var afterRestart = new ReturnTicket(dir.FullName);
                Assert.IsTrue(afterRestart.HasTicket);
                Assert.IsEmpty(afterRestart.For("10.0.0.4", seat.Name));
                Assert.IsEmpty(afterRestart.For("10.0.0.4:47779", "Yağmur 2"));
                var saved = afterRestart.For("10.0.0.4:47779", seat.Name);
                Assert.AreSame(seat, Enter(2, seat.Name, saved, true));
                afterRestart.Clear();
                Assert.IsFalse(afterRestart.HasTicket);
                Assert.IsFalse(new ReturnTicket(dir.FullName).HasTicket);
                Assert.IsEmpty(new ReturnTicket(dir.FullName).For("10.0.0.4:47779", seat.Name));
            }
            finally { dir.Delete(true); }
        }
    }
}
