using System.ComponentModel.DataAnnotations;
using AppsChangeLog.ViewModels;

namespace AppsChangeLog.Tests;

public class FormValidationTests
{
    private static ApplicationFormViewModel ValidForm() => new()
    {
        Name = "Staff portal",
        CurrVersion = "1.0.0",
        WhatWasChanged = "Added employee search",
        InstructionsForImport = "Run import",
        ReleaseDate = new DateTime(2026, 11, 30),
        VendorId = 1
    };

    [Fact]
    public void Optional_category_does_not_block_a_valid_form()
    {
        var results = new List<ValidationResult>();
        var form = ValidForm();
        Assert.True(Validator.TryValidateObject(form, new ValidationContext(form), results, true));
    }

    [Theory]
    [InlineData("Name")]
    [InlineData("CurrVersion")]
    [InlineData("WhatWasChanged")]
    [InlineData("InstructionsForImport")]
    [InlineData("ReleaseDate")]
    [InlineData("VendorId")]
    [InlineData("CategoryId")]
    public void Invalid_fields_produce_validation_errors(string field)
    {
        var form = ValidForm();
        switch (field)
        {
            case "Name": form.Name = " "; break;
            case "CurrVersion": form.CurrVersion = new string('1', 51); break;
            case "WhatWasChanged": form.WhatWasChanged = ""; break;
            case "InstructionsForImport": form.InstructionsForImport = ""; break;
            case "ReleaseDate": form.ReleaseDate = null; break;
            case "VendorId": form.VendorId = 0; break;
            case "CategoryId": form.CategoryId = 0; break;
        }

        var results = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(form, new ValidationContext(form), results, true));
        Assert.Contains(results, result => result.MemberNames.Contains(field));
    }

    [Fact]
    public void Application_form_mapping_keeps_category_without_copying_related_records()
    {
        var form = ValidForm();
        form.Id = 999;
        form.CategoryId = 5;
        var application = form.ToApplication();
        Assert.Equal(0, application.Id);
        Assert.Equal(5, application.CategoryId);
        Assert.Empty(application.Releases);
        Assert.Equal(form.Name, ApplicationFormViewModel.FromApplication(application).Name);
    }
}
