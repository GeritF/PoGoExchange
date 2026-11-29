using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PoGoExchange.Models;
using PoGoExchange.Services;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace PoGoExchange.ViewModels;

// Seite "Neues Exemplar" bzw. "Erhalten": Merkmale und Anzahl oben,
// Auswahl der Form unten. Beim Erhalten sind die Merkmale aus der Suche
// vorbelegt und die Auswahl ist auf das Pokemon bzw. die Form beschraenkt.
public sealed partial class HabeNeuViewModel : SeiteViewModel
{
  // Mehr Eintraege machen die Seite auf dem Handy traege
  internal const int MaxZiele = 100;

  private readonly Datenbestand _bestand;
  private readonly Action<HabeAnlegeErgebnis> _gespeichert;
  private readonly Guid? _nurPokemon;
  private readonly Guid? _nurForm;
  private readonly string _titel;
  private readonly Navigation? _navigation;
  private bool _aktualisiertGerade;

  // Nur beim Erhalten: vor dem Speichern pruefen, ob das Exemplar eine offene
  // Zeile in "Suche ich" erfuellt; sonst Rueckfrage (siehe Speichern)
  private bool _gegenSucheIchPruefen;

  public HabeNeuViewModel(
    Datenbestand bestand,
    Action<HabeAnlegeErgebnis> gespeichert,
    HabeEintrag? vorlage = null,
    Guid? nurPokemon = null,
    Guid? nurForm = null,
    string titel = "Neues Exemplar",
    Navigation? navigation = null)
  {
    _navigation = navigation;
    _bestand = bestand;
    _gespeichert = gespeichert;
    _nurPokemon = nurPokemon;
    _nurForm = nurForm;
    _titel = titel;
    RegionFilter = new RegionFilterViewModel(bestand.Katalog.RegionenInReihenfolge());
    RegionFilter.Geaendert += ZieleAktualisieren;
    if (vorlage != null)
    {
      Merkmale.Uebernehmen(vorlage);
    }

    ZieleAktualisieren();

    // Ist die Form fest vorgegeben, ist sie gleich ausgewaehlt
    if (_nurForm != null && Ziele.Count == 1)
    {
      Auswahl = Ziele[0];
    }
  }

  // Seite "Erhalten" zu einer Zeile in "Suche ich": vorbelegt mit deren
  // Anforderungen; eine bestimmte Form ist fest gewaehlt, bei "Form beliebig"
  // stehen nur die Formen dieses Pokemon zur Auswahl. Gemeinsam genutzt von
  // der Zeilenseite, der Liste "Suche ich" und dem Abgleich-Ergebnis.
  // angebot (nur im Abgleich): die Zeile des Tauschpartners; sie ergaenzt die
  // Vorbelegung (HabeBearbeitung.VorlageAusSucheUndAngebot) und waehlt bei
  // "Form beliebig" seine Form vor.
  public static HabeNeuViewModel FuerErhalten(
    Datenbestand bestand,
    SucheEintrag suche,
    Action<HabeAnlegeErgebnis> gespeichert,
    Navigation navigation,
    ListenEintrag? angebot = null)
  {
    var vorlage = angebot == null
      ? HabeBearbeitung.VorlageAusSuche(suche)
      : HabeBearbeitung.VorlageAusSucheUndAngebot(suche, angebot);
    Guid? form = suche.FormBeliebig ? null : suche.FormGuid;
    var seite = new HabeNeuViewModel(
      bestand, gespeichert, vorlage, suche.PokemonGuid, form, "Erhalten", navigation)
    {
      _gegenSucheIchPruefen = true
    };

    if (suche.FormBeliebig && angebot is { FormBeliebig: false })
    {
      seite.Auswahl = seite.Ziele.FirstOrDefault(z => z.FormGuid == angebot.FormGuid);
    }

    return seite;
  }

  public override string Titel => _titel;

  // Das Suchfeld wird nur gebraucht, wenn alle Pokemon zur Auswahl stehen
  public bool SuchfeldSichtbar => _nurPokemon == null;

  // Link "Form fehlt?" nur, wenn die Form nicht fest vorgegeben ist
  public bool FormAnlegenSichtbar => _navigation != null && _nurForm == null;

  public ExemplarViewModel Merkmale { get; } = new();

  [ObservableProperty] private decimal? _anzahl = 1;

  [ObservableProperty] private string _suchtext = "";

  // Nur sichtbar, wenn auch das Suchfeld sichtbar ist
  public RegionFilterViewModel RegionFilter { get; }

  public ObservableCollection<FormZiel> Ziele { get; } = [];

  [ObservableProperty] [NotifyPropertyChangedFor(nameof(HatMehrHinweis))]
  private string _mehrHinweis = "";

  public bool HatMehrHinweis => MehrHinweis != "";

  // Auswahl in der Liste; Ziel haelt die Auswahl auch, wenn das Suchfeld sie ausblendet
  [ObservableProperty] private FormZiel? _auswahl;

  [ObservableProperty] [NotifyPropertyChangedFor(nameof(AuswahlText))]
  private FormZiel? _ziel;

  public string AuswahlText => Ziel == null
    ? "Noch kein Pok\u00e9mon ausgew\u00e4hlt"
    : "Ausgew\u00e4hlt: " + Ziel.Anzeige;

  [ObservableProperty] [NotifyPropertyChangedFor(nameof(HatMeldung))]
  private string _meldung = "";

  public bool HatMeldung => Meldung != "";

