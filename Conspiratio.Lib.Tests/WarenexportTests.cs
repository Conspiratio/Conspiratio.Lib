using Conspiratio.Lib.Allgemein;
using Conspiratio.Lib.Gameplay.Niederlassung;
using Conspiratio.Lib.Gameplay.Spielwelt;

using Xunit;

namespace Conspiratio.Lib.Tests
{
    public class WarenexportTests
    {
        private const int Dragonrock = 5;
        private const int Icepike = 2;
        private const int Holz = 5;

        [Theory]
        [InlineData(EnumProduktionsslotAktionsart.Verkaufen, 0, 7)]
        [InlineData(EnumProduktionsslotAktionsart.PermanentVerkaufen, 7, 0)]
        public void ExportErhoehtNurDenZielmarktbestand(
            EnumProduktionsslotAktionsart aktionsart, int erneutReserviert, int restLagerbestand)
        {
            const int slot = 0;
            const int exportmenge = 20;
            const int erloes = 20 * 13;

            var buch = new BuchManager();
            StarteSpielweltMitMaerkten();
            buch.ErstelleJahresbuchFuerAktivenSpieler();
            var ohneExport = ErfasseMarktbestaendeNachJahresende();

            StarteSpielweltMitMaerkten();
            var spieler = SW.Dynamisch.GetAktHum();
            var handel = new HandelsManager();
            int werkstattNr = SW.Dynamisch.GetWerkposInStadtXzuRohIDy(Dragonrock, Holz);
            var werkstatt = spieler.GetSpielerHatInStadtXWerkstaettenY(werkstattNr, Dragonrock);
            werkstatt.SetEnabled(true);
            werkstatt.SetRohstoffID(Holz);
            werkstatt.SetSkillX(1, 10);
            Assert.Equal(27, spieler.SetStadtRohstoffAnzahl(Dragonrock, Holz, 27));

            handel.SetzeTaetigkeit(Dragonrock, slot, aktionsart);
            handel.SetzeVerkaufsRohstoff(Dragonrock, slot, Holz);
            handel.SetzeVerkaufsStadt(Dragonrock, slot, Icepike);
            Assert.Equal(exportmenge, handel.SetzeVerkaufsAnzahl(Dragonrock, slot, exportmenge));
            Assert.Equal(7, handel.GetLagerbestand(Dragonrock, Holz));

            int talerVorher = spieler.GetTaler();
            var ergebnis = buch.ErstelleJahresbuchFuerAktivenSpieler();

            Assert.Equal(exportmenge, ergebnis.ExportierteWaren[Holz]);
            Assert.Equal(erloes, ergebnis.ExportErloese[Holz]);
            Assert.Equal(erloes, spieler.GetTaler() - talerVorher);
            Assert.Equal(erloes, spieler.GetUmsatzInStadtX(Dragonrock));
            Assert.Equal(0, spieler.GetUmsatzInStadtX(Icepike));
            Assert.Equal(erneutReserviert, handel.GetProduktionsslot(Dragonrock, slot).GetVerkaufAnzahl());
            Assert.Equal(restLagerbestand, handel.GetLagerbestand(Dragonrock, Holz));

            var mitExport = ErfasseMarktbestaendeNachJahresende();
            Assert.Equal((0, exportmenge), (mitExport.Start - ohneExport.Start, mitExport.Ziel - ohneExport.Ziel));

            var abrechnung = new AbrechnungsManager().ErstelleAbrechnungFuerAktivenSpieler();
            Assert.Equal(26, abrechnung.Verkaufssteuern);
        }

        private static void StarteSpielweltMitMaerkten()
        {
            TestSpielwelt.Starte(seed: 4711);
            var startstadt = SW.Dynamisch.GetStadtwithID(Dragonrock);
            var zielstadt = SW.Dynamisch.GetStadtwithID(Icepike);
            startstadt.SetRohstoffVorratWithIDXToY(Holz, 800);
            zielstadt.SetRohstoffVorratWithIDXToY(Holz, 800);
            startstadt.SetRohstoffPreisVonIDXToY(Holz, 8);
            zielstadt.SetRohstoffPreisVonIDXToY(Holz, 13);
            startstadt.SetUmsatzsteuerAufX(0.10);
            zielstadt.SetUmsatzsteuerAufX(0.20);
        }

        private static (int Start, int Ziel) ErfasseMarktbestaendeNachJahresende()
        {
            SW.Dynamisch.RohBedarfAktRundenEnde();
            return (SW.Dynamisch.GetStadtwithID(Dragonrock).GetRohstoffIDXVorrat(Holz),
                    SW.Dynamisch.GetStadtwithID(Icepike).GetRohstoffIDXVorrat(Holz));
        }
    }
}
