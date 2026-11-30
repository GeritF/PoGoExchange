using PoGoExchange.Models;
using PoGoExchange.Services;

namespace PoGoExchange.Tests;

public class NutzdatenTests
{
  [Fact]
  public void Pokemon_WerdenGelesen_MitKorrektemSonderzeichen()
  {
    var pokemon = EingebetteteNutzdaten.Lesen<Pokemon, PokemonMap>("pokemon.csv");

    Assert.NotEmpty(pokemon);
    Assert.Contains(pokemon, p => p.DexNr == 669 && p.Name == "Flab\u00e9b\u00e9");
  }

  [Fact]
  public void Formen_VerweisenNurAufVorhandenePokemon()
  {
    var pokemon = EingebetteteNutzdaten.Lesen<Pokemon, PokemonMap>("pokemon.csv");
    var formen = EingebetteteNutzdaten.Lesen<PokemonForm, PokemonFormMap>("formen.csv");
    var bekannt = pokemon.Select(p => p.Guid).ToHashSet();

    var verwaist = formen.Where(f => !bekannt.Contains(f.PokemonGuid)).ToList();
    Assert.Empty(verwaist);
  }

  [Fact]
  public void JedesPokemon_HatMindestensEineForm()
  {
    var pokemon = EingebetteteNutzdaten.Lesen<Pokemon, PokemonMap>("pokemon.csv");
    var formen = EingebetteteNutzdaten.Lesen<PokemonForm, PokemonFormMap>("formen.csv");

    var ohneForm = pokemon
      .Where(p => formen.All(f => f.PokemonGuid != p.Guid))
      .Select(p => p.Name)
      .ToList();
    Assert.Empty(ohneForm);
  }

  [Fact]
  public void Formen_SindProPokemonEindeutig()
  {
    var formen = EingebetteteNutzdaten.Lesen<PokemonForm, PokemonFormMap>("formen.csv");

    var doppelt = formen
      .GroupBy(f => (
        f.PokemonGuid,
        Form: f.Form.ToLowerInvariant(),
        Region: f.Region.ToLowerInvariant()))
      .Where(g => g.Count() > 1)
      .Select(g => g.Key)
      .ToList();
    Assert.Empty(doppelt);
  }

  [Fact]
  public void Guids_SindUeberAlleDateienEindeutig()
  {
    var pokemon = EingebetteteNutzdaten.Lesen<Pokemon, PokemonMap>("pokemon.csv");
    var formen = EingebetteteNutzdaten.Lesen<PokemonForm, PokemonFormMap>("formen.csv");

    var alle = pokemon.Select(p => p.Guid).Concat(formen.Select(f => f.Guid)).ToList();
    Assert.Equal(alle.Count, alle.Distinct().Count());
  }

  [Fact]
  public void Regionen_HabenBeideGrenzenOderKeine()
  {
    var regionen = EingebetteteNutzdaten.Lesen<RegionBereich, RegionBereichMap>("regionen.csv");

    var halb = regionen
      .Where(r => (r.DexVon == null) != (r.DexBis == null))
      .Select(r => r.Region)
      .ToList();
    Assert.Empty(halb);
  }

  [Fact]
  public void Regionen_BereicheSindGueltigUndUeberschneidungsfrei()
  {
    var bereiche = EingebetteteNutzdaten.Lesen<RegionBereich, RegionBereichMap>("regionen.csv")
      .Where(r => r.DexVon != null && r.DexBis != null)
      .OrderBy(r => r.DexVon)
      .ToList();

    foreach (var b in bereiche)
    {
      Assert.True(b.DexVon <= b.DexBis, $"{b.Region}: DexVon {b.DexVon} > DexBis {b.DexBis}");
    }

    for (var i = 1; i < bereiche.Count; i++)
    {
      Assert.True(
        bereiche[i].DexVon > bereiche[i - 1].DexBis,
        $"{bereiche[i - 1].Region} und {bereiche[i].Region} ueberschneiden sich");
    }
  }

  [Fact]
  public void Regionen_HoechstensEineOhneBereich()
  {
    var regionen = EingebetteteNutzdaten.Lesen<RegionBereich, RegionBereichMap>("regionen.csv");

    var ohneBereich = regionen.Count(r => r.DexVon == null && r.DexBis == null);
    Assert.True(ohneBereich <= 1, $"Regionen ohne Bereich: {ohneBereich}");
  }

