using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MyPortal.ViewModels
{
    public class EnrollmentCreateViewModel
    {
        [Required(ErrorMessage = "Please select a student.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid student.")]
        [Display(Name = "Student")]
        public int? StudentId { get; set; }

        [Required(ErrorMessage = "Please select a class offering.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid class offering.")]
        [Display(Name = "Class Offering")]
        public int? ClassOfferingId { get; set; }

        public List<SelectListItem> Students { get; set; } = new();

        public List<SelectListItem> ClassOfferings { get; set; } = new();
    }
}