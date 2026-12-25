using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PoGoExchange.Diagnose;
using PoGoExchange.Services;
using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoGoExchange.ViewModels;

public sealed partial class VerwaltungViewModel : SeiteViewModel
{
  private readonly Datenbestand? _bestand;
  private readonly string _ordner;
  private readonly Navigation? _navigation;
  private readonly Func<Datenbestand?>? _neuLaden;

  public VerwaltungViewModel(
    Datenbestand? bestand,
    string ordner,
    string ladefehler,
    Navigation? navigation = null,
    Func<Datenbestand?>? neuLaden = null)
  {
    _bestand = bestand;
    _ordner = ordner;
    _navigation = navigation;
    _neuLaden = neuLaden;
    Status = StatusText(bestand, ordner, ladefehler);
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

  public override string Titel => "Verwaltung";

  // Vorlaeufig: Datenordner, Anzahl der Eintraege und Lademeldungen
  public string Status { get; }

  // Rueckmeldung nach dem Kopieren, z.B. "In die Zwischenablage kopiert"
  [ObservableProperty] [NotifyPropertyChangedFor(nameof(HatRueckmeldung))]
  private string _rueckmeldung = "";

  public bool HatRueckmeldung => Rueckmeldung != "";

  [RelayCommand]
  private async Task Kopieren()
  {
    var kopieren = AppActions.InZwischenablageKopieren;
    if (kopieren == null)
    {
      Rueckmeldung = "Zwischenablage nicht verf\u00fcgbar";
      return;
    }

    try
    {
      await kopieren(Status);
      Rueckmeldung = "In die Zwischenablage kopiert";
    }
    catch (Exception ex)
    {
      Rueckmeldung = "Kopieren fehlgeschlagen: " + ex.Message;
    }
  }

  // Nur im Debug-Build und nur, wo es ein Teilen-Menue gibt (Android)
  public bool KannProtokollTeilen =>
#if DEBUG
    AppActions.TextdateiTeilen != null;
#else
    false;
#endif

  // Als Datei, weil das Protokoll fuer eine Nachricht schnell zu lang wird.
  // Endung .txt, damit es sich ueberall oeffnen laesst.
  [RelayCommand]
  private async Task ProtokollTeilen()
  {
    var teilen = AppActions.TextdateiTeilen;
    if (!KannProtokollTeilen || teilen == null)
    {
      return;
    }

    try
    {
      var name = $"ruckler_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt";
      await teilen(name, DiagnoseProtokoll.Lesen(_ordner), "Diagnoseprotokoll");
      Rueckmeldung = "";
    }
    catch (Exception ex)
    {
      Rueckmeldung = "Teilen fehlgeschlagen: " + ex.Message;
    }
  }

  private static string StatusText(Datenbestand? bestand, string ordner, string ladefehler)
  {
    var text = new StringBuilder();
    text.AppendLine($"Datenordner: {ordner}");

    if (ladefehler != "")
    {
      text.AppendLine($"Laden fehlgeschlagen: {ladefehler}");
      return text.ToString();
    }

    if (bestand == null)
    {
      text.AppendLine("Keine Daten geladen");
      return text.ToString();
    }

    // Einfach nur, damit die Zeilen nicht so lang sind:
    var iAnzahl = bestand.Habe.Sum(e => e.Anzahl);
    var sAenderung = bestand.LetzteAenderung?.ToString("yyyy-MM-dd HH:mm:ss") ?? "noch keine";

    var version = bestand.NutzdatenVersion == "" ? "unbekannt" : bestand.NutzdatenVersion;
    text.AppendLine($"Nutzdaten-Version: {version}");
    text.AppendLine($"Pok\u00e9mon (mit eigenen): {bestand.Katalog.AllePokemon().Count()}");
    text.AppendLine($"Eigene Pok\u00e9mon: {bestand.EigenePokemon.Count}");
    text.AppendLine($"Eigene Formen: {bestand.EigeneFormen.Count}");
    text.AppendLine($"Shiny-Freischaltungen: {bestand.ShinyFreischaltungen.Count}");
    text.AppendLine($"Habe ich: {bestand.Habe.Count} Zeilen, {iAnzahl} Exemplare");
    text.AppendLine($"Suche ich: {bestand.Suche.Count} Zeilen");
    text.AppendLine($"Habe ich \u00fcber: {bestand.Ueber.Count}");
    text.AppendLine($"Letzte \u00c4nderung: {sAenderung} (UTC)");

    if (bestand.Meldungen.Count == 0)
    {
      text.AppendLine("Meldungen: keine");
      return text.ToString();
    }

    text.AppendLine($"Meldungen: {bestand.Meldungen.Count}");
    foreach (var meldung in bestand.Meldungen)
    {
      var art = meldung.IstFehler ? "Fehler" : "Hinweis";
      text.AppendLine($"- {art} in {meldung.Datei}: {meldung.Text}");
    }

    return text.ToString();
  }
}
