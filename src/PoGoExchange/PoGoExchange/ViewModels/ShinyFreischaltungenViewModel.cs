using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PoGoExchange.Models;
using PoGoExchange.Services;
using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;

namespace PoGoExchange.ViewModels;

// Eine offizielle Form ohne Shiny in den Nutzdaten, mit Button
// "freischalten" bzw. "zuruecknehmen"
public sealed partial class ShinyFreischaltungZeile : ViewModelBase
{
  private readonly Action<ShinyFreischaltungZeile> _umschalten;

  public ShinyFreischaltungZeile(
    Guid formGuid,
    string text,
    DateTime? freigeschaltetAm,
    Action<ShinyFreischaltungZeile> umschalten)
  {
    FormGuid = formGuid;
    Text = text;
    FreigeschaltetAm = freigeschaltetAm;
    _umschalten = umschalten;
  }

  public Guid FormGuid { get; }
  public string Text { get; }
  public DateTime? FreigeschaltetAm { get; }
  public bool Freigeschaltet => FreigeschaltetAm != null;
  public string ButtonText => Freigeschaltet ? "zur\u00fccknehmen" : "freischalten";

  public string Status => FreigeschaltetAm is { } am
    ? "freigeschaltet am " +
      am.ToLocalTime().ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)
    : "";

  public bool HatStatus => Freigeschaltet;

  [RelayCommand]
  private void Umschalten()
  {
    _umschalten(this);
  }
}

// Seite "Shiny-Freischaltungen" (aus der Verwaltung): offizielle Formen,
// deren Shiny laut Nutzdaten (noch) nicht verfuegbar ist. Freischalten macht
// die Form ueberall "Shiny verfuegbar", bis ein Update es offiziell bringt.
public sealed partial class ShinyFreischaltungenViewModel : SeiteViewModel
{
  private readonly Datenbestand _bestand;
  private readonly Func<DateTime> _jetzt;

  public ShinyFreischaltungenViewModel(Datenbestand bestand, Func<DateTime>? jetzt = null)
  {
    _bestand = bestand;
    _jetzt = jetzt ?? (() => DateTime.UtcNow);
    RegionFilter = new RegionFilterViewModel(bestand.Katalog.RegionenInReihenfolge());
    RegionFilter.Geaendert += Aktualisieren;
    Aktualisieren();
  }

  public override string Titel => "Eigene Shiny-Freischaltungen";

  public string Erklaerung =>
    "Hier stehen Formen, deren Shiny es laut mitgelieferten Daten noch nicht " +
    "gibt. Erscheint ein Shiny im Spiel vor dem n\u00e4chsten Update, kannst du " +
    "es hier freischalten. Bringt ein Update das Shiny offiziell mit, entf\u00e4llt " +
    "die Freischaltung von selbst.";

  public ObservableCollection<ShinyFreischaltungZeile> Zeilen { get; } = [];

  public RegionFilterViewModel RegionFilter { get; }

  // Schreibgeschuetzt, wenn shiny_freischaltungen.csv fehlerhaft geladen wurde
  public bool Gesperrt => _bestand.IstGesperrt(Dateinamen.ShinyFreischaltungen);

  public string GesperrtHinweis =>
    $"{Dateinamen.ShinyFreischaltungen} enth\u00e4lt Fehler; Freischaltungen " +
    "k\u00f6nnen nicht ge\u00e4ndert werden.";

  [ObservableProperty] private string _suchtext = "";

  [ObservableProperty] [NotifyPropertyChangedFor(nameof(HatMeldung))]
  private string _meldung = "";

  public bool HatMeldung => Meldung != "";

  public bool IstLeer => Zeilen.Count == 0;

  partial void OnSuchtextChanged(string value)
  {
    Aktualisieren();
  }

  public void Aktualisieren()
  {
    var katalog = _bestand.Katalog;
    var freigeschaltet = _bestand.ShinyFreischaltungen.ToDictionary(f => f.FormGuid);
    var zeilen = _bestand.OffizielleFormen
      .Where(f => !f.ShinyVerfuegbar && f.ArchiviertAm == null)
      .Select(f => (Form: f, Pokemon: katalog.PokemonZuGuid(f.PokemonGuid)))
      .Where(x => x.Pokemon != null)
      .Where(x => ListenAnzeige.FilterPasst(Suchtext, x.Pokemon!))
      .Where(x => ListenAnzeige.RegionPasst(katalog, RegionFilter.Region, x.Pokemon!, x.Form))
      .OrderBy(x => x.Pokemon!.DexNr)
      .ThenBy(x => x.Form.Form, StringComparer.OrdinalIgnoreCase)
      .Select(x => new ShinyFreischaltungZeile(
        x.Form.Guid,
        $"#{x.Pokemon!.DexNr} {EintragText.Erzeugen(x.Pokemon!, x.Form, new HabeEintrag())}",
        freigeschaltet.TryGetValue(x.Form.Guid, out var f) ? f.FreigeschaltetAm : null,
        Umschalten));

    Zeilen.Clear();
    foreach (var zeile in zeilen)
    {
      Zeilen.Add(zeile);
    }

    OnPropertyChanged(nameof(IstLeer));
  }

  private void Umschalten(ShinyFreischaltungZeile zeile)
  {
    if (Gesperrt)
    {
      return;
    }

    var fehler = zeile.Freigeschaltet
      ? _bestand.ShinyFreischaltungZuruecknehmen(zeile.FormGuid)
      : _bestand.ShinyFreischalten(zeile.FormGuid, _jetzt());
    Meldung = fehler ?? (zeile.Freigeschaltet
      ? $"Freischaltung zur\u00fcckgenommen: {zeile.Text}"
      : $"Shiny freigeschaltet: {zeile.Text}");
    Aktualisieren();
  }
}
