using System.IO;

using Conspiratio.Lib.Allgemein;
using Conspiratio.Lib.Gameplay.Spielwelt;

using Xunit;

namespace Conspiratio.Lib.Tests
{
    public class SpeicherTests
    {
        [Fact]
        public void StandardladenLehntAltesFormatAb()
        {
            TestSpielwelt.Starte(seed: 42);
            var spielstand = SW.Dynamisch.Spielstand;
            using var ordner = new SpielstandOrdner();
            File.WriteAllText(ordner.Altdatei, "Kein gültiger Spielstand.");

            Assert.False(ordner.Speicher.Laden(SpielstandOrdner.Name, out string fehler));

            Assert.Contains("standardmäßig deaktiviert", fehler);
            Assert.Same(spielstand, SW.Dynamisch.Spielstand);
            Assert.True(File.Exists(ordner.Altdatei));
            Assert.False(File.Exists(ordner.JsonDatei));
        }

        [Fact]
        public void StandardladenBevorzugtJsonVorAltemFormat()
        {
            TestSpielwelt.Starte(seed: 42);
            using var ordner = new SpielstandOrdner();
            File.WriteAllText(ordner.Altdatei, "Kein gültiger Spielstand.");
            SW.Dynamisch.SpielName = "Gespeichertes Spiel";
            Assert.True(ordner.Speicher.Speichern(SpielstandOrdner.Name, out string fehler), fehler);
            SW.Dynamisch.SpielName = "Anderes Spiel";

            Assert.True(ordner.Speicher.Laden(SpielstandOrdner.Name, out fehler), fehler);

            Assert.Equal("Gespeichertes Spiel", SW.Dynamisch.SpielName);
            Assert.True(File.Exists(ordner.Altdatei));
        }

        [Fact]
        public void AltformatImportGiltNurFuerDiesenAufruf()
        {
            TestSpielwelt.Starte(seed: 42);
            var spielstand = SW.Dynamisch.Spielstand;
            using var ordner = new SpielstandOrdner();
            File.WriteAllText(ordner.Altdatei, "Kein gültiger Spielstand.");

            Assert.False(ordner.Speicher.ImportiereVertrauenswuerdigenAltspielstand(SpielstandOrdner.Name, out string fehler));
            Assert.DoesNotContain("standardmäßig deaktiviert", fehler);
            Assert.False(ordner.Speicher.Laden(SpielstandOrdner.Name, out fehler));

            Assert.Contains("standardmäßig deaktiviert", fehler);
            Assert.Same(spielstand, SW.Dynamisch.Spielstand);
            Assert.True(File.Exists(ordner.Altdatei));
            Assert.False(File.Exists(ordner.JsonDatei));
        }

        [Fact]
        public void AltformatImportUeberschreibtKeinenJsonSpielstand()
        {
            TestSpielwelt.Starte(seed: 42);
            using var ordner = new SpielstandOrdner();
            File.WriteAllText(ordner.Altdatei, "Kein gültiger Spielstand.");
            Assert.True(ordner.Speicher.Speichern(SpielstandOrdner.Name, out string fehler), fehler);
            string json = File.ReadAllText(ordner.JsonDatei);

            Assert.False(ordner.Speicher.ImportiereVertrauenswuerdigenAltspielstand(SpielstandOrdner.Name, out fehler));

            Assert.Contains("nicht überschrieben", fehler);
            Assert.Equal(json, File.ReadAllText(ordner.JsonDatei));
            Assert.True(File.Exists(ordner.Altdatei));
        }

        private sealed class SpielstandOrdner : System.IDisposable
        {
            public const string Name = "Spielstand";
            private readonly DirectoryInfo _ordner = Directory.CreateTempSubdirectory("conspiratio-speicher-");

            public SpielstandOrdner()
            {
                Speicher = new SpeicherManager(_ordner.FullName);
            }

            public SpeicherManager Speicher { get; }
            public string Altdatei => Path.Combine(_ordner.FullName, Name + ".dat");
            public string JsonDatei => Path.Combine(_ordner.FullName, Name + ".json");

            public void Dispose()
            {
                File.Delete(Altdatei);
                File.Delete(JsonDatei);
                _ordner.Delete();
            }
        }
    }
}
