using System;
using System.Collections.Generic;
using System.Linq;

using Conspiratio.Lib.Gameplay.Ereignisse;
using Conspiratio.Lib.Gameplay.Hinterzimmer;
using Conspiratio.Lib.Gameplay.Niederlassung;
using Conspiratio.Lib.Gameplay.Privilegien.BauwerkStiften;
using Conspiratio.Lib.Gameplay.Schreibstube;
using Conspiratio.Lib.Gameplay.Spielwelt;
using Conspiratio.Lib.Gameplay.Wohnsitz;

namespace Conspiratio.Lib.Gameplay.Personen
{
    [Serializable]
    public class HumSpieler : Spieler
    {
        #region Variablen

        public int WirbtUmSpielerID { get; set; }
        public bool HatAngebotFuerStuetzpunktAbgegeben { get; set; }

        /// <summary>
        /// Verknüpfung zum spielübergreifenden Profil (GUID). Leer/null = „ohne Profil", wird dann nicht
        /// in ein Profil gewertet. Alte Spielstände starten ohne Zuordnung (null).
        /// </summary>
        public string ProfilId { get; set; }

        /// <summary>
        /// Snapshot der zuletzt ins Profil gewerteten Statistik (Basis für die Delta-Wertung beim Speichern).
        /// Null = für dieses Spiel wurde noch nichts gewertet. Nur für die spielübergreifende Statistik.
        /// </summary>
        public SpielerStatistik GewerteteStatistik { get; set; }

        /// <summary>Bereits ins Profil gutgeschriebene Spieljahre dieses Spiels (Delta-Basis).</summary>
        public int GewerteteJahre { get; set; }

        /// <summary>Ob dieses Spiel bereits als „gespielt" im Profil (SpieleGesamt) gezählt wurde.</summary>
        public bool WurdeGezaehlt { get; set; }

        /// <summary>
        /// Anzahl der Jahre in Folge, die dieser Spieler das Amt des Domherrn hält (für den Auftrag
        /// „Herr des Doms"). Wird je Zug aktualisiert (Amt gehalten ⇒ +1, sonst zurück auf 0). Alte
        /// Spielstände starten mit 0.
        /// </summary>
        public int DomherrJahreInFolge { get; set; }

        /// <summary>
        /// Gesamtwert der von diesem Spieler dem Reich gestifteten Bauwerke in Talern (für den Auftrag
        /// „Mäzen"). Wird beim Stiften aufaddiert. Alte Spielstände starten mit 0.
        /// </summary>
        public int GestifteterBauwert { get; set; }

        /// <summary>
        /// Fechtfähigkeit (Issue #17): steigt durch Fechtunterricht und erhöht die Gewinnchance im Duell.
        /// Alte Spielstände starten mit 0.
        /// </summary>
        public int Fechtfaehigkeit { get; set; }

        /// <summary>Anzahl der bisher genommenen Fechtstunden – bestimmt den (steigenden) Preis der nächsten Stunde.</summary>
        public int FechtstundenGenommen { get; set; }

        /// <summary>
        /// Ob ein Faktor in Diensten steht (siehe <c>FaktorManager</c>). Ein fehlendes Feld kommt aus
        /// einem alten Spielstand als <c>false</c> – also als „kein Faktor“, und das ist genau der
        /// bisherige Zustand; ein Lazy-Init-Accessor wäre hier ohne Nutzen.
        /// </summary>
        public bool FaktorAngestellt { get; set; }

        /// <summary>Ob der Spieler in diesem Jahr bereits ein Duell geführt hat (max. eines pro Zug). Reset zu Zugbeginn.</summary>
        public bool DuellGefuehrtDiesesJahr { get; set; }

        /// <summary>
        /// Wie oft der Spieler in diesem Zug ein Kreditangebot abgelehnt hat. Reset zu Zugbeginn, analog
        /// zu <see cref="DuellGefuehrtDiesesJahr"/>. Feldbasierte Serialisierung: Ein alter Spielstand
        /// kennt das Feld nicht und liefert 0 – „in diesem Zug noch nichts abgelehnt", also genau richtig.
        ///
        /// Begrenzt zusammen mit <c>SchreibstubeManager.MaxKreditAbsagenProZug</c>, wie oft ein neues
        /// Angebot erwürfelt werden darf, und verschlechtert nebenbei die Konditionen: Wer den
        /// Geldverleiher warten lässt, bekommt nicht noch einmal denselben freundlichen Satz.
        /// </summary>
        public int KreditAbsagenDiesenZug { get; set; }

        /// <summary>
        /// Punkte permanenten Ansehens, die dieser Spieler in diesem Jahr bereits aus Bauwerk-Stiftungen
        /// gewonnen hat (<see cref="Privilegien.BauwerkStiften.BauwerkStiftenManager.FuehreStiftungAus"/>) –
        /// gedeckelt auf <see cref="Allgemein.AbrechnungsManager.AnsehenMaxProJahr"/> wie die beiden
        /// anderen Ansehensquellen. Reset zu Zugbeginn, analog zu <see cref="DuellGefuehrtDiesesJahr"/>.
        /// Feldbasierte Serialisierung: Ein alter Spielstand kennt das Feld nicht und liefert 0 – das ist
        /// hier genau der richtige Default ("in diesem Jahr noch nichts gestiftet"), eine Lazy-Init wie
        /// bei <see cref="GetAhnentafelListe"/> ist also nicht nötig.
        /// </summary>
        public int AnsehenAusStiftungenDiesesJahr { get; set; }

        /// <summary>
        /// Die Ahnentafel der Dynastie: je Generation das verstorbene Oberhaupt samt Ehepartner und Kindern,
        /// festgehalten beim Erbfall (sonst gingen diese Daten bei der Erbübernahme verloren). Übersteht den
        /// Erbfall, da sie am fortbestehenden Spielerobjekt hängt. Alte Spielstände starten mit null (leer).
        /// </summary>
        public List<Dynastiegeneration> Ahnentafel { get; set; }

        /// <summary>Liefert die Ahnentafel-Liste und legt sie bei Bedarf an (kompatibel mit alten Spielständen).</summary>
        /// <summary>Obergrenze der Produktionsfertigkeit. 0 ist der Anfang, 100 die Vollendung.</summary>
        public const int MaxProduktionsfertigkeit = 100;

