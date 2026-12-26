using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Metadata;
using Avalonia.VisualTree;
using System.Collections.Generic;

namespace PoGoExchange.Views;

// Vorlage fuer lange Listen: verwendet Karten wieder, die aus dem sichtbaren
// Bereich gescrollt sind. Avalonia 12 baut sie sonst beim Scrollen laufend neu
// auf, was auf dem S10 zu spuerbarem Haengen fuehrte. Den neuen Inhalt bekommt
// eine Karte ueber ihren DataContext.
public sealed class KartenVorrat : IRecyclingDataTemplate
{
  private readonly Stack<Control> _frei = new();

  // Aufbau einer Karte (DataTemplate)
  [Content] public IDataTemplate? Vorlage { get; set; }

  public bool Match(object? data)
  {
    return Vorlage?.Match(data) == true;
  }

  public Control? Build(object? param)
  {
    return Build(param, null);
  }

  public Control? Build(object? data, Control? existing)
  {
    if (existing != null)
    {
      return existing;
    }

    // Beim Seitenwechsel wird die ganze Liste abgehaengt; ihre Karten haben
    // dann noch einen Platz und sind nicht frei
    while (_frei.TryPop(out var karte))
    {
      if (karte.GetVisualParent() == null && karte.Parent == null)
      {
        return karte;
      }
    }

    var neu = Vorlage?.Build(data);
    if (neu != null)
    {
      neu.DetachedFromVisualTree += Abgehaengt;
    }

    return neu;
  }

  private void Abgehaengt(object? sender, VisualTreeAttachmentEventArgs e)
  {
    if (sender is Control karte && !_frei.Contains(karte))
    {
      _frei.Push(karte);
    }
  }
}
