using PoGoExchange.Services;

namespace PoGoExchange.Tests;

public class MengenschrittTests
{
  [Theory]
  [InlineData(3, 1, 1, 4)]
  [InlineData(3, -1, 1, 2)]
  [InlineData(1, -1, 1, 1)]
  [InlineData(1, -1, 0, 0)]
  [InlineData(0, -1, 0, 0)]
  public void Aendern_ZaehltUndHaeltDasMinimumEin(
    int wert, int schritt, int minimum, int erwartet)
  {
    Assert.Equal(erwartet, Mengenschritt.Aendern(wert, schritt, minimum));
  }

  [Theory]
  [InlineData(1, 1)]
  [InlineData(-1, 0)]
  public void Aendern_LeeresFeldZaehltAlsNull(int schritt, int erwartet)
  {
    Assert.Equal(erwartet, Mengenschritt.Aendern(null, schritt, 0));
  }

  [Fact]
  public void Aendern_EntferntNachkommastellen()
  {
    Assert.Equal(2m, Mengenschritt.Aendern(1.5m, 1, 1));
  }
}
