using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using System;

namespace PoGoExchange.Views;

// Schmaler Balken "Stand von Ziel". Zeichnet sich selbst, weil er in jeder
// Karte der Tauschlisten steht (ProgressBar besteht aus vielen Elementen).
public sealed class Fortschrittsbalken : Control
{
  private const double Hoehe = 5;

  public static readonly StyledProperty<int> StandProperty =
    AvaloniaProperty.Register<Fortschrittsbalken, int>(nameof(Stand));

  public static readonly StyledProperty<int> ZielProperty =
    AvaloniaProperty.Register<Fortschrittsbalken, int>(nameof(Ziel));

  public static readonly StyledProperty<IBrush?> LeerProperty =
    AvaloniaProperty.Register<Fortschrittsbalken, IBrush?>(nameof(Leer));

  public static readonly StyledProperty<IBrush?> VollProperty =
    AvaloniaProperty.Register<Fortschrittsbalken, IBrush?>(nameof(Voll));

  static Fortschrittsbalken()
  {
    AffectsRender<Fortschrittsbalken>(StandProperty, ZielProperty, LeerProperty, VollProperty);
  }

  public int Stand
  {
    get => GetValue(StandProperty);
    set => SetValue(StandProperty, value);
  }

  public int Ziel
  {
    get => GetValue(ZielProperty);
    set => SetValue(ZielProperty, value);
  }

  // Farbe des ganzen Balkens
  public IBrush? Leer
  {
    get => GetValue(LeerProperty);
    set => SetValue(LeerProperty, value);
  }

  // Farbe des erledigten Teils
  public IBrush? Voll
  {
    get => GetValue(VollProperty);
    set => SetValue(VollProperty, value);
  }

  protected override Size MeasureOverride(Size availableSize)
  {
    return new Size(0, Hoehe);
  }

  public override void Render(DrawingContext context)
  {
    var breite = Bounds.Width;
    context.DrawRectangle(Leer, null, new Rect(0, 0, breite, Hoehe), Hoehe / 2, Hoehe / 2);
    if (Stand > 0 && Ziel > 0)
    {
      var teil = breite * Math.Min(Stand, Ziel) / Ziel;
      context.DrawRectangle(Voll, null, new Rect(0, 0, teil, Hoehe), Hoehe / 2, Hoehe / 2);
    }
  }
}
