using Avalonia;
using Avalonia.Controls;
using PoGoExchange.Services;
using System;
using System.Linq;

namespace PoGoExchange.Views;

// Fenster der Desktop-Version; merkt sich Position und Groesse (Fensterlage)
public partial class MainWindow : Window
{
  // Letzte bekannte Lage im Normalzustand, falls maximiert beendet wird
  private Fensterlage _lage = new(100, 100, 800, 600, false);

  public MainWindow()
  {
    InitializeComponent();
    if (!Design.IsDesignMode)
    {
      LageWiederherstellen();
    }
  }

  protected override void OnClosing(WindowClosingEventArgs e)
  {
    base.OnClosing(e);
    if (!e.Cancel && !Design.IsDesignMode)
    {
      LageMerken();
    }
  }

  private void LageWiederherstellen()
  {
    var lage = Fensterlage.Laden(Datenordner.Standard());
    if (lage == null)
    {
      return;
    }

    _lage = lage;
    Width = lage.Breite;
    Height = lage.Hoehe;

    // Position nur uebernehmen, wenn die Titelleiste erreichbar ist, z.B.
    // nicht, wenn der zweite Bildschirm inzwischen fehlt
    var titelleiste =
      new PixelRect(lage.X + 50, lage.Y, Math.Max(1, (int)lage.Breite - 100), 30);
    if (Screens.All.Any(s => s.WorkingArea.Intersects(titelleiste)))
    {
      WindowStartupLocation = WindowStartupLocation.Manual;
      Position = new PixelPoint(lage.X, lage.Y);
    }

    if (lage.Maximiert)
    {
      WindowState = WindowState.Maximized;
    }
  }

  // Minimiert oder maximiert liefert das Fenster nicht seine normale Lage;
  // dann bleibt die zuletzt bekannte erhalten
  private void LageMerken()
  {
    if (WindowState == WindowState.Normal)
    {
      _lage = new Fensterlage(
        Position.X, Position.Y, ClientSize.Width, ClientSize.Height, false);
    }
    else if (WindowState == WindowState.Maximized)
    {
      _lage = _lage with { Maximiert = true };
    }

    _lage.Speichern(Datenordner.Standard());
  }
}
