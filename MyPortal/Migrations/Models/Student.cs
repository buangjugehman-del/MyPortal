using System.ComponentModel.DataAnnotations;

namespace MyPortal.Models
{
    public class Student
    {
        public int Id { get; set; }

        [Required]
        [StringLength(20)]
        public string StudentNumber { get; set; } = "";

        [Required]
        [StringLength(100)]
        public string FirstName { get; set; } = "";

        [Required]
        [StringLength(100)]
        public string LastName { get; set; } = "";

        [EmailAddress]
        public string? Email { get; set; }

        public string? ContactNumber { get; set; }

        public string? Program { get; set; }

        public string Status { get; set; } = "Active";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Enrollment> Enrollments { get; set; }
            = new List<Enrollment>();

        public string FullName => $"{FirstName} {LastName}";
    }
}