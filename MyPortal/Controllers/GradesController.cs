
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyPortal.Data;
using MyPortal.Models;

namespace MyPortal.Controllers
{
    [Authorize(Roles = "Registrar,Instructor")]
    public class GradesController : Controller
    {
        private readonly PostgreSqlDbContext _context;

        public GradesController(PostgreSqlDbContext context)
        {
            _context = context;
        }

        // Display grades
        public async Task<IActionResult> Index()
        {
            var gradesQuery = _context.Grades
                .Include(g => g.Enrollment)
                    .ThenInclude(e => e!.Student)
                .Include(g => g.Enrollment)
                    .ThenInclude(e => e!.Course)
                .AsQueryable();

            if (User.IsInRole("Instructor"))
            {
                var instructorId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                if (string.IsNullOrEmpty(instructorId))
                    return Forbid();

                gradesQuery = gradesQuery.Where(g =>
                    g.Enrollment != null &&
                    g.Enrollment.ClassOffering != null &&
                    g.Enrollment.ClassOffering.InstructorId == instructorId);
            }

            var grades = await gradesQuery
                .OrderBy(g => g.Enrollment!.Student!.LastName)
                .ToListAsync();

            return View(grades);
        }

        // Display Add Grade form
        public async Task<IActionResult> Create()
        {
            await LoadEnrollments();
            return View();
        }

        // Save a new grade
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Grade grade)
        {
            var currentUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(currentUserId))
                return Forbid();

            var enrollmentQuery = _context.Enrollments
                .Where(e =>
                    e.Id == grade.EnrollmentId &&
                    e.Status == "Enrolled");

            if (User.IsInRole("Instructor"))
            {
                enrollmentQuery = enrollmentQuery.Where(e =>
                    e.ClassOffering != null &&
                    e.ClassOffering.InstructorId == currentUserId);
            }

            if (!await enrollmentQuery.AnyAsync())
            {
                ModelState.AddModelError(
                    "EnrollmentId",
                    "Please select a valid student from your assigned classes.");
            }

            ValidateGrade(grade);

            if (await _context.Grades.AnyAsync(g =>
                g.EnrollmentId == grade.EnrollmentId &&
                g.Period == grade.Period))
            {
                ModelState.AddModelError(
                    "",
                    "A grade for this enrollment and period already exists.");
            }

            if (ModelState.IsValid)
            {
                var now = DateTime.UtcNow;

                grade.CreatedAt = now;
                grade.RecordedByUserId = currentUserId;
                grade.UpdatedAt = now;
                grade.UpdatedByUserId = currentUserId;

                await using var transaction =
                    await _context.Database.BeginTransactionAsync();

                _context.Grades.Add(grade);

                await _context.SaveChangesAsync();

                _context.AuditLogs.Add(CreateAuditLog(
                    currentUserId,
                    "Create",
                    grade.Id.ToString(),
                    $"Recorded a {grade.Period} grade with a score of {grade.Score:0.0} for enrollment ID {grade.EnrollmentId}."));

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["Success"] = "Grade added successfully.";

                return RedirectToAction(nameof(Index));
            }