        /// <summary>
        /// Die Produktionsfertigkeit je Ware, indiziert mit der Rohstoff-ID.
        ///
        /// Sie hebt in <c>Produktionsslot.GetProduktion</c> den <b>unteren</b> Rand der
        /// Jahresschwankung: Der Meister hat weniger Fehlchargen, nicht bessere Glücksjahre. Weil die
        /// Qualitätsangabe des Jahresbuchs aus derselben Schwankung abgeleitet wird, wandert sie
        /// automatisch mit - jene Zahl zeigte bis dahin reinen Zufall an, ohne Ursache und ohne Wirkung.
        ///
        /// Alte Spielstände bringen <c>null</c> mit; der Zugriff läuft deshalb ausschließlich über
        /// <see cref="GetProduktionsfertigkeitenSicher"/> und nie direkt auf das Feld. <b>Fertigkeit 0
        /// ist exakt das bisherige Verhalten</b>, ein geladener Spielstand rechnet also unverändert
        /// weiter.
        ///
        /// Siehe docs/produktionsfertigkeit-konzept.md im Godot-Repo.
        /// </summary>
        private int[] Produktionsfertigkeiten;

        /// <summary>
        /// Das Fertigkeitenfeld, bei Bedarf angelegt. Fängt auch ein zu kurzes Feld ab: Die Zahl der
        /// Waren könnte in einer späteren Fassung wachsen, und ein Spielstand von heute brächte dann
        /// ein Feld der alten Länge mit.
        /// </summary>
        public int[] GetProduktionsfertigkeitenSicher()
        {
            int laenge = SW.Statisch.GetMaxRohID();

            if (Produktionsfertigkeiten == null)
            {
                Produktionsfertigkeiten = new int[laenge];
            }
            else if (Produktionsfertigkeiten.Length < laenge)
            {
                var gewachsen = new int[laenge];
                Produktionsfertigkeiten.CopyTo(gewachsen, 0);
                Produktionsfertigkeiten = gewachsen;
            }

            return Produktionsfertigkeiten;
        }

        /// <summary>Die Fertigkeit für diese Ware, 0 bis <see cref="MaxProduktionsfertigkeit"/>.</summary>
        public int GetProduktionsfertigkeit(int rohstoffId)
        {
            var fertigkeiten = GetProduktionsfertigkeitenSicher();

            return rohstoffId >= 0 && rohstoffId < fertigkeiten.Length ? fertigkeiten[rohstoffId] : 0;
        }

        /// <summary>Setzt die Fertigkeit und klemmt sie auf 0 bis <see cref="MaxProduktionsfertigkeit"/>.</summary>
        public void SetProduktionsfertigkeit(int rohstoffId, int wert)
        {
            var fertigkeiten = GetProduktionsfertigkeitenSicher();

            if (rohstoffId < 0 || rohstoffId >= fertigkeiten.Length)
                return;

            if (wert < 0)
                wert = 0;
            else if (wert > MaxProduktionsfertigkeit)
                wert = MaxProduktionsfertigkeit;

            fertigkeiten[rohstoffId] = wert;
        }

        /// <summary>Ändert die Fertigkeit um einen Betrag; die Klemmung besorgt der Setter.</summary>
        public void ErhoeheProduktionsfertigkeit(int rohstoffId, int wert)
        {
            SetProduktionsfertigkeit(rohstoffId, GetProduktionsfertigkeit(rohstoffId) + wert);
        }

        /// <summary>
        /// Wie viele Lehrstunden fuer diese Ware schon genommen wurden. Traegt die Preisstaffel des
        /// Unterrichts - dasselbe Muster wie <see cref="FechtstundenGenommen"/>. Alte Spielstaende
        /// bringen <c>null</c> mit, deshalb nur ueber den Accessor.
        /// </summary>
        private int[] Lehrstunden;

        /// <summary>
        /// Welche Schriften zu einer Ware schon gelesen wurden, als Bitmaske: 1 = Grundlagenbuch,
        /// 2 = Meisterschrift. Beide gibt es je Ware nur einmal - ein zweites Exemplar lehrt nichts.
        /// </summary>
        private int[] Fertigkeitsschriften;

        /// <summary>
        /// Das Jahr, in dem diese Ware zuletzt produziert wurde. Grundlage des Verlernens: Wer eine
        /// Ware jahrelang nicht mehr anfasst, kommt aus der Uebung. 0 heisst "noch nie produziert" und
        /// laesst die Fertigkeit unangetastet - sonst verloere ein frisch erworbenes Buchwissen sofort
        /// wieder an Wert.
        /// </summary>
        private int[] LetzteProduktion;

        private int[] FeldSicher(ref int[] feld)
        {
            int laenge = SW.Statisch.GetMaxRohID();

            if (feld == null)
            {
                feld = new int[laenge];
            }
            else if (feld.Length < laenge)
            {
                var gewachsen = new int[laenge];
                feld.CopyTo(gewachsen, 0);
                feld = gewachsen;
            }

            return feld;
        }

        /// <summary>Genommene Lehrstunden je Ware, bei Bedarf angelegt.</summary>
        public int[] GetLehrstundenSicher() => FeldSicher(ref Lehrstunden);

        /// <summary>Gelesene Schriften je Ware als Bitmaske, bei Bedarf angelegt.</summary>
        public int[] GetFertigkeitsschriftenSicher() => FeldSicher(ref Fertigkeitsschriften);

        /// <summary>Jahr der letzten Produktion je Ware, bei Bedarf angelegt.</summary>
        public int[] GetLetzteProduktionSicher() => FeldSicher(ref LetzteProduktion);

        public List<Dynastiegeneration> GetAhnentafelListe()
        {
            if (Ahnentafel == null)
                Ahnentafel = new List<Dynastiegeneration>();

            return Ahnentafel;
        }

        /// <summary>
        /// Die Bauwerke, die dieser Spieler bereits gestiftet hat (<c>BauwerkStiftenManager</c>). Jedes
        /// der vier Bauwerke lässt sich je Stadt nur einmal stiften, die Lebensobergrenze liegt damit
        /// bei vier Bauwerken mal vierzehn Städten. Alte Spielstände starten mit null (leer) –
        /// die Serialisierung ist feldbasiert und umgeht Konstruktoren, deshalb wird ausschließlich
        /// über <see cref="GetGestifteteBauwerke"/> zugegriffen und nie direkt auf das Feld.
        /// </summary>
        public List<GestiftetesBauwerk> GestifteteBauwerke { get; set; }

        /// <summary>Liefert die Liste der gestifteten Bauwerke und legt sie bei Bedarf an (kompatibel mit alten Spielständen).</summary>
        public List<GestiftetesBauwerk> GetGestifteteBauwerke()
        {
            if (GestifteteBauwerke == null)
                GestifteteBauwerke = new List<GestiftetesBauwerk>();

            return GestifteteBauwerke;
        }

