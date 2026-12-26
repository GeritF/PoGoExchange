using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;
using PoGoExchange.Services;

namespace PoGoExchange.Views;

// Zahl mit Minus- und Plus-Button. Ersetzt die Pfeile des NumericUpDown: Dort
// holt der erste Klick nur den Fokus ins Textfeld (auf Android klappt dabei die
// Tastatur auf), und der Wert aendert sich erst beim naechsten Klick.
public partial class MengenFeld : UserControl
{
  public static readonly StyledProperty<decimal?> WertProperty =
    AvaloniaProperty.Register<MengenFeld, decimal?>(
      nameof(Wert), defaultBindingMode: BindingMode.TwoWay);

  public static readonly StyledProperty<decimal> MinimumProperty =
    AvaloniaProperty.Register<MengenFeld, decimal>(nameof(Minimum));

  public MengenFeld()
  {
    InitializeComponent();
    MinusAktualisieren();
  }

  public decimal? Wert
  {
    get => GetValue(WertProperty);
    set => SetValue(WertProperty, value);
  }

  public decimal Minimum
  {
    get => GetValue(MinimumProperty);
    set => SetValue(MinimumProperty, value);
  }

  protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
  {
    base.OnPropertyChanged(change);
    if (change.Property == WertProperty || change.Property == MinimumProperty)
    {
      MinusAktualisieren();
    }
  }

  private void MinusGeklickt(object? sender, RoutedEventArgs e)
  {
    Aendern(-1);
  }

  private void PlusGeklickt(object? sender, RoutedEventArgs e)
  {
    Aendern(1);
  }

  // SetCurrentValue, damit die Bindung der Seite an Wert erhalten bleibt
  private void Aendern(int schritt)
  {
    SetCurrentValue(WertProperty, Mengenschritt.Aendern(Wert, schritt, Minimum));
  }

  private void MinusAktualisieren()
  {
    Minus.IsEnabled = Wert > Minimum;
  }
}