            await LoadEnrollments();
            return View(grade);
        }

        // Display Edit Grade form
        public async Task<IActionResult> Edit(int id)
        {
            var gradeQuery = _context.Grades
                .Include(g => g.Enrollment)
                    .ThenInclude(e => e!.Student)
                .Include(g => g.Enrollment)
                    .ThenInclude(e => e!.Course)
                .Include(g => g.Enrollment)
                    .ThenInclude(e => e!.ClassOffering)
                .AsQueryable();

            if (User.IsInRole("Instructor"))
            {
                var instructorId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                if (string.IsNullOrEmpty(instructorId))
                    return Forbid();

                gradeQuery = gradeQuery.Where(g =>
                    g.Enrollment != null &&
                    g.Enrollment.ClassOffering != null &&
                    g.Enrollment.ClassOffering.InstructorId == instructorId);
            }

            var grade = await gradeQuery
                .FirstOrDefaultAsync(g => g.Id == id);

            if (grade == null)
                return NotFound();

            return View(grade);
        }

        // Save edited grade
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Grade updatedGrade)
        {
            if (id != updatedGrade.Id)
                return BadRequest();

            var currentUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(currentUserId))
                return Forbid();

            var gradeQuery = _context.Grades
                .Include(g => g.Enrollment)
                    .ThenInclude(e => e!.ClassOffering)
                .AsQueryable();

            if (User.IsInRole("Instructor"))
            {
                gradeQuery = gradeQuery.Where(g =>
                    g.Enrollment != null &&
                    g.Enrollment.ClassOffering != null &&
                    g.Enrollment.ClassOffering.InstructorId == currentUserId);
            }

            var grade = await gradeQuery
                .FirstOrDefaultAsync(g => g.Id == id);

            if (grade == null)
                return NotFound();

            ValidateGrade(updatedGrade);

            if (await _context.Grades.AnyAsync(g =>
                g.Id != id &&
                g.EnrollmentId == grade.EnrollmentId &&
                g.Period == updatedGrade.Period))
            {
                ModelState.AddModelError(
                    "",
                    "A grade for this enrollment and period already exists.");
            }

            if (ModelState.IsValid)
            {
                var previousPeriod = grade.Period;
                var previousScore = grade.Score;

                grade.Period = updatedGrade.Period;
                grade.Score = updatedGrade.Score;
                grade.Remarks = updatedGrade.Remarks;

                grade.UpdatedAt = DateTime.UtcNow;
                grade.UpdatedByUserId = currentUserId;

                await using var transaction =
                    await _context.Database.BeginTransactionAsync();

                _context.AuditLogs.Add(CreateAuditLog(
                    currentUserId,
                    "Update",
                    grade.Id.ToString(),
                    $"Updated grade for enrollment ID {grade.EnrollmentId}. " +
                    $"Previous: {previousPeriod} {previousScore:0.0}. " +
                    $"New: {grade.Period} {grade.Score:0.0}."));

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["Success"] = "Grade updated successfully.";

                return RedirectToAction(nameof(Index));
            }

            return View(grade);
        }

        // Delete a grade - Registrar only
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Registrar")]
        public async Task<IActionResult> Delete(int id)
        {
            var grade = await _context.Grades.FindAsync(id);

            if (grade == null)
            {
                TempData["Error"] = "Grade record not found.";
                return RedirectToAction(nameof(Index));
            }

            var currentUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(currentUserId))
                return Forbid();

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            _context.AuditLogs.Add(CreateAuditLog(
                currentUserId,
                "Delete",
                grade.Id.ToString(),
                $"Deleted a {grade.Period} grade with a score of {grade.Score:0.0} for enrollment ID {grade.EnrollmentId}."));

            _context.Grades.Remove(grade);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["Success"] = "Grade deleted successfully.";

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
                EntityType = "Grade",
                EntityId = entityId,
                Timestamp = DateTime.UtcNow,
                ChangeMetadata = changeMetadata
            };
        }

        // Validate grading rules
        private void ValidateGrade(Grade grade)
        {
            if (grade.Period != "Midterm" &&
                grade.Period != "Final")
            {
                ModelState.AddModelError(
                    "Period",
                    "Only Midterm and Final grading periods are allowed.");
            }

            if (grade.Score < 1.0m ||
                grade.Score > 5.0m ||
                decimal.Round(grade.Score, 1) != grade.Score)
            {
                ModelState.AddModelError(
                    "Score",
                    "Grade must be between 1.0 and 5.0 in increments of 0.1.");
            }
        }

        // Load enrolled students and their courses
        private async Task LoadEnrollments()
        {
            var enrollmentsQuery = _context.Enrollments
                .Include(e => e.Student)
                .Include(e => e.Course)
                .Where(e => e.Status == "Enrolled")
                .AsQueryable();

            if (User.IsInRole("Instructor"))
            {
                var instructorId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                if (string.IsNullOrEmpty(instructorId))
                {
                    ViewBag.Enrollments = new SelectList(
                        Enumerable.Empty<SelectListItem>());

                    return;
                }

                enrollmentsQuery = enrollmentsQuery.Where(e =>
                    e.ClassOffering != null &&
                    e.ClassOffering.InstructorId == instructorId);
            }

            var enrollments = await enrollmentsQuery
                .OrderBy(e => e.Student!.LastName)
                .ToListAsync();

            ViewBag.Enrollments = new SelectList(
                enrollments.Select(e => new
                {
                    e.Id,
                    DisplayName =
                        e.Student!.StudentNumber + " - " +
                        e.Student.FirstName + " " +
                        e.Student.LastName + " | " +
                        e.Course!.Code + " - " +
                        e.Course.Name
                }),
                "Id",
                "DisplayName"
            );
        }
    }
}