        /// <summary>Hat dieser Spieler das angegebene Bauwerk in der angegebenen Stadt bereits gestiftet?</summary>
        public bool HatBauwerkGestiftet(int stadtId, int bauwerkIndex)
        {
            return GetGestifteteBauwerke().Any(b => b.StadtId == stadtId && b.BauwerkIndex == bauwerkIndex);
        }

        /// <summary>
        /// Hält eine ausgeführte Stiftung fest. Ein bereits vermerktes Bauwerk wird nicht doppelt
        /// eingetragen (wie bei <see cref="ErpressungAnlegen"/>), damit die Liste nicht wachsen kann.
        /// </summary>
        public void MerkeBauwerkStiftung(int stadtId, int bauwerkIndex)
        {
            if (HatBauwerkGestiftet(stadtId, bauwerkIndex))
                return;

            GetGestifteteBauwerke().Add(new GestiftetesBauwerk { StadtId = stadtId, BauwerkIndex = bauwerkIndex });
        }

        /// <summary>
        /// Die derzeit von diesem Spieler ausgeübten Erpressungen (Issue #13). Mehrere gleichzeitig sind
        /// erlaubt. Alte Spielstände starten mit null (leer).
        /// </summary>
        public List<Erpressung> Erpressungen { get; set; }

        /// <summary>Liefert die Erpressungsliste und legt sie bei Bedarf an (kompatibel mit alten Spielständen).</summary>
        public List<Erpressung> GetErpressungen()
        {
            if (Erpressungen == null)
                Erpressungen = new List<Erpressung>();

            return Erpressungen;
        }

        /// <summary>Erpresst dieser Spieler das angegebene Opfer bereits?</summary>
        public bool ErpresstBereits(int opferId)
        {
            return GetErpressungen().Any(e => e.OpferId == opferId);
        }

        /// <summary>Nimmt ein Opfer bis einschließlich <paramref name="laufendBis"/> unter die Fuchtel.</summary>
        public void ErpressungAnlegen(int opferId, int laufendBis)
        {
            if (ErpresstBereits(opferId))
                return;

            GetErpressungen().Add(new Erpressung { OpferId = opferId, LaufendBis = laufendBis });
        }

        /// <summary>
        /// Entfernt die im angegebenen Jahr abgelaufenen Erpressungen und liefert die Opfer-IDs zurück,
        /// damit der Aufrufer sie melden kann.
        /// </summary>
        public List<int> AbgelaufeneErpressungenEntfernen(int jahr)
        {
            var abgelaufen = GetErpressungen().Where(e => e.LaufendBis < jahr).Select(e => e.OpferId).ToList();
            GetErpressungen().RemoveAll(e => e.LaufendBis < jahr);

            return abgelaufen;
        }

        /// <summary>
        /// Seit dem letzten Zug dieses Spielers eingenommene Zölle aus seinen Zollburgen (wird ihm zu
        /// Zugbeginn gemeldet und danach zurückgesetzt). Alte Spielstände starten mit 0.
        /// </summary>
        public int ZolleinnahmenGesammelt { get; set; }
        public List<Ereigniszeitpunkt> EreignisseZuletztPassiert { get; set; }

        /// <summary>
        /// Zu Zugbeginn vorzulegende Meldungen zum Stützpunkt-Handel (z. B. Annahme/Ablehnung eines eigenen
        /// Kaufangebots). Lazy initialisiert, damit ältere Spielstände (ohne dieses Feld) kompatibel bleiben.
        /// </summary>
        public List<string> HandelsNachrichten
        {
            get
            {
                if (_handelsNachrichten == null)
                    _handelsNachrichten = new List<string>();

                return _handelsNachrichten;
            }
        }

        private int _bannerID;
        private bool _sitztImKerker;
        private int _bekamHandelszertifikatX;
        private int _bekamTitelX;
        private int _permaAnsehen;
        private bool _kindBekommen;  // nur mit Cheats
        private bool _hatMaetresse;  // Privileg „Mätresse nehmen" (Issue #8); alte Spielstände starten mit false
        private int[] _umsatzInStadt;
        private int _klagtSpielerMitIDXAn;
        private bool _gebeichtet;
        private int[,] _rohstoffeEinVerkaeufeInStadt;
        private int[] _bestechungen = new int[SW.Statisch.GetMaxKIID()];
        private bool _henkersHand;
        private int[,] _hatInStadtXMengeYRohstoffe;
        private int _spieltKartenGegenSpielerID;
        private int _ermordetKISpielerID;
        private int _vergiftetWeinVonKISpielerID;
        private int _erbeSpielerID;
        private bool[] _rohstoffrechte = new bool[SW.Statisch.GetMaxRohID()];  // Welche Handelsrechte der Spieler von welchem Rohstoff schon besitzt
        private int[] _karawaneInStadt = new int[SW.Statisch.GetMaxStadtID()];
        private bool _privilegKaufmannBenutzt;
        private List<string> _handelsNachrichten;

        /// <summary>
        /// Abweichung vom standesgemaessen Hofhaltungsaufwand: -1 sparsam, 0 standesgemaess,
        /// +1 aufwendig. Bewusst als Abweichung gespeichert und nicht als Stufe: Serialisierung ist
        /// feldbasiert, ein aelterer Spielstand liefert 0 - und 0 bedeutet so das bisherige Verhalten.
        /// </summary>
        private int _hofhaltungAbweichung;

        private SpielerStatistik _spielerStatistik;
        private Produktionsslot[,] _produktionsslotsInStadtX;
        private AktiveSabotagen[] _aktiveSabotagen = new AktiveSabotagen[SW.Statisch.GetMaxKIID()];
        private AktiveSpionagen[] _aktiveSpionagen = new AktiveSpionagen[SW.Statisch.GetMaxKIID()];
        private Kredit[] _aktiveKredite = new Kredit[SW.Statisch.GetMaxKredite()+1];
        private Kind[] _kinder = new Kind[SW.Statisch.GetMaxKinderAnzahl()];
        private SpHatHaus[] _spielerHatHausVonStadtAnArraystelle = new SpHatHaus[SW.Statisch.GetMaxStadtID()];
        private SpHatWerkstaetten[,] _spielerHatInStadtXWerkstaettenY = new SpHatWerkstaetten[SW.Statisch.GetMaxStadtID(), SW.Statisch.GetMaxWerkstaettenProStadt()];  // Das sind jene Werkstätten, die der Spieler besitzt

        #endregion

