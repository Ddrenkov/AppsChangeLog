using System.ComponentModel.DataAnnotations;
using AppsChangeLog.Models;
using AppsChangeLog.ViewModels;

namespace AppsChangeLog.Tests;

public class ReleaseFormValidationTests
{
    [Theory]
    [InlineData("VersionNumber")]
    [InlineData("ReleaseDate")]
    [InlineData("ImportInstructions")]
    public void Invalid_release_form_has_field_errors(string field)
    {
        var model = new ReleaseFormViewModel
        {
            VersionNumber = "1.0.0", ReleaseDate = new DateTime(2026, 12, 1), ImportInstructions = "Run import"
        };
        if (field == "VersionNumber") model.VersionNumber = new string('1', 51);
        if (field == "ReleaseDate") model.ReleaseDate = null;
        if (field == "ImportInstructions") model.ImportInstructions = " ";
        var results = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(model, new ValidationContext(model), results, true));
        Assert.Contains(results, result => result.MemberNames.Contains(field));
    }

    [Fact]
    public void Change_form_rejects_an_undefined_enum_value()
    {
        var model = new ReleaseChangeFormViewModel
        {
            Title = "Fix", Description = "Fixed search", Type = (ChangeType)999
        };
        var results = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(model, new ValidationContext(model), results, true));
        Assert.Contains(results, result => result.MemberNames.Contains("Type"));
    }
}
