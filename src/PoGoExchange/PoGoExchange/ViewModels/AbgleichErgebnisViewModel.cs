using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PoGoExchange.Models;
using PoGoExchange.Services;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PoGoExchange.ViewModels;

// Ein Treffer fuer die Anzeige: seine Originalzeile, mein Eintrag und
// gegebenenfalls Hinweise ("pruefen: ...", "1:1 gewuenscht").
// erhalten: optional, Button "erhalten" (nur wenn ich etwas bekomme)
public sealed partial class TrefferAnzeige : ViewModelBase
{
  private readonly Action<TrefferAnzeige>? _erhalten;

  public TrefferAnzeige(
    AbgleichTreffer treffer,
    string er,
    string ich,
    string zusatz,
    bool istPruefen,
    Action<TrefferAnzeige>? erhalten = null)
  {
    Treffer = treffer;
    Er = er;
    Ich = ich;
    Zusatz = zusatz;
    IstPruefen = istPruefen;
    _erhalten = erhalten;
  }

  public AbgleichTreffer Treffer { get; }
  public string Er { get; }
  public string Zusatz { get; }
  public bool IstPruefen { get; }
  public bool HatZusatz => Zusatz != "";
  public bool KannErhalten => _erhalten != null;

  // Mein Eintrag; nach "erhalten" mit neuem Zaehler
  [ObservableProperty] private string _ich = "";

  [RelayCommand]
  private void Erhalten()
  {
    _erhalten?.Invoke(this);
  }
}

public sealed record TrefferAbschnitt(string Titel, IReadOnlyList<TrefferAnzeige> Treffer);

// Ergebnisseite des Abgleichs mit einer fremden Tauschliste.
// Leere Abschnitte werden nicht angezeigt. Mit navigation gibt es in "1:1
// passt exakt" und "Er hat, was ich suche" den Button "erhalten" (nur wenn
// "Habe ich" bearbeitet werden kann). Das Ergebnis wird danach nicht neu
// berechnet; nur der Zaehler meines Eintrags aendert sich.
public sealed partial class AbgleichErgebnisViewModel : SeiteViewModel
{
  private readonly Datenbestand _bestand;
  private readonly Navigation? _navigation;
  private List<SuchZeile> _suchZeilen;

  public AbgleichErgebnisViewModel(
    Datenbestand bestand,
    AbgleichErgebnis ergebnis,
    Navigation? navigation = null)
  {
    _bestand = bestand;
    _navigation = navigation;
    _suchZeilen = SuchZeilen.Bilden(bestand.Suche, bestand.Habe);
    var kannErhalten = navigation != null && !bestand.IstGesperrt(Dateinamen.Habe);

    var abschnitte = new List<TrefferAbschnitt>();
    Hinzufuegen(abschnitte, "1:1 passt exakt", ergebnis.EinsZuEins, kannErhalten);
    Hinzufuegen(abschnitte, "Er hat, was ich suche", ergebnis.ErHat, kannErhalten);
    Hinzufuegen(abschnitte, "Er sucht, was ich \u00fcbrig habe", ergebnis.ErSucht, false);
    Abschnitte = abschnitte;

    Fehler =
    [
      .. ergebnis.Fehler
        .Select(f => $"Zeile {f.ZeilenNummer}: {f.Zeile.Trim()} ({f.Grund})")
    ];

    Hinweise =
    [
      .. ergebnis.Hinweise
        .Select(h => $"Zeile {h.ZeilenNummer}: {h.Zeile.Trim()} ({h.Text})")
    ];
  }

  public override string Titel => "Abgleich";

  public IReadOnlyList<TrefferAbschnitt> Abschnitte { get; }

  public bool KeineTreffer => Abschnitte.Count == 0;

  public IReadOnlyList<string> Fehler { get; }

  public bool HatFehler => Fehler.Count > 0;

  public string FehlerTitel => $"Nicht erkannte Zeilen ({Fehler.Count})";

  // Uebernommene Zeilen mit Auffaelligkeit, z.B. falsche Dex-Nummer
  public IReadOnlyList<string> Hinweise { get; }