        #region Konstruktor
        public HumSpieler(int taler, string name, bool maennlich, int verheiratetMitSpielerID, int verbleibendeJahre): base(taler, name, maennlich, verheiratetMitSpielerID, verbleibendeJahre)
        {
            this.Name = name;
            this.Taler = taler;
            this.Maennlich = maennlich;
            this.Alter = SW.Statisch.GetStartAlter();
            this.VerheiratetMit = verheiratetMitSpielerID;

            HatAngebotFuerStuetzpunktAbgegeben = false;

            _erbeSpielerID = 0;
            _bannerID = 0;
            _spielerStatistik = new SpielerStatistik();
            _hatInStadtXMengeYRohstoffe = new int[SW.Statisch.GetMaxStadtID(), SW.Statisch.GetMaxRohID()];
            _umsatzInStadt = new int[SW.Statisch.GetMaxStadtID()];  // Umsatz pro Stadt
            _rohstoffeEinVerkaeufeInStadt = new int[SW.Statisch.GetMaxStadtID(), SW.Statisch.GetMaxRohID()];
            EreignisseZuletztPassiert = new List<Ereigniszeitpunkt>();

            for (int i = 1; i < SW.Statisch.GetMaxStadtID(); i++)
            {
                _spielerHatHausVonStadtAnArraystelle[i] = new SpHatHaus(0, 0, 100, false, null);

                for (int j = 1; j < SW.Statisch.GetMaxRohID(); j++)
                    _hatInStadtXMengeYRohstoffe[i, j] = 0;
            }

            _produktionsslotsInStadtX = new Produktionsslot[15, 2];
            for (int i = SW.Statisch.GetMinStadtID(); i < SW.Statisch.GetMaxStadtID(); i++)
            {
                for (int j = 0; j < SW.Statisch.GetMaxProdSlots(); j++)
                    _produktionsslotsInStadtX[i, j] = new Produktionsslot(0, SW.Dynamisch.GetStadtwithID(i).GetSingleRohstoff(1), 0, 0, SW.Dynamisch.GetStadtwithID(i).GetSingleRohstoff(1), 0, 1);
            }

            // Sabotagen und Spionagen anlegen
            for (int i = 0; i < SW.Statisch.GetMaxKIID(); i++)
            {
                _aktiveSabotagen[i] = new AktiveSabotagen(0, 0);
                _aktiveSpionagen[i] = new AktiveSpionagen(0);
            }

            // Kredite anlegen
            for (int i = 0; i <= SW.Statisch.GetMaxKredite(); i++)
                _aktiveKredite[i] = new Kredit(0, 0, 0);

            // Kinder anlegen
            for (int i = 1; i < SW.Statisch.GetMaxKinderAnzahl(); i++)
                _kinder[i] = new Kind(false, "", 0); 

            // Werkstätten anlegen
            for (int i = 0; i < SW.Statisch.GetMaxStadtID(); i++)
            {
                for (int j = 0; j < SW.Statisch.GetMaxWerkstaettenProStadt();  j++)
                    _spielerHatInStadtXWerkstaettenY[i, j] = new SpHatWerkstaetten();
            }
        }
        #endregion

        #region Rohstoffe
        public int GetStadtRohstoffAnzahl(int stadtID, int rohID)
        {
            return _hatInStadtXMengeYRohstoffe[stadtID, rohID];
        }

        /// <summary>So viele Einheiten passen über das Fassungsvermögen hinaus immer noch ins Lager.</summary>
        private const int LagerToleranz = 4;

        /// <summary>
        /// Setzt den Lagerbestand einer Ware. Ein Zuwachs wird auf den vorhandenen Lagerraum begrenzt,
        /// eine Entnahme ist immer möglich - auch aus einem Lager, das bereits überfüllt ist.
        /// </summary>
        /// <returns>
        /// Immer der neue Bestand. Früher kam je nach Zweig der Bestand, nur der Zuwachs oder 0 zurück;
        /// die Aufrufer rechneten aber durchgehend mit dem Bestand. Bei knappem Lager zählte das
        /// Jahresbuch deshalb das Altlager als verloren, und ein Teilkauf blieb unbezahlt.
        /// </returns>
        public int SetStadtRohstoffAnzahl(int stadtID, int rohID, int anzahl)
        {
            int bestand = _hatInStadtXMengeYRohstoffe[stadtID, rohID];

            if (anzahl < 0)
                return bestand;

            if (anzahl > bestand)
            {
                var rohstoff = SW.Dynamisch.GetRohstoffwithID(rohID);
                int lagerplatz = ErmittleLagerplatzInStadt(stadtID, rohID);

                if (rohstoff.ErmittleBenoetigtenLagerplatz(anzahl) > lagerplatz)
                {
                    int fassungsvermoegen = lagerplatz * rohstoff.GetLagermengeProQMeter();

                    if (lagerplatz == 0 || anzahl - fassungsvermoegen > LagerToleranz)
                        anzahl = Math.Max(bestand, fassungsvermoegen);
                }
            }

            _hatInStadtXMengeYRohstoffe[stadtID, rohID] = anzahl;

            return anzahl;
        }

        public int VeraenderStadtRohstoffAnzahl(int stadtID, int rohID, int anzahl)
        {
            return SetStadtRohstoffAnzahl(stadtID, rohID, GetStadtRohstoffAnzahl(stadtID, rohID) + anzahl);
        }
        #endregion

        #region ErmittleLagerplatzInStadt
        public int ErmittleLagerplatzInStadt(int stadtID, int rohID)
        {
            int lagerplatz = 0;

            for (int i = 0; i < SW.Statisch.GetMaxWerkstaettenProStadt(); i++)
            {
                if ((_spielerHatInStadtXWerkstaettenY[stadtID, i].GetEnabled()) && ((_spielerHatInStadtXWerkstaettenY[stadtID, i].GetRohstoffID() == rohID) || SW.Dynamisch.GetStadtwithID(stadtID).GetSingleRohstoff(i + 1) == rohID))
                {
                    lagerplatz += _spielerHatInStadtXWerkstaettenY[stadtID, i].GetSKillX(1);
                    break;
                }
            }

            return lagerplatz;
        }
        #endregion

        #region ZaehleWerkstaetten
        /// <summary>
        /// Zahl der aktiven Werkstätten dieses Spielers über alle Städte. Grundlage der Kaufpreis-
        /// staffelung in <c>HandelsManager.GetWerkstattKaufpreis</c>.
        ///
        /// Das Feld ist als <c>[stadtID, werkstattIndex]</c> mit 0-basiertem Werkstattindex angelegt –
        /// anders als der öffentliche Zugriff, der 1-basiert zählt und die Parameter vertauscht.
        /// </summary>
        public int ZaehleWerkstaetten()
        {
            int anzahl = 0;

            for (int stadtId = 1; stadtId < SW.Statisch.GetMaxStadtID(); stadtId++)
            {
                for (int i = 0; i < SW.Statisch.GetMaxWerkstaettenProStadt(); i++)
                {
                    if (_spielerHatInStadtXWerkstaettenY[stadtId, i].GetEnabled())
                        anzahl++;
                }
            }

            return anzahl;
        }
        #endregion

