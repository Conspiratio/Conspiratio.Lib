using System;
using System.Reflection;

using Conspiratio.Lib.Allgemein;
using Conspiratio.Lib.Gameplay.Niederlassung;
using Conspiratio.Lib.Gameplay.Spielwelt;

using Xunit;

namespace Conspiratio.Lib.Tests
{
    public class BuchTests
    {
        private const int DragonrockId = 5;
        private const int HolzId = 5;

        [Fact]
        public void WerkstaetteOhneArbeiterBrichtDasJahresbuchNichtAb()
        {
            TestSpielwelt.Starte(seed: 1);
            RichteHolzproduktionEin(slot: 0, arbeiter: 0);
            var spieler = SW.Dynamisch.GetAktHum();
            spieler.SetStadtRohstoffAnzahl(DragonrockId, HolzId, 12);

            var ergebnis = new BuchManager().ErstelleJahresbuchFuerAktivenSpieler();

            Assert.False(ergebnis.EtwasProduziert);
            Assert.Equal(0, ergebnis.ProduzierteWaren[HolzId]);
            Assert.Equal(0, ergebnis.ProduktionsQualitaetProzent[HolzId]);
            Assert.Equal(12, spieler.GetStadtRohstoffAnzahl(DragonrockId, HolzId));
        }

        [Fact]
        public void KleineProduktionOhneSchwankungHatNormaleQualitaet()
        {
            TestSpielwelt.Starte(seed: 1);
            RichteHolzproduktionEin(slot: 0, arbeiter: 7);
            var stadt = SW.Dynamisch.GetStadtwithID(DragonrockId);
            // Mit der regulären Effizienz liegt der Holzertrag immer über der Rundungsgrenze.
            var effizienzen = Assert.IsType<double[]>(stadt.GetType()
                .GetField("_produktionRohstoffEffizienz", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(stadt));
            effizienzen[HolzId] = 0.03;

            var ergebnis = new BuchManager().ErstelleJahresbuchFuerAktivenSpieler();

            Assert.True(ergebnis.EtwasProduziert);
            Assert.Equal(5, ergebnis.ProduzierteWaren[HolzId]);
            Assert.Equal(50, ergebnis.ProduktionsQualitaetProzent[HolzId]);
            Assert.Equal(5, SW.Dynamisch.GetAktHum().GetStadtRohstoffAnzahl(DragonrockId, HolzId));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void HolzproduktionBehaeltIhreSchwankungUndQualitaet(bool zusaetzlicherAuftragOhneArbeiter)
        {
            TestSpielwelt.Starte(seed: 1);
            RichteHolzproduktionEin(slot: 0, arbeiter: 7);
            if (zusaetzlicherAuftragOhneArbeiter)
                RichteHolzproduktionEin(slot: 1, arbeiter: 0);
            SW.Statisch.SetRnd(1);

            var ergebnis = new BuchManager().ErstelleJahresbuchFuerAktivenSpieler();

            Assert.Equal(164, ergebnis.ProduzierteWaren[HolzId]);
            Assert.Equal(24, ergebnis.ProduktionsQualitaetProzent[HolzId]);
            Assert.Equal(164, SW.Dynamisch.GetAktHum().GetStadtRohstoffAnzahl(DragonrockId, HolzId));
        }

        /// <summary>
        /// Gemeldet aus einem Testspiel: Bei 5.034 geschorener Wolle nannte das Buch einen Verlust von
        /// 20.724 - das volle Altlager von 15.690 war mitgezählt. Verloren gehen kann nur, was in
        /// diesem Jahr hergestellt wurde.
        /// </summary>
        [Theory]
        [InlineData(1000, 1000)]  // Lager voll: die ganze Produktion geht verloren
        [InlineData(950, 1000)]   // Platz für einen Teil
        [InlineData(953, 1000)]   // ... auch wenn der letzte Quadratmeter nur angebrochen ist
        [InlineData(500, 500)]    // Platz für alles (Endbestand kommt aus der Produktion)
        public void VerlustIstNurDerTeilDerProduktionOhnePlatz(int altbestand, int erwarteterMindestbestand)
        {
            TestSpielwelt.Starte(seed: 1);
            RichteHolzproduktionEin(slot: 0, arbeiter: 7);
            var spieler = SW.Dynamisch.GetAktHum();
            spieler.GetSpielerHatInStadtXWerkstaettenY(1, DragonrockId).SetSkillX(1, 100);  // 100 m² = 1.000 Holz
            spieler.SetStadtRohstoffAnzahl(DragonrockId, HolzId, altbestand);

            var ergebnis = new BuchManager().ErstelleJahresbuchFuerAktivenSpieler();

            int produziert = ergebnis.ProduzierteWaren[HolzId];
            int bestand = spieler.GetStadtRohstoffAnzahl(DragonrockId, HolzId);
            int erwarteterBestand = Math.Min(altbestand + produziert, 1000);

            Assert.True(produziert > 50);
            Assert.True(bestand >= erwarteterMindestbestand);
            Assert.Equal(erwarteterBestand, bestand);
            Assert.Equal(altbestand + produziert - erwarteterBestand, ergebnis.VerloreneWaren[HolzId]);
            Assert.Equal(altbestand + produziert > 1000, ergebnis.EtwasVerloren);
        }

        private static void RichteHolzproduktionEin(int slot, int arbeiter)
        {
            SW.Dynamisch.GetAktHum().SetProduktionsslot(
                DragonrockId, slot, arbeiter, 1, HolzId, (int)EnumProduktionsslotAktionsart.Produzieren);
        }
    }
}
