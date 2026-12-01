using System.ComponentModel.DataAnnotations;
using AppsChangeLog.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace AppsChangeLog.ViewModels;

public class ReleaseFormViewModel
{
    [BindNever] public int Id { get; set; }
    [BindNever] public int ApplicationId { get; set; }
    [BindNever, ValidateNever] public string ApplicationName { get; set; } = string.Empty;

    [Display(Name = "Version number")]
    [Required(ErrorMessage = "Enter the version number.")]
    [MaxLength(50, ErrorMessage = "The version number cannot exceed 50 characters.")]
    public string VersionNumber { get; set; } = string.Empty;

    [Display(Name = "Release date"), DataType(DataType.Date)]
    [Required(ErrorMessage = "Enter a release date.")]
    public DateTime? ReleaseDate { get; set; }

    [Display(Name = "Import instructions")]
    [Required(ErrorMessage = "Enter the steps for importing this version.")]
    public string ImportInstructions { get; set; } = string.Empty;

    public ApplicationRelease ToRelease() => new()
    {
        VersionNumber = VersionNumber,
        ReleaseDate = ReleaseDate.GetValueOrDefault(),
        ImportInstructions = ImportInstructions
    };
}