        #region Produktionsslot
        public Produktionsslot GetProduktionsslot(int stadtID, int nr0Oder1)
        {
            return _produktionsslotsInStadtX[stadtID, nr0Oder1];
        }

        public void SetProduktionsslot(int stadtID, int nr1Oder2, int arbeiter, int prodstaetten, int rohNr, int taetigkeit)
        {
            _produktionsslotsInStadtX[stadtID, nr1Oder2].SetProduktionArbeiter(arbeiter);
            _produktionsslotsInStadtX[stadtID, nr1Oder2].SetProduktionStaetten(prodstaetten);
            _produktionsslotsInStadtX[stadtID, nr1Oder2].SetProduktionRohstoff(rohNr);
            _produktionsslotsInStadtX[stadtID, nr1Oder2].SetTaetigkeit(taetigkeit);
        }
        #endregion

        #region Sabotage
        public AktiveSabotagen GetAktiveSabotage(int sabotageID)
        {
            return _aktiveSabotagen[sabotageID];
        }

        public void AktiveSabotageEntfernen(int sabotageID)
        {
            _aktiveSabotagen[sabotageID].SetDauer(0);
            _aktiveSabotagen[sabotageID].SetKosten(0);
        }
        #endregion

        #region GegnerischeSabotage
        // Bewusst NICHT im Konstruktor initialisiert (anders als _aktiveSabotagen): das Feld muss bei
        // alten Spielständen als null ankommen und erst bei Bedarf angelegt werden (Lazy-Init-
        // Konvention, siehe CLAUDE.md „Savegame compatibility").
        private AktiveSabotagen[] _gegnerischeSabotagen;

        /// <summary>
        /// Sabotage, die die KI <paramref name="taeterKiId"/> gegen diesen Menschen laufen hat —
        /// Spiegelbild zu <see cref="GetAktiveSabotage"/>.
        /// </summary>
        public AktiveSabotagen GetGegnerischeSabotage(int taeterKiId)
        {
            if (_gegnerischeSabotagen == null)
                _gegnerischeSabotagen = new AktiveSabotagen[SW.Statisch.GetMaxKIID()];

            if (_gegnerischeSabotagen[taeterKiId] == null)
                _gegnerischeSabotagen[taeterKiId] = new AktiveSabotagen(0, 0);

            return _gegnerischeSabotagen[taeterKiId];
        }

        public void GegnerischeSabotageEntfernen(int taeterKiId)
        {
            GetGegnerischeSabotage(taeterKiId).SetDauer(0);
            GetGegnerischeSabotage(taeterKiId).SetKosten(0);
        }
        #endregion

        #region Spionage
        public AktiveSpionagen GetAktiveSpionage(int spionageID)
        {
            return _aktiveSpionagen[spionageID];
        }

        public void AktiveSpionageEntfernen(int spionageID)
        {
            _aktiveSpionagen[spionageID].SetKosten(0);
            _aktiveSpionagen[spionageID].SetDauer(0);
        }
        #endregion

        #region Karten spielen
        public void SetSpieltKartenGegenSpielerID(int spielerID)
        {
            _spieltKartenGegenSpielerID = spielerID;
        }

        public int GetSpieltKartenGegenSpielerID()
        {
            return _spieltKartenGegenSpielerID;
        }
        #endregion

        #region Kredite
        public Kredit GetKreditMitID(int kreditID)
        {
            return _aktiveKredite[kreditID];
        }

        public int GetEmptyKreditID()
        {
            for (int i = 0; i < SW.Statisch.GetMaxKredite(); i++)
            {
                if (_aktiveKredite[i].GetDauer() == 0)
                    return i;
            }

            return 5;
        }
        #endregion

        #region Getter und Setter

        public int GetBestechungVonSpielerMitIDX(int X)
        {
            return _bestechungen[X];
        }

        public int[] GetBestechungVonAllen()
        {
            return _bestechungen;
        }

        public void SetBestechungVonSpielerMitIDXAufY(int X, int Y)
        {
            _bestechungen[X] = Y;
        }

        public void ErhoeheBestechungVonSpielerMitIDXUmY(int X, int Y)
        {
            _bestechungen[X] += Y;
        }

        public int GetHofhaltungAbweichung()
        {
            return _hofhaltungAbweichung;
        }

        public void SetHofhaltungAbweichung(int wert)
        {
            _hofhaltungAbweichung = System.Math.Max(-1, System.Math.Min(1, wert));
        }

        public int GetEinVerkaeufeInStadtXVonRohstoffIDY(int X, int Y)
        {
            return _rohstoffeEinVerkaeufeInStadt[X, Y];
        }

        public void SetEinVerkaeufeInStadtXVonRohstoffIDYAufZ(int X, int Y, int Z)
        {
            _rohstoffeEinVerkaeufeInStadt[X, Y] = Z;
        }

        public void ErhoeheEinVerkaeufeInStadtXVonRohstoffIDYUmZ(int X, int Y, int Z)
        {
            _rohstoffeEinVerkaeufeInStadt[X, Y] += Z;
        }

        public SpielerStatistik GetSpielerStatistik()
        {
            return _spielerStatistik;
        }

        public bool GetHenkersHand()
        {
            return _henkersHand;
        }

