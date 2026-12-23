using System;
using System.IO;
using System.Linq;

using Conspiratio.Lib.Allgemein;
using Conspiratio.Lib.Gameplay.Spielwelt;

using Xunit;

namespace Conspiratio.Lib.Tests
{
    /// <summary>
    /// Der Spielstandordner gehört beiden Clients: Der WinForms-Client legt dort seine binären
    /// *.dat-Dateien ab. Die Lib darf sie weder laden (der BinaryFormatter kann dabei fremden Code
    /// ausführen) noch anfassen.
    /// </summary>
    public sealed class SpeicherTests : IDisposable
    {
        private const string Name = "Spielstand";

        private readonly DirectoryInfo _ordner = Directory.CreateTempSubdirectory("conspiratio-speicher-");
        private readonly SpeicherManager _speicher;

        public SpeicherTests()
        {
            TestSpielwelt.Starte(seed: 42);
            _speicher = new SpeicherManager(_ordner.FullName);
        }

        private string Altdatei => Path.Combine(_ordner.FullName, Name + ".dat");
        private string JsonDatei => Path.Combine(_ordner.FullName, Name + ".json");

        public void Dispose() => _ordner.Delete(recursive: true);

        [Fact]
        public void Gespeichertes_Spiel_laesst_sich_wieder_laden()
        {
            SW.Dynamisch.SpielName = "Gespeichertes Spiel";
            Assert.True(_speicher.Speichern(Name, out string fehler), fehler);
            SW.Dynamisch.SpielName = "Anderes Spiel";

            Assert.True(_speicher.Laden(Name, out fehler), fehler);
            Assert.Equal("Gespeichertes Spiel", SW.Dynamisch.SpielName);
        }

        [Fact]
        public void Altes_Binaerformat_wird_weder_geladen_noch_angetastet()
        {
            File.WriteAllText(Altdatei, "Inhalt des WinForms-Clients");
            var vorher = SW.Dynamisch.Spielstand;

            Assert.False(_speicher.Laden(Name, out string fehler));

            Assert.NotEmpty(fehler);
            Assert.Same(vorher, SW.Dynamisch.Spielstand);
            Assert.Equal("Inhalt des WinForms-Clients", File.ReadAllText(Altdatei));
            Assert.False(File.Exists(JsonDatei));
        }

        [Fact]
        public void Die_Liste_zeigt_nur_ladbare_Spielstaende()
        {
            File.WriteAllText(Path.Combine(_ordner.FullName, "Nur alt.dat"), "");
            Assert.True(_speicher.Speichern(Name, out string fehler), fehler);

            Assert.Equal(new[] { Name }, _speicher.GetSpielstaende().Select(s => s.Name));
        }

        [Fact]
        public void Loeschen_laesst_den_gleichnamigen_Spielstand_des_WinForms_Clients_stehen()
        {
            File.WriteAllText(Altdatei, "Inhalt des WinForms-Clients");
            Assert.True(_speicher.Speichern(Name, out string fehler), fehler);

            Assert.True(_speicher.Loeschen(Name));

            Assert.False(File.Exists(JsonDatei));
            Assert.True(File.Exists(Altdatei));
        }

        /// <summary>Die Zuordnung früherer Typnamen dient auch dem JSON-Format und muss erhalten bleiben.</summary>
        [Fact]
        public void Json_Spielstand_mit_frueheren_Typnamen_laesst_sich_laden()
        {
            const string heute = "\"Conspiratio.Lib.Gameplay.Kampf.Zollburg\"";
            const string frueher = "\"Conspiratio.Kampf.Zollburg\"";

            Assert.True(_speicher.Speichern(Name, out string fehler), fehler);
            string json = File.ReadAllText(JsonDatei);
            Assert.Contains(heute, json);
            File.WriteAllText(JsonDatei, json.Replace(heute, frueher));
            int burgen = SW.Dynamisch.GetStuetzpunkte().Count(s => s is Gameplay.Kampf.Zollburg);

            Assert.True(_speicher.Laden(Name, out fehler), fehler);
            Assert.Equal(burgen, SW.Dynamisch.GetStuetzpunkte().Count(s => s is Gameplay.Kampf.Zollburg));
        }
    }
}
