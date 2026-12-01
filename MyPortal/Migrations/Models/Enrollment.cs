using System.ComponentModel.DataAnnotations;

namespace MyPortal.Models
{
    public class Enrollment
    {
        public int Id { get; set; }

        [Required]
        public int StudentId { get; set; }

        public Student? Student { get; set; }

        [Required]
        public int CourseId { get; set; }

        public Course? Course { get; set; }

        public int? ClassOfferingId { get; set; }

        public ClassOffering? ClassOffering { get; set; }

        public string AcademicYear { get; set; } = "2026-2027";

        public string Term { get; set; } = "1st Semester";

        public string Status { get; set; } = "Enrolled";

        public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
        public ICollection<Grade> Grades { get; set; }
    = new List<Grade>();
    }
}