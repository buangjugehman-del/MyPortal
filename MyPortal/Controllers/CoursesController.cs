
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPortal.Data;
using MyPortal.Models;

namespace MyPortal.Controllers
{
    [Authorize(Roles = "Registrar")]
    public class CoursesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CoursesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Display all courses and search
        public async Task<IActionResult> Index(string? search)
        {
            var courses = _context.Courses.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                courses = courses.Where(c =>
                    c.Code.Contains(search) ||
                    c.Name.Contains(search));
            }

            ViewData["Search"] = search;

            var courseList = await courses
                .OrderBy(c => c.Code)
                .ToListAsync();

            return View(courseList);
        }

        // Display Add Course form
        public IActionResult Create()
        {
            return View();
        }

        // Save new course
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Course course)
        {
            if (await _context.Courses.AnyAsync(c =>
                c.Code == course.Code))
            {
                ModelState.AddModelError(
                    "Code",
                    "This course code already exists.");
            }

            if (ModelState.IsValid)
            {
                _context.Courses.Add(course);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Course added successfully.";

                return RedirectToAction(nameof(Index));
            }

            return View(course);
        }

        // Display the Edit Course form
        public async Task<IActionResult> Edit(int id)
        {
            var course = await _context.Courses.FindAsync(id);

            if (course == null)
            {
                return NotFound();
            }

            return View(course);
        }

        // Save changes to an existing course
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Course course)
        {
            if (id != course.Id)
            {
                return NotFound();
            }

            if (await _context.Courses.AnyAsync(c =>
                c.Code == course.Code && c.Id != course.Id))
            {
                ModelState.AddModelError(
                    "Code",
                    "This course code already exists.");
            }

            if (ModelState.IsValid)
            {
                var existingCourse = await _context.Courses.FindAsync(id);

                if (existingCourse == null)
                {
                    return NotFound();
                }

                existingCourse.Code = course.Code;
                existingCourse.Name = course.Name;
                existingCourse.Units = course.Units;
                existingCourse.IsActive = course.IsActive;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Course updated successfully.";

                return RedirectToAction(nameof(Index));
            }

            return View(course);
        }

        // Activate or deactivate a course
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var course = await _context.Courses.FindAsync(id);

            if (course == null)
            {
                return NotFound();
            }

            course.IsActive = !course.IsActive;

            await _context.SaveChangesAsync();

            TempData["Success"] = course.IsActive
                ? "Course activated successfully."
                : "Course deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }

    }
}