        public override int GetGesamtVermoegen(int spielerID)
        {
            int gesamtVermoegen = 0;

            gesamtVermoegen += Taler;  // Bargeld

            // Wohnsitze, Rohstoffe, Werkstätten
            for (int i = 1; i < SW.Statisch.GetMaxStadtID(); i++)
            {
                // Wohnsitze
                gesamtVermoegen += _spielerHatHausVonStadtAnArraystelle[i].GetAktuellerWert();

                // Werkstätten und Rohstoffe. _spielerHatInStadtXWerkstaettenY ist 0-basiert (Platz 1
                // liegt auf Index 0) - die Schleife muss deshalb bei 0 beginnen, sonst fehlt Platz 1
                // jeder Stadt komplett. GetSingleRohstoff() ist dagegen 1-basiert (wie bei
                // ErmittleLagerplatzInStadt), daher hier j + 1.
                for (int j = 0; j < SW.Statisch.GetMaxWerkstaettenProStadt(); j++)
                {
                    // Werkstätten
                    if (_spielerHatInStadtXWerkstaettenY[i, j].GetEnabled() == true)
                    {
                        // Bewertung mit dem tatsächlichen Verkaufserlös (siehe Rohstoff.GetWSVerkaufspreis),
                        // damit Vermögensbewertung und echter Verkauf (HandelsManager.GetWerkstattVerkaufspreis)
                        // nicht auseinanderlaufen.
                        gesamtVermoegen += SW.Dynamisch.GetRohstoffwithID(SW.Dynamisch.GetStadtwithID(i).GetSingleRohstoff(j + 1)).GetWSVerkaufspreis();
                    }

                    // Rohstoffe. _hatInStadtXMengeYRohstoffe ist über [stadtID, rohID] indiziert (wie
                    // GetStadtRohstoffAnzahl/SetStadtRohstoffAnzahl) - nicht über den Werkstattplatz j.
                    int rohid = SW.Dynamisch.GetStadtwithID(i).GetSingleRohstoff(j + 1);
                    gesamtVermoegen += SW.Dynamisch.GetStadtwithID(i).GetRohstoffPreisVonIDX(rohid) * _hatInStadtXMengeYRohstoffe[i, rohid];
                }
            }

            // Stützpunkte
            for (int i = 0; i < SW.Dynamisch.GetStuetzpunkte().Length; i++)
            {
                if (SW.Dynamisch.GetStuetzpunkte()[i].Besitzer == spielerID)
                    gesamtVermoegen += SW.Dynamisch.GetStuetzpunkte()[i].BerechneWert();
            }

            if (gesamtVermoegen < 0)
                gesamtVermoegen = 0;

            return gesamtVermoegen;
        }

        public int GetAnzahlHaeuser()
        {
            int counter = 0;

            for (int i = SW.Statisch.GetMinStadtID(); i < SW.Statisch.GetMaxStadtID(); i++)
            {
                if (GetSpielerHatHausVonStadtAnArraystelle(i).GetHausID() != 0)
                    counter++;
            }

            return counter;
        }

        public void SetHenkersHand(bool x)
        {
            _henkersHand = x;
        }

        public bool GetGebeichtet()
        {
            return _gebeichtet;
        }

        public void SetGebeichtet(bool x)
        {
            _gebeichtet = x;
        }

        public bool GetPrivilegKaufmannBenutzt()
        {
            return _privilegKaufmannBenutzt;
        }

        public void SetPrivilegKaufmannBenutzt(bool x)
        {
            _privilegKaufmannBenutzt = x;
        }

        public void SetKlagtSpielerMitIDXAn(int X)
        {
            _klagtSpielerMitIDXAn = X;
        }

        public int GetKlagtSpielerMitIDXAn()
        {
            return _klagtSpielerMitIDXAn;
        }

        public bool GetKindBekommen()
        {
            return _kindBekommen;
        }

        /// <summary>Ob der Spieler eine Mätresse unterhält (Privileg „Mätresse nehmen", Issue #8).</summary>
        public bool HatMaetresse()
        {
            return _hatMaetresse;
        }

        public void SetHatMaetresse(bool wert)
        {
            _hatMaetresse = wert;
        }

        public int GetUmsatzInStadtX(int X)
        {
            return _umsatzInStadt[X];
        }

        public void SetUmsatzInStadtX(int value, int X)
        {
            _umsatzInStadt[X] = value;
        }

        public void ErhoeheUmsatzInStadtX(int value, int X)
        {
            _umsatzInStadt[X] += value;
        }

        public void SetKindBekommen(bool value)
        {
            _kindBekommen = value;
        }

        public int GetEmptyKindSlot()
        {
            for (int i = SW.Statisch.GetMinKindSlotNr(); i < SW.Statisch.GetMaxKinderAnzahl(); i++)
            {
                if (_kinder[i].GetKindName() == "")
                    return i;
            }

            return SW.Statisch.GetMaxKinderAnzahl();
        }

        public void SetKindX(int x, bool maennlich, string name, int alter = 0)
        {
            _kinder[x].SetName(name);
            _kinder[x].SetMaennlich(maennlich);
            _kinder[x].SetAlter(alter);
            _kinder[x].Geburtsjahr = SW.Dynamisch.GetAktuellesJahr() - alter;
        }

        public void KinderAltern()
        {
            for (int i = 1; i < SW.Statisch.GetMaxKinderAnzahl(); i++)
            {
                if (_kinder[i].GetKindName() != "")
                    _kinder[i].AlterPlusEins();
            }
        }

        public Kind GetKindX(int x)
        {
            return _kinder[x];
        }

        public int GetErbeSpielerID()
        {
            return _erbeSpielerID;
        }

        public void SetErbeSpielerID(int x)
        {
            _erbeSpielerID = x;
        }

        public SpHatHaus GetSpielerHatHausVonStadtAnArraystelle(int x)
        {
            return _spielerHatHausVonStadtAnArraystelle[x];
        }

        public SpHatWerkstaetten GetSpielerHatInStadtXWerkstaettenY(int werkstaettenNr, int stadtID)
        {
            return _spielerHatInStadtXWerkstaettenY[stadtID, werkstaettenNr - 1];
        }

        public int GetBanner()
        {
            return _bannerID;
        }

        public void SetBanner(int x)
        {
            _bannerID = x;
        }

        public int GetKarawaneInStadtX(int x)
        {
            return _karawaneInStadt[x];
        }

        public void SetKarawaneInStadtXzuY(int x, int y)
        {
            _karawaneInStadt[x] = y;
        }

        public bool GetRohstoffrechteX(int x)
        {
            return _rohstoffrechte[x];
        }

        public void SetRohstoffrechteXZuY(int x, bool y)
        {
            _rohstoffrechte[x] = y;
        }

        public void SetBekamHandelszertifikatX(int rohstoff)
        {
            _bekamHandelszertifikatX = rohstoff;
        }

        public int GetBekamHandeslzertifikatX()
        {
            return _bekamHandelszertifikatX;
        }

        public void SetBekamTitelX(int titel)
        {
            _bekamTitelX = titel;
        }

        public int GetBekamTitelX()
        {
            return _bekamTitelX;
        }

        public int GetErmordetKISpielerID()
        {
            return _ermordetKISpielerID;
        }

        public void SetErmordetKISpielerID(int spielerID)
        {
            _ermordetKISpielerID = spielerID;
        }

        public int GetVergiftetWeinVonKISpielerID()
        {
            return _vergiftetWeinVonKISpielerID;
        }

        public void SetVergiftetWeinVonKISpielerID(int id)
        {
            _vergiftetWeinVonKISpielerID = id;
        }