  public bool HatHinweise => Hinweise.Count > 0;

  public string HinweiseTitel => $"Hinweise zu erkannten Zeilen ({Hinweise.Count})";

  // Rueckmeldung nach "erhalten", z.B. "Erhalten: #4 Glumanda. Fortschritt: 1/2"
  [ObservableProperty] [NotifyPropertyChangedFor(nameof(HatRueckmeldung))]
  private string _rueckmeldung = "";

  public bool HatRueckmeldung => Rueckmeldung != "";

  private void Hinzufuegen(
    List<TrefferAbschnitt> abschnitte,
    string titel,
    IReadOnlyList<AbgleichTreffer> treffer,
    bool mitErhalten)
  {
    if (treffer.Count == 0)
    {
      return;
    }

    var anzeigen = treffer.Select(t => Anzeige(t, mitErhalten)).ToList();
    abschnitte.Add(new TrefferAbschnitt($"{titel} ({treffer.Count})", anzeigen));
  }

  // Button "erhalten": Seite "Erhalten", vorbelegt aus meiner Suche und
  // ergaenzt um seine Angaben; danach zurueck auf diese Seite
  private void Erhalten(TrefferAnzeige anzeige)
  {
    if (_navigation == null || anzeige.Treffer.Eigen is not SucheEintrag suche)
    {
      return;
    }

    _navigation.Oeffnen(HabeNeuViewModel.FuerErhalten(
      _bestand,
      suche,
      _ => ErhaltenGespeichert(anzeige, suche),
      _navigation,
      anzeige.Treffer.Fremd));
  }

  private void ErhaltenGespeichert(TrefferAnzeige anzeige, SucheEintrag suche)
  {
    _navigation!.Zurueck();
    _suchZeilen = SuchZeilen.Bilden(_bestand.Suche, _bestand.Habe);
    anzeige.Ich = EigenText(suche);

    var (pokemon, form) = Tauschliste.Aufloesen(_bestand.Katalog, suche);
    var schluessel = SuchZeilen.Schluessel(suche);
    var zeile = _suchZeilen.FirstOrDefault(z => SuchZeilen.Schluessel(z.Muster) == schluessel);
    var fortschritt = zeile == null ? "" : $". Fortschritt: {zeile.Erledigt}/{zeile.Ziel}";
    Rueckmeldung =
      $"Erhalten: #{pokemon.DexNr} {EintragText.Erzeugen(pokemon, form, suche)}{fortschritt}";
  }

  private TrefferAnzeige Anzeige(AbgleichTreffer treffer, bool mitErhalten)
  {
    var teile = new List<string>();
    var pruefen = treffer.Passung == Passung.Pruefen;
    if (pruefen)
    {
      teile.Add("pr\u00fcfen: " + string.Join(", ", treffer.Hinweise));
    }

    if (treffer.EinsZuEinsGewuenscht)
    {
      teile.Add("1:1 gew\u00fcnscht");
    }

    return new TrefferAnzeige(
      treffer,
      treffer.Fremd.Zeile.Trim(),
      EigenText(treffer.Eigen),
      string.Join(" \u00b7 ", teile),
      pruefen,
      mitErhalten && treffer.Eigen is SucheEintrag ? Erhalten : null);
  }

  // Mein Eintrag in der gewohnten Darstellung; bei "Suche ich" mit
  // Bedingungen und Zaehler wie in der Liste
  private string EigenText(ListenEintrag eigen)
  {
    var (pokemon, form) = Tauschliste.Aufloesen(_bestand.Katalog, eigen);
    var text = $"#{pokemon.DexNr} {EintragText.Erzeugen(pokemon, form, eigen)}";
    if (eigen is SucheEintrag suche)
    {
      var schluessel = SuchZeilen.Schluessel(suche);
      var zeile = _suchZeilen.FirstOrDefault(z => SuchZeilen.Schluessel(z.Muster) == schluessel);
      if (zeile != null)
      {
        text += ListenAnzeige.SuchZusatz(zeile);
      }
    }

    return text;
  }
}
