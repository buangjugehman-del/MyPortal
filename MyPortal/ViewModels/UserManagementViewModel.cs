namespace MyPortal.ViewModels
{
    public class UserManagementViewModel
    {
        public string Id { get; set; } = "";

        public string Email { get; set; } = "";

        public string Roles { get; set; } = "";

        public string Role { get; set; } = "";

        public bool IsActive { get; set; }
    }
}