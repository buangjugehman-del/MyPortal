using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPortal.Data;
using MyPortal.ViewModels;

namespace MyPortal.Controllers
{
    [Authorize(Roles = "Instructor")]
    public class InstructorController : Controller
    {
        private readonly PostgreSqlDbContext _context;

        public InstructorController(PostgreSqlDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var dashboard = new DashboardViewModel
            {
                TotalStudents = await _context.Students.CountAsync(),
                TotalCourses = await _context.Courses.CountAsync(),
                TotalEnrollments = await _context.Enrollments.CountAsync(),
                TotalGrades = await _context.Grades.CountAsync()
            };

            return View(dashboard);
        }

        // Display classes assigned to the logged-in instructor
        public async Task<IActionResult> MyClasses()
        {
            var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(instructorId))
            {
                return Forbid();
            }

            var classOfferings = await _context.ClassOfferings
                .Include(co => co.Course)
                .Include(co => co.Enrollments)
                .Where(co =>
                    co.InstructorId == instructorId &&
                    co.IsActive)
                .OrderBy(co => co.Course!.Code)
                .ThenBy(co => co.Section)
                .ToListAsync();

            return View(classOfferings);
        }
        // Display students enrolled in an assigned class
        public async Task<IActionResult> ClassRoster(int id)
        {
            var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(instructorId))
            {
                return Forbid();
            }

            // Verify that this class belongs to the logged-in instructor
            var classOffering = await _context.ClassOfferings
                .Include(co => co.Course)
                .FirstOrDefaultAsync(co =>
                    co.Id == id &&
                    co.InstructorId == instructorId &&
                    co.IsActive);

            if (classOffering == null)
            {
                return NotFound();
            }

            // Retrieve only students enrolled in this class
            var enrollments = await _context.Enrollments
                .Include(e => e.Student)
                .Where(e =>
                    e.ClassOfferingId == id &&
                    e.Status == "Enrolled")
                .OrderBy(e => e.Student!.LastName)
                .ThenBy(e => e.Student!.FirstName)
                .ToListAsync();

            ViewBag.ClassOffering = classOffering;

            return View(enrollments);
        }
    }
}