
using System.ComponentModel.DataAnnotations;

namespace MyPortal.Models
{
    public class Grade
    {
        public int Id { get; set; }

        [Required]
        public int EnrollmentId { get; set; }

        public Enrollment? Enrollment { get; set; }

        [Required]
        public string Period { get; set; } = "Midterm";

        [Range(1.0, 5.0,
            ErrorMessage = "Grade must be between 1.0 and 5.0.")]
        public decimal Score { get; set; }

        public string? Remarks { get; set; }

        // Grade recording information
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string? RecordedByUserId { get; set; }

        // Grade update information
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public string? UpdatedByUserId { get; set; }
    }
}
