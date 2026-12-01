
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MyPortal.ViewModels
{
    public class ClassOfferingViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please select a course.")]
        [Display(Name = "Course")]
        public int CourseId { get; set; }

        [Required(ErrorMessage = "Please assign an instructor.")]
        [Display(Name = "Instructor")]
        public string InstructorId { get; set; } = "";

        [Required(ErrorMessage = "Academic year is required.")]
        [Display(Name = "Academic Year")]
        public string AcademicYear { get; set; } = "2026-2027";

        [Required(ErrorMessage = "Please select a term.")]
        public string Term { get; set; } = "1st Semester";

        [Required(ErrorMessage = "Section is required.")]
        public string Section { get; set; } = "A";

        [Range(1, 500, ErrorMessage = "Capacity must be between 1 and 500.")]
        public int? Capacity { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        public List<SelectListItem> Courses { get; set; } = new();

        public List<SelectListItem> Instructors { get; set; } = new();
    }
}
