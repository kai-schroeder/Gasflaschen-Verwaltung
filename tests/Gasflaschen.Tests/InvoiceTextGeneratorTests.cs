using Gasflaschen.Core.Text;
using Xunit;
using static Gasflaschen.Tests.TestData;

namespace Gasflaschen.Tests;

public class InvoiceTextGeneratorTests
{
    private static readonly DateOnly Today = Nov(12);
    private readonly InvoiceTextGenerator _generator = new("\n");

    private IReadOnlyList<string> Lines(
        IEnumerable<Gasflaschen.Core.Models.Movement> movements, DateOnly? from = null, DateOnly? to = null)
    {
        var result = _generator.Build(movements, Types, Today, from, to);
        return _generator.FormatLines(result);
    }

    [Fact]
    public void Beispiel_aus_der_Anforderung_zwei_Flaschen_und_spaeter_eine_dazu()
    {
        var lines = Lines([Issue(2, Nov(1)), Issue(1, Nov(4))]);

        Assert.Equal(
        [
            "Bestand vom 01.11.2026 - 03.11.2026: 2 Flaschen = 6 Miettage",
            "Bestand ab 04.11.2026: 3 Flaschen",
            "",
            "Gesamtbestand aktuell:",
            "• 3 Flaschen Sauerstoff 10 L",
        ], lines.ToArray());
    }

    [Fact]
    public void Vollstaendige_Rueckgabe_ergibt_nur_abgeschlossenen_Zeitraum()
    {
        var result = _generator.Build([Issue(3, Nov(2), Argon), Return(3, Nov(6), Argon)], Types, Today);

        Assert.Equal(["Bestand vom 02.11.2026 - 06.11.2026: 3 Flaschen = 15 Miettage"], _generator.FormatLines(result).ToArray());
        Assert.Equal(15, result.TotalRentalDays);
    }

    [Fact]
    public void Teilrueckgabe_verringert_den_Bestand_ab_dem_Folgetag()
    {
        var lines = Lines([Issue(2, Nov(1)), Issue(1, Nov(4)), Return(1, Nov(6))]);

        Assert.Equal(
        [
            "Bestand vom 01.11.2026 - 03.11.2026: 2 Flaschen = 6 Miettage",
            "Bestand vom 04.11.2026 - 06.11.2026: 3 Flaschen = 9 Miettage",
            "Bestand ab 07.11.2026: 2 Flaschen",
            "",
            "Gesamtbestand aktuell:",
            "• 2 Flaschen Sauerstoff 10 L",
        ], lines.ToArray());
    }

    [Fact]
    public void Mehrere_Flaschenarten_werden_im_Text_zusammengerechnet_und_in_der_Aufzaehlung_getrennt()
    {
        var lines = Lines([Issue(3, Nov(2), Argon), Return(3, Nov(6), Argon), Issue(2, Nov(5), Acetylen)]);

        Assert.Equal(
        [
            "Bestand vom 02.11.2026 - 04.11.2026: 3 Flaschen = 9 Miettage",
            "Bestand vom 05.11.2026 - 06.11.2026: 5 Flaschen = 10 Miettage",
            "Bestand ab 07.11.2026: 2 Flaschen",
            "",
            "Gesamtbestand aktuell:",
            "• 2 Flaschen Acetylen 10 L",
        ], lines.ToArray());
    }

    [Fact]
    public void Abrechnungszeitraum_schneidet_Zeitraeume_zu_und_nennt_den_Stichtag()
    {
        var result = _generator.Build([Issue(2, Nov(1)), Issue(1, Nov(4))], Types, Today, Nov(3), Nov(5));

        Assert.Equal(
        [
            "Bestand am 03.11.2026: 2 Flaschen = 2 Miettage",
            "Bestand vom 04.11.2026 - 05.11.2026: 3 Flaschen = 6 Miettage",
            "",
            "Gesamtbestand zum 05.11.2026:",
            "• 3 Flaschen Sauerstoff 10 L",
        ], _generator.FormatLines(result).ToArray());
        Assert.Equal(8, result.TotalRentalDays);
    }

    [Fact]
    public void Einzahl_bei_einer_Flasche_und_einem_Miettag()
    {
        var lines = Lines([Issue(1, Nov(3)), Return(1, Nov(3))]);

        Assert.Equal(["Bestand am 03.11.2026: 1 Flasche = 1 Miettag"], lines.ToArray());
    }

