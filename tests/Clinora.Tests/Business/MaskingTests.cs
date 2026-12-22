using Clinora.Business.AI.Safety;

namespace Clinora.Tests.Business;

/// <summary>What must not leave the machine, and what must survive for the text to stay useful.</summary>
public sealed class MaskingTests
{
    [Theory]
    [InlineData("Ayşe bugün geldi", "[hasta] bugün geldi")]
    [InlineData("AYŞE YILMAZ", "[hasta] [hasta]")]
    [InlineData("Ayse Yilmaz", "[hasta] [hasta]")]
    [InlineData("Ayşe'nin tansiyonu", "[hasta]'nin tansiyonu")]
    [InlineData("Ayşenin tansiyonu", "[hasta]nin tansiyonu")]
    [InlineData("Yılmazların kızı", "[hasta]ların kızı")]
    [InlineData("TC 100 003 000 34", "TC [kimlik]")]
    [InlineData("TC 10000300034", "TC [kimlik]")]
    [InlineData("tel 0555 000 03 03", "tel [telefon]")]
    [InlineData("tel +90 555 000 03 03", "tel [telefon]")]
    [InlineData("ev 0424 233 00 00", "ev [telefon]")]
    [InlineData("ev (0424) 233 00 00", "ev (0424) 233 00 00", false)]
    [InlineData("a.b@ornek.com yazdı", "[e-posta] yazdı")]
    public void Identifiers_are_hidden(string text, string expected, bool exact = true)
    {
        var masked = PatientDataMinimizer.Mask(text, "Ayşe", "Yılmaz");
        if (exact)
        {
            Assert.Equal(expected, masked);
        }
        else
        {
            Assert.DoesNotContain("233 00 00", masked, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("Tansiyon 120/80, nabız 72, SpO2 98")]
    [InlineData("Hemoglobin 11.2, lökosit 7800, trombosit 245000")]
    [InlineData("Randevu 14.12.2026 09:30")]
    [InlineData("22.12.2026 120/80 mmHg")]
    [InlineData("15.12.2026 500 mg Amoksisilin")]
    [InlineData("yılmaz bir öksürük değil, ayşekadın fasulye yemiş")]
    public void Clinical_values_and_ordinary_words_survive(string text)
    {
        // "Yılmaz" as a separate word is masked on purpose; everything else here must stay.
        var masked = PatientDataMinimizer.Mask(text, "Ayşe");
        Assert.Equal(text, masked);
    }

    [Fact]
    public void A_short_name_never_eats_the_start_of_a_word()
        => Assert.Equal("Aliye alındı, [hasta] iyi", PatientDataMinimizer.Mask("Aliye alındı, Ali iyi", "Ali"));

    [Fact]
    public void Empty_text_stays_empty()
        => Assert.Equal(string.Empty, PatientDataMinimizer.Mask(null, "Ayşe"));
}
