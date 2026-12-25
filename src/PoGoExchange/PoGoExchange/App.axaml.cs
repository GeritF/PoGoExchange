using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using PoGoExchange.Diagnose;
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
}
