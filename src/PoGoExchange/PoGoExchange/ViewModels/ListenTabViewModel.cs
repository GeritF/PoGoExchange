using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PoGoExchange.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace PoGoExchange.ViewModels;

// Ueberschrift einer Regionsgruppe in der Liste
public sealed record RegionKopf(string Region);

// Eine Registerkarte mit Suchfeld, Regionsauswahl und gruppierter Liste.
// aufbauen(filter, region, mitErledigten) liefert die anzuzeigenden Gruppen;
// region ist null bei "Alle Regionen". regionen: waehlbare Regionen.
// neu: optional, oeffnet "Neuer Eintrag"; oeffnen: optional, oeffnet eine angetippte Zeile.
// erhalten: optional, Button "erhalten" an jeder Zeile (nur "Suche ich"; nicht
// bei fehlerhaften Zeilen).
public sealed partial class ListenTabViewModel : ViewModelBase
{
  private readonly Func<string, string?, bool, List<AnzeigeGruppe>> _aufbauen;
  private readonly Action? _neu;
  private readonly Action<AnzeigeZeile>? _oeffnen;
  private readonly Action? _mehrere;
  private readonly Action<AnzeigeZeile>? _erhalten;

  public ListenTabViewModel(
    bool hatErledigtUmschalter,
    Func<string, string?, bool, List<AnzeigeGruppe>> aufbauen,
    Action? neu = null,
    Action<AnzeigeZeile>? oeffnen = null,
    Action? mehrere = null,
    IReadOnlyList<string>? regionen = null,
    Action<AnzeigeZeile>? erhalten = null)
  {
    HatErledigtUmschalter = hatErledigtUmschalter;
    _aufbauen = aufbauen;
    _neu = neu;
    _oeffnen = oeffnen;
    _mehrere = mehrere;
    _erhalten = erhalten;
    RegionFilter = new RegionFilterViewModel(regionen ?? []);
    RegionFilter.Geaendert += Aktualisieren;
    Aktualisieren();
  }

  public bool HatErledigtUmschalter { get; }

  public bool HatNeu => _neu != null;
  public bool HatMehrere => _mehrere != null;
  public bool HatErhalten => _erhalten != null;

  public RegionFilterViewModel RegionFilter { get; }

  // Ueberschriften (RegionKopf) und Zeilen (AnzeigeZeile) gemischt
  public ObservableCollection<object> Zeilen { get; } = [];

  public bool IstLeer => Zeilen.Count == 0;

  [ObservableProperty] private string _suchtext = "";

  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(ErledigtStatus))]
  [NotifyPropertyChangedFor(nameof(ErledigtButtonText))]
  private bool _erledigteAnzeigen;

  [ObservableProperty] private bool _rueckfrageSichtbar;

  // Rueckmeldung nach einer Aktion, z.B. "1 von 3 bereits erledigt"
  [ObservableProperty] [NotifyPropertyChangedFor(nameof(HatRueckmeldung))]
  private string _rueckmeldung = "";

  public bool HatRueckmeldung => Rueckmeldung != "";

  // Angetippte Zeile; wird nach dem Oeffnen zurueckgesetzt,
  // damit dieselbe Zeile erneut angetippt werden kann
  [ObservableProperty] private object? _ausgewaehlt;

  public string ErledigtStatus => ErledigteAnzeigen
    ? "Erledigte werden angezeigt"
    : "Erledigte werden nicht angezeigt";

  public string ErledigtButtonText => ErledigteAnzeigen
    ? "Erledigte ausblenden"
    : "Erledigte anzeigen";

  partial void OnSuchtextChanged(string value)
  {
    Aktualisieren();
  }

  partial void OnAusgewaehltChanged(object? value)
  {
    if (value == null)
    {
      return;
    }

    Ausgewaehlt = null;
    if (value is AnzeigeZeile { Eintrag: not null } zeile && _oeffnen != null)
    {
      _oeffnen(zeile);
    }
  }

  [RelayCommand]
  private void Neu()
  {
    _neu?.Invoke();
  }

  [RelayCommand]
  private void Mehrere()
  {
    _mehrere?.Invoke();
  }

  // Einblenden nur nach Rueckfrage, Ausblenden sofort
  [RelayCommand]
  private void ErledigtUmschalten()
  {
    if (ErledigteAnzeigen)
    {
      ErledigteAnzeigen = false;
      Aktualisieren();
      return;
    }

    RueckfrageSichtbar = true;
  }

  [RelayCommand]
  private void RueckfrageJa()
  {
    RueckfrageSichtbar = false;
    ErledigteAnzeigen = true;
    Aktualisieren();
  }

  [RelayCommand]
  private void RueckfrageNein()
  {
    RueckfrageSichtbar = false;
  }

  public void Aktualisieren()
  {
    Zeilen.Clear();
    foreach (var gruppe in _aufbauen(Suchtext, RegionFilter.Region, ErledigteAnzeigen))
    {
      Zeilen.Add(new RegionKopf(gruppe.Region));
      foreach (var zeile in gruppe.Zeilen)
      {
        Zeilen.Add(zeile);
      }
    }

    OnPropertyChanged(nameof(IstLeer));
  }

  // Button "erhalten" an einer Zeile; fehlerhafte Zeilen zeigen ihn nicht
  [RelayCommand]
  private void Erhalten(AnzeigeZeile? zeile)
  {
    if (zeile == null || zeile.Fehlerhaft)
    {
      return;
    }

    _erhalten?.Invoke(zeile);
  }
}
