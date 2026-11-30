using System.ComponentModel.DataAnnotations;

namespace AppsChangeLog.ViewModels;

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Category name")]
    [Required(ErrorMessage = "Enter the category name.")]
    [MaxLength(100, ErrorMessage = "The category name cannot exceed 100 characters.")]
    public string Name { get; set; } = string.Empty;
}
