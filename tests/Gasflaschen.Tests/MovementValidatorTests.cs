using Gasflaschen.Core.Calculations;
using Xunit;
using static Gasflaschen.Tests.TestData;

namespace Gasflaschen.Tests;

public class MovementValidatorTests
{
    [Fact]
    public void Menge_null_ist_ungueltig()
    {
        Assert.NotNull(MovementValidator.Validate([], Issue(0, Nov(1))));
    }

    [Fact]
    public void Rueckgabe_im_Rahmen_des_Bestands_ist_zulaessig()
    {
        var existing = new[] { Issue(3, Nov(1)) };

        Assert.Null(MovementValidator.Validate(existing, Return(3, Nov(5))));
    }

    [Fact]
    public void Rueckgabe_ueber_dem_Bestand_ist_unzulaessig()
    {
        var existing = new[] { Issue(3, Nov(1)) };

        Assert.NotNull(MovementValidator.Validate(existing, Return(4, Nov(5))));
    }

    [Fact]
    public void Rueckdatierte_Rueckgabe_darf_spaetere_Rueckgaben_nicht_ins_Minus_bringen()
    {
        var existing = new[] { Issue(2, Nov(1)), Return(2, Nov(10)) };

        Assert.NotNull(MovementValidator.Validate(existing, Return(1, Nov(5))));
    }

    [Fact]
    public void Rueckgabe_wird_je_Flaschenart_geprueft()
    {
        var existing = new[] { Issue(3, Nov(1), Argon) };

        Assert.NotNull(MovementValidator.Validate(existing, Return(1, Nov(5), Sauerstoff)));
    }

    [Fact]
    public void Ausgabe_ohne_spaetere_Rueckgabe_kann_storniert_werden()
    {
        var issue = Issue(3, Nov(1));

        Assert.Null(MovementValidator.ValidateCancellation([issue], issue));
    }

    [Fact]
    public void Ausgabe_mit_spaeterer_Rueckgabe_kann_nicht_storniert_werden()
    {
        var issue = Issue(3, Nov(1));
        var existing = new[] { issue, Return(3, Nov(5)) };

        Assert.NotNull(MovementValidator.ValidateCancellation(existing, issue));
    }

    [Fact]
    public void Rueckgabe_kann_immer_storniert_werden()
    {
        var giveBack = Return(3, Nov(5));
        var existing = new[] { Issue(3, Nov(1)), giveBack };

        Assert.Null(MovementValidator.ValidateCancellation(existing, giveBack));
    }
}
