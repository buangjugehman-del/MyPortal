
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPortal.Data;

namespace MyPortal.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AuditLogsController : Controller
    {
        private readonly PostgreSqlDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public AuditLogsController(
            PostgreSqlDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(
            string? search,
            string? actionFilter,
            string? entityType)
        {
            var logsQuery = _context.AuditLogs.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                logsQuery = logsQuery.Where(log =>
                    log.EntityId.Contains(search) ||
                    (log.ChangeMetadata != null &&
                     log.ChangeMetadata.Contains(search)) ||
                    log.ActorUserId.Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(actionFilter))
            {
                logsQuery = logsQuery.Where(log =>
                    log.Action == actionFilter);
            }

            if (!string.IsNullOrWhiteSpace(entityType))
            {
                logsQuery = logsQuery.Where(log =>
                    log.EntityType == entityType);
            }

            var auditLogs = await logsQuery
                .OrderByDescending(log => log.Timestamp)
                .ToListAsync();

            var actorEmails = new Dictionary<string, string>();

            foreach (var actorId in auditLogs
                .Select(log => log.ActorUserId)
                .Distinct())
            {
                var user = await _userManager.FindByIdAsync(actorId);

                actorEmails[actorId] =
                    user?.Email ?? "Account no longer available";
            }

            ViewBag.ActorEmails = actorEmails;
            ViewBag.Search = search;
            ViewBag.SelectedAction = actionFilter;
            ViewBag.SelectedEntityType = entityType;

            return View(auditLogs);
        }
    }
}
