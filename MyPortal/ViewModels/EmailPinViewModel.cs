
using System.ComponentModel.DataAnnotations;

namespace MyPortal.ViewModels
{
    public class EmailPinViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Please enter your 6-digit PIN.")]
        [RegularExpression(@"^\d{6}$",
            ErrorMessage = "The PIN must contain exactly 6 digits.")]
        public string Pin { get; set; } = "";
    }
}
