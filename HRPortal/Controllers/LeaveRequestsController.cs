using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HRPortal.Data;
using HRPortal.Models;
using Microsoft.AspNetCore.Identity;

namespace HRPortal.Controllers
{
    [Authorize]
    public class LeaveRequestsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<Employee> _userManager;

        public LeaveRequestsController(ApplicationDbContext context, UserManager<Employee> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Мои заявки (для сотрудника)
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var requests = await _context.LeaveRequests
                .Include(r => r.Employee)
                .Where(r => r.EmployeeId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
            return View(requests);
        }

        // Заявки на согласование (для руководителей и HR)
        [Authorize(Roles = "Manager,Admin,HR")]
        public async Task<IActionResult> PendingApprovals()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            List<LeaveRequest> pendingRequests;

            if (User.IsInRole("Admin") || User.IsInRole("HR"))
            {
                // Admin/HR видят все заявки, согласованные руководителем
                pendingRequests = await _context.LeaveRequests
                    .Include(r => r.Employee)
                    .ThenInclude(e => e.Manager)
                    .Where(r => r.Status == LeaveRequestStatus.ApprovedByManager)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync();
            }
            else if (User.IsInRole("Manager"))
            {
                // Руководитель видит заявки своих подчинённых
                var subordinateIds = await _context.Employees
                    .Where(e => e.ManagerId != null && e.ManagerId == currentUser.Id)
                    .Select(e => e.Id)
                    .ToListAsync();

                pendingRequests = await _context.LeaveRequests
                    .Include(r => r.Employee)
                    .Where(r => subordinateIds.Contains(r.EmployeeId) && r.Status == LeaveRequestStatus.Pending)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync();
            }
            else
            {
                pendingRequests = new List<LeaveRequest>();
            }

            return View(pendingRequests);
        }

        // Форма создания заявки
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LeaveRequest request)
        {
            ModelState.Remove("Employee");
            ModelState.Remove("EmployeeId");

            if (ModelState.IsValid)
            {
                if (request.EndDate < request.StartDate)
                {
                    ModelState.AddModelError("EndDate", "Дата окончания не может быть раньше даты начала");
                    return View(request);
                }

                request.EmployeeId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                request.CreatedAt = DateTime.Now;
                request.Status = LeaveRequestStatus.Pending;

                _context.Add(request);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(request);
        }

        // Согласование заявки руководителем
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Manager,Admin,HR")]
        public async Task<IActionResult> ApproveByManager(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var request = await _context.LeaveRequests
                .Include(r => r.Employee)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null) return NotFound();

            // Проверка: руководитель ли текущий пользователь для этого сотрудника
            if (!User.IsInRole("Admin") && !User.IsInRole("HR"))
            {
                if (request.Employee?.ManagerId != currentUser.Id)
                {
                    return Forbid();
                }
            }

            if (request.Status == LeaveRequestStatus.Pending)
            {
                request.Status = LeaveRequestStatus.ApprovedByManager;
                request.ApprovedByManagerId = currentUser.Id;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(PendingApprovals));
        }

        // Отклонение заявки
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Manager,Admin,HR")]
        public async Task<IActionResult> Reject(int id, string reason)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var request = await _context.LeaveRequests
                .Include(r => r.Employee)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null) return NotFound();

            // Проверка прав
            if (!User.IsInRole("Admin") && !User.IsInRole("HR"))
            {
                if (request.Employee?.ManagerId != currentUser.Id)
                {
                    return Forbid();
                }
            }

            if (request.Status == LeaveRequestStatus.Pending || request.Status == LeaveRequestStatus.ApprovedByManager)
            {
                request.Status = LeaveRequestStatus.Rejected;
                request.RejectionReason = reason;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(PendingApprovals));
        }

        // Окончательное утверждение HR
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,HR")]
        public async Task<IActionResult> FinalApprove(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var request = await _context.LeaveRequests.FindAsync(id);

            if (request == null) return NotFound();

            if (request.Status == LeaveRequestStatus.ApprovedByManager)
            {
                request.Status = LeaveRequestStatus.Approved;
                request.ApprovedByHrId = currentUser.Id;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(PendingApprovals));
        }

        // Отмена заявки сотрудником
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var request = await _context.LeaveRequests.FindAsync(id);

            if (request != null && request.EmployeeId == userId && request.Status == LeaveRequestStatus.Pending)
            {
                request.Status = LeaveRequestStatus.Rejected;
                request.RejectionReason = "Отменено сотрудником";
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        // Детали заявки
        public async Task<IActionResult> Details(int id)
        {
            var request = await _context.LeaveRequests
                .Include(r => r.Employee)
                .Include(r => r.ApprovedByManager)
                .Include(r => r.ApprovedByHr)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null) return NotFound();

            return View(request);
        }
    }
}