using System.Collections.Generic;

namespace Conspiratio.Lib.Allgemein
{
    /// <summary>
    /// Ordnet frühere Typnamen den heutigen zu, für Klassen und Enums, die umbenannt oder in einen anderen
    /// Namespace verschoben wurden. Spielstände führen Typnamen im Klartext – wer einen darin
    /// vorkommenden Typ umbenennt, trägt hier den alten Namen nach, sonst lassen sie sich nicht mehr laden.
    /// </summary>
    internal static class SpielstandTypzuordnung
    {
        /// <summary>Key = früherer Typname, Value = heutiger Typname.</summary>
        internal static readonly Dictionary<string, string> Tabelle = new Dictionary<string, string>
        {
            { "Conspiratio.Rohstoff", "Conspiratio.Lib.Gameplay.Rohstoffe.Rohstoff" },
            { "Conspiratio.Enumeratoren+StuetzpunktArt", "Conspiratio.Lib.Gameplay.Kampf.EnumStuetzpunktArt" },
            { "Conspiratio.Enumeratoren+KampfArt", "Conspiratio.Lib.Gameplay.Kampf.EnumKampfArt" },
            { "Conspiratio.Enumeratoren+AktionsartZollburg", "Conspiratio.Lib.Gameplay.Kampf.EnumAktionsartZollburg" },
            { "Conspiratio.Enumeratoren+AktionsartRaeuberlager", "Conspiratio.Lib.Gameplay.Kampf.EnumAktionsartRaeuberlager" },
            { "Conspiratio.Classes.Privilegien.FestGeben.Fest", "Conspiratio.Lib.Gameplay.Privilegien.FestGeben.Fest" },
            { "Conspiratio.Classes.Privilegien.FestGeben.EnumFestMusiker", "Conspiratio.Lib.Gameplay.Privilegien.FestGeben.EnumFestMusiker" },
            { "Conspiratio.Classes.Privilegien.FestGeben.EnumFestGroesse", "Conspiratio.Lib.Gameplay.Privilegien.FestGeben.EnumFestGroesse" },
            { "Conspiratio.AktiveSpionagen", "Conspiratio.Lib.Gameplay.Hinterzimmer.AktiveSpionagen" },
            { "Conspiratio.AktiveSabotagen", "Conspiratio.Lib.Gameplay.Hinterzimmer.AktiveSabotagen" },
            { "Conspiratio.Gebiet", "Conspiratio.Lib.Gameplay.Gebiete.Gebiet" },
            { "Conspiratio.Kampf.Einheit", "Conspiratio.Lib.Gameplay.Kampf.Einheiten.Einheit" },
            { "Conspiratio.Kampf.Kampf", "Conspiratio.Lib.Gameplay.Kampf.Kampf" },
            { "Conspiratio.Kampf.KampfKarawane", "Conspiratio.Lib.Gameplay.Kampf.KampfKarawane" },
            { "Conspiratio.Kampf.KampfErgebnis", "Conspiratio.Lib.Gameplay.Kampf.KampfErgebnis" },
            { "Conspiratio.Classes.Ereignisse.Ereigniszeitpunkt", "Conspiratio.Lib.Gameplay.Ereignisse.Ereigniszeitpunkt" },
            { "Conspiratio.Land", "Conspiratio.Lib.Gameplay.Gebiete.Land" },
            { "Conspiratio.Reich", "Conspiratio.Lib.Gameplay.Gebiete.Reich" },
            { "Conspiratio.Kind", "Conspiratio.Lib.Gameplay.Personen.Kind" },
            { "Conspiratio.SpielerStatistik", "Conspiratio.Lib.Gameplay.Personen.SpielerStatistik" },
            { "Conspiratio.Amtsenthebung", "Conspiratio.Lib.Gameplay.Privilegien.Amtsenthebung" },
            { "Conspiratio.Gerichtsverhandlung", "Conspiratio.Lib.Gameplay.Justiz.Gerichtsverhandlung" },
            { "Conspiratio.AmtsInfo", "Conspiratio.Lib.Gameplay.Schreibstube.AmtsInfo" },
            { "Conspiratio.Kredite", "Conspiratio.Lib.Gameplay.Schreibstube.Kredit" },
            { "Conspiratio.WahlAbhalten", "Conspiratio.Lib.Gameplay.Schreibstube.WahlAbhalten" },
            { "Conspiratio.SpHatHaus", "Conspiratio.Lib.Gameplay.Wohnsitz.SpHatHaus" },
            { "Conspiratio.SpHatWerkstaetten", "Conspiratio.Lib.Gameplay.Niederlassung.SpHatWerkstaetten" },
            { "Conspiratio.Classes.Spielstand", "Conspiratio.Lib.Gameplay.Spielwelt.Spielstand" },
            { "Conspiratio.Spieler", "Conspiratio.Lib.Gameplay.Personen.Spieler" },
            { "Conspiratio.KISpieler", "Conspiratio.Lib.Gameplay.Personen.KISpieler" },
            { "Conspiratio.HumSpieler", "Conspiratio.Lib.Gameplay.Personen.HumSpieler" },
            { "Conspiratio.Produktionsslot", "Conspiratio.Lib.Gameplay.Niederlassung.Produktionsslot" },
            { "Conspiratio.Stadt", "Conspiratio.Lib.Gameplay.Gebiete.Stadt" },
            { "Conspiratio.Kampf.Stuetzpunkt", "Conspiratio.Lib.Gameplay.Kampf.Stuetzpunkt" },
            { "Conspiratio.Kampf.Landsicherheit", "Conspiratio.Lib.Gameplay.Kampf.Landsicherheit" },
            { "Conspiratio.Kampf.StuetzpunktAktion", "Conspiratio.Lib.Gameplay.Kampf.StuetzpunktAktion" },
            { "Conspiratio.Kampf.Raeuberlager", "Conspiratio.Lib.Gameplay.Kampf.Raeuberlager" },
            { "Conspiratio.Kampf.RaeuberlagerAktion", "Conspiratio.Lib.Gameplay.Kampf.RaeuberlagerAktion" },
            { "Conspiratio.Kampf.RaubBombenleger", "Conspiratio.Lib.Gameplay.Kampf.RaubBombenleger" },
            { "Conspiratio.Kampf.RaubKanonier", "Conspiratio.Lib.Gameplay.Kampf.RaubKanonier" },
            { "Conspiratio.Kampf.RaubRaeuber", "Conspiratio.Lib.Gameplay.Kampf.RaubRaeuber" },
            { "Conspiratio.Kampf.RaubSchuetze", "Conspiratio.Lib.Gameplay.Kampf.RaubSchuetze" },
            { "Conspiratio.Kampf.Zollburg", "Conspiratio.Lib.Gameplay.Kampf.Zollburg" },
            { "Conspiratio.Kampf.ZollburgAktion", "Conspiratio.Lib.Gameplay.Kampf.ZollburgAktion" },
            { "Conspiratio.Kampf.ZollKanonier", "Conspiratio.Lib.Gameplay.Kampf.ZollKanonier" },
            { "Conspiratio.Kampf.ZollMusketier", "Conspiratio.Lib.Gameplay.Kampf.ZollMusketier" },
            { "Conspiratio.Kampf.ZollOffizier", "Conspiratio.Lib.Gameplay.Kampf.ZollOffizier" },
            { "Conspiratio.Kampf.ZollSoeldner", "Conspiratio.Lib.Gameplay.Kampf.ZollSoeldner" },
        };
    }
}
