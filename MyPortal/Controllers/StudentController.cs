
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPortal.Data;
using MyPortal.Models;
using MyPortal.ViewModels;

namespace MyPortal.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly PostgreSqlDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public StudentController(
            PostgreSqlDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Student Dashboard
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

        // Display grades belonging to the logged-in student
        public async Task<IActionResult> Grades()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || string.IsNullOrWhiteSpace(user.Email))
            {
                return Forbid();
            }

            var matchingStudents = await _context.Students
                .Where(s => s.Email == user.Email)
                .ToListAsync();

            if (matchingStudents.Count != 1)
            {
                TempData["ErrorMessage"] =
                    "Your student record could not be identified. Please contact the Registrar.";

                return RedirectToAction(nameof(Index));
            }

            var studentId = matchingStudents[0].Id;

            var grades = await _context.Grades
                .Where(g => g.Enrollment != null &&
                            g.Enrollment.StudentId == studentId)
                .Include(g => g.Enrollment)
                    .ThenInclude(e => e!.Course)
                .OrderBy(g => g.Enrollment!.Course!.Code)
                .ThenBy(g => g.Period)
                .ToListAsync();

            ViewData["ActivePage"] = "MyGrades";

            return View(grades);
        }

        // Display the logged-in student's profile
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || string.IsNullOrWhiteSpace(user.Email))
            {
                return Forbid();
            }

            var matchingStudents = await _context.Students
                .Where(s => s.Email != null &&
                            s.Email.ToLower() == user.Email.ToLower())
                .ToListAsync();

            if (matchingStudents.Count != 1)
            {
                TempData["ErrorMessage"] =
                    "Your student record could not be identified. Please contact the Registrar.";

                return RedirectToAction(nameof(Index));
            }

            ViewData["ActivePage"] = "Profile";

            return View(matchingStudents[0]);
        }

        // Display enrollments belonging to the logged-in student
        public async Task<IActionResult> Enrollments()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null || string.IsNullOrWhiteSpace(user.Email))
            {
                return Forbid();
            }

            var matchingStudents = await _context.Students
                .Where(s => s.Email == user.Email)
                .ToListAsync();

            if (matchingStudents.Count != 1)
            {
                TempData["ErrorMessage"] =
                    "Your student record could not be identified. Please contact the Registrar.";

                return RedirectToAction(nameof(Index));
            }

            var studentId = matchingStudents[0].Id;

            var enrollments = await _context.Enrollments
                .Where(e => e.StudentId == studentId)
                .Include(e => e.Course)
                .Include(e => e.ClassOffering)
                .OrderByDescending(e => e.EnrolledAt)
                .ToListAsync();

            ViewData["ActivePage"] = "MyEnrollments";

            return View(enrollments);
        }
    }
}
