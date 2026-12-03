using ResidenceForm.Domain.Dropdowns;

namespace ResidenceForm.Domain.Tests;

public class DropdownOptionTests
{
    [Theory]
    [InlineData("Bangladesh - 145", "Bangladesh")]
    [InlineData("18 Private-sector work", "Private-sector work")]
    [InlineData("Sister's daughter's son - 133", "Sister's daughter's son")]
    [InlineData("Brother (full) - 3", "Brother (full)")]
    [InlineData("Hawalli Governorate", "Hawalli Governorate")]
    public void The_label_has_no_code_numbers(string english, string expected)
    {
        Assert.Equal(expected, new DropdownOption("raw", "ar", english).Label);
    }

    [Fact]
    public void The_label_has_no_arabic_and_the_stored_value_is_unchanged()
    {
        var option = new DropdownOption(" بنجلاديش - 145", "بنجلاديش - 145", "Bangladesh - 145");

        Assert.Equal("Bangladesh", option.Display);
        Assert.DoesNotContain("بنجلاديش", option.Display);
        Assert.Equal(" بنجلاديش - 145", option.Raw);          // exactly what is written to the PDF, leading space included
    }

    [Fact]
    public void Without_an_English_translation_the_arabic_is_shown_but_not_its_code()
    {
        Assert.Equal("مصر", new DropdownOption("x", "مصر - 7", null).Label);
    }

    [Fact]
    public void Search_still_finds_options_by_arabic_text_and_by_code()
    {
        var options = new[]
        {
            new DropdownOption("a", "بنجلاديش - 145", "Bangladesh - 145"),
            new DropdownOption("b", "مصر - 7", "Egypt - 7"),
        };

        Assert.Equal("a", DropdownOption.Search(options, "145").Single().Raw);
        Assert.Equal("b", DropdownOption.Search(options, "مصر").Single().Raw);
        Assert.Equal("a", DropdownOption.Search(options, "bangla").Single().Raw);
    }

    [Fact]
    public void Exact_duplicates_are_dropped_and_different_options_with_the_same_label_stay_distinguishable()
    {
        var options = new[]
        {
            new DropdownOption("r1", "ar1", "Sister's son - 1"),
            new DropdownOption("r2", "ar2", "Sister's son - 2"),       // a different stored value with the same English
            new DropdownOption("dup", "dup", "Chalets"),
            new DropdownOption(" dup", "dup", "Chalets"),              // the same stored value listed twice
        };

        var result = DropdownOption.Distinguish(options);

        Assert.Equal(new[] { "Sister's son", "Sister's son (alternative)", "Chalets" }, result.Select(o => o.Label));
        Assert.Equal(new[] { "r1", "r2", "dup" }, result.Select(o => o.Raw));
    }
}
