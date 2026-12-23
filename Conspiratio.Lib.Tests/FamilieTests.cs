using System.Linq;

using Conspiratio.Lib.Allgemein;
using Conspiratio.Lib.Gameplay.Spielwelt;

using Xunit;

namespace Conspiratio.Lib.Tests
{
    public class FamilieTests
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void KiEhepartnerStirbtUndAndererErbeBleibtEingesetzt(bool kindErbt)
        {
            TestSpielwelt.Starte(seed: 4711);
            var familie = new FamilieManager();
            int partnerId = UnverheirateteKiSpieler().First();
            SW.Dynamisch.VerheirateXundY(1, partnerId);
            int erbeId = 0;
            if (kindErbt)
            {
                familie.FuehreGeburtDurch(true, "Alrik");
                erbeId = Assert.Single(familie.GetKinder()).Slot;
            }
            familie.SetzeErbe(erbeId);
            Assert.False(familie.KannPartnerSuchen(out _));
            Assert.Contains(familie.GetErbeOptionen(), option => option.ErbeId == partnerId);

            FuehreTodesfallDurch(partnerId);

            Assert.Equal(0, SW.Dynamisch.GetKIwithID(partnerId).GetVerheiratet());
            Assert.False(familie.IstVerheiratet());
            Assert.True(familie.KannPartnerSuchen(out _));
            Assert.Equal(erbeId, familie.GetAktuellerErbeId());
            Assert.DoesNotContain(familie.GetErbeOptionen(), option => option.ErbeId == partnerId);
        }

        [Fact]
        public void KiEhepartnerStirbtUndNurSeinEhepartnerVerliertEheUndErben()
        {
            TestSpielwelt.Starte(menschen: 2, seed: 4711);
            var kiSpieler = UnverheirateteKiSpieler();
            int partnerId = kiSpieler[0];
            int andererPartnerId = kiSpieler[1];
            SW.Dynamisch.VerheirateXundY(1, andererPartnerId);
            SW.Dynamisch.GetHumWithID(1).SetErbeSpielerID(andererPartnerId);
            SW.Dynamisch.VerheirateXundY(2, partnerId);
            var verwitweterSpieler = SW.Dynamisch.GetHumWithID(2);
            verwitweterSpieler.SetErbeSpielerID(partnerId);
            // Nach dem Umordnen menschlicher Spieler kann der KI-Gegenverweis noch auf den alten Slot zeigen.
            SW.Dynamisch.GetKIwithID(partnerId).SetVerheiratet(1);

            FuehreTodesfallDurch(partnerId);

            Assert.Equal(0, SW.Dynamisch.GetKIwithID(partnerId).GetVerheiratet());
            Assert.Equal(0, verwitweterSpieler.GetVerheiratet());
            Assert.Equal(0, verwitweterSpieler.GetErbeSpielerID());
            Assert.Equal(andererPartnerId, SW.Dynamisch.GetHumWithID(1).GetVerheiratet());
            Assert.Equal(andererPartnerId, SW.Dynamisch.GetHumWithID(1).GetErbeSpielerID());
            Assert.Equal(1, SW.Dynamisch.GetAktiverSpieler());
            Assert.Contains(verwitweterSpieler.GetName(), Assert.IsType<TextStub>(SW.UI.ShowText).LetzterText);
        }

        [Fact]
        public void UnverheirateterKiErbeStirbtUndBestehendeEheBleibtErhalten()
        {
            TestSpielwelt.Starte(seed: 4711);
            var kiSpieler = UnverheirateteKiSpieler();
            int erbeId = kiSpieler[0];
            int partnerId = kiSpieler[1];
            SW.Dynamisch.VerheirateXundY(1, partnerId);
            var familie = new FamilieManager();
            familie.SetzeErbe(erbeId);

            FuehreTodesfallDurch(erbeId);

            Assert.Equal(0, familie.GetAktuellerErbeId());
            Assert.Equal(partnerId, SW.Dynamisch.GetAktHum().GetVerheiratet());
            Assert.Equal(1, SW.Dynamisch.GetKIwithID(partnerId).GetVerheiratet());
        }

        private static int[] UnverheirateteKiSpieler()
        {
            int minId = SW.Statisch.GetMaennerFrauenGrenze();
            return Enumerable.Range(minId, SW.Statisch.GetMaxKIID() - minId)
                .Where(id => SW.Dynamisch.GetKIwithID(id).GetVerheiratet() == 0)
                .Take(2)
                .ToArray();
        }

        private static void FuehreTodesfallDurch(int kiId)
        {
            for (int id = SW.Statisch.GetMinKIID(); id < SW.Statisch.GetMaxKIID(); id++)
                SW.Dynamisch.GetKIwithID(id).SetVerbleibendeJahre(30);

            SW.Dynamisch.GetKIwithID(kiId).SetStirbt(true);
            Assert.Single(new RundenEndeManager().FuehreKiTodesfaelleDurch());
        }
    }
}
