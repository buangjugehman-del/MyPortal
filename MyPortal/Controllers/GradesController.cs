
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyPortal.Data;
using MyPortal.Models;

namespace MyPortal.Controllers
{
    [Authorize(Roles = "Registrar")]
    public class GradesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public GradesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Display all grades
        public async Task<IActionResult> Index()
        {
            var grades = await _context.Grades
                .Include(g => g.Enrollment)
                    .ThenInclude(e => e!.Student)
                .Include(g => g.Enrollment)
                    .ThenInclude(e => e!.Course)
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
            if (!await _context.Enrollments.AnyAsync(e => e.Id == grade.EnrollmentId))
            {
                ModelState.AddModelError("EnrollmentId", "Please select a valid enrollment.");
            }

            ValidateGrade(grade);

            if (await _context.Grades.AnyAsync(g =>
                g.EnrollmentId == grade.EnrollmentId &&
                g.Period == grade.Period))
            {
                ModelState.AddModelError("", "A grade for this enrollment and period already exists.");
            }

            if (ModelState.IsValid)
            {
                grade.UpdatedAt = DateTime.UtcNow;

                _context.Grades.Add(grade);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Grade added successfully.";
                return RedirectToAction(nameof(Index));
            }

            await LoadEnrollments();
            return View(grade);
        }

        // Display Edit Grade form
        public async Task<IActionResult> Edit(int id)
        {
            var grade = await _context.Grades
                .Include(g => g.Enrollment)
                    .ThenInclude(e => e!.Student)
                .Include(g => g.Enrollment)
                    .ThenInclude(e => e!.Course)
                .FirstOrDefaultAsync(g => g.Id == id);

            if (grade == null)
            {
                return NotFound();
            }

            return View(grade);
        }

        // Save edited grade
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Grade updatedGrade)
        {
            if (id != updatedGrade.Id)
            {
                return BadRequest();
            }

            var grade = await _context.Grades.FindAsync(id);

            if (grade == null)
            {
                return NotFound();
            }

            ValidateGrade(updatedGrade);

            if (ModelState.IsValid)
            {
                grade.Period = updatedGrade.Period;
                grade.Score = updatedGrade.Score;
                grade.Remarks = updatedGrade.Remarks;
                grade.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Grade updated successfully.";
                return RedirectToAction(nameof(Index));
            }

            return View(updatedGrade);
        }

        // Delete a grade
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var grade = await _context.Grades.FindAsync(id);

            if (grade == null)
            {
                TempData["Error"] = "Grade record not found.";
                return RedirectToAction(nameof(Index));
            }

            _context.Grades.Remove(grade);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Grade deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        // Validate grading rules
        private void ValidateGrade(Grade grade)
        {
            if (grade.Period != "Midterm" && grade.Period != "Final")
            {
                ModelState.AddModelError("Period", "Only Midterm and Final grading periods are allowed.");
            }

            if (grade.Score < 1.0m || grade.Score > 5.0m ||
                decimal.Round(grade.Score, 1) != grade.Score)
            {
                ModelState.AddModelError("Score", "Grade must be between 1.0 and 5.0 in increments of 0.1.");
            }
        }

        // Load enrolled students and their courses
        private async Task LoadEnrollments()
        {
            var enrollments = await _context.Enrollments
                .Include(e => e.Student)
                .Include(e => e.Course)
                .Where(e => e.Status == "Enrolled")
                .OrderBy(e => e.Student!.LastName)
                .ToListAsync();

            ViewBag.Enrollments = new SelectList(
                enrollments.Select(e => new
                {
                    e.Id,
                    DisplayName = e.Student!.StudentNumber + " - " +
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
