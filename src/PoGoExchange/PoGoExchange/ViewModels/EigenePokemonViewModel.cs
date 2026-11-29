using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PoGoExchange.Models;
using PoGoExchange.Services;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace PoGoExchange.ViewModels;

// Ein eigenes Pokemon in der Liste; Antippen oeffnet es
public sealed partial class EigenesPokemonEintrag : ViewModelBase
{
  private readonly Action<Pokemon> _oeffnen;

  public EigenesPokemonEintrag(Pokemon pokemon, Action<Pokemon> oeffnen)
  {
    Pokemon = pokemon;
    _oeffnen = oeffnen;
  }

  public Pokemon Pokemon { get; }

  public string Text => $"#{Pokemon.DexNr} {Pokemon.Name}";

  [RelayCommand]
  private void Oeffnen()
  {
    _oeffnen(Pokemon);
  }
}

// Seite "Eigene Pokemon" (aus der Verwaltung)
public sealed partial class EigenePokemonViewModel : SeiteViewModel
{
  private readonly Navigation _navigation;
  private readonly Datenbestand _bestand;

  public EigenePokemonViewModel(Navigation navigation, Datenbestand bestand)
  {
    _navigation = navigation;
    _bestand = bestand;
    Aktualisieren();
  }

  public override string Titel => "Eigene Pok\u00e9mon";

  public ObservableCollection<EigenesPokemonEintrag> Liste { get; } = [];

  [ObservableProperty] private bool _keineVorhanden;

  [ObservableProperty] [NotifyPropertyChangedFor(nameof(HatRueckmeldung))]
  private string _rueckmeldung = "";

  public bool HatRueckmeldung => Rueckmeldung != "";

  [RelayCommand]
  private void Neu()
  {
    _navigation.Oeffnen(new EigenesPokemonViewModel(_bestand, Geaendert));
  }

  private void Oeffnen(Pokemon pokemon)
  {
    _navigation.Oeffnen(new EigenesPokemonViewModel(_bestand, Geaendert, pokemon));
  }

  // Nach Anlegen, Aendern oder Loeschen: zurueck zur Liste
  private void Geaendert(string rueckmeldung)
  {
    _navigation.Zurueck();
    Aktualisieren();
    Rueckmeldung = rueckmeldung;
  }

  private void Aktualisieren()
  {
    Liste.Clear();
    foreach (var pokemon in _bestand.EigenePokemon.OrderBy(p => p.DexNr))
    {
      Liste.Add(new EigenesPokemonEintrag(pokemon, Oeffnen));
    }

    KeineVorhanden = Liste.Count == 0;
  }
}
