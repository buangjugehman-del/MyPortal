
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyPortal.Data;
using MyPortal.Models;

namespace MyPortal.Controllers
{
    [Authorize(Roles = "Registrar")]
    public class EnrollmentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EnrollmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Display all enrollment records
        public async Task<IActionResult> Index()
        {
            var enrollments = await _context.Enrollments
                .Include(e => e.Student)
                .Include(e => e.Course)
                .OrderByDescending(e => e.EnrolledAt)
                .ToListAsync();

            return View(enrollments);
        }

        // Display the Add Enrollment form
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();
            return View();
        }

        // Save a new enrollment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Enrollment enrollment)
        {
            var studentExists = await _context.Students
                .AnyAsync(s => s.Id == enrollment.StudentId);

            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.Id == enrollment.CourseId);

            if (!studentExists)
            {
                ModelState.AddModelError("StudentId", "Please select a valid student.");
            }

            if (course == null || !course.IsActive)
            {
                ModelState.AddModelError("CourseId", "Please select an active course.");
            }

            if (await _context.Enrollments.AnyAsync(e =>
                e.StudentId == enrollment.StudentId &&
                e.CourseId == enrollment.CourseId &&
                e.AcademicYear == enrollment.AcademicYear &&
                e.Term == enrollment.Term))
            {
                ModelState.AddModelError("", "This student is already enrolled in this course for the selected academic year and term.");
            }

            if (ModelState.IsValid)
            {
                enrollment.Status = "Enrolled";
                enrollment.EnrolledAt = DateTime.UtcNow;

                _context.Enrollments.Add(enrollment);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Student enrolled successfully.";

                return RedirectToAction(nameof(Index));
            }

            await LoadDropdowns();
            return View(enrollment);
        }

        // Load student and active course dropdowns
        private async Task LoadDropdowns()
        {
            var students = await _context.Students
                .OrderBy(s => s.LastName)
                .ThenBy(s => s.FirstName)
                .ToListAsync();

            var courses = await _context.Courses
                .Where(c => c.IsActive)
                .OrderBy(c => c.Code)
                .ToListAsync();

            ViewBag.Students = new SelectList(
                students.Select(s => new
                {
                    s.Id,
                    DisplayName = s.StudentNumber + " - " + s.FirstName + " " + s.LastName
                }),
                "Id",
                "DisplayName"
            );

            ViewBag.Courses = new SelectList(
                courses.Select(c => new
                {
                    c.Id,
                    DisplayName = c.Code + " - " + c.Name
                }),
                "Id",
                "DisplayName"
            );
        }
    }
}
