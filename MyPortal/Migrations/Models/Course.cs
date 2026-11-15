using System.ComponentModel.DataAnnotations;

namespace MyPortal.Models
{
    public class Course
    {
        public int Id { get; set; }

        [Required]
        public string Code { get; set; } = "";

        [Required]
        public string Name { get; set; } = "";

        public int Units { get; set; } = 3;

        public bool IsActive { get; set; } = true;

        public ICollection<Enrollment> Enrollments { get; set; }
            = new List<Enrollment>();
    }
}