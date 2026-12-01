
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPortal.Data;
using MyPortal.Models;
using MyPortal.ViewModels;

namespace MyPortal.Controllers
{
    [Authorize(Roles = "Registrar")]
    public class ClassOfferingsController : Controller
    {
        private readonly PostgreSqlDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ClassOfferingsController(
            PostgreSqlDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Display all class offerings
        public async Task<IActionResult> Index()
        {
            var offerings = await _context.ClassOfferings
                .Include(co => co.Course)
                .Include(co => co.Instructor)
                .OrderByDescending(co => co.AcademicYear)
                .ThenBy(co => co.Term)
                .ThenBy(co => co.Section)
                .ToListAsync();

            return View(offerings);
        }

        // Display Create form
        public async Task<IActionResult> Create()
        {
            var model = new ClassOfferingViewModel();

            await LoadDropdownsAsync(model);

            return View(model);
        }

        // Save new class offering
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            ClassOfferingViewModel model)
        {
            if (ModelState.IsValid)
            {
                var courseExists = await _context.Courses
                    .AnyAsync(c => c.Id == model.CourseId && c.IsActive);

                var instructor = await _userManager.FindByIdAsync(
                    model.InstructorId);

                var isInstructor = instructor != null &&
                    await _userManager.IsInRoleAsync(
                        instructor, "Instructor");

                if (!courseExists)
                {
                    ModelState.AddModelError(
                        "CourseId",
                        "Please select an active course.");
                }

                if (!isInstructor)
                {
                    ModelState.AddModelError(
                        "InstructorId",
                        "Please select a valid instructor account.");
                }

                var duplicate = await _context.ClassOfferings
                    .AnyAsync(co =>
                        co.CourseId == model.CourseId &&
                        co.AcademicYear == model.AcademicYear &&
                        co.Term == model.Term &&
                        co.Section == model.Section);

                if (duplicate)
                {
                    ModelState.AddModelError(
                        "Section",
                        "This class offering already exists.");
                }

                if (ModelState.IsValid)
                {
                    var offering = new ClassOffering
                    {
                        CourseId = model.CourseId,
                        InstructorId = model.InstructorId,
                        AcademicYear = model.AcademicYear.Trim(),
                        Term = model.Term.Trim(),
                        Section = model.Section.Trim(),
                        Capacity = model.Capacity,
                        IsActive = model.IsActive
                    };

                    _context.ClassOfferings.Add(offering);

                    await _context.SaveChangesAsync();

                    return RedirectToAction(nameof(Index));
                }
            }

            await LoadDropdownsAsync(model);

            return View(model);
        }

        // Display Edit form
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var offering = await _context.ClassOfferings
                .FirstOrDefaultAsync(co => co.Id == id);

            if (offering == null)
                return NotFound();

            var model = new ClassOfferingViewModel
            {
                Id = offering.Id,
                CourseId = offering.CourseId,
                InstructorId = offering.InstructorId,
                AcademicYear = offering.AcademicYear,
                Term = offering.Term,
                Section = offering.Section,
                Capacity = offering.Capacity,
                IsActive = offering.IsActive
            };

            await LoadDropdownsAsync(model);

            return View(model);
        }

        // Save offering changes
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            ClassOfferingViewModel model)
        {
            if (id != model.Id)
                return NotFound();

            var offering = await _context.ClassOfferings
                .FirstOrDefaultAsync(co => co.Id == id);

            if (offering == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                var courseExists = await _context.Courses
                    .AnyAsync(c => c.Id == model.CourseId && c.IsActive);

                var instructor = await _userManager.FindByIdAsync(
                    model.InstructorId);

                var isInstructor = instructor != null &&
                    await _userManager.IsInRoleAsync(
                        instructor, "Instructor");

                if (!courseExists)
                {
                    ModelState.AddModelError(
                        "CourseId",
                        "Please select an active course.");
                }

                if (!isInstructor)
                {
                    ModelState.AddModelError(
                        "InstructorId",
                        "Please select a valid instructor account.");
                }

                var duplicate = await _context.ClassOfferings
                    .AnyAsync(co =>
                        co.Id != id &&
                        co.CourseId == model.CourseId &&
                        co.AcademicYear == model.AcademicYear &&
                        co.Term == model.Term &&
                        co.Section == model.Section);

                if (duplicate)
                {
                    ModelState.AddModelError(
                        "Section",
                        "This class offering already exists.");
                }

                if (ModelState.IsValid)
                {
                    offering.CourseId = model.CourseId;
                    offering.InstructorId = model.InstructorId;
                    offering.AcademicYear = model.AcademicYear.Trim();
                    offering.Term = model.Term.Trim();
                    offering.Section = model.Section.Trim();
                    offering.Capacity = model.Capacity;
                    offering.IsActive = model.IsActive;

                    await _context.SaveChangesAsync();

                    return RedirectToAction(nameof(Index));
                }
            }

            await LoadDropdownsAsync(model);

            return View(model);
        }

        // Load active courses and Instructor-role accounts
        private async Task LoadDropdownsAsync(
            ClassOfferingViewModel model)
        {
            model.Courses = await _context.Courses
                .Where(c => c.IsActive)
                .OrderBy(c => c.Code)
                .Select(c => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Code + " - " + c.Name
                })
                .ToListAsync();

            var instructors =
                await _userManager.GetUsersInRoleAsync("Instructor");

            model.Instructors = instructors
                .OrderBy(u => u.Email)
                .Select(u => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = u.Id,
                    Text = u.Email ?? u.UserName ?? u.Id
                })
                .ToList();
        }
    }
}
