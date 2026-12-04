namespace Multiverse.Globalization.UnitTests.Languages;

public class LanguageCodeFormTests
{
    [Theory]
    [InlineData("deu", "ger")]
    [InlineData("fra", "fre")]
    [InlineData("zho", "chi")]
    [InlineData("nld", "dut")]
    [InlineData("cym", "wel")]
    public void TerminologyCode_FindsLanguageStoredUnderBibliographicCode(string terminology, string bibliographic)
    {
        var language = Language.GetLanguage(terminology);

        Assert.Equal(bibliographic, language.Alpha3Code);
        Assert.Equal(terminology, language.Alpha3TerminologyCode);
        Assert.Equal(bibliographic, language.Alpha3BibliographicCode);
        Assert.True(Language.IsValid(terminology));
    }

    [Fact]
    public void Maori_StoredUnderTerminologyCode_FoundByBibliographic()
    {
        var maori = Language.GetLanguage("mao");

        Assert.Equal("mri", maori.Alpha3Code);
        Assert.Equal("mao", maori.Alpha3BibliographicCode);
        Assert.Equal("mri", maori.Alpha3TerminologyCode);
    }

    [Fact]
    public void LanguagesWithOneCode_ReturnItForBothForms()
    {
        var english = Language.GetLanguage("en");

        Assert.Equal("eng", english.Alpha3BibliographicCode);
        Assert.Equal("eng", english.Alpha3TerminologyCode);
    }

    [Fact]
    public void BothForms_ResolveToTheSameInstance()
    {
        Assert.Same(Language.GetLanguage("ger"), Language.GetLanguage("DEU"));
    }
}
