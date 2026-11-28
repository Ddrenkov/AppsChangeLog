using System.ComponentModel.DataAnnotations;

namespace AppsChangeLog.Models
{
    public class ApplicationCategory
    {
        public int Id { get; set; }

        [Display(Name = "Category name")]
        [Required(ErrorMessage = "Enter the category name.")]
        [MaxLength(100, ErrorMessage = "The category name cannot exceed 100 characters.")]
        public string Name { get; set; } = string.Empty;

        public ICollection<Application> Applications { get; set; }
            = new List<Application>();
    }
}
