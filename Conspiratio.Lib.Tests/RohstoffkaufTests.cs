using Conspiratio.Lib.Allgemein;
using Conspiratio.Lib.Gameplay.Spielwelt;

using Xunit;

namespace Conspiratio.Lib.Tests
{
    public class RohstoffkaufTests
    {
        private const int Dragonrock = 5;
        private const int Holz = 5;

        [Fact]
        public void Wiederholte_Kaeufe_koennen_den_Stadtbestand_nicht_ueberschreiten()
        {
            StarteHolzhandel(menschen: 1);
            var handel = new HandelsManager();
            var spieler = SW.Dynamisch.GetAktHum();

            Assert.Equal(6, handel.KaufeRohstoff(Dragonrock, Holz, 6, out _));
            int talerNachErstemKauf = spieler.GetTaler();

            Assert.Equal(0, handel.KaufeRohstoff(Dragonrock, Holz, 6, out string fehler));
            Assert.NotEmpty(fehler);
            Assert.Equal(6, handel.GetLagerbestand(Dragonrock, Holz));
            Assert.Equal(talerNachErstemKauf, spieler.GetTaler());

            Assert.Equal(4, handel.KaufeRohstoff(Dragonrock, Holz, 4, out _));
            Assert.Equal(10, handel.GetLagerbestand(Dragonrock, Holz));
        }

        [Fact]
        public void Hotseat_Kaeufe_teilen_den_Bestand_und_werden_nur_einmal_ausgebucht()
        {
            StarteHolzhandel(menschen: 2);
            var handel = new HandelsManager();
            var stadt = SW.Dynamisch.GetStadtwithID(Dragonrock);

            Assert.Equal(6, handel.KaufeRohstoff(Dragonrock, Holz, 6, out _));
            SW.Dynamisch.SetAktiverSpieler(2);
            Assert.Equal(0, handel.KaufeRohstoff(Dragonrock, Holz, 6, out _));
            Assert.Equal(3, handel.KaufeRohstoff(Dragonrock, Holz, 3, out _));

            Assert.Equal(10, stadt.GetRohstoffIDXVorrat(Holz));
            SW.Dynamisch.RohBedarfAktRundenEnde();
            Assert.Equal(1, stadt.GetRohstoffIDXVorrat(Holz));

            SW.Dynamisch.RohBedarfAktRundenEnde();
            Assert.Equal(1, stadt.GetRohstoffIDXVorrat(Holz));
        }

        [Theory]
        [InlineData(10, 5, 13, 2)]
        [InlineData(0, 10, 10, 0)]
        public void Vorgemerkte_Verkaeufe_zaehlen_auch_wenn_der_Verkaeufer_spaeter_abgerechnet_wird(
            int stadtbestand, int verkauf, int kauf, int restbestand)
        {
            StarteHolzhandel(menschen: 2, stadtbestand: stadtbestand);
            var handel = new HandelsManager();
            var stadt = SW.Dynamisch.GetStadtwithID(Dragonrock);

            SW.Dynamisch.SetAktiverSpieler(2);
            Assert.Equal(verkauf, SW.Dynamisch.GetAktHum().SetStadtRohstoffAnzahl(Dragonrock, Holz, verkauf));
            Assert.True(handel.VerkaufeRohstoff(Dragonrock, Holz, verkauf) > 0);

            SW.Dynamisch.SetAktiverSpieler(1);
            Assert.Equal(kauf, handel.KaufeRohstoff(Dragonrock, Holz, kauf, out _));
            Assert.Equal(stadtbestand, stadt.GetRohstoffIDXVorrat(Holz));

            SW.Dynamisch.RohBedarfAktRundenEnde();
            Assert.Equal(restbestand, stadt.GetRohstoffIDXVorrat(Holz));
        }

        /// <summary>
        /// Passt nur ein Teil ins Lager, wird genau dieser Teil gekauft und bezahlt. Vorher wanderte er
        /// bei vorhandenem Altbestand ins Lager, während der Kauf als gescheitert galt - die Ware war
        /// umsonst.
        /// </summary>
        [Fact]
        public void Teilkauf_bei_knappem_Lager_wird_bezahlt()
        {
            StarteHolzhandel(menschen: 1, stadtbestand: 500);
            var handel = new HandelsManager();
            var spieler = SW.Dynamisch.GetAktHum();
            spieler.SetTaler(100_000);
            spieler.SetStadtRohstoffAnzahl(Dragonrock, Holz, 950);
            int preis = SW.Dynamisch.GetStadtwithID(Dragonrock).GetRohstoffPreisVonIDX(Holz)
                + SW.Statisch.GetEinkaufspreisZuschlag();

            Assert.Equal(50, handel.KaufeRohstoff(Dragonrock, Holz, 200, out string fehler));

            Assert.Contains("50", fehler);
            Assert.Equal(1000, handel.GetLagerbestand(Dragonrock, Holz));
            Assert.Equal(100_000 - 50 * preis, spieler.GetTaler());
        }

        [Fact]
        public void Kauf_bei_vollem_Lager_kostet_nichts_und_liefert_nichts()
        {
            StarteHolzhandel(menschen: 1, stadtbestand: 500);
            var handel = new HandelsManager();
            var spieler = SW.Dynamisch.GetAktHum();
            spieler.SetTaler(100_000);
            spieler.SetStadtRohstoffAnzahl(Dragonrock, Holz, 1000);

            Assert.Equal(0, handel.KaufeRohstoff(Dragonrock, Holz, 200, out string fehler));

            Assert.NotEmpty(fehler);
            Assert.Equal(1000, handel.GetLagerbestand(Dragonrock, Holz));
            Assert.Equal(100_000, spieler.GetTaler());
        }

        /// <summary>
        /// Ein leicht überfülltes Lager (die Toleranz lässt bis zu vier Einheiten zu) muss sich leeren
        /// lassen. Vorher galt auch die Entnahme als "kein Platz": Der Erlös kam, die Ware blieb.
        /// </summary>
        [Fact]
        public void Verkauf_aus_ueberfuelltem_Lager_mindert_den_Bestand()
        {
            StarteHolzhandel(menschen: 1);
            var handel = new HandelsManager();
            var spieler = SW.Dynamisch.GetAktHum();
            Assert.Equal(1004, spieler.SetStadtRohstoffAnzahl(Dragonrock, Holz, 1004));

            Assert.True(handel.VerkaufeRohstoff(Dragonrock, Holz, 1) > 0);

            Assert.Equal(1003, handel.GetLagerbestand(Dragonrock, Holz));
        }

        private static void StarteHolzhandel(int menschen, int stadtbestand = 10)
        {
            TestSpielwelt.Starte(menschen: menschen, seed: 44);
            var stadt = SW.Dynamisch.GetStadtwithID(Dragonrock);
            stadt.SetRohstoffVorratWithIDXToY(Holz, stadtbestand);
            stadt.SetEinwohnerAufX(0); // Nur die Handelsbuchungen wirken beim Jahreswechsel.

            for (int id = 1; id <= menschen; id++)
            {
                var spieler = SW.Dynamisch.GetHumWithID(id);
                spieler.SetTaler(1000);
                var werkstatt = spieler.GetSpielerHatInStadtXWerkstaettenY(1, Dragonrock);
                werkstatt.SetRohstoffID(Holz);
                werkstatt.SetEnabled(true);
                werkstatt.SetSkillX(1, 100);
            }
        }
    }
}
