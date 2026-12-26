using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PoGoExchange.Models;
using PoGoExchange.Services;
using System;
using System.Linq;

namespace PoGoExchange.ViewModels;

// Seite "Zeile bearbeiten" fuer eine Zeile in "Suche ich".
// geaendert(rueckmeldung) wird nach jeder gespeicherten Aenderung aufgerufen.
public sealed partial class SuchZeileViewModel : SeiteViewModel
{
  private readonly Navigation _navigation;
  private readonly Datenbestand _bestand;
  private readonly Action<string> _geaendert;
  private SucheEintrag _eintrag;

  public SuchZeileViewModel(
    Navigation navigation,
    Datenbestand bestand,
    SucheEintrag eintrag,
    Action<string> geaendert,
    string meldung = "")
  {
    _navigation = navigation;
    _bestand = bestand;
    _eintrag = eintrag;
    _geaendert = geaendert;
    Meldung = meldung;
    Anforderungen.Uebernehmen(eintrag);
    Anzahl = eintrag.Anzahl;
    Karte = KarteBilden();
  }

  public override string Titel => "Zeile bearbeiten";

  public AnforderungenViewModel Anforderungen { get; } = new();

  // Karte oben auf der Seite, wie in der Liste
  [ObservableProperty] private AnzeigeZeile _karte;

  [ObservableProperty] private decimal? _anzahl;

  [ObservableProperty] [NotifyPropertyChangedFor(nameof(HatMeldung))]
  private string _meldung = "";

  public bool HatMeldung => Meldung != "";

  [ObservableProperty] private string _konfliktText = "";

  [ObservableProperty] private bool _konfliktSichtbar;

  [ObservableProperty] private bool _loeschHinweisSichtbar;

  [ObservableProperty] private bool _loeschRueckfrageSichtbar;

  [RelayCommand]
  private void AnforderungenUebernehmen()
  {
    KonfliktSichtbar = false;
    if (Anforderungen.HatFehler)
    {
      Meldung = Anforderungen.Fehler;
      return;
    }

    var zeile = AktuelleZeile();
    if (zeile == null)
    {
      Meldung = "Die Zeile ist nicht mehr vorhanden.";
      return;
    }

    var konflikt = SuchBearbeitung.Konflikt(
      _bestand.Suche, _bestand.Habe, zeile, Anforderungen.Vorlage());
    if (konflikt != null)
    {
      var passend = _bestand.Habe.Count(h => Anforderung.Erfuellt(h, konflikt.Muster));
      var ziel = zeile.Ziel + konflikt.Ziel;
      KonfliktText =
        $"Diese Zeile: {zeile.Erledigt}/{zeile.Ziel}, " +
        $"gefundene Zeile: {konflikt.Erledigt}/{konflikt.Ziel}, " +
        $"zusammen: {Math.Min(passend, ziel)}/{ziel}. Zusammenf\u00fchren?";
      KonfliktSichtbar = true;
      return;
    }

    Aendern(zeile);
  }

  [RelayCommand]
  private void KonfliktJa()
  {
    KonfliktSichtbar = false;
    var zeile = AktuelleZeile();
    if (zeile != null)
    {
      Aendern(zeile);
    }
  }

  [RelayCommand]
  private void KonfliktNein()
  {
    KonfliktSichtbar = false;
  }

  // Ueberschreibt die Anzahl ohne Rueckfrage; 0 entfernt die Zeile erst nach Rueckfrage
  [RelayCommand]
  private void AnzahlUebernehmen()
  {
    LoeschRueckfrageSichtbar = false;
    var anzahl = (int)(Anzahl ?? -1);
    if (anzahl < 0)
    {
      Meldung = "Die Anzahl darf nicht negativ sein.";
      return;
    }

    if (anzahl == 0)
    {
      LoeschRueckfrageSichtbar = true;
      return;
    }

    var zeile = AktuelleZeile();
    if (zeile == null)
    {
      Meldung = "Die Zeile ist nicht mehr vorhanden.";
      return;
    }

    SuchBearbeitung.AnzahlSetzen(_bestand.Suche, zeile, anzahl);
    if (Speichern("Gespeichert"))
    {
      Karte = KarteBilden();
      Meldung = "Gespeichert";
    }
  }

  // Rueckfrage bei Anzahl 0 mit "Ja" bestaetigt: Zeile entfernen, zurueck zur Liste
  [RelayCommand]
  private void LoeschenJa()
  {
    LoeschRueckfrageSichtbar = false;
    var zeile = AktuelleZeile();
    if (zeile == null)
    {
      Meldung = "Die Zeile ist nicht mehr vorhanden.";
      return;
    }

    SuchBearbeitung.AnzahlSetzen(_bestand.Suche, zeile, 0);
    if (Speichern("Zeile gel\u00f6scht"))
    {
      _navigation.Zurueck();
    }
  }

  // Rueckfrage abgelehnt: Anzahl im Eingabefeld auf den gespeicherten Wert zuruecksetzen
  [RelayCommand]
  private void LoeschenNein()
  {
    LoeschRueckfrageSichtbar = false;
    var zeile = AktuelleZeile();
    if (zeile != null)
    {
      Anzahl = zeile.Ziel;
    }
  }

  [RelayCommand]
  private void Loeschen()
  {
    LoeschHinweisSichtbar = true;
  }

  // Oeffnet "Erhalten", vorbelegt mit den Anforderungen der Zeile
  [RelayCommand]
  private void Erhalten()
  {
    _navigation.Oeffnen(
      HabeNeuViewModel.FuerErhalten(_bestand, _eintrag, ErhaltenGespeichert, _navigation));
  }

  private void ErhaltenGespeichert(HabeAnlegeErgebnis ergebnis)
  {
    _navigation.Zurueck();
    _geaendert("Erhalten");
    Karte = KarteBilden();
    Meldung = Karte.HatZiel ? $"Erhalten. Fortschritt: {Karte.Fortschritt}" : "Erhalten.";
  }

  private void Aendern(SuchZeile zeile)
  {
    _eintrag = SuchBearbeitung.AnforderungenAendern(
      _bestand.Suche, zeile, Anforderungen.Vorlage());
    if (!Speichern("Gespeichert"))
    {
      return;
    }

    Anforderungen.Uebernehmen(_eintrag);
    Anzahl = _eintrag.Anzahl;
    Karte = KarteBilden();
    Meldung = "Gespeichert";
  }

  // Liefert false, wenn das Speichern fehlgeschlagen ist (Meldung ist dann gesetzt)
  private bool Speichern(string rueckmeldung)
  {
    var fehler = _bestand.SucheSpeichern();
    _geaendert(fehler ?? rueckmeldung);
    if (fehler != null)
    {
      Meldung = fehler;
      return false;
    }

    return true;
  }

  private SuchZeile? AktuelleZeile()
  {
    var schluessel = SuchZeilen.Schluessel(_eintrag);
    return SuchZeilen.Bilden(_bestand.Suche, _bestand.Habe)
      .FirstOrDefault(z => SuchZeilen.Schluessel(z.Muster) == schluessel);
  }

  // Ist die Zeile nicht mehr vorhanden, bleibt die Karte ohne Fortschritt
  private AnzeigeZeile KarteBilden()
  {
    var zeile = AktuelleZeile() ?? new SuchZeile { Muster = _eintrag, Erledigt = 0, Ziel = 0 };
    return ListenAnzeige.Zeile(_bestand.Katalog, zeile);
  }
}