  [Fact]
  public void Meltan_LiegtInDerAuffangRegion()
  {
    var regionen = EingebetteteNutzdaten.Lesen<RegionBereich, RegionBereichMap>("regionen.csv");
    var katalog = new Katalog(new Pokemon[0], new PokemonForm[0], regionen);

    Assert.Equal("Unbekannt", katalog.RegionZuDex(808));
    Assert.Equal("Unbekannt", katalog.RegionZuDex(809));
    Assert.Equal("Alola", katalog.RegionZuDex(807));
  }

  [Fact]
  public void FormRegionen_SindBekannteRegionen()
  {
    var regionen = EingebetteteNutzdaten.Lesen<RegionBereich, RegionBereichMap>("regionen.csv")
      .Select(r => r.Region)
      .ToHashSet();
    var formen = EingebetteteNutzdaten.Lesen<PokemonForm, PokemonFormMap>("formen.csv");

    var unbekannt = formen
      .Where(f => f.Region != "" && !regionen.Contains(f.Region))
      .Select(f => f.Region)
      .ToList();
    Assert.Empty(unbekannt);
  }

  [Fact]
  public void NutzdatenInfo_EnthaeltVersion()
  {
    var info = EingebetteteNutzdaten.Lesen<SchluesselWert, SchluesselWertMap>("nutzdaten_info.csv");

    var version = info.SingleOrDefault(e => e.Schluessel == "Version");
    Assert.NotNull(version);
    Assert.True(int.TryParse(version.Wert, out var nummer),
      $"Version keine Zahl: '{version.Wert}'");
    Assert.True(nummer >= 1, $"Version kleiner 1: {nummer}");
  }

  [Fact]
  public void OffizielleFormtexte_ErfuellenDieZeichenregeln()
  {
    var formen = EingebetteteNutzdaten.Lesen<PokemonForm, PokemonFormMap>("formen.csv");

    var verstoesse = formen
      .Where(f => FormVerwaltung.FormTextFehler(f.Form) != null)
      .Select(f => f.Form)
      .ToList();

    Assert.Empty(verstoesse);
  }

  [Fact]
  public void SpalteInGoVerfuegbar_WirdGelesen()
  {
    var pokemon = EingebetteteNutzdaten.Lesen<Pokemon, PokemonMap>("pokemon.csv");

    Assert.Contains(pokemon, p => p.InGoVerfuegbar);
    Assert.Contains(pokemon, p => !p.InGoVerfuegbar);
  }

  // Kein Vergleichsschluessel darf zu zwei Pokemon fuehren, sonst waere ein
  // Name in fremden Listen nicht mehr eindeutig (siehe VergleichsSchluessel)
  [Fact]
  public void Namen_VergleichsschluesselSindEindeutig()
  {
    var pokemon = EingebetteteNutzdaten.Lesen<Pokemon, PokemonMap>("pokemon.csv");

    var doppelt = pokemon
      .SelectMany(p => VergleichsSchluessel.Bilden(p.Name).Select(s => (s, p.DexNr)))
      .Distinct()
      .GroupBy(x => x.s)
      .Where(g => g.Count() > 1)
      .Select(g => g.Key + ": " + string.Join(", ", g.Select(x => x.DexNr)))
      .ToList();
    Assert.True(pokemon.Count > 0, "Keine Pokemon gelesen");
    Assert.Empty(doppelt);
  }

  // Ebenso fuer die Formtexte eines Pokemon (bei gleicher Region)
  [Fact]
  public void Formen_VergleichsschluesselSindProPokemonEindeutig()
  {
    var formen = EingebetteteNutzdaten.Lesen<PokemonForm, PokemonFormMap>("formen.csv");

    var doppelt = formen
      .SelectMany(f => VergleichsSchluessel.Bilden(f.Form)
        .Select(s => (f.PokemonGuid, s, Region: f.Region.ToLowerInvariant(), f.Guid)))
      .Distinct()
      .GroupBy(x => (x.PokemonGuid, x.s, x.Region))
      .Where(g => g.Count() > 1)
      .Select(g => $"{g.Key.PokemonGuid}: '{g.Key.s}' Region '{g.Key.Region}'")
      .ToList();
    Assert.True(formen.Count > 0, "Keine Formen gelesen");
    Assert.Empty(doppelt);
  }

