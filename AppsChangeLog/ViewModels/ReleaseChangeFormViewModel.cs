using System.ComponentModel.DataAnnotations;
using AppsChangeLog.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace AppsChangeLog.ViewModels;

public class ReleaseChangeFormViewModel
{
    [BindNever] public int Id { get; set; }
    [BindNever] public int ReleaseId { get; set; }
    [BindNever, ValidateNever] public string VersionNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a title for the change.")]
    [MaxLength(150, ErrorMessage = "The title cannot exceed 150 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Describe the change.")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Change type")]
    [EnumDataType(typeof(ChangeType), ErrorMessage = "Select a valid change type.")]
    public ChangeType Type { get; set; }

    public ReleaseChange ToChange() => new() { Title = Title, Description = Description, Type = Type };
}
