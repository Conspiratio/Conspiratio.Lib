using System;
using System.Linq;

using Conspiratio.Lib.Allgemein;
using Conspiratio.Lib.Gameplay.Spielwelt;

using Xunit;

namespace Conspiratio.Lib.Tests
{
    public class AemterTests
    {
        [Theory]
        [InlineData(2)]
        [InlineData(3)]
        public void StimmeZaehltNachRueckzugFuerDenAngezeigtenBewerber(int erwarteterGewinner)
        {
            var aemter = BereiteWahlMitBewerbungslueckeVor();
            var ansicht = aemter.ErstelleWahlAnsicht(1);
            int stimme = ansicht.Kandidaten.FindIndex(kandidat => kandidat.SpielerId == erwarteterGewinner);

            var ergebnis = aemter.WerteWahlAus(1, Enumerable.Repeat(stimme, ansicht.Waehler.Count).ToArray());

            Assert.Equal(erwarteterGewinner, ergebnis.GewinnerId);
            Assert.False(ergebnis.WarLoswahl);
            Assert.Equal(erwarteterGewinner, SW.Dynamisch.GetStadtwithID(1).GetAmtX(1));
            Assert.False(SW.Dynamisch.GetWahlX(1).IstDieWahlVoll());

            for (int spielerId = 1; spielerId <= 3; spielerId++)
            {
                var statistik = SW.Dynamisch.GetHumWithID(spielerId).GetSpielerStatistik();
                Assert.Equal(spielerId == 1 ? 0 : 1, statistik.SWahlenTeilgenommen);
                Assert.Equal(spielerId == erwarteterGewinner ? 1 : 0, statistik.SWahlenGewonnen);
            }
        }

        [Fact]
        public void LosBeiStimmengleichheitBeruecksichtigtNurBewerberMitDenMeistenStimmen()
        {
            var aemter = BereiteWahlMitBewerbungslueckeVor();
            SW.Dynamisch.GetWahlX(1).Waehler3 = 0;
            var ansicht = aemter.ErstelleWahlAnsicht(1);
            int stimmeFuerSpieler2 = ansicht.Kandidaten.FindIndex(kandidat => kandidat.SpielerId == 2);
            int stimmeFuerSpieler3 = ansicht.Kandidaten.FindIndex(kandidat => kandidat.SpielerId == 3);
            SW.Statisch.SetRnd(1);

            var ergebnis = aemter.WerteWahlAus(1, new[] { stimmeFuerSpieler2, stimmeFuerSpieler3 });

            Assert.True(ergebnis.WarLoswahl);
            Assert.Contains(ergebnis.GewinnerId, new[] { 2, 3 });
        }

        [Fact]
        public void LoswahlZiehtDenEinzigenBewerberAuchHinterEinerLuecke()
        {
            TestSpielwelt.Starte(seed: 1);
            var wahl = SW.Dynamisch.GetWahlX(1);
            wahl.AmtID = 1;
            wahl.GebietID = 1;
            wahl.SetKandidatenXAufY(2, 1);

            var ergebnis = new AemterManager().WerteWahlAus(1, Array.Empty<int>());

            Assert.True(ergebnis.WarLoswahl);
            Assert.Equal(1, ergebnis.GewinnerId);
        }

        [Theory]
        [InlineData(1, false)]
        [InlineData(2, false)]
        [InlineData(1, true)]
        public void WahlOhneLueckenBehaeltDieZufallsfolge(int seed, bool ohneStimmen)
        {
            TestSpielwelt.Starte(seed: 1);
            SW.Dynamisch.AmtVonXfreigeben(SW.Dynamisch.GetStadtwithID(1).GetAmtX(1));
            var wahl = SW.Dynamisch.GetWahlX(1);
            int[] kandidaten =
            {
                TestSpielwelt.SetzeKiGegner(1, 0),
                TestSpielwelt.SetzeKiGegner(2, 0),
                TestSpielwelt.SetzeKiGegner(3, 0)
            };
            for (int platz = 0; platz < kandidaten.Length; platz++)
                wahl.SetKandidatenXAufY(platz, kandidaten[platz]);

            var zufall = new Random(seed);
            int[] auslosbareIndizes = ohneStimmen ? new[] { 0, 1, 2 } : new[] { 0, 2 };
            int erwarteterGewinner = kandidaten[auslosbareIndizes[zufall.Next(0, auslosbareIndizes.Length)]];
            SW.Statisch.SetRnd(seed);

            var ergebnis = new AemterManager().WerteWahlAus(1, ohneStimmen ? null : new[] { 2, 0 });

            Assert.True(ergebnis.WarLoswahl);
            Assert.Equal(erwarteterGewinner, ergebnis.GewinnerId);
            Assert.Equal(zufall.Next(), SW.Statisch.Rnd.Next());
        }

