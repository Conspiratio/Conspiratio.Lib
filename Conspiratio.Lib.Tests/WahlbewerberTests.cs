using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using Conspiratio.Lib.Allgemein;
using Conspiratio.Lib.Gameplay.Spielwelt;

using Xunit;

namespace Conspiratio.Lib.Tests
{
    /// <summary>
    /// Jede offene Wahl hat zwei KI-Bewerber. Eine KI kann in mehreren Wahlen stehen, weil die
    /// Sperre `NimmtAnWahlTeil` zum Jahreswechsel fällt, während die Wahlen der eben Verstorbenen noch
    /// offen sind. Gewinnt sie eine davon, scheidet sie aus den übrigen aus – und dort rückte niemand
    /// nach. Verlor eine Wahl so beide Bewerber, blieb sie für immer leer stehen: Der Wahldialog bot
    /// einem menschlichen Wähler jedes Jahr dieselbe leere Liste an, aus der es kein Weiter gab.
    /// </summary>
    public class WahlbewerberTests
    {
        private const int Mensch = 1;
        private const int AmtRichter = 5;
        private const int StadtGebiet = 1;

        private static int Ki(int nummer) => SW.Statisch.GetMinKIID() + nummer;

        /// <summary>Legt eine Wahl zum Stadtrichter an und setzt die Bewerber der Reihe nach ein.</summary>
        private static void LegeWahlAn(int wahlId, int stadtId, params int[] bewerber)
        {
            var wahl = SW.Dynamisch.GetWahlX(wahlId);
            wahl.NullSetzen();
            wahl.AmtID = AmtRichter;
            wahl.GebietID = stadtId;

            for (int i = 0; i < bewerber.Length; i++)
                wahl.SetKandidatenXAufY(i, bewerber[i]);
        }

        private static List<int> KiBewerber(int wahlId)
            => SW.Dynamisch.GetWahlX(wahlId).GetKandidaten().Where(k => k >= SW.Statisch.GetMinKIID()).ToList();

        private static IEnumerable<int> OffeneWahlen()
            => Enumerable.Range(1, SW.Statisch.GetMaxAnzahlWahlen() - 1)
                         .Where(id => SW.Dynamisch.GetWahlX(id).IstDieWahlVoll());

        [Fact]
        public void Gewinnt_eine_KI_anderswo_rueckt_ein_Bewerber_nach()
        {
            TestSpielwelt.Starte(seed: 1);
            LegeWahlAn(1, 1, Ki(0), Ki(1));
            LegeWahlAn(2, 2, Ki(0), Ki(2));

            new AemterManager().WerteWahlAus(1, new List<int> { 0 });

            var bewerber = KiBewerber(2);
            Assert.Equal(2, bewerber.Distinct().Count());
            Assert.Contains(Ki(2), bewerber);
            Assert.DoesNotContain(Ki(0), bewerber);
        }

        /// <summary>Der gemeldete Fall: Beide Bewerber gewinnen anderswo, die dritte Wahl stand leer da.</summary>
        [Fact]
        public void Verliert_eine_Wahl_beide_Bewerber_steht_der_Waehler_nicht_vor_einer_leeren_Liste()
        {
            TestSpielwelt.Starte(seed: 1);
            LegeWahlAn(1, 1, Ki(0), Ki(2));
            LegeWahlAn(2, 2, Ki(1), Ki(3));
            LegeWahlAn(3, 3, Ki(0), Ki(1));
            var aemter = new AemterManager();

            aemter.WerteWahlAus(1, new List<int> { 0 });
            aemter.WerteWahlAus(2, new List<int> { 0 });

            Assert.Equal(2, aemter.ErstelleWahlAnsicht(3).Kandidaten.Count);
        }

