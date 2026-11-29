using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PoGoExchange.Models;
using PoGoExchange.Services;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace PoGoExchange.ViewModels;

// Seite "Neues eigenes Pokemon" bzw. "Eigenes Pokemon bearbeiten".
// Angaben wie in pokemon.csv; beim Anlegen zusaetzlich "Shiny verfuegbar"
// fuer die Grundform (spaeter unter "Eigene Formen" aenderbar).
// fertig(rueckmeldung) wird nach dem Speichern bzw. Loeschen aufgerufen.
public sealed partial class EigenesPokemonViewModel : SeiteViewModel
{
  private readonly Datenbestand _bestand;
  private readonly Action<string> _fertig;
  private readonly Pokemon? _pokemon;

  public EigenesPokemonViewModel(
    Datenbestand bestand,
    Action<string> fertig,
    Pokemon? pokemon = null)
  {
    _bestand = bestand;
    _fertig = fertig;
    _pokemon = pokemon;
    if (pokemon != null)
    {
      DexText = pokemon.DexNr.ToString(CultureInfo.InvariantCulture);
      Name = pokemon.Name;
      KategorieIndex = Math.Max(0, IndexVon(pokemon.Kategorie));
      InGoVerfuegbar = pokemon.InGoVerfuegbar;
    }
  }

  public override string Titel =>
    IstNeu ? "Neues eigenes Pok\u00e9mon" : "Eigenes Pok\u00e9mon bearbeiten";

  public bool IstNeu => _pokemon == null;

  public string Erklaerung =>
    "F\u00fcr Pok\u00e9mon, die in den mitgelieferten Daten noch fehlen. Nur freie " +
    "Dex-Nummern. Bringt ein Update die Dex-Nummer offiziell mit, ersetzt der " +
    "offizielle Eintrag das eigene Pok\u00e9mon.";

  // Anzeige der Kategorien; Werte wie in pokemon.csv (PokemonVerwaltung)
  public IReadOnlyList<string> KategorieAuswahl { get; } =
    ["keine", "Legend\u00e4r", "Mysteri\u00f6s", "Ultrabestie", "Paradox"];

  [ObservableProperty] [NotifyPropertyChangedFor(nameof(RegionText))]
  private string _dexText = "";

  [ObservableProperty] private string _name = "";

  [ObservableProperty] private int _kategorieIndex;

  [ObservableProperty] private bool _inGoVerfuegbar = true;

  // Nur beim Anlegen: Shiny der Grundform
  [ObservableProperty] private bool _shinyVerfuegbar;

  [ObservableProperty] [NotifyPropertyChangedFor(nameof(HatMeldung))]
  private string _meldung = "";

  public bool HatMeldung => Meldung != "";

  [ObservableProperty] private bool _loeschRueckfrageSichtbar;

  // Region, die sich aus der Dex-Nummer ergibt (regionen.csv)
  public string RegionText => DexLesen() is { } dex
    ? "Region: " + _bestand.Katalog.RegionZuDex(dex)
    : "";

  [RelayCommand]
  private void Speichern()
  {
    if (DexLesen() is not { } dex)
    {
      Meldung = "Bitte eine Dex-Nummer als Zahl eingeben.";
      return;
    }

    var kategorie = PokemonVerwaltung.Kategorien[
      Math.Clamp(KategorieIndex, 0, PokemonVerwaltung.Kategorien.Count - 1)];
    string? fehler;
    if (_pokemon == null)
    {
      (_, fehler) = PokemonVerwaltung.Anlegen(
        _bestand.EigenePokemon, _bestand.EigeneFormen, _bestand.Katalog,
        dex, Name, kategorie, InGoVerfuegbar, ShinyVerfuegbar);
    }
    else
    {
      fehler = PokemonVerwaltung.Aendern(
        _bestand.Katalog, _pokemon, dex, Name, kategorie, InGoVerfuegbar);
    }

    if (fehler != null)
    {
      Meldung = fehler;
      return;
    }

    Abschliessen(IstNeu ? "Pok\u00e9mon angelegt" : "Gespeichert");
  }

  [RelayCommand]
  private void Loeschen()
  {
    if (_pokemon == null)
    {
      return;
    }

    var verwendung = PokemonVerwaltung.Verwendung(
      _pokemon, _bestand.Habe, _bestand.Suche, _bestand.Ueber);
    if (verwendung.Count > 0)
    {
      Meldung = "Das Pok\u00e9mon wird noch verwendet in: " + string.Join(", ", verwendung) +
        ". Erst dort entfernen oder \u00e4ndern.";
      return;
    }

    LoeschRueckfrageSichtbar = true;
  }

  [RelayCommand]
  private void LoeschenJa()
  {
    LoeschRueckfrageSichtbar = false;
    if (_pokemon == null)
    {
      return;
    }

    var fehler = PokemonVerwaltung.Loeschen(
      _bestand.EigenePokemon, _bestand.EigeneFormen, _pokemon,
      _bestand.Habe, _bestand.Suche, _bestand.Ueber);
    if (fehler != null)
    {
      Meldung = fehler;
      return;
    }

    Abschliessen("Pok\u00e9mon gel\u00f6scht");
  }

  [RelayCommand]
  private void LoeschenNein()
  {
    LoeschRueckfrageSichtbar = false;
  }

  // Beide Dateien schreiben, Katalog neu aufbauen, Aufrufer benachrichtigen
  private void Abschliessen(string rueckmeldung)
  {
    var fehler = _bestand.EigenePokemonSpeichern() ?? _bestand.EigeneFormenSpeichern();
    _bestand.KatalogAufbauen();
    if (fehler != null)
    {
      Meldung = fehler;
      return;
    }

    _fertig(rueckmeldung);
  }

  private int? DexLesen()
  {
    return int.TryParse(
      DexText.Trim().TrimStart('#'),
      NumberStyles.None,
      CultureInfo.InvariantCulture,
      out var dex)
      ? dex
      : null;
  }

  private static int IndexVon(string kategorie)
  {
    for (var i = 0; i < PokemonVerwaltung.Kategorien.Count; i++)
    {
      if (PokemonVerwaltung.Kategorien[i] == kategorie)
      {
        return i;
      }
    }

    return 0;
  }
}
