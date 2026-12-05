namespace Multiverse.Globalization.UnitTests.Countries;

public class AddressFormTests
{
    [Fact]
    public void UnitedStates_RequiresStateAndZip()
    {
        var form = Country.GetCountry("US").AddressForm;

        Assert.True(form.RequiresState);
        Assert.True(form.RequiresPostalCode);
        Assert.Equal("State", form.StateLabel);
        Assert.Equal("ZIP code", form.PostalCodeLabel);
        Assert.NotEmpty(form.StateOptions);
    }

    [Fact]
    public void UnitedStates_ValidAddress_HasNoErrors()
    {
        var form = Country.GetCountry("US").AddressForm;

        Assert.Empty(form.Validate("1600 Amphitheatre Pkwy", "Mountain View", "CA", "94043"));
        Assert.True(form.IsValid("1600 Amphitheatre Pkwy", "Mountain View", "California", "94043-1351"));
        Assert.True(form.IsValid("1 Main St", "San Juan", "PR", "00901"));
    }

    [Fact]
    public void UnitedStates_MissingAndInvalidFields_AreReported()
    {
        var errors = Country.GetCountry("US").AddressForm.Validate("1 Main St", "", "Atlantis", "ABCDE");

        Assert.Contains(errors, e => e.Field == AddressField.City);
        Assert.Contains(errors, e => e.Field == AddressField.State && e.Message.Contains("state"));
        Assert.Contains(errors, e => e.Field == AddressField.PostalCode && e.Message.Contains("ZIP code"));
    }

    [Fact]
    public void ValidationMessages_DoNotEchoTheInput()
    {
        const string payload = "<img src=x onerror=alert(1)>";

        var errors = Country.GetCountry("US").AddressForm.Validate("1 Main St", "Austin", payload, payload);

        Assert.Equal(2, errors.Count);
        Assert.All(errors, e => Assert.DoesNotContain("<img", e.Message));
    }

    [Fact]
    public void UnitedStates_MissingState_UsesLabelInMessage()
    {
        var errors = Country.GetCountry("US").AddressForm.Validate("1 Main St", "Austin", null, "78701");

        Assert.Equal("State is required.", Assert.Single(errors).Message);
    }

    [Fact]
    public void UnitedKingdom_CountyIsOptional()
    {
        var form = Country.GetCountry("GB").AddressForm;

        Assert.False(form.RequiresState);
        Assert.Equal("County", form.StateLabel);
        Assert.Equal("Postcode", form.PostalCodeLabel);
        Assert.Empty(form.StateOptions);
    }

    [Fact]
    public void Ireland_EircodeIsOptional()
    {
        var form = Country.GetCountry("IE").AddressForm;

        Assert.False(form.RequiresPostalCode);
        Assert.Equal("Eircode", form.PostalCodeLabel);
    }

    [Fact]
    public void Japan_CityNotRequired_PrefectureRequired()
    {
        var form = Country.GetCountry("JP").AddressForm;

        Assert.False(form.RequiresCity);
        Assert.True(form.RequiresState);
        Assert.Equal("Prefecture", form.StateLabel);

        // Japan's subdivision list is partial, so free text is accepted rather than validated.
        Assert.Empty(form.StateOptions);
    }

    [Fact]
    public void Switzerland_LabelsFromDefaultsAndOverrides()
    {
        var form = Country.GetCountry("CH").AddressForm;

        Assert.Equal("Canton", form.StateLabel);
        Assert.Equal("PLZ", form.PostalCodeLabel);
        Assert.False(form.RequiresState);
    }

    [Fact]
    public void CountryWithoutPostalCodes_DoesNotRequireOne()
    {
        var ae = Country.GetCountry("AE");
        var form = ae.AddressForm;

        Assert.False(form.HasPostalCodes);
        Assert.False(form.RequiresPostalCode);
        Assert.Equal("Emirate", form.StateLabel);
        Assert.Empty(form.Validate("Sheikh Zayed Rd", "Dubai", "Dubai"));
    }

    [Fact]
    public void Canada_ProvinceValidatedByCodeOrName()
    {
        var form = Country.GetCountry("CA").AddressForm;

        Assert.True(form.IsValid("1 Main St", "Toronto", "ON", "M5V 3L9"));
        Assert.True(form.IsValid("1 Main St", "Toronto", "Ontario", "M5V 3L9"));
        Assert.True(form.IsValid("1 Main St", "Toronto", "CA-ON", "M5V 3L9"));
        Assert.False(form.IsValid("1 Main St", "Toronto", "TX", "M5V 3L9"));
    }

    [Fact]
    public void StreetIsAlwaysRequired()
    {
        Assert.Contains(Country.GetCountry("DE").AddressForm.Validate(null, "Berlin", null, "10115"), e => e.Field == AddressField.Street);
    }

    [Fact]
    public void EveryCountry_HasAnAddressForm()
    {
        Assert.All(Country.GetCurrent(), c =>
        {
            Assert.NotNull(c.AddressForm);
            Assert.False(string.IsNullOrWhiteSpace(c.AddressForm.StateLabel));
            Assert.False(string.IsNullOrWhiteSpace(c.AddressForm.PostalCodeLabel));
        });
    }

    [Fact]
    public void UsStateOptions_IncludeEveryAcceptedTerritoryAndMilitaryState()
    {
        var form = Country.GetCountry("US").AddressForm;
        var codes = form.StateOptions.Select(s => s.Code).ToList();

        Assert.Contains("US-CA", codes);
        Assert.Contains("US-PR", codes);
        Assert.Contains("US-AE", codes);

        foreach (var option in form.StateOptions)
            Assert.DoesNotContain(form.Validate("1 Main St", "City", option.Code, "12345"), e => e.Field == AddressField.State);

        Assert.DoesNotContain(form.Validate("1 Main St", "San Juan", "PR", "00901"), e => e.Field == AddressField.State);
    }
}
