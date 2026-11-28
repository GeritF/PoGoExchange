using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PoGoExchange.Services;

namespace PoGoExchange.ViewModels;

// Seite "Kopf- und Fusszeilen der Tauschliste" (aus "Verwaltung"): Texte vor
// und nach der eigenen Tauschliste, z.B. Trainername und Freundescode.
// Gespeichert in einstellungen.csv.
public sealed partial class TauschlistenTexteViewModel : SeiteViewModel
{
  private readonly Datenbestand _bestand;

  public TauschlistenTexteViewModel(Datenbestand bestand)
  {
    _bestand = bestand;
    Kopftext = bestand.Einstellung(EinstellungsSchluessel.TauschlisteKopftext);
    Fusstext = bestand.Einstellung(EinstellungsSchluessel.TauschlisteFusstext);
  }

  public override string Titel => "Kopf- und Fu\u00dfzeilen der Tauschliste";

  public string Erklaerung =>
    "Diese Texte stehen vor bzw. nach deiner Tauschliste (Import/Export, " +
    "Meine Tauschliste), z.B. Trainername und Freundescode. Leere Texte entfallen.";

  // Zeilen mit Aufzaehlungszeichen liest der Import als Eintrag
  public string Hinweis =>
    "Zeilen, die mit \"-\" oder \"*\" beginnen, h\u00e4lt die App des " +
    "Tauschpartners f\u00fcr Eintr\u00e4ge und meldet sie als nicht erkannt.";

  [ObservableProperty] private string _kopftext = "";

  [ObservableProperty] private string _fusstext = "";

  [ObservableProperty] [NotifyPropertyChangedFor(nameof(HatMeldung))]
  private string _meldung = "";

  public bool HatMeldung => Meldung != "";

  // Schreibgeschuetzt, wenn einstellungen.csv beim Laden fehlerhaft war
  public bool Gesperrt => _bestand.IstGesperrt(Dateinamen.Einstellungen);

  [RelayCommand]
  private void Speichern()
  {
    var fehler = _bestand.EinstellungenSpeichern(
      (EinstellungsSchluessel.TauschlisteKopftext, Kopftext),
      (EinstellungsSchluessel.TauschlisteFusstext, Fusstext));
    Meldung = fehler ?? "Gespeichert";
  }
}
