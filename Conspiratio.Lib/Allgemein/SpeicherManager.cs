using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Conspiratio.Lib.Gameplay.Spielwelt;

using JetBrains.Annotations;

using Newtonsoft.Json;

namespace Conspiratio.Lib.Allgemein
{
    /// <summary>
    /// Speichert und lädt Spielstände als offene, von Hand editierbare JSON-Dateien (*.json).
    /// Die binären Spielstände des WinForms-Clients (*.dat) werden bewusst nicht unterstützt: Ihr
    /// Format (BinaryFormatter) kann beim Laden beliebigen Code ausführen. Beide Clients teilen sich
    /// den Spielstandordner, *.dat-Dateien werden hier deshalb weder angezeigt noch gelöscht.
    /// </summary>
    public class SpeicherManager
    {
        private readonly string _savegamePath;

        public SpeicherManager(string savegamePath)
        {
            _savegamePath = savegamePath;
        }

        /// <summary>
        /// Speichert den aktuellen Spielstand als JSON-Datei unter dem angegebenen Namen.
        /// </summary>
        [PublicAPI]
        public bool Speichern(string name, out string fehler)
        {
            fehler = "";

            try
            {
                Directory.CreateDirectory(_savegamePath);

                string json = JsonConvert.SerializeObject(SW.Dynamisch.Spielstand, typeof(Spielstand), ErstelleJsonEinstellungen());
                File.WriteAllText(GetJsonDateiname(name), json);

                return true;
            }
            catch (Exception ex)
            {
                fehler = $"Fehler beim Speichern des Spielstandes. Meldung: {ex.Message}";
                return false;
            }
        }

        [PublicAPI]
        public string GetAutosaveName()
        {
            return SW.Dynamisch.SpielName + "_" + SW.Dynamisch.GetAktuellesJahr();
        }

        /// <summary>
        /// Speichert automatisch unter "&lt;Spielname&gt;_&lt;Jahr&gt;" und löscht den vorvorletzten Autosave.
        /// </summary>
        [PublicAPI]
        public bool Autosave(out string fehler)
        {
            if (!Speichern(GetAutosaveName(), out fehler))
                return false;

            // Vorvorletzten Autosave löschen
            try
            {
                File.Delete(GetJsonDateiname(SW.Dynamisch.SpielName + "_" + (SW.Dynamisch.GetAktuellesJahr() - 2)));
            }
            catch
            {
                // Ein fehlgeschlagenes Aufräumen ist unkritisch
            }

            return true;
        }

        /// <summary>
        /// Lädt den Spielstand mit dem angegebenen Namen und setzt ihn als aktuellen Spielstand.
        /// </summary>
        [PublicAPI]
        public bool Laden(string name, out string fehler)
        {
            fehler = "";

            if (File.Exists(GetJsonDateiname(name)))
                return LadeJson(name, out fehler);

            fehler = $"Es ist kein gültiger Spielstand mit diesem Namen vorhanden: {name}";
            return false;
        }

        private bool LadeJson(string name, out string fehler)
        {
            fehler = "";

            try
            {
                string json = File.ReadAllText(GetJsonDateiname(name));
                SW.Dynamisch.Spielstand = JsonConvert.DeserializeObject<Spielstand>(json, ErstelleJsonEinstellungen());

                AlteObjekteNachLadenAnreichern();
                return true;
            }
            catch (Exception ex)
            {
                fehler = $"Der Spielstand konnte nicht geladen werden, er scheint beschädigt zu sein. Fehler: {ex.Message}";
                return false;
            }
        }

        /// <summary>
        /// Liefert alle vorhandenen Spielstände, der zuletzt gespeicherte zuerst.
        /// </summary>
        [PublicAPI]
        public List<SpielstandInfo> GetSpielstaende()
        {
            var spielstaende = new List<SpielstandInfo>();

            if (!Directory.Exists(_savegamePath))
                return spielstaende;

            var verzeichnis = new DirectoryInfo(_savegamePath);

            foreach (var datei in verzeichnis.GetFiles("*.json").OrderByDescending(f => f.LastWriteTime))
                spielstaende.Add(new SpielstandInfo(Path.GetFileNameWithoutExtension(datei.Name), datei.LastWriteTime));

            return spielstaende;
        }

        [PublicAPI]
        public bool Loeschen(string name)
        {
            try
            {
                File.Delete(GetJsonDateiname(name));
                return true;
            }
            catch
            {
                return false;
            }
        }

        private string GetJsonDateiname(string name)
        {
            return Path.Combine(_savegamePath, name + ".json");
        }

        private static JsonSerializerSettings ErstelleJsonEinstellungen()
        {
            return new JsonSerializerSettings
            {
                ContractResolver = new SpielstandContractResolver(),
                TypeNameHandling = TypeNameHandling.Auto,
                SerializationBinder = new SpielstandJsonTypBinder(),
                Formatting = Formatting.None,  // Kompakt; zum Anschauen/Editieren einfach in einem Editor mit JSON-Formatierung öffnen
                ObjectCreationHandling = ObjectCreationHandling.Replace
            };
        }

        /// <summary>
        /// Wenn Objekte um neue Felder erweitert wurden, werden diese hier für alte Spielstände
        /// gesetzt oder initialisiert (übernommen aus dem WinForms-Client).
        /// </summary>
        private static void AlteObjekteNachLadenAnreichern()
        {
            for (int i = 1; i <= SW.Dynamisch.GetAktivSpielerAnzahl(); i++)
            {
                for (int j = 1; j < SW.Statisch.GetMaxKinderAnzahl(); j++)
                {
                    var kind = SW.Dynamisch.GetHumWithID(i).GetKindX(j);

                    if (!string.IsNullOrEmpty(kind.GetKindName()) && kind.Geburtsjahr <= SW.Statisch.StartJahr)
                        kind.Geburtsjahr = SW.Dynamisch.GetAktuellesJahr() - kind.GetAlter();
                }
            }

            // Bis 4.14.1 rückte niemand nach, wenn ein KI-Bewerber ausschied: Solche Spielstände enthalten
            // Wahlen ohne Bewerber, an denen der Wahldialog hängen blieb.
            SW.Dynamisch.FehlendeWahlbewerberNachruecken();
        }
    }

    /// <summary>
    /// Ein vorhandener Spielstand mit seinem letzten Speicherzeitpunkt.
    /// </summary>
    public class SpielstandInfo
    {
        public SpielstandInfo(string name, DateTime geaendertAm)
        {
            Name = name;
            GeaendertAm = geaendertAm;
        }

        public string Name { get; }

        public DateTime GeaendertAm { get; }
    }
}
