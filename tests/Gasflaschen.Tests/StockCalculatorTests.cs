using Gasflaschen.Core.Calculations;
using Xunit;
using static Gasflaschen.Tests.TestData;

namespace Gasflaschen.Tests;

public class StockCalculatorTests
{
    [Fact]
    public void Rueckgabetag_zaehlt_noch_als_Miettag_aber_nicht_mehr_im_Tagesabschluss()
    {
        var movements = new[] { Issue(3, Nov(2)), Return(3, Nov(6)) };

        Assert.Equal(3, StockCalculator.BillableStockOn(movements, Nov(6)));
        Assert.Equal(0, StockCalculator.BillableStockOn(movements, Nov(7)));
        Assert.Equal(0, StockCalculator.StockAtEndOf(movements, Nov(6)));
        Assert.Equal(3, StockCalculator.StockAtEndOf(movements, Nov(5)));
    }

    [Fact]
    public void Stornierte_Bewegungen_werden_ignoriert()
    {
        var cancelled = Issue(5, Nov(2));
        cancelled.IsCancelled = true;
        var movements = new[] { Issue(2, Nov(1)), cancelled };

        Assert.Equal(2, StockCalculator.StockAtEndOf(movements, Nov(30)));
    }

    [Fact]
    public void Bestand_je_Flaschenart()
    {
        var movements = new[] { Issue(3, Nov(2), Argon), Issue(2, Nov(5), Acetylen), Return(1, Nov(6), Argon) };

        var stock = StockCalculator.StockAtEndOfByType(movements, Nov(12));

        Assert.Equal(2, stock[Argon]);
        Assert.Equal(2, stock[Acetylen]);
    }

    [Fact]
    public void Tausch_am_selben_Tag_ersetzt_die_zurueckgegebene_Flasche()
    {
        var movements = new[]
        {
            Issue(5, Nov(3), Acetylen),
            Return(1, Nov(10), Acetylen),
            Issue(1, Nov(10), Argon),
        };

        Assert.Equal(5, StockCalculator.BillableStockOn(movements, Nov(10)));
        Assert.Equal(5, StockCalculator.BillableStockOn(movements, Nov(11)));
    }

    [Fact]
    public void Ohne_Tausch_zaehlt_die_neue_Flasche_am_Ausgabetag_zusaetzlich()
    {
        var movements = new[] { Issue(5, Nov(3), Acetylen), Issue(1, Nov(10), Argon) };

        Assert.Equal(6, StockCalculator.BillableStockOn(movements, Nov(10)));
    }
}
