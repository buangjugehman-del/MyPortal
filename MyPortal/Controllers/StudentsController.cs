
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

                existingStudent.StudentNumber = student.StudentNumber;
                existingStudent.FirstName = student.FirstName;
                existingStudent.LastName = student.LastName;
                existingStudent.Email = student.Email;
                existingStudent.ContactNumber = student.ContactNumber;
                existingStudent.Program = student.Program;
                existingStudent.Status = student.Status;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Student updated successfully.";

                return RedirectToAction(nameof(Index));
            }

            return View(student);
        }

    }
}
