
using MyPortal.Models;

namespace MyPortal.ViewModels
{
    public class ReportsViewModel
    {
        // Selected report type
        public string ReportType { get; set; } = "Students";

        // Report filters
        public string? SearchTerm { get; set; }
        public string? AcademicYear { get; set; }
        public string? Term { get; set; }
        public string? Program { get; set; }
        public string? Status { get; set; }
        public string? Period { get; set; }

        // Report data
        public List<Student> Students { get; set; } = new();
        public List<Enrollment> Enrollments { get; set; } = new();
        public List<Grade> Grades { get; set; } = new();
    }
}
