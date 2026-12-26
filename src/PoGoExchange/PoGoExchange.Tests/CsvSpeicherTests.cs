using PoGoExchange.Models;
using PoGoExchange.Services;
using System.Text;

namespace PoGoExchange.Tests;

public class CsvSpeicherTests : IDisposable
{
  private readonly string _pfad =
    Path.Combine(Path.GetTempPath(), $"pogo_test_{Guid.NewGuid():N}.csv");

  public void Dispose()
  {
    if (File.Exists(_pfad))
    {
      File.Delete(_pfad);
    }
  }

  [Fact]
  public void Pokemon_HinUndZurueck_LiefertGleicheWerte()
  {
    var original = new List<Pokemon>
    {
      new() { Guid = Guid.NewGuid(), DexNr = 4, Name = "Glumanda" },
      new() { Guid = Guid.NewGuid(), DexNr = 669, Name = "Flab\u00e9b\u00e9" }
    };

    CsvSpeicher.Schreiben<Pokemon, PokemonMap>(_pfad, original);
    var gelesen = CsvSpeicher.Lesen<Pokemon, PokemonMap>(_pfad);

    Assert.Equal(original.Count, gelesen.Count);
    for (var i = 0; i < original.Count; i++)
    {
      Assert.Equal(original[i].Guid, gelesen[i].Guid);
      Assert.Equal(original[i].DexNr, gelesen[i].DexNr);
      Assert.Equal(original[i].Name, gelesen[i].Name);
      Assert.Equal(original[i].Kategorie, gelesen[i].Kategorie);
    }
  }

  [Fact]
  public void Datei_BeginntMitBom_UndNutztSemikolon()
  {
    var eintrag = new Pokemon { Guid = Guid.NewGuid(), DexNr = 4, Name = "Glumanda" };
    CsvSpeicher.Schreiben<Pokemon, PokemonMap>(_pfad, [eintrag]);

    var bytes = File.ReadAllBytes(_pfad);
    Assert.True(bytes.Length >= 3, $"Datei zu kurz: {bytes.Length} Bytes");
    Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray());