        [Fact]
        public void WahlOhneBewerberKannNichtAusgezaehltWerden()
        {
            TestSpielwelt.Starte(seed: 1);
            SW.Dynamisch.AmtVonXfreigeben(SW.Dynamisch.GetStadtwithID(1).GetAmtX(1));
            var wahl = SW.Dynamisch.GetWahlX(1);
            Array.Clear(wahl.GetKandidaten(), 0, wahl.GetKandidaten().Length);

            Assert.Throws<InvalidOperationException>(() => new AemterManager().WerteWahlAus(1, Array.Empty<int>()));

            Assert.Equal(0, SW.Dynamisch.GetStadtwithID(1).GetAmtX(1));
            Assert.True(wahl.IstDieWahlVoll());
        }

        /// <summary>
        /// Eine angelegte Wahl ohne einen einzigen Bewerber darf den Jahreswechsel nicht abbrechen.
        /// `IstDieWahlVoll` prüft nur, ob die Wahl überhaupt angelegt ist – zuvor wurde trotzdem blind
        /// einer der KI-Plätze ausgewürfelt und der leere Platz (Kandidat 0) führte zur
        /// NullReferenceException. Gefunden vom automatischen Spieldurchlauf des Godot-Clients.
        /// </summary>
        [Fact]
        public void WahlOhneBewerberBrichtDasAuffuellenNichtAb()
        {
            TestSpielwelt.Starte(seed: 1);

            var wahl = SW.Dynamisch.GetWahlX(1);
            wahl.AmtID = 1;
            wahl.GebietID = 1;
            wahl.Stufe = 0;

            // Kein einziger Kandidat – genau der Zustand, der den Absturz auslöste.
            foreach (int platz in new[] { 0, 1 })
                wahl.SetKandidatenXAufY(platz, 0);

            var aemter = new AemterManager();

            aemter.FuelleRestlicheAemter();

            // Das Amt bleibt unbesetzt; die Wahl steht damit im nächsten Jahr erneut an.
            Assert.Equal(1, SW.Dynamisch.GetWahlX(1).AmtID);
        }

        /// <summary>Ist genau ein Bewerber da, gewinnt er – auch wenn die übrigen Plätze leer sind.</summary>
        [Fact]
        public void EinzelnerBewerberGewinntDasAmt()
        {
            TestSpielwelt.Starte(seed: 2);

            int kiId = TestSpielwelt.SetzeKiGegner(1, 0);

            var wahl = SW.Dynamisch.GetWahlX(1);
            wahl.AmtID = 1;
            wahl.GebietID = 1;
            wahl.Stufe = 0;
            wahl.SetKandidatenXAufY(0, 0);
            wahl.SetKandidatenXAufY(1, kiId);

            new AemterManager().FuelleRestlicheAemter();

            Assert.Equal(1, SW.Dynamisch.GetSpWithID(kiId).GetAmtID());
        }

        private static AemterManager BereiteWahlMitBewerbungslueckeVor()
        {
            TestSpielwelt.Starte(menschen: 3, seed: 1);
            SW.Dynamisch.AmtVonXfreigeben(SW.Dynamisch.GetStadtwithID(1).GetAmtX(1));
            var aemter = new AemterManager();

            for (int spielerId = 1; spielerId <= 3; spielerId++)
            {
                SW.Dynamisch.SetAktiverSpieler(spielerId);
                Assert.True(aemter.WahlAnmeldungUmschalten(1).Angemeldet);
            }

            SW.Dynamisch.SetAktiverSpieler(1);
            Assert.False(aemter.WahlAnmeldungUmschalten(1).Angemeldet);

            return aemter;
        }
    }
}
