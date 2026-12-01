
using System.ComponentModel.DataAnnotations;

namespace MyPortal.Models
{
    public class AuditLog
    {
        public int Id { get; set; }

        [Required]
        public string ActorUserId { get; set; } = "";

        [Required]
        [StringLength(50)]
        public string Action { get; set; } = "";

        [Required]
        [StringLength(100)]
        public string EntityType { get; set; } = "";

        [Required]
        [StringLength(100)]
        public string EntityId { get; set; } = "";

        [Required]
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        public string? ChangeMetadata { get; set; }
    }
}
