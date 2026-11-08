using System.ComponentModel.DataAnnotations;

namespace MyPortal.Models
{
    public class Grade
    {
        public int Id { get; set; }

        [Required]
        public int EnrollmentId { get; set; }

        public Enrollment? Enrollment { get; set; }

        public string Period { get; set; } = "Final";

        [Range(0, 100)]
        public decimal Score { get; set; }

        public string? Remarks { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}