
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPortal.Data;
using MyPortal.Models;

namespace MyPortal.Controllers
{
    [Authorize(Roles = "Registrar")]
    public class StudentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StudentsController(ApplicationDbContext context)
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
                _context.Students.Add(student);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Student added successfully.";

                return RedirectToAction(nameof(Index));
            }

            return View(student);
        }
    }
}