    var kopf = File.ReadAllLines(_pfad, Encoding.UTF8)[0];
    Assert.Equal("Guid;DexNr;Name;Kategorie;InGoVerfuegbar", kopf);
  }

  [Fact]
  public void SucheEintrag_WirdWieFestgelegtGeschrieben_UndGelesen()
  {
    var original = new SucheEintrag
    {
      Guid = Guid.NewGuid(),
      FormGuid = Guid.NewGuid(),
      Geschlecht = Geschlecht.Weiblich,
      Shiny = true,
      Dynamax = DynamaxStufe.Gigadynamax,
      HintergrundAktiv = true,
      HintergrundText = "Paris; Eiffelturm",
      Glueck = true,
      EinsZuEins = true,
      Anzahl = 3
    };

    CsvSpeicher.Schreiben<SucheEintrag, SucheEintragMap>(_pfad, [original]);

    // Gemessen: Rohtext der Datei
    var zeilen = File.ReadAllLines(_pfad, Encoding.UTF8);
    Assert.Equal(
      "Guid;PokemonGuid;FormGuid;Geschlecht;Shiny;Dynamax;KostuemAktiv;KostuemText;" +
      "HintergrundAktiv;HintergrundText;Glueck;Hundert;EinsZuEins;Anzahl",
      zeilen[0]);
    Assert.EndsWith(";W;1;Gigadynamax;0;;1;\"Paris; Eiffelturm\";1;0;1;3", zeilen[1]);

    // Gemessen: zurueckgelesene Werte
    var gelesen = CsvSpeicher.Lesen<SucheEintrag, SucheEintragMap>(_pfad).Single();
    Assert.Equal(original.Guid, gelesen.Guid);
    Assert.Equal(Geschlecht.Weiblich, gelesen.Geschlecht);
    Assert.True(gelesen.Shiny);
    Assert.Equal(DynamaxStufe.Gigadynamax, gelesen.Dynamax);
    Assert.False(gelesen.KostuemAktiv);
    Assert.Equal("Paris; Eiffelturm", gelesen.HintergrundText);
    Assert.True(gelesen.Glueck);
    Assert.False(gelesen.Hundert);
    Assert.True(gelesen.EinsZuEins);
    Assert.Equal(3, gelesen.Anzahl);
  }

  [Fact]
  public void FormBeliebig_WirdAlsLeeresFeldGeschrieben_UndGelesen()
  {
    var pokemonGuid = Guid.NewGuid();
    var original = new SucheEintrag
    {
      Guid = Guid.NewGuid(),
      PokemonGuid = pokemonGuid,
      FormGuid = Guid.Empty
    };

    CsvSpeicher.Schreiben<SucheEintrag, SucheEintragMap>(_pfad, [original]);

    // Gemessen: drittes Feld (FormGuid) ist leer
    var felder = File.ReadAllLines(_pfad, Encoding.UTF8)[1].Split(';');
    Assert.Equal(pokemonGuid.ToString(), felder[1]);
    Assert.Equal("", felder[2]);

    var gelesen = CsvSpeicher.Lesen<SucheEintrag, SucheEintragMap>(_pfad).Single();
    Assert.Equal(pokemonGuid, gelesen.PokemonGuid);
    Assert.True(gelesen.FormBeliebig);
  }

  [Theory]
  [InlineData("  Glumanda  ", "Glumanda")]
  [InlineData("\u200BGlumanda\u200B", "Glumanda")]
  [InlineData("\t\r\nBla Rot\u00A0", "Bla Rot")]
  [InlineData("", "")]
  public void Bereinigen_EntferntNurZeichenAmRand(string eingabe, string erwartet)
  {
    Assert.Equal(erwartet, TextBereinigung.Bereinigen(eingabe));
  }

  [Fact]
  public void Schreiben_NutztWindowsZeilenumbruch()
  {
    var eintrag = new Pokemon { Guid = Guid.NewGuid(), DexNr = 4, Name = "Glumanda" };
    CsvSpeicher.Schreiben<Pokemon, PokemonMap>(_pfad, [eintrag]);

    // Gemessen: jeder Zeilenvorschub gehoert zu einem CRLF
    var text = File.ReadAllText(_pfad, Encoding.UTF8);
    var crlf = text.Split("\r\n").Length - 1;
    var lf = text.Count(c => c == '\n');
    Assert.Equal(2, crlf);
    Assert.Equal(crlf, lf);
  }

  [Fact]
  public void LeereListe_SchreibtNurKopfzeile()
  {
    CsvSpeicher.Schreiben<Pokemon, PokemonMap>(_pfad, []);

    var zeilen = File.ReadAllLines(_pfad, Encoding.UTF8);
    Assert.Equal(new[] { "Guid;DexNr;Name;Kategorie;InGoVerfuegbar" }, zeilen);
  }

  [Fact]
  public void LesenMitPruefung_SpaltenInAndererReihenfolge()
  {
    var guid = Guid.NewGuid();
    File.WriteAllText(
      _pfad,
      $"Name;InGoVerfuegbar;Kategorie;DexNr;Guid\r\nGlumanda;1;;4;{guid}\r\n",
      new UTF8Encoding(true));

    var ergebnis = CsvSpeicher.LesenMitPruefung<Pokemon, PokemonMap>(_pfad);

    Assert.Empty(ergebnis.FehlendeSpalten);
    Assert.Empty(ergebnis.UnbekannteSpalten);
    Assert.Empty(ergebnis.Fehler);
    var pokemon = Assert.Single(ergebnis.Eintraege);
    Assert.Equal(guid, pokemon.Guid);
    Assert.Equal(4, pokemon.DexNr);
    Assert.Equal("Glumanda", pokemon.Name);
    Assert.True(pokemon.InGoVerfuegbar);
  }

  // Zweite Spalte "name" zaehlt nicht, "Kategorie" fehlt, "Notiz" ist unbekannt.
  // Datensaetze: Trennzeichen und Umbruch im Feld, zu kurz, falsche DexNr
  [Fact]
  public void LesenMitPruefung_AbweichendeSpaltenUndZeilen()
  {
    var guid = Guid.NewGuid();
    File.WriteAllText(
      _pfad,
      "NAME;Notiz;Guid;DexNr;name;InGoVerfuegbar\r\n" +
      $"\"Glu;man\nda\";x;{guid};4;falsch;1\r\n" +
      "\r\n" +
      $"Bisasam;x;{guid};1\r\n" +
      $"Schiggy;x;{guid};sieben;;1\r\n",
      new UTF8Encoding(true));

    var ergebnis = CsvSpeicher.LesenMitPruefung<Pokemon, PokemonMap>(_pfad);

    Assert.Equal(["Kategorie"], ergebnis.FehlendeSpalten);
    Assert.Equal(["Notiz"], ergebnis.UnbekannteSpalten);
    Assert.Equal(["Glu;man\nda", "Bisasam"], ergebnis.Eintraege.Select(p => p.Name));
    Assert.Equal([4, 1], ergebnis.Eintraege.Select(p => p.DexNr));
    Assert.Equal([true, false], ergebnis.Eintraege.Select(p => p.InGoVerfuegbar));
    Assert.Equal(4, Assert.Single(ergebnis.Fehler).Zeile);
  }

  [Fact]
  public void LesenMitPruefung_LeereDatei_MeldetAlleSpaltenAlsFehlend()
  {
    File.WriteAllText(_pfad, "");

    var ergebnis = CsvSpeicher.LesenMitPruefung<Pokemon, PokemonMap>(_pfad);

    Assert.Equal(CsvSpeicher.Spaltennamen<Pokemon, PokemonMap>(), ergebnis.FehlendeSpalten);
    Assert.Empty(ergebnis.UnbekannteSpalten);
    Assert.Empty(ergebnis.Eintraege);
    Assert.Empty(ergebnis.Fehler);
  }

  [Theory]
  [InlineData("Guid;DexNr;Name;Kategorie;InGoVerfuegbar\r\n{0};1;Bisasam;;1\r\n", true)]
  [InlineData("Guid;DexNr;Name;Kategorie\r\n{0};1;Bisasam;\r\n", false)]
  public void Pokemon_InGoVerfuegbar_WirdGelesen_SpalteIstOptional(string vorlage, bool erwartet)
  {
    var text = string.Format(vorlage, Guid.NewGuid());

    var pokemon = CsvSpeicher.Lesen<Pokemon, PokemonMap>(new StringReader(text)).Single();

    Assert.Equal(erwartet, pokemon.InGoVerfuegbar);
  }
}
