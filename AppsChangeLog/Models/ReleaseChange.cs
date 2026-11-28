using System.ComponentModel.DataAnnotations;

namespace AppsChangeLog.Models
{
    public class ReleaseChange
    {
        public int Id { get; set; }

        public int ReleaseId { get; set; }

        public ApplicationRelease Release { get; set; } = null!;

        [Required(ErrorMessage = "Enter a title for the change.")]
        [MaxLength(150, ErrorMessage = "The title cannot exceed 150 characters.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Describe the change.")]
        public string Description { get; set; } = string.Empty;

        [Display(Name = "Change type")]
        [EnumDataType(typeof(ChangeType), ErrorMessage = "Select a valid change type.")]
        public ChangeType Type { get; set; } = ChangeType.Other;
    }
}