  private static Func<int, Pokemon?> PokemonZuDex(List<Pokemon> pokemon)
  {
    return dex => pokemon.FirstOrDefault(p => p.DexNr == dex);
  }

  [Fact]
  public void Schreibweisen_SindGueltig()
  {
    var pokemon = EingebetteteNutzdaten.Lesen<Pokemon, PokemonMap>("pokemon.csv");
    var eintraege =
      EingebetteteNutzdaten.Lesen<SchreibweisenEintrag, SchreibweisenEintragMap>(
        "schreibweisen.csv");

    var ungueltig = eintraege
      .Select(e => (e, Grund: Schreibweisen.EintragPruefen(e, PokemonZuDex(pokemon))))
      .Where(x => x.Grund != null)
      .Select(x => $"{x.e.Schreibweise}: {x.Grund}")
      .ToList();
    Assert.True(eintraege.Count > 0, "Keine Schreibweisen gelesen");
    Assert.Empty(ungueltig);
  }

  // Kein Vergleichsschluessel darf zu zwei verschiedenen Merkmalen fuehren,
  // auch nicht zusammen mit den eigenen Texten ("Shiny", "Weiblich", ...)
  [Fact]
  public void Schreibweisen_MerkmalsschluesselSindEindeutig()
  {
    var eintraege =
      EingebetteteNutzdaten.Lesen<SchreibweisenEintrag, SchreibweisenEintragMap>(
        "schreibweisen.csv");
    List<(string Schreibweise, string Ziel)> alle =
    [
      ("Shiny", "Shiny"),
      ("Weiblich", "Weiblich"),
      ("M\u00e4nnlich", "Maennlich"),
      ("Dynamax", "Dynamax"),
      ("Gigadynamax", "Gigadynamax"),
      .. eintraege
        .Where(e => e.Bereich == Schreibweisen.BereichMerkmal)
        .Select(e => (e.Schreibweise, e.Ziel))
    ];

    var doppelt = alle
      .SelectMany(x => VergleichsSchluessel.Bilden(x.Schreibweise)
        .Select(s => (s, Ziel: x.Ziel.ToLowerInvariant())))
      .Distinct()
      .GroupBy(x => x.s)
      .Where(g => g.Count() > 1)
      .Select(g => g.Key)
      .ToList();
    Assert.Empty(doppelt);
  }

