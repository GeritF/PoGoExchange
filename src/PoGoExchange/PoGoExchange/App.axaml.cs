using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using PoGoExchange.Diagnose;
using PoGoExchange.Services;
using PoGoExchange.ViewModels;
using PoGoExchange.Views;

namespace PoGoExchange;

public partial class App : Application
{
  public override void Initialize()
  {
#if DEBUG
    // Moeglichst frueh, damit der Programmstart mitgemessen wird
    Diagnose.RuckelWaechter.Starten();
#endif
    AvaloniaXamlLoader.Load(this);
    DiagnoseProtokoll.Abschnitt("App.axaml und Thema laden");
#if DEBUG
    this.AttachDeveloperTools();
    DiagnoseProtokoll.Abschnitt("Entwicklerwerkzeuge (nur Debug)");
#endif
  }

  public override void OnFrameworkInitializationCompleted()
  {
    DiagnoseProtokoll.Abschnitt("Avalonia fertig einrichten");
    AppActions.DarstellungAnwenden = DarstellungAnwenden;
    if (!Design.IsDesignMode)
    {
      // Vor dem ersten Fenster, damit es nicht kurz im falschen Thema erscheint
      DarstellungAnwenden(DarstellungsWahl.Laden(Datenordner.Standard()));
      DiagnoseProtokoll.Abschnitt("Darstellung laden");
    }

    if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
    {
      AppActions.CloseApp = () => desktop.Shutdown();
      desktop.MainWindow = new MainWindow
      {
        DataContext = new MainViewModel()
      };
      DiagnoseProtokoll.Abschnitt("Daten an das Fenster binden");
#if DEBUG
      desktop.MainWindow.Opened += (_, _) =>
        DiagnoseProtokoll.Abschnitt("Fenster oeffnen (erstes Layout)");
#endif
    }
    else if (ApplicationLifetime is IActivityApplicationLifetime activity)
    {
      activity.MainViewFactory = () => new MainView { DataContext = new MainViewModel() };
    }
    else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
    {
      singleViewPlatform.MainView = new MainView
      {
        DataContext = new MainViewModel()
      };
    }

    base.OnFrameworkInitializationCompleted();
  }

  // Default folgt dem System, auch wenn dort im Betrieb umgeschaltet wird
  private void DarstellungAnwenden(Darstellung darstellung)
  {
    RequestedThemeVariant = darstellung switch
    {
      Darstellung.Hell => ThemeVariant.Light,
      Darstellung.Dunkel => ThemeVariant.Dark,
      _ => ThemeVariant.Default
    };
  }
}
