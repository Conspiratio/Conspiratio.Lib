using Conspiratio.Lib.Allgemein;
using Conspiratio.Lib.Gameplay.Spielwelt;

using Xunit;

namespace Conspiratio.Lib.Tests
{
    public class KiWahlstimmenTests
    {
        [Fact]
        public void HoehererGesamtwertGewinntInBeidenReihenfolgen()
        {
            TestSpielwelt.Starte(seed: 1);
            int waehlerId = SW.Statisch.GetMinKIID();
            int katholisch = SW.Statisch.GetRelKathID();
            int evangelisch = SW.Statisch.GetRelEvanID();
            SW.Dynamisch.GetKIwithID(waehlerId).SetReligion(katholisch);
            int kandidatA = SetzeKandidat(waehlerId, 1, katholisch, 50, 100); // Gesamtwert 65
            int kandidatB = SetzeKandidat(waehlerId, 2, evangelisch, 57, 0); // Gesamtwert 52
            var aemter = new AemterManager();

            Assert.Equal(1, aemter.ErmittleKiStimme(waehlerId, new[] { kandidatB, kandidatA }));
            Assert.Equal(0, aemter.ErmittleKiStimme(waehlerId, new[] { kandidatA, kandidatB }));
        }

        [Fact]
        public void HoechsterNegativerGesamtwertGewinnt()
        {
            TestSpielwelt.Starte(seed: 1);
            int waehlerId = SW.Statisch.GetMinKIID();
            int evangelisch = SW.Statisch.GetRelEvanID();
            SW.Dynamisch.GetKIwithID(waehlerId).SetReligion(SW.Statisch.GetRelKathID());
            int kandidatA = SetzeKandidat(waehlerId, 1, evangelisch, 0, 0); // Gesamtwert -5
            int kandidatB = SetzeKandidat(waehlerId, 2, evangelisch, 4, 0); // Gesamtwert -1

            Assert.Equal(1, new AemterManager().ErmittleKiStimme(waehlerId, new[] { kandidatA, kandidatB }));
        }

        [Fact]
        public void BeiGleichemGesamtwertGewinntDerErsteKandidat()
        {
            TestSpielwelt.Starte(seed: 1);
            int waehlerId = SW.Statisch.GetMinKIID();
            int evangelisch = SW.Statisch.GetRelEvanID();
            SW.Dynamisch.GetKIwithID(waehlerId).SetReligion(SW.Statisch.GetRelKathID());
            int kandidatA = SetzeKandidat(waehlerId, 1, evangelisch, 65, 0); // Gesamtwert 60
            int kandidatB = SetzeKandidat(waehlerId, 2, evangelisch, 60, 50); // Gesamtwert 60
            var aemter = new AemterManager();

            Assert.Equal(0, aemter.ErmittleKiStimme(waehlerId, new[] { kandidatA, kandidatB }));
            Assert.Equal(0, aemter.ErmittleKiStimme(waehlerId, new[] { kandidatB, kandidatA }));
        }

        private static int SetzeKandidat(int waehlerId, int nummer, int religion, int beziehung, int ansehen)
        {
            int kandidatId = SW.Statisch.GetMinKIID() + nummer;
            var kandidat = SW.Dynamisch.GetKIwithID(kandidatId);
            kandidat.SetReligion(religion);
            kandidat.SetAnsehen(ansehen);
            SW.Dynamisch.GetKIwithID(waehlerId).SetBeziehungZuX(kandidatId, beziehung);
            return kandidatId;
        }
    }
}
