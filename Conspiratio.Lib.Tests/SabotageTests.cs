using System.Threading.Tasks;

using Conspiratio.Lib.Allgemein;
using Conspiratio.Lib.Gameplay.Spielwelt;

using Xunit;

namespace Conspiratio.Lib.Tests
{
    public class SabotageTests
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task SabotageKostetNurFuenfJahreAuchBeiFehlversuchen(bool erfolgImLetztenJahr)
        {
            TestSpielwelt.Starte(seed: 4711);
            int zielId = SW.Statisch.GetMinKIID();
            var ziel = SW.Dynamisch.GetKIwithID(zielId);
            ziel.SetTaler(10000);
            ziel.SetPrivilegX(18, false);
            ziel.SetPrivilegX(19, false);

            Assert.True(await SW.Dynamisch.Sabotage(zielId));
            var spieler = SW.Dynamisch.GetAktHum();
            var auftrag = spieler.GetAktiveSabotage(zielId);
            int startTaler = spieler.GetTaler();
            var abrechnung = new AbrechnungsManager();
            var nachrichten = new ZugNachrichtenManager();
            var jahreskosten = new int[6];
            var restlaufzeiten = new int[6];
            int unterhalt = 0;

            for (int jahr = 0; jahr < jahreskosten.Length; jahr++)
            {
                var ergebnis = abrechnung.ErstelleAbrechnungFuerAktivenSpieler();
                jahreskosten[jahr] = ergebnis.Saboteurekosten;
                unterhalt += ergebnis.Unterhalt;
                bool erfolg = erfolgImLetztenJahr && jahr == 4;
                int zielTaler = ziel.GetTaler();
                // Ohne Schutzprivilegien würfelt Seed 1 einen Fehlschlag und Seed 0 einen Treffer.
                SW.Statisch.SetRnd(erfolg ? 0 : 1);
                nachrichten.ErmittleSabotageNachrichten();
                restlaufzeiten[jahr] = auftrag.GetDauer();
                SW.Dynamisch.ErhoehAktuellesJahrUmEins();

                if (erfolg)
                    Assert.True(ziel.GetTaler() < zielTaler);
                else
                    Assert.Equal(zielTaler, ziel.GetTaler());
            }

            Assert.Equal(new[] { 1000, 1000, 1000, 1000, 1000, 0 }, jahreskosten);
            // Der Werkstattunterhalt fällt unabhängig von der Sabotage jedes Jahr an.
            Assert.Equal(startTaler - 5000 - unterhalt, spieler.GetTaler());
            Assert.Equal(new[] { 4, 3, 2, 1, 0, 0 }, restlaufzeiten);
        }

        [Fact]
        public async Task SabotageWuerfeltFuerJedesZielSeparat()
        {
            TestSpielwelt.Starte(seed: 4711);
            int erstesZielId = SW.Statisch.GetMinKIID();
            int zweitesZielId = erstesZielId + 1;
            var erstesZiel = SW.Dynamisch.GetKIwithID(erstesZielId);
            var zweitesZiel = SW.Dynamisch.GetKIwithID(zweitesZielId);
            erstesZiel.SetPrivilegX(19, true);
            zweitesZiel.SetPrivilegX(18, false);
            zweitesZiel.SetPrivilegX(19, false);
            erstesZiel.SetTaler(10000);
            zweitesZiel.SetTaler(10000);
            Assert.True(await SW.Dynamisch.Sabotage(erstesZielId));
            Assert.True(await SW.Dynamisch.Sabotage(zweitesZielId));

            // Seed 0 ergibt zuerst 2 bei vier Möglichkeiten, danach 1 bei zwei Möglichkeiten.
            SW.Statisch.SetRnd(0);
            new ZugNachrichtenManager().ErmittleSabotageNachrichten();

            Assert.Equal(10000, erstesZiel.GetTaler());
            Assert.True(zweitesZiel.GetTaler() < 10000);
            var spieler = SW.Dynamisch.GetAktHum();
            Assert.Equal(4, spieler.GetAktiveSabotage(erstesZielId).GetDauer());
            Assert.Equal(4, spieler.GetAktiveSabotage(zweitesZielId).GetDauer());
        }
    }
}