  // Rueckfrage beim Erhalten, wenn das Exemplar keine offene Suche erfuellt
  [ObservableProperty] private bool _rueckfrageSichtbar;

  [ObservableProperty] private string _rueckfrageText = "";

  partial void OnSuchtextChanged(string value)
  {
    ZieleAktualisieren();
  }

  partial void OnAuswahlChanged(FormZiel? value)
  {
    if (value != null && !_aktualisiertGerade)
    {
      Ziel = value;
    }
  }

  [RelayCommand]
  private void Speichern()
  {
    if (Ziel == null)
    {
      Meldung = "Bitte ein Pok\u00e9mon ausw\u00e4hlen.";
      return;
    }

    if (Merkmale.HatFehler)
    {
      Meldung = Merkmale.Fehler;
      return;
    }

    var anzahl = (int)(Anzahl ?? 0);
    if (anzahl < 1)
    {
      Meldung = "Die Anzahl muss mindestens 1 sein.";
      return;
    }

    if (_gegenSucheIchPruefen && !ErfuelltOffeneSuche(Ziel))
    {
      RueckfrageSichtbar = true;
      return;
    }

    SpeichernOhnePruefung(Ziel, anzahl);
  }

  // Rueckfrage: trotzdem speichern
  [RelayCommand]
  private void TrotzdemSpeichern()
  {
    if (Ziel != null)
    {
      SpeichernOhnePruefung(Ziel, Math.Max(1, (int)(Anzahl ?? 1)));
    }
  }

  // Rueckfrage: nicht speichern, Angaben aendern
  [RelayCommand]
  private void NichtSpeichern()
  {
    RueckfrageSichtbar = false;
  }

  partial void OnZielChanged(FormZiel? value)
  {
    RueckfrageSichtbar = false;
  }

  // Erfuellt das Exemplar (Merkmale + Ziel) eine noch offene Zeile in "Suche
  // ich"? Sonst den Text der Rueckfrage setzen und false liefern.
  private bool ErfuelltOffeneSuche(FormZiel ziel)
  {
    var exemplar = Merkmale.Vorlage();
    exemplar.PokemonGuid = ziel.PokemonGuid;
    exemplar.FormGuid = ziel.FormGuid;
    if (SuchBearbeitung.OffeneZeilenFuer(_bestand.Suche, _bestand.Habe, exemplar).Count > 0)
    {
      return true;
    }

    var offen = SuchBearbeitung
      .OffeneZeilenZuPokemon(_bestand.Suche, _bestand.Habe, ziel.PokemonGuid)
      .Select(z =>
      {
        var (pokemon, form) = Tauschliste.Aufloesen(_bestand.Katalog, z.Muster);
        return EintragText.Erzeugen(pokemon, form, z.Muster) + ListenAnzeige.SuchZusatz(z);
      })
      .ToList();
    RueckfrageText =
      "Dieses Exemplar erf\u00fcllt keine offene Zeile in \"Suche ich\"" +
      (offen.Count > 0 ? " (offen: " + string.Join("; ", offen) + ")" : "") +
      ". Trotzdem speichern?";
    return false;
  }

  private void SpeichernOhnePruefung(FormZiel ziel, int anzahl)
  {
    RueckfrageSichtbar = false;
    var ergebnis = HabeBearbeitung.Anlegen(_bestand.Habe, Merkmale.Vorlage(), ziel, anzahl);
    var fehler = _bestand.HabeSpeichern();
    if (fehler != null)
    {
      Meldung = fehler;
      return;
    }

    _gespeichert(ergebnis);
  }

  [RelayCommand]
  private void FormAnlegen()
  {
    _navigation?.Oeffnen(
      new EigeneFormViewModel(_navigation, _bestand, FormAngelegt, null, _nurPokemon));
  }

  // Zurueck von "Neue eigene Form": Liste neu aufbauen und die neue Form waehlen
  private void FormAngelegt(PokemonForm? form, string rueckmeldung)
  {
    _navigation?.Zurueck();
    if (form == null)
    {
      return;
    }

    // Die neue Form soll sichtbar sein, auch wenn sie nicht zur Region passt
    RegionFilter.RegionIndex = 0;
    var pokemon = _bestand.Katalog.PokemonZuGuid(form.PokemonGuid);
    if (_nurPokemon == null && pokemon != null)
    {
      Suchtext = pokemon.DexNr.ToString();
    }

    ZieleAktualisieren();
    var ziel = Ziele.FirstOrDefault(z => z.FormGuid == form.Guid);
    if (ziel != null)
    {
      Auswahl = ziel;
    }
  }

  private void ZieleAktualisieren()
  {
    _aktualisiertGerade = true;
    try
    {
      var ziele = HabeBearbeitung.Ziele(
        _bestand.Katalog, Suchtext, _nurPokemon, _nurForm, RegionFilter.Region);
      Ziele.Clear();
      foreach (var ziel in ziele.Take(MaxZiele))
      {
        Ziele.Add(ziel);
      }

      MehrHinweis = ziele.Count > MaxZiele
        ? $"Es werden h\u00f6chstens {MaxZiele} Eintr\u00e4ge angezeigt. Bitte das Suchfeld nutzen."
        : "";

      // Gleiche Werte gelten als gleiches Ziel (record)
      Auswahl = Ziel != null && Ziele.Contains(Ziel) ? Ziele.First(z => z == Ziel) : null;
    }
    finally
    {
      _aktualisiertGerade = false;
    }
  }
}