        public int GetPermaAnsehen()
        {
            return _permaAnsehen;
        }

        public void ErhoehePermaAnsehen(int wert)
        {
            _permaAnsehen += wert;
        }

        public void SetPermaAnsehen(int wert)
        {
            _permaAnsehen = wert;
        }

        public void SetSitztImKerker(bool value)
        {
            _sitztImKerker = value;
        }

        public bool GetSitztImKerker()
        {
            return _sitztImKerker;
        }

        #endregion

        #region GetFirstStadtIDMitWohnsitz
        public int GetFirstStadtIDMitWohnsitz()
        {
            for (int i = 1; i < SW.Statisch.GetMaxStadtID(); i++)
            {
                if (SW.Dynamisch.GetAktHum().GetSpielerHatHausVonStadtAnArraystelle(i).GetHausID() != 0)
                    return i;
            }

            return 0;  // Kein Wohnsitz vorhanden
        }
        #endregion

        #region GetNextStadtIDMitWohnsitz
        public int GetNextStadtIDMitWohnsitz(int aktuelleStadtID)
        {
            int firstStadtIDMitWohnsitz = 0;

            for (int i = 1; i < SW.Statisch.GetMaxStadtID(); i++)
            {
                if (SW.Dynamisch.GetAktHum().GetSpielerHatHausVonStadtAnArraystelle(i).GetHausID() != 0)
                {
                    if (firstStadtIDMitWohnsitz == 0)
                        firstStadtIDMitWohnsitz = i;

                    if (i > aktuelleStadtID)
                        return i;
                }
            }

            return firstStadtIDMitWohnsitz;
        }
        #endregion

        #region NeuesHandelszertifikatVerleihen
        public void NeuesHandelszertifikatVerleihen(int tierStufeRohstoff)
        {
            if (GetBekamHandeslzertifikatX() != 0)  // Pro Runde kann immer nur ein Handelszertifikat verliehen werden, der erste Aufruf gewinnt daher immer
                return;

            List<int> rohstoffOhneRecht = new List<int>();

            // Liste aller RohstoffIDs zur Tier-Stufe ermitteln, für die der Spieler noch kein Rohstoff Recht besitzt.
            while (tierStufeRohstoff > 0)
            {
                rohstoffOhneRecht = ErmittleRohstoffeOhneRohstoffrecht(tierStufeRohstoff);

                if (rohstoffOhneRecht.Any())
                    break;  // Es gibt auf der aktuellen Tier-Stufe Rohstoffe ohne Recht

                if (tierStufeRohstoff == 1)
                    break;  // Der Spieler bereits alle möglichen Rohstoffrechte auf dieser oder kleineren Tier-Stufen

                // Der Spieler hat alle Rohstoffrechte der aktuellen Tier-Stufe bereits und es handelt sich nicht um Tier-Stufe 1.
                // Dann ermitteln wir Liste aller RohstoffIDs zur nächst niedrigeren Tier-Stufe, für die der Spieler noch kein Rohstoff Recht besitzt.
                tierStufeRohstoff--;
            }

            if (!rohstoffOhneRecht.Any())  // Hat der Spieler bereits alle möglichen Rohstoffrechte?
                return;

            int neueRohstoffID;
            if (rohstoffOhneRecht.Count() > 1)
            {
                // Zufälligen Rohstoff aus der Liste wählen
                neueRohstoffID = rohstoffOhneRecht[SW.Statisch.Rnd.Next(0, rohstoffOhneRecht.Count())];
            }
            else
                neueRohstoffID = rohstoffOhneRecht.First();

            SetRohstoffrechteXZuY(neueRohstoffID, true);
            SetBekamHandelszertifikatX(neueRohstoffID);
        }
        #endregion

        #region ErmittleRohstoffeOhneRohstoffrecht
        public List<int> ErmittleRohstoffeOhneRohstoffrecht(int tierStufeRohstoff)
        {
            List<int> rohstoffeOhneRecht = new List<int>();

            for (int i = 1; i < SW.Statisch.GetMaxRohID(); i++)
            {
                if (SW.Dynamisch.GetRohstoffwithID(i).GetRohStufe() != tierStufeRohstoff)
                    continue;

                if (!GetRohstoffrechteX(i))
                    rohstoffeOhneRecht.Add(i);
            }

            return rohstoffeOhneRecht;
        }
        #endregion

        #region AnsehenAktualisieren
        public void AnsehenAktualisieren()
        {
            int perm_ans = GetPermaAnsehen();
            int ans_plus = 0;

            // Kein Geldansehen mehr: Der Kontostand ergab bei 2 500 Talern je Punkt Werte um 1 160,
            // waehrend ein Amt 3 bis 12 und ein ganzer KI-Spieler 15 bis 60 erreicht. Geltung war damit
            // gekauft statt verdient - und weil AnsehenAktualisieren nur auf HumSpieler existiert, war
            // es ein Vorteil, den die KI nie hatte. Ansehen kommt jetzt aus Taten (PermaAnsehen), Amt
            // und Wohnsitzen.

            // Amtansehen
            int amt_id = GetAmtID();
            if (amt_id != 0)
            {
                ans_plus += SW.Statisch.GetAmtwithID(amt_id).GetBonusAnsehen();
            }

            // Häuser Ansehen
            for (int i = 1; i < SW.Statisch.GetMaxStadtID(); i++)
            {
                if (GetSpielerHatHausVonStadtAnArraystelle(i).GetHausID() != 0 &&
                    GetSpielerHatHausVonStadtAnArraystelle(i).GetStadtID() != 0)   // Haus vorhanden?
                {
                    ans_plus += GetSpielerHatHausVonStadtAnArraystelle(i).GetAnsehensbonus();

                    // Gesundheit berücksichtigen
                    ErhoeheGesundheit(GetSpielerHatHausVonStadtAnArraystelle(i).GetGesundheitsbonus());
                }
            }

            SetAnsehen(perm_ans + ans_plus);
        }
        #endregion

        #region DarfWaisenkindAdoptieren
        public bool DarfWaisenkindAdoptieren()
        {
            // Hat der Spieler noch kein eigenes Kind?
            for (int j = 1; j < SW.Statisch.GetMaxKinderAnzahl(); j++)
            {
                if (!string.IsNullOrEmpty(GetKindX(j).GetKindName()))
                    return false;
            }
            
            return true;
        }
        #endregion

