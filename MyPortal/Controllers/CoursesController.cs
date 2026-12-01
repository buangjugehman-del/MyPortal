
using System.Security.Claims;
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
        private readonly PostgreSqlDbContext _context;

        public CoursesController(PostgreSqlDbContext context)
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
                var actorUserId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                if (string.IsNullOrWhiteSpace(actorUserId))
                {
                    return Forbid();
                }

                await using var transaction =
                    await _context.Database.BeginTransactionAsync();

                _context.Courses.Add(course);
                await _context.SaveChangesAsync();

                _context.AuditLogs.Add(CreateAuditLog(
                    actorUserId,
                    "Create",
                    course.Id.ToString(),
                    $"Created course {course.Code} - {course.Name}."));

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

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

                var actorUserId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                if (string.IsNullOrWhiteSpace(actorUserId))
                {
                    return Forbid();
                }

                existingCourse.Code = course.Code;
                existingCourse.Name = course.Name;
                existingCourse.Units = course.Units;
                existingCourse.IsActive = course.IsActive;

                await using var transaction =
                    await _context.Database.BeginTransactionAsync();

                _context.AuditLogs.Add(CreateAuditLog(
                    actorUserId,
                    "Update",
                    existingCourse.Id.ToString(),
                    $"Updated course information for {existingCourse.Code} - {existingCourse.Name}."));

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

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

            var actorUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(actorUserId))
            {
                return Forbid();
            }

            var newStatus = !course.IsActive;

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            course.IsActive = newStatus;

            _context.AuditLogs.Add(CreateAuditLog(
                actorUserId,
                newStatus ? "Activate" : "Deactivate",
                course.Id.ToString(),
                newStatus
                    ? $"Activated course {course.Code} - {course.Name}."
                    : $"Deactivated course {course.Code} - {course.Name}."));

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["Success"] = course.IsActive
                ? "Course activated successfully."
                : "Course deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Create an audit log record
        private AuditLog CreateAuditLog(
            string actorUserId,
            string action,
            string entityId,
            string changeMetadata)
        {
            return new AuditLog
            {
                ActorUserId = actorUserId,
                Action = action,
                EntityType = "Course",
                EntityId = entityId,
                Timestamp = DateTime.UtcNow,
                ChangeMetadata = changeMetadata
            };
        }
    }
}
