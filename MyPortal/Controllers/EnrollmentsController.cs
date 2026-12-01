
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyPortal.Data;
using MyPortal.Models;
using MyPortal.ViewModels;

namespace MyPortal.Controllers
{
    [Authorize(Roles = "Registrar")]
    public class EnrollmentsController : Controller
    {
        private readonly PostgreSqlDbContext _context;

        public EnrollmentsController(PostgreSqlDbContext context)
        {
            _context = context;
        }

        // Display all enrollment records
        public async Task<IActionResult> Index()
        {
            var enrollments = await _context.Enrollments
                .Include(e => e.Student)
                .Include(e => e.Course)
                .Include(e => e.ClassOffering)
                    .ThenInclude(co => co!.Course)
                .OrderByDescending(e => e.EnrolledAt)
                .ToListAsync();

            return View(enrollments);
        }

        // Display the Add Enrollment form
        public async Task<IActionResult> Create()
        {
            var viewModel = new EnrollmentCreateViewModel();

            await LoadDropdownsAsync(viewModel);

            return View(viewModel);
        }

        // Save a new enrollment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            EnrollmentCreateViewModel viewModel)
        {
            var studentExists = await _context.Students
                .AnyAsync(s =>
                    s.Id == viewModel.StudentId &&
                    s.Status == "Active");

            if (!studentExists)
            {
                ModelState.AddModelError(
                    nameof(viewModel.StudentId),
                    "Please select a valid and active student.");
            }

            var offering = await _context.ClassOfferings
                .Include(co => co.Course)
                .FirstOrDefaultAsync(co =>
                    co.Id == viewModel.ClassOfferingId &&
                    co.IsActive &&
                    co.Course != null &&
                    co.Course.IsActive);

            if (offering == null)
            {
                ModelState.AddModelError(
                    nameof(viewModel.ClassOfferingId),
                    "Please select an active class offering with an active course.");
            }

            if (offering != null && viewModel.StudentId.HasValue)
            {
                var alreadyEnrolled = await _context.Enrollments
                    .AnyAsync(e =>
                        e.StudentId == viewModel.StudentId.Value &&
                        e.ClassOfferingId == offering.Id);

                if (alreadyEnrolled)
                {
                    ModelState.AddModelError(
                        "",
                        "This student is already enrolled in the selected class offering.");
                }

                if (offering.Capacity.HasValue)
                {
                    var enrolledCount = await _context.Enrollments
                        .CountAsync(e =>
                            e.ClassOfferingId == offering.Id &&
                            e.Status == "Enrolled");

                    if (enrolledCount >= offering.Capacity.Value)
                    {
                        ModelState.AddModelError(
                            nameof(viewModel.ClassOfferingId),
                            "This class offering has reached its enrollment capacity.");
                    }
                }
            }

            if (ModelState.IsValid && offering != null)
            {
                var actorUserId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                if (string.IsNullOrWhiteSpace(actorUserId))
                {
                    return Forbid();
                }

                var enrollment = new Enrollment
                {
                    StudentId = viewModel.StudentId!.Value,
                    ClassOfferingId = offering.Id,
                    CourseId = offering.CourseId,
                    AcademicYear = offering.AcademicYear,
                    Term = offering.Term,
                    Status = "Enrolled",
                    EnrolledAt = DateTime.UtcNow
                };

                await using var transaction =
                    await _context.Database.BeginTransactionAsync();

                _context.Enrollments.Add(enrollment);

                await _context.SaveChangesAsync();

                var auditLog = new AuditLog
                {
                    ActorUserId = actorUserId,
                    Action = "Create",
                    EntityType = "Enrollment",
                    EntityId = enrollment.Id.ToString(),
                    Timestamp = DateTime.UtcNow,
                    ChangeMetadata =
                        $"Enrolled student record ID {enrollment.StudentId} " +
                        $"in class offering ID {offering.Id}."
                };

                _context.AuditLogs.Add(auditLog);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["Success"] = "Student enrolled successfully.";

                return RedirectToAction(nameof(Index));
            }

            await LoadDropdownsAsync(viewModel);

            return View(viewModel);
        }

        // Load active students and class offerings
        private async Task LoadDropdownsAsync(
            EnrollmentCreateViewModel viewModel)
        {
            var students = await _context.Students
                .Where(s => s.Status == "Active")
                .OrderBy(s => s.LastName)
                .ThenBy(s => s.FirstName)
                .ToListAsync();

            var offerings = await _context.ClassOfferings
                .Include(co => co.Course)
                .Where(co =>
                    co.IsActive &&
                    co.Course != null &&
                    co.Course.IsActive)
                .OrderBy(co => co.Course!.Code)
                .ThenBy(co => co.Section)
                .ToListAsync();

            viewModel.Students = students.Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = s.StudentNumber + " - " +
                       s.FirstName + " " + s.LastName,
                Selected = s.Id == viewModel.StudentId
            }).ToList();

            viewModel.ClassOfferings = offerings.Select(co => new SelectListItem
            {
                Value = co.Id.ToString(),
                Text = co.Course!.Code + " - " +
                       co.Course.Name + " | Section " +
                       co.Section + " | " +
                       co.AcademicYear + " | " +
                       co.Term,
                Selected = co.Id == viewModel.ClassOfferingId
            }).ToList();
        }
    }
}