        /// <summary>Der Rückzug eines Menschen lässt die KI-Bewerber unberührt.</summary>
        [Fact]
        public void Gewinnt_der_Mensch_anderswo_rueckt_niemand_nach()
        {
            TestSpielwelt.Starte(seed: 1);
            LegeWahlAn(1, 1, Ki(0), Ki(1), Mensch);
            LegeWahlAn(2, 2, Ki(2), Ki(3), Mensch);

            new AemterManager().WerteWahlAus(1, new List<int> { 2 });

            Assert.Equal(new[] { Ki(2), Ki(3) }, SW.Dynamisch.GetWahlX(2).GetKandidaten().Where(k => k != 0));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void Ueber_viele_Jahre_behaelt_jede_offene_Wahl_zwei_KI_Bewerber(int seed)
        {
            TestSpielwelt.Starte(seed: seed);

            for (int jahr = 1; jahr <= 25; jahr++)
            {
                SW.Dynamisch.KIAktionenDurchfuehren();
                new AemterManager().FuelleRestlicheAemter();
                new RundenEndeManager().FuehreKiTodesfaelleDurch();
                new RundenManager().SchalteZumNaechstenSpieler();

                foreach (int wahlId in OffeneWahlen())
                    Assert.True(KiBewerber(wahlId).Distinct().Count() == 2,
                                $"Jahr {jahr}: Wahl {wahlId} hat {KiBewerber(wahlId).Count} KI-Bewerber");
            }
        }

        /// <summary>
        /// Bestehende Spielstände tragen die leeren Wahlen schon in sich. Ohne Nachrücken beim Laden
        /// hinge ein betroffenes Spiel am nächsten Jahresende wieder an derselben Stelle.
        /// </summary>
        [Fact]
        public void Ein_Spielstand_mit_leerer_Wahl_ist_nach_dem_Laden_repariert()
        {
            TestSpielwelt.Starte(seed: 1);
            LegeWahlAn(1, StadtGebiet);
            LegeWahlAn(2, 2, Mensch, Ki(0));
            var ordner = Directory.CreateTempSubdirectory("conspiratio-wahl-");

            try
            {
                var speicher = new SpeicherManager(ordner.FullName);
                Assert.True(speicher.Speichern("Leer", out string fehler), fehler);
                Assert.True(speicher.Laden("Leer", out fehler), fehler);
            }
            finally
            {
                ordner.Delete(recursive: true);
            }

            Assert.Equal(2, KiBewerber(1).Distinct().Count());
            Assert.Equal(2, KiBewerber(2).Distinct().Count());
            Assert.Contains(Ki(0), KiBewerber(2));
            Assert.Contains(Mensch, SW.Dynamisch.GetWahlX(2).GetKandidaten());
        }

        /// <summary>
        /// Sind alle KIs schon für eine Wahl gemeldet, muss die Suche trotzdem enden. Sie zog bis dahin
        /// so lange weiter, bis sie eine unbeteiligte KI traf – also endlos.
        /// </summary>
        [Fact]
        public async Task Die_Bewerbersuche_endet_auch_wenn_alle_KIs_schon_gemeldet_sind()
        {
            TestSpielwelt.Starte(seed: 1);
            int inhaber = TestSpielwelt.SetzeKiGegner(0, AmtRichter);

            for (int id = SW.Statisch.GetMinKIID(); id < SW.Statisch.GetMaxKIID(); id++)
                SW.Dynamisch.GetKIwithID(id).SetNimmtAnWahlTeil(true);

            // Endet die Suche nicht, schlägt der Test nach dem Zeitlimit mit einer TimeoutException fehl.
            await Task.Run(() => SW.Dynamisch.AmtVonXfreigeben(inhaber)).WaitAsync(TimeSpan.FromSeconds(10));

            Assert.Equal(2, KiBewerber(OffeneWahlen().Single()).Distinct().Count());
        }

        /// <summary>
        /// In reparierten Spielständen kann der Spieler auf einem der vorderen Plätze stehen, die sonst
        /// den KIs gehören. Er ist dann nicht sein eigener Mitbewerber, und kein Gegner fällt unter den Tisch.
        /// </summary>
        [Fact]
        public void Die_Mitbewerber_werden_unabhaengig_vom_Platz_genannt()
        {
            TestSpielwelt.Starte(seed: 1);
            LegeWahlAn(1, StadtGebiet, Mensch, Ki(0), Ki(1));

            var namen = new AemterManager().GetWahlDetails(1).MitbewerberNamen;

            Assert.Equal(new[] { Ki(0), Ki(1) }.Select(id => SW.Dynamisch.GetSpWithID(id).GetKompletterName()), namen);
        }

        /// <summary>
        /// Das Los bevorzugt niemanden: Gegen zwei Mitbewerber gewinnt der Spieler jedes dritte Mal,
        /// gleich auf welchem Platz er steht.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        public void Das_Los_gibt_jedem_Bewerber_die_gleiche_Chance(int platz)
        {
            const int Lose = 6000;

            TestSpielwelt.Starte(seed: 4711);
            SW.Dynamisch.GetStadtwithID(StadtGebiet).SetAmtXtoY(AmtRichter, 0);

            var bewerber = new List<int> { Ki(0), Ki(1) };
            bewerber.Insert(platz, Mensch);
            var aemter = new AemterManager();
            int gewonnen = 0;

            for (int i = 0; i < Lose; i++)
            {
                LegeWahlAn(1, StadtGebiet, bewerber.ToArray());
                int gewinner = aemter.WerteWahlAus(1, new List<int>()).GewinnerId;

                if (gewinner == Mensch)
                    gewonnen++;

                // Das Amt ohne neue Wahl zurücknehmen, damit jede Ziehung gleich beginnt.
                SW.Dynamisch.GetSpWithID(gewinner).SetAmt(0, 0);
            }

            Assert.InRange((double)gewonnen / Lose, 0.31, 0.36);
        }
    }
}
