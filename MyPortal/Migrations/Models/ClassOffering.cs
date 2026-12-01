using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MyPortal.Models
{
    public class ClassOffering
    {
        public int Id { get; set; }

        [Required]
        public int CourseId { get; set; }

        public Course? Course { get; set; }

        [Required]
        public string InstructorId { get; set; } = "";

        public IdentityUser? Instructor { get; set; }

        [Required]
        public string AcademicYear { get; set; } = "2026-2027";

        [Required]
        public string Term { get; set; } = "1st Semester";

        [Required]
        public string Section { get; set; } = "A";

        public int? Capacity { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<Enrollment> Enrollments { get; set; }
            = new List<Enrollment>();
    }
}
