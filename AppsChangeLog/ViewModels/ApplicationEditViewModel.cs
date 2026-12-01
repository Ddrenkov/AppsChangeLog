using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using AppEntity = AppsChangeLog.Models.Application;

namespace AppsChangeLog.ViewModels;

public class ApplicationEditViewModel
{
    [BindNever] public int Id { get; set; }

    [Display(Name = "Application name")]
    [Required(ErrorMessage = "Enter the application name.")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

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

    public static ApplicationEditViewModel FromApplication(AppEntity application) => new()
    {
        Id = application.Id, Name = application.Name,
        VendorId = application.VendorId, CategoryId = application.CategoryId
    };

    public AppEntity ToApplication(AppEntity existing) => new()
    {
        Name = Name, VendorId = VendorId, CategoryId = CategoryId,
        // Legacy fields are kept until the old schema is retired.
        CurrVersion = existing.CurrVersion, ReleaseDate = existing.ReleaseDate,
        WhatWasChanged = existing.WhatWasChanged,
        InstructionsForImport = existing.InstructionsForImport
    };
}
