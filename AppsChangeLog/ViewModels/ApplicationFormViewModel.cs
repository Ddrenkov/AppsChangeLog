using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using AppEntity = AppsChangeLog.Models.Application;

namespace AppsChangeLog.ViewModels;

public class ApplicationFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Application name")]
    [Required(ErrorMessage = "Enter the application name.")]
    [MaxLength(100, ErrorMessage = "The application name cannot exceed 100 characters.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Current version")]
    [Required(ErrorMessage = "Enter the current version.")]
    [MaxLength(50, ErrorMessage = "The version number cannot exceed 50 characters.")]
    public string CurrVersion { get; set; } = string.Empty;

    [Display(Name = "What was changed")]
    [Required(ErrorMessage = "Describe the changes in this version.")]
    public string WhatWasChanged { get; set; } = string.Empty;

    [Display(Name = "Import instructions")]
    [Required(ErrorMessage = "Enter the steps for importing this version.")]
    public string InstructionsForImport { get; set; } = string.Empty;

    [Display(Name = "Release date")]
    [Required(ErrorMessage = "Enter a release date.")]
    [DataType(DataType.Date)]
    public DateTime? ReleaseDate { get; set; }

    [Display(Name = "Vendor")]
    [Range(1, int.MaxValue, ErrorMessage = "Select a valid vendor.")]
    public int VendorId { get; set; }

    [Display(Name = "Category")]
    [Range(1, int.MaxValue, ErrorMessage = "Select a valid category.")]
    public int? CategoryId { get; set; }

    [BindNever, ValidateNever]
    public IEnumerable<SelectListItem> VendorOptions { get; set; } = Array.Empty<SelectListItem>();

    [BindNever, ValidateNever]
    public IEnumerable<SelectListItem> CategoryOptions { get; set; } = Array.Empty<SelectListItem>();

    public AppEntity ToApplication()
    {
        return new AppEntity
        {
            Name = Name,
            CurrVersion = CurrVersion,
            WhatWasChanged = WhatWasChanged,
            InstructionsForImport = InstructionsForImport,
            ReleaseDate = ReleaseDate.GetValueOrDefault(),
            VendorId = VendorId,
            CategoryId = CategoryId
        };
    }

    public static ApplicationFormViewModel FromApplication(AppEntity application)
    {
        return new ApplicationFormViewModel
        {
            Id = application.Id,
            Name = application.Name,
            CurrVersion = application.CurrVersion,
            WhatWasChanged = application.WhatWasChanged,
            InstructionsForImport = application.InstructionsForImport,
            ReleaseDate = application.ReleaseDate,
            VendorId = application.VendorId,
            CategoryId = application.CategoryId
        };
    }
}