    [Fact]
    public void Rueckgabe_und_gleichzeitige_Neuausgabe_gleicher_Menge_ergibt_einen_durchgehenden_Zeitraum()
    {
        var lines = Lines([Issue(2, Nov(1)), Return(2, Nov(4)), Issue(2, Nov(5))]);

        Assert.Equal(
        [
            "Bestand ab 01.11.2026: 2 Flaschen",
            "",
            "Gesamtbestand aktuell:",
            "• 2 Flaschen Sauerstoff 10 L",
        ], lines.ToArray());
    }

    [Fact]
    public void Stornierte_Bewegungen_erscheinen_nicht_im_Text()
    {
        var cancelled = Issue(5, Nov(2));
        cancelled.IsCancelled = true;

        var lines = Lines([Issue(2, Nov(1)), cancelled]);

        Assert.Equal(
        [
            "Bestand ab 01.11.2026: 2 Flaschen",
            "",
            "Gesamtbestand aktuell:",
            "• 2 Flaschen Sauerstoff 10 L",
        ], lines.ToArray());
    }

    [Fact]
    public void Ohne_Bewegungen_wird_ein_Hinweis_ausgegeben()
    {
        var result = _generator.Build([], Types, Today);

        Assert.Equal("(Keine Bestände gefunden)", _generator.Format(result));
    }

    [Fact]
    public void Gesamttext_verbindet_die_Zeilen_mit_dem_konfigurierten_Zeilenumbruch()
    {
        var result = _generator.Build([Issue(2, Nov(1))], Types, Today);

        Assert.Equal(
            "Bestand ab 01.11.2026: 2 Flaschen\n\nGesamtbestand aktuell:\n• 2 Flaschen Sauerstoff 10 L",
            _generator.Format(result));
    }

    [Fact]
    public void Tausch_der_Flaschengroesse_am_selben_Tag_laesst_den_Bestand_unveraendert()
    {
        // Acetylen zurück, dafür Argon ausgegeben (z. B. andere Flaschengröße): Bestand bleibt 5.
        var movements = new[]
        {
            Issue(2, Nov(3), Acetylen),
            Issue(3, Nov(6), Argon),
            Return(1, Nov(10), Acetylen),
            Issue(1, Nov(10), Argon),
        };

        Assert.Equal(
        [
            "Bestand vom 03.11.2026 - 05.11.2026: 2 Flaschen = 6 Miettage",
            "Bestand ab 06.11.2026: 5 Flaschen",
            "",
            "Gesamtbestand aktuell:",
            "• 1 Flasche Acetylen 10 L",
            "• 4 Flaschen Argon 10 L",
        ], Lines(movements).ToArray());
    }

    [Fact]
    public void Tausch_mit_Stichtag_zaehlt_den_Tauschtag_nur_einmal()
    {
        var movements = new[]
        {
            Issue(2, Nov(3), Acetylen),
            Issue(3, Nov(6), Argon),
            Return(1, Nov(10), Acetylen),
            Issue(1, Nov(10), Argon),
        };

        Assert.Equal(
        [
            "Bestand vom 03.11.2026 - 05.11.2026: 2 Flaschen = 6 Miettage",
            "Bestand vom 06.11.2026 - 10.11.2026: 5 Flaschen = 25 Miettage",
            "",
            "Gesamtbestand zum 10.11.2026:",
            "• 1 Flasche Acetylen 10 L",
            "• 4 Flaschen Argon 10 L",
        ], Lines(movements, to: Nov(10)).ToArray());
    }

    [Fact]
    public void Tausch_von_zwei_Flaschen_gegen_eine_zaehlt_die_uebrige_Rueckgabe_noch_am_Rueckgabetag()
    {
        var movements = new[]
        {
            Issue(3, Nov(1), Acetylen),
            Return(2, Nov(5), Acetylen),
            Issue(1, Nov(5), Argon),
        };

        Assert.Equal(
        [
            "Bestand vom 01.11.2026 - 05.11.2026: 3 Flaschen = 15 Miettage",
            "Bestand ab 06.11.2026: 2 Flaschen",
            "",
            "Gesamtbestand aktuell:",
            "• 1 Flasche Acetylen 10 L",
            "• 1 Flasche Argon 10 L",
        ], Lines(movements).ToArray());
    }
}
