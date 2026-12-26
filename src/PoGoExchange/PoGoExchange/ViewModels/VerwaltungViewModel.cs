using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PoGoExchange.Services;
using System;
using System.Collections.Generic;

namespace PoGoExchange.ViewModels;

public sealed partial class VerwaltungViewModel : SeiteViewModel
{
  private readonly Datenbestand? _bestand;
  private readonly string _ordner;
  private readonly Navigation? _navigation;
  private readonly Func<Datenbestand?>? _neuLaden;
  private Darstellung _darstellung;

  public VerwaltungViewModel(
    Datenbestand? bestand,
    string ordner,
    Navigation? navigation = null,
    Func<Datenbestand?>? neuLaden = null)
  {
    _bestand = bestand;
    _ordner = ordner;
    _navigation = navigation;
    _neuLaden = neuLaden;
    _darstellung = DarstellungsWahl.Laden(ordner);
  }

  // Sicherungen gibt es nur mit geladenen Daten
  public bool HatSicherungen => _bestand != null && _navigation != null && _neuLaden != null;

  [RelayCommand]
  private void SicherungenOeffnen()
  {
    if (HatSicherungen)
    {
      _navigation!.Oeffnen(new SicherungenViewModel(_bestand!, _neuLaden!));
    }
  }

  public bool HatEigeneFormen => _bestand != null && _navigation != null;

  [RelayCommand]
  private void EigeneFormenOeffnen()
  {
    if (HatEigeneFormen)
    {
      _navigation!.Oeffnen(new EigeneFormenViewModel(_navigation, _bestand!));
    }
  }

  public bool HatTauschlistenTexte => _bestand != null && _navigation != null;
  public bool HatShinyFreischaltungen => _bestand != null && _navigation != null;
  public bool HatEigenePokemon => _bestand != null && _navigation != null;

  [RelayCommand]
  private void EigenePokemonOeffnen()
  {
    if (HatEigenePokemon)
    {
      _navigation!.Oeffnen(new EigenePokemonViewModel(_navigation, _bestand!));
    }
  }

  [RelayCommand]
  private void ShinyFreischaltungenOeffnen()
  {
    if (HatShinyFreischaltungen)
    {
      _navigation!.Oeffnen(new ShinyFreischaltungenViewModel(_bestand!));
    }
  }

  [RelayCommand]
  private void TauschlistenTexteOeffnen()
  {
    if (HatTauschlistenTexte)
    {
      _navigation!.Oeffnen(new TauschlistenTexteViewModel(_bestand!));
    }
  }

  // Reihenfolge wie im Enum Darstellung
  public IReadOnlyList<string> DarstellungAuswahl { get; } = ["Wie das System", "Hell", "Dunkel"];

  // Wirkt sofort und wird gleich gespeichert. -1 meldet die Auswahl kurzzeitig
  // beim Auf- und Abbau der Seite.
  public int DarstellungIndex
  {
    get => (int)_darstellung;
    set
    {
      if (value < 0 || value == (int)_darstellung)
      {
        return;
      }

      _darstellung = (Darstellung)value;
      AppActions.DarstellungAnwenden?.Invoke(_darstellung);
      DarstellungFehler = DarstellungsWahl.Speichern(_ordner, _darstellung)
        ? ""
        : "Die Darstellung konnte nicht gespeichert werden und gilt nur bis zum Beenden.";
      OnPropertyChanged();
    }
  }

  [ObservableProperty] [NotifyPropertyChangedFor(nameof(HatDarstellungFehler))]
  private string _darstellungFehler = "";

  public bool HatDarstellungFehler => DarstellungFehler != "";

  public override string Titel => "Verwaltung";
}
