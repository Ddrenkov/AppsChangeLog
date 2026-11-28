using System.ComponentModel.DataAnnotations;

namespace AppsChangeLog.Models
{
    public class ApplicationRelease
    {
        public int Id { get; set; }

        public int ApplicationId { get; set; }

        public Application Application { get; set; } = null!;

        [Display(Name = "Version number")]
        [Required(ErrorMessage = "Enter the version number.")]
        [MaxLength(50, ErrorMessage = "The version number cannot exceed 50 characters.")]
        public string VersionNumber { get; set; } = string.Empty;

        [Display(Name = "Release date")]
        [DataType(DataType.Date)]
        public DateTime ReleaseDate { get; set; }

        [Display(Name = "Import instructions")]
        [Required(ErrorMessage = "Enter the steps for importing this version.")]
        public string ImportInstructions { get; set; } = string.Empty;

        public ICollection<ReleaseChange> Changes { get; set; }
            = new List<ReleaseChange>();
    }
}
