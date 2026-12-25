using System;
using System.Linq;

using Conspiratio.Lib.Gameplay.Hinterzimmer;
using Conspiratio.Lib.Gameplay.Spielwelt;

using Xunit;

namespace Conspiratio.Lib.Tests
{
    /// <summary>
    /// Die Wertung des Kartenspiels "17 und 4". Ein Ass zählt immer 11 Punkte (anders als beim Black
    /// Jack); zwei Asse als Startblatt sind ein "Feuer" und gewinnen sofort. Gemeldet aus einem
    /// Testspiel: Mit zwei Assen fragte das Spiel nach einer weiteren Karte, und die überkaufte.
    /// </summary>
    public class KartenspielTests
    {
        // Kartennummern, wie Kartenspiel sie zieht: 0 = Zwei ... 8 = Zehn, 9 = Bube, 10 = Dame, 11 = König, 12 = Ass
        private const int Zwei = 0, Fuenf = 3, Sieben = 5, Neun = 7, Zehn = 8, Koenig = 11, Ass = 12;
        private const int AnzahlKarten = 13;
        private const int Startgeld = 10_000;
        private const int Einsatz = 100;

        [Theory]
        [InlineData(Ass, Koenig, 21)]
        [InlineData(Neun, Ass, 20)]
        [InlineData(Koenig, Zehn, 20)]
        public void Gewoehnliches_Startblatt_wird_gezaehlt_und_ist_kein_Feuer(int karte1, int karte2, int punkte)
        {
            var start = StarteRunde(Sieben, karte1, karte2).Austeilen();

            Assert.Equal(punkte, start.EigenePunkte);
            Assert.False(start.IstFeuer);
        }

        [Theory]
        [InlineData(Koenig, 26)]
        [InlineData(Ass, 27)]  // ein später gezogenes zweites Ass ist kein Feuer
        public void Ein_Ass_zaehlt_immer_elf(int gezogen, int punkte)
        {
            var spiel = StarteRunde(Sieben, Ass, Fuenf, gezogen);
            Assert.False(spiel.Austeilen().IstFeuer);

            var zug = spiel.SpielerZiehtKarte();

            Assert.Equal(punkte, zug.EigenePunkte);
            Assert.Equal(KartenZugStatus.Ueberkauft, zug.Status);
        }

        [Fact]
        public void Zwei_Asse_gewinnen_sofort_den_einfachen_Einsatz()
        {
            var spiel = StarteRunde(Sieben, Ass, Ass);
            Assert.True(spiel.Austeilen().IstFeuer);

            string meldung = spiel.FeuerAuswerten();

            Assert.Contains("Feuer", meldung);
            Assert.Equal(Startgeld + Einsatz, SW.Dynamisch.GetAktHum().GetTaler());
            Assert.False(spiel.FindetKartenspielStatt);  // die Runde ist beendet
        }

        /// <summary>Für den Bankhalter gilt dasselbe - auch gegen 21 Punkte.</summary>
        [Fact]
        public void Zwei_Asse_des_Gegners_schlagen_jedes_Blatt()
        {
            var spiel = StarteRunde(Ass, Koenig, Ass, Ass);
            Assert.Equal(21, spiel.Austeilen().EigenePunkte);

            var auswertung = spiel.GegnerZiehtUndWertetAus();

            Assert.Contains("Feuer", auswertung.Ergebnis);
            Assert.Equal(-Einsatz, auswertung.TalerDelta);
            Assert.Equal(Startgeld - Einsatz, SW.Dynamisch.GetAktHum().GetTaler());
            Assert.DoesNotContain("22", Assert.Single(auswertung.GegnerZuege));
            Assert.False(spiel.FindetKartenspielStatt);
        }

        [Fact]
        public void Spaeter_gezogene_Asse_ueberkaufen_den_Gegner()
        {
            var spiel = StarteRunde(Zwei, Koenig, Zehn, Ass, Ass);
            spiel.Austeilen();

            var auswertung = spiel.GegnerZiehtUndWertetAus();

            Assert.Contains("mit 24 überkauft", auswertung.Ergebnis);
            Assert.Equal(Einsatz, auswertung.TalerDelta);
        }

        /// <summary>Gibt die Karten in der gewünschten Reihenfolge aus: Gegner, zweimal Spieler, dann gezogene.</summary>
        private static Kartenspiel StarteRunde(params int[] karten)
        {
            TestSpielwelt.Starte(seed: 1);
            var spieler = SW.Dynamisch.GetAktHum();
            spieler.SetTaler(Startgeld);
            spieler.SetSpieltKartenGegenSpielerID(SW.Statisch.GetMinKIID());

            var spiel = new Kartenspiel();
            spiel.InitiiereKartenspielUndErmittleGegner();
            spiel.SetzeEinsatz(Einsatz);

            SW.Statisch.SetRnd(FindeSeed(karten));
            return spiel;
        }

        private static int FindeSeed(int[] karten)
        {
            for (int seed = 0; seed < 10_000_000; seed++)
            {
                var rnd = new Random(seed);

                if (karten.All(karte => rnd.Next(0, AnzahlKarten) == karte))
                    return seed;
            }

            throw new InvalidOperationException("Kein Seed liefert die Kartenfolge.");
        }
    }
}
