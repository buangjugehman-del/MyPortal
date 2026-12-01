
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPortal.Data;
using MyPortal.Models;

namespace MyPortal.Controllers
{
    [Authorize(Roles = "Admin,Registrar")]
    public class StudentsController : Controller
    {
        private readonly PostgreSqlDbContext _context;

        public StudentsController(PostgreSqlDbContext context)
        {
            _context = context;
        }

        // Display all student records
        public async Task<IActionResult> Index(string? search)
        {
            var students = _context.Students.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                students = students.Where(s =>
                    s.StudentNumber.Contains(search) ||
                    s.FirstName.Contains(search) ||
                    s.LastName.Contains(search) ||
                    (s.Email != null && s.Email.Contains(search)));
            }

            ViewData["Search"] = search;

            var studentList = await students
                .OrderBy(s => s.LastName)
                .ThenBy(s => s.FirstName)
                .ToListAsync();

            return View(studentList);
        }

        // Display the Add Student form
        public IActionResult Create()
        {
            return View();
        }

        // Save a new student record
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Student student)
        {
            if (await _context.Students.AnyAsync(s =>
                s.StudentNumber == student.StudentNumber))
            {
                ModelState.AddModelError(
                    "StudentNumber",
                    "This student number already exists.");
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

                _context.Students.Add(student);
                await _context.SaveChangesAsync();

                _context.AuditLogs.Add(CreateAuditLog(
                    actorUserId,
                    "Create",
                    "Student",
                    student.Id.ToString(),
                    "Created a student record."));

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["Success"] = "Student added successfully.";

                return RedirectToAction(nameof(Index));
            }

            return View(student);
        }

        // Display the Edit Student form
        public async Task<IActionResult> Edit(int id)
        {
            var student = await _context.Students.FindAsync(id);

            if (student == null)
            {
                return NotFound();
            }

            return View(student);
        }

        // Save changes to an existing student record
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Student student)
        {
            if (id != student.Id)
            {
                return NotFound();
            }

            if (await _context.Students.AnyAsync(s =>
                s.StudentNumber == student.StudentNumber &&
                s.Id != student.Id))
            {
                ModelState.AddModelError(
                    "StudentNumber",
                    "This student number already exists.");
            }

            if (ModelState.IsValid)
            {
                var existingStudent = await _context.Students.FindAsync(id);

                if (existingStudent == null)
                {
                    return NotFound();
                }

                var actorUserId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                if (string.IsNullOrWhiteSpace(actorUserId))
                {
                    return Forbid();
                }

                existingStudent.StudentNumber = student.StudentNumber;
                existingStudent.FirstName = student.FirstName;
                existingStudent.LastName = student.LastName;
                existingStudent.Email = student.Email;
                existingStudent.ContactNumber = student.ContactNumber;
                existingStudent.Program = student.Program;
                existingStudent.Status = student.Status;

                _context.AuditLogs.Add(CreateAuditLog(
                    actorUserId,
                    "Update",
                    "Student",
                    existingStudent.Id.ToString(),
                    "Updated a student profile."));

                await _context.SaveChangesAsync();

                TempData["Success"] = "Student updated successfully.";

                return RedirectToAction(nameof(Index));
            }

            return View(student);
        }

        // Deactivate a student
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(int id)
        {
            var student = await _context.Students.FindAsync(id);

            if (student == null)
            {
                return NotFound();
            }

            var actorUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(actorUserId))
            {
                return Forbid();
            }

            if (student.Status != "Inactive")
            {
                student.Status = "Inactive";

                _context.AuditLogs.Add(CreateAuditLog(
                    actorUserId,
                    "Deactivate",
                    "Student",
                    student.Id.ToString(),
                    "Deactivated a student record."));

                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Student deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Reactivate a student
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reactivate(int id)
        {
            var student = await _context.Students.FindAsync(id);

            if (student == null)
            {
                return NotFound();
            }

            var actorUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(actorUserId))
            {
                return Forbid();
            }

            if (student.Status != "Active")
            {
                student.Status = "Active";

                _context.AuditLogs.Add(CreateAuditLog(
                    actorUserId,
                    "Reactivate",
                    "Student",
                    student.Id.ToString(),
                    "Reactivated a student record."));

                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Student reactivated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Create an audit log record
        private AuditLog CreateAuditLog(
            string actorUserId,
            string action,
            string entityType,
            string entityId,
            string changeMetadata)
        {
            return new AuditLog
            {
                ActorUserId = actorUserId,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Timestamp = DateTime.UtcNow,
                ChangeMetadata = changeMetadata
            };
        }
    }
}
