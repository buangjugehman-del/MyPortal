
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPortal.Data;
using MyPortal.ViewModels;

namespace MyPortal.Controllers
{
    [Authorize(Roles = "Admin,Registrar,Instructor")]
    public class ReportsController : Controller
    {
        private readonly PostgreSqlDbContext _context;

        public ReportsController(PostgreSqlDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(ReportsViewModel model)
        {
            // Instructors can only access Academic Performance reports.
            if (User.IsInRole("Instructor"))
            {
                model.ReportType = "AcademicPerformance";
            }

            if (model.ReportType != "Students" &&
                model.ReportType != "Enrollments" &&
                model.ReportType != "AcademicPerformance")
            {
                return BadRequest();
            }

            // STUDENT REPORT
            if (model.ReportType == "Students")
            {
                if (User.IsInRole("Instructor"))
                    return Forbid();

                var studentsQuery = _context.Students
                    .AsNoTracking()
                    .AsQueryable();

                if (!string.IsNullOrWhiteSpace(model.SearchTerm))
                {
                    var search = model.SearchTerm.Trim();

                    studentsQuery = studentsQuery.Where(s =>
                        s.StudentNumber.Contains(search) ||
                        s.FirstName.Contains(search) ||
                        s.LastName.Contains(search) ||
                        (s.Email != null && s.Email.Contains(search)));
                }

                if (!string.IsNullOrWhiteSpace(model.Program))
                {
                    studentsQuery = studentsQuery.Where(s =>
                        s.Program == model.Program);
                }

                if (!string.IsNullOrWhiteSpace(model.Status))
                {
                    studentsQuery = studentsQuery.Where(s =>
                        s.Status == model.Status);
                }

                model.Students = await studentsQuery
                    .OrderBy(s => s.LastName)
                    .ThenBy(s => s.FirstName)
                    .ToListAsync();
            }

            // ENROLLMENT REPORT
            else if (model.ReportType == "Enrollments")
            {
                if (User.IsInRole("Instructor"))
                    return Forbid();

                var enrollmentsQuery = _context.Enrollments
                    .AsNoTracking()
                    .Include(e => e.Student)
                    .Include(e => e.Course)
                    .Include(e => e.ClassOffering)
                    .AsQueryable();

                if (!string.IsNullOrWhiteSpace(model.SearchTerm))
                {
                    var search = model.SearchTerm.Trim();

                    enrollmentsQuery = enrollmentsQuery.Where(e =>
                        (e.Student != null &&
                         (e.Student.StudentNumber.Contains(search) ||
                          e.Student.FirstName.Contains(search) ||
                          e.Student.LastName.Contains(search))) ||
                        (e.Course != null &&
                         (e.Course.Code.Contains(search) ||
                          e.Course.Name.Contains(search))));
                }

                if (!string.IsNullOrWhiteSpace(model.AcademicYear))
                {
                    enrollmentsQuery = enrollmentsQuery.Where(e =>
                        e.AcademicYear == model.AcademicYear);
                }

                if (!string.IsNullOrWhiteSpace(model.Term))
                {
                    enrollmentsQuery = enrollmentsQuery.Where(e =>
                        e.Term == model.Term);
                }

                if (!string.IsNullOrWhiteSpace(model.Status))
                {
                    enrollmentsQuery = enrollmentsQuery.Where(e =>
                        e.Status == model.Status);
                }

                model.Enrollments = await enrollmentsQuery
                    .OrderBy(e => e.Student!.LastName)
                    .ThenBy(e => e.Course!.Code)
                    .ToListAsync();
            }

            // ACADEMIC PERFORMANCE REPORT
            else if (model.ReportType == "AcademicPerformance")
            {
                var gradesQuery = _context.Grades
                    .AsNoTracking()
                    .Include(g => g.Enrollment)
                        .ThenInclude(e => e!.Student)
                    .Include(g => g.Enrollment)
                        .ThenInclude(e => e!.Course)
                    .Include(g => g.Enrollment)
                        .ThenInclude(e => e!.ClassOffering)
                    .AsQueryable();

                // Restrict instructors to their assigned classes.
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

                if (!string.IsNullOrWhiteSpace(model.SearchTerm))
                {
                    var search = model.SearchTerm.Trim();

                    gradesQuery = gradesQuery.Where(g =>
                        g.Enrollment != null &&
                        g.Enrollment.Student != null &&
                        (g.Enrollment.Student.StudentNumber.Contains(search) ||
                         g.Enrollment.Student.FirstName.Contains(search) ||
                         g.Enrollment.Student.LastName.Contains(search)));
                }

                if (!string.IsNullOrWhiteSpace(model.AcademicYear))
                {
                    gradesQuery = gradesQuery.Where(g =>
                        g.Enrollment != null &&
                        g.Enrollment.AcademicYear == model.AcademicYear);
                }

                if (!string.IsNullOrWhiteSpace(model.Term))
                {
                    gradesQuery = gradesQuery.Where(g =>
                        g.Enrollment != null &&
                        g.Enrollment.Term == model.Term);
                }

                if (!string.IsNullOrWhiteSpace(model.Program))
                {
                    gradesQuery = gradesQuery.Where(g =>
                        g.Enrollment != null &&
                        g.Enrollment.Student != null &&
                        g.Enrollment.Student.Program == model.Program);
                }

                if (!string.IsNullOrWhiteSpace(model.Status))
                {
                    gradesQuery = gradesQuery.Where(g =>
                        g.Enrollment != null &&
                        g.Enrollment.Status == model.Status);
                }

                if (!string.IsNullOrWhiteSpace(model.Period))
                {
                    gradesQuery = gradesQuery.Where(g =>
                        g.Period == model.Period);
                }

                model.Grades = await gradesQuery
                    .OrderBy(g => g.Enrollment!.Student!.LastName)
                    .ThenBy(g => g.Period)
                    .ToListAsync();
            }

            return View(model);
        }
    }
}