  // Voraussetzung dafuer, dass der Import Merkmalswoerter an beliebiger
  // Stelle herausnehmen darf: Kein Name und kein Wort eines Formtexts ist ein
  // Merkmalswort, und kein Formtext enthaelt eine Klammer. Ausserdem enthaelt
  // kein Formtext "1:1" oder "1 zu 1", das der Import als Kennzeichen fuer
  // einen 1:1-Eintrag liest (Muster wie in TauschlistenImport).
  [Fact]
  public void NamenUndFormtexte_EnthaltenKeineMerkmalswoerter()
  {
    var pokemon = EingebetteteNutzdaten.Lesen<Pokemon, PokemonMap>("pokemon.csv");
    var formen = EingebetteteNutzdaten.Lesen<PokemonForm, PokemonFormMap>("formen.csv");
    var eintraege =
      EingebetteteNutzdaten.Lesen<SchreibweisenEintrag, SchreibweisenEintragMap>(
        "schreibweisen.csv");
    var schreibweisen = new Schreibweisen(eintraege, PokemonZuDex(pokemon));

    var woerter = pokemon.Select(p => p.Name)
      .Concat(formen.SelectMany(f => f.Form.Split(' ', StringSplitOptions.RemoveEmptyEntries)))
      .Distinct()
      .ToList();
    var treffer = woerter
      .Where(w => schreibweisen.Merkmal(w) != null || w.IndexOfAny(['(', '[']) >= 0)
      .ToList();
    var einsZuEins = new System.Text.RegularExpressions.Regex(
      @"1\s*(?::|zu)\s*1",
      System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    var mitEinsZuEins = formen
      .Where(f => einsZuEins.IsMatch(f.Form))
      .Select(f => f.Form)
      .ToList();
    Assert.True(woerter.Count > 0, "Keine Woerter gelesen");
    Assert.Empty(treffer);
    Assert.Empty(mitEinsZuEins);
  }

  [Fact]
  public void Schreibweisen_AbschnittsschluesselSindEindeutig()
  {
    var eintraege =
      EingebetteteNutzdaten.Lesen<SchreibweisenEintrag, SchreibweisenEintragMap>(
        "schreibweisen.csv");

    var abschnitte = eintraege
      .Where(e => e.Bereich == Schreibweisen.BereichAbschnitt)
      .ToList();
    var doppelt = abschnitte
      .SelectMany(e => VergleichsSchluessel.Bilden(e.Schreibweise)
        .Select(s => (s, Ziel: e.Ziel.ToLowerInvariant())))
      .Distinct()
      .GroupBy(x => x.s)
      .Where(g => g.Count() > 1)
      .Select(g => g.Key)
      .ToList();
    Assert.True(abschnitte.Count > 0, "Keine Abschnittswoerter gelesen");
    Assert.Empty(doppelt);
  }

  // Voraussetzung fuer den Import (Name auf bis zu drei Woerter verteilt,
  // Merkmalswoerter an beliebiger Stelle): Pokemon-Namen sind ein Wort
  [Fact]
  public void Namen_EnthaltenKeineLeerzeichen()
  {
    var pokemon = EingebetteteNutzdaten.Lesen<Pokemon, PokemonMap>("pokemon.csv");

    var mitLeerzeichen = pokemon
      .Where(p => p.Name.Any(char.IsWhiteSpace))
      .Select(p => $"#{p.DexNr} {p.Name}")
      .ToList();
    Assert.True(pokemon.Count > 0, "Keine Pokemon gelesen");
    Assert.Empty(mitLeerzeichen);
  }

  // Formgruppen im Tauschtext kuerzen Formnamen ab FormGruppen.KuerzenAb
  // benannten Formen. Mit den echten Daten muss das immer klappen (sonst
  // stuenden dort unerwartet die vollen Namen).
  [Fact]
  public void Formgruppen_KuerzungAbVierFormenGelingt()
  {
    var formen = EingebetteteNutzdaten.Lesen<PokemonForm, PokemonFormMap>("formen.csv");

    var misslungen = formen
      .Where(f => f.ArchiviertAm == null && f.Region == "" && f.Form != "")
      .GroupBy(f => f.PokemonGuid)
      .Where(g => g.Count() >= FormGruppen.KuerzenAb)
      .Where(g => FormGruppen.Kuerzen([.. g.Select(f => f.Form)]) == null)
      .Select(g => string.Join(", ", g.Select(f => f.Form)))
      .ToList();
    Assert.True(formen.Count > 0, "Keine Formen gelesen");
    Assert.Empty(misslungen);
  }

  // Woerter fuer die Grundform beim Einlesen ("Normalform", "Standard", ...)
  // sind kein offizieller Formtext
  [Fact]
  public void Formtexte_SindKeineGrundformWoerter()
  {
    var formen = EingebetteteNutzdaten.Lesen<PokemonForm, PokemonFormMap>("formen.csv");

    var treffer = formen
      .Where(f => FormGruppen.GrundformWoerter.Any(w => VergleichsSchluessel.Passt(w, f.Form)))
      .Select(f => f.Form)
      .ToList();
    Assert.True(formen.Count > 0, "Keine Formen gelesen");
    Assert.Empty(treffer);
  }

  // Ein Formtext darf nicht wie eine Region heissen (auch nicht mit "Form"
  // dahinter), sonst waere "Raichu (Alola)" beim Einlesen mehrdeutig
  [Fact]
  public void Formtexte_SindKeineRegionsnamen()
  {
    var formen = EingebetteteNutzdaten.Lesen<PokemonForm, PokemonFormMap>("formen.csv");
    var regionen = EingebetteteNutzdaten.Lesen<RegionBereich, RegionBereichMap>("regionen.csv")
      .Select(r => r.Region)
      .ToList();
    var formZusatz = new System.Text.RegularExpressions.Regex(
      @"[\s-]*form$",
      System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    var treffer = formen
      .Where(f => regionen.Any(r => string.Equals(
        r, formZusatz.Replace(f.Form.Trim(), ""), StringComparison.OrdinalIgnoreCase)))
      .Select(f => f.Form)
      .ToList();
    Assert.True(regionen.Count > 0, "Keine Regionen gelesen");
    Assert.Empty(treffer);
  }
}