        #region WaisenkindAdoptieren
        public void WaisenkindAdoptieren(int preis)
        {
            if (!SW.Dynamisch.CheckIfenoughGold(preis))
                return;

            SW.Dynamisch.GetAktHum().ErhoeheTaler(-preis);
            SW.Dynamisch.GetHumWithID(SW.Dynamisch.GetAktiverSpieler()).ErhoehePermaAnsehen(-100);

            int random = SW.Statisch.Rnd.Next(0, 2);
            bool maennlich = random == 0;

            if (maennlich)
                random = SW.Statisch.Rnd.Next(SW.Statisch.GetMinKIID(), SW.Statisch.GetMaennerFrauenGrenze());
            else
                random = SW.Statisch.Rnd.Next(SW.Statisch.GetMaennerFrauenGrenze(), SW.Statisch.GetMaxKIID());

            string name = SW.Statisch.GetKINameX(random);

            SetKindX(SW.Dynamisch.GetAktHum().GetEmptyKindSlot(), maennlich, name, 1);
            SW.Dynamisch.PrivilegienAktualisieren();

            SW.Dynamisch.BelTextAnzeigen($"Dank Eurer großzügigen Spende \nkonntet Ihr das Kind {name} \naus dem Waisenhaus adoptieren. Euer Ansehen hat gelitten.");
        }
        #endregion

        #region ErmittlePreisWaisenkindAdoptieren
        public int ErmittlePreisWaisenkindAdoptieren(int spielerID)
        {
            int prozentfaktor = 30;
            int gesamtvermoegen = GetGesamtVermoegen(spielerID);

            if (gesamtvermoegen < SW.Statisch.GetStartgold())  // falls das Vermögen kleiner als das Startkapital ist, wird immer vom Startkapital ausgegangen
                gesamtvermoegen = SW.Statisch.GetStartgold();  

            return Convert.ToInt32(prozentfaktor * gesamtvermoegen / 100);
        }
        #endregion

        #region BesitztSpielerFertigesHausAbStufe
        /// <summary>
        /// Gibt zurück, ob der Spieler irgendwo ein fertiges Haus <b>mindestens</b> dieser Stufe besitzt.
        ///
        /// Die <c>HausID</c> ist die Stufe: Kate 1, Hütte 2, Haus 3, Bürgerhaus 4, Landhaus 5, Villa 6,
        /// Landsitz 7, Burg 8, Schloss 9 – mit durchweg steigendem Kaufpreis und Ansehensbonus.
        ///
        /// <b>Vorher wurde der Hausname exakt verglichen</b>, und das war ein Fehler: Die Titelleiter
        /// verlangt aufsteigende Stufen (Landherr 5, Freiherr 6, Baron 7, Graf 8, Fürst und Herzog 9)
        /// bei ebenso steigenden Talerschwellen, ist also eine Leiter und keine Sammlung. Mit dem
        /// Namensvergleich machte der teurere Kauf den Spieler schlechter: Wer statt eines Landhauses
        /// (10 000) ein Schloss (250 000) baute, verlor den Landherrn-Titel, den er sonst bekommen
        /// hätte – ohne dass irgendetwas darauf hinwies.
        /// </summary>
        /// <param name="mindestHausId">Stufe des verlangten Hauses, z.B. 6 für die Villa.</param>
        public bool BesitztSpielerFertigesHausAbStufe(int mindestHausId)
        {
            for (int i = 1; i < SW.Statisch.GetMaxStadtID(); i++)
            {
                var hausInStadt = _spielerHatHausVonStadtAnArraystelle[i];

                if (hausInStadt.GetHausID() >= mindestHausId &&  // Mindestens die verlangte Stufe?
                    hausInStadt.GetRestlicheBauzeit() == 0)      // Und fertig gebaut?
                {
                    return true;
                }
            }

            return false;
        }
        #endregion

        #region GetAnzahlStuetzpunkte
        /// <summary>
        /// Liefert die Anzahl der militärischen Stützpunkte, die der übergebene Spieler besitzt.
        /// </summary>
        /// <param name="spielerId">Id des Spielers</param>
        /// <returns>Anzahl der Stützpunkte in seinem Besitz</returns>
        public int GetAnzahlStuetzpunkte(int spielerId)
        {
            int anzahl = 0;

            // Stützpunkte
            for (int i = 0; i < SW.Dynamisch.GetStuetzpunkte().Length; i++)
            {
                if (SW.Dynamisch.GetStuetzpunkte()[i].Besitzer == spielerId)
                    anzahl++;
            }

            return anzahl;
        }
        #endregion

        #region ToString (for debugging)
        /// <summary>
        /// Only for debugging purposes
        /// </summary>
        /// <returns></returns>
        public override string ToString()
        {
            string text = "";
            text += base.ToString() + Environment.NewLine;

            string rohstoffrechte = "";

            for (int i = 1; i < SW.Statisch.GetMaxRohID(); i++)
            {
                if (GetRohstoffrechteX(i))
                    rohstoffrechte += SW.Dynamisch.GetRohstoffwithID(i).GetRohName() + ": Ja";
            }

            text += $"{nameof(_rohstoffrechte)}: {rohstoffrechte}{Environment.NewLine}";

            string spielerHatHausVonStadtAnArraystelle = "";

            for (int i = 1; i < SW.Statisch.GetMaxStadtID(); i++)
            {
                if (GetSpielerHatHausVonStadtAnArraystelle(i).GetHausID() != 0)
                    spielerHatHausVonStadtAnArraystelle += $"Stadt {SW.Dynamisch.GetStadtwithID(i).GetGebietsName()} ({i}):\t\t{GetSpielerHatHausVonStadtAnArraystelle(i)}{Environment.NewLine}";
            }

            text += $"{nameof(_spielerHatHausVonStadtAnArraystelle)}:{Environment.NewLine}{spielerHatHausVonStadtAnArraystelle}";

            string spielerHatInStadtXWerkstaettenY = "";

            for (int i = 0; i < SW.Statisch.GetMaxStadtID(); i++)
            {
                for (int j = 0; j < SW.Statisch.GetMaxWerkstaettenProStadt(); j++)
                {
                    if (_spielerHatInStadtXWerkstaettenY[i, j].GetEnabled())
                    {
                        string stadtName = "Unbekannt";
                        if (i > 0)
                            stadtName = SW.Dynamisch.GetStadtwithID(i).GetGebietsName();

                        spielerHatInStadtXWerkstaettenY += $"Stadt {stadtName} ({i}):\t\tPlatz: {j + 1} {_spielerHatInStadtXWerkstaettenY[i, j]}{Environment.NewLine}";
                    }
                }
            }

            text += $"{nameof(_spielerHatInStadtXWerkstaettenY)}:{Environment.NewLine}{spielerHatInStadtXWerkstaettenY}";
            return text;
        }
        #endregion
    }
}
