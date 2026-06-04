using HRPortal.Data;
using HRPortal.Extensions;
using HRPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRPortal.Controllers
{
    [Authorize]
    public class TasksController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<Employee> _userManager;

        public TasksController(ApplicationDbContext context, UserManager<Employee> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            List<TaskItem> tasks;

            if (User.IsInRole("Admin") || User.IsInRole("HR"))
            {
                tasks = await _context.Tasks
                    .Include(t => t.CreatedBy)
                    .Include(t => t.AssignedTo)
                    .OrderByDescending(t => t.CreatedAt)
                    .ToListAsync();
            }
            else if (User.IsInRole("Manager") && currentUser != null)
            {
                var subordinateIds = await _context.Employees
                    .Where(e => e.ManagerId != null && e.ManagerId == currentUser.Id && e.IsActive)
                    .Select(e => e.Id)
                    .ToListAsync();
                subordinateIds.Add(currentUser.Id);

                tasks = await _context.Tasks
                    .Include(t => t.CreatedBy)
                    .Include(t => t.AssignedTo)
                    .Where(t => subordinateIds.Contains(t.AssignedToId) || t.CreatedById == currentUser.Id)
                    .OrderByDescending(t => t.CreatedAt)
                    .ToListAsync();
            }
            else if (currentUser != null)
            {
                string userId = currentUser.Id;
                tasks = await _context.Tasks
                    .Include(t => t.CreatedBy)
                    .Include(t => t.AssignedTo)
                    .Where(t => t.AssignedToId == userId || t.CreatedById == userId)
                    .OrderByDescending(t => t.CreatedAt)
                    .ToListAsync();
            }
            else
            {
                tasks = new List<TaskItem>();
            }

            return View(tasks);
        }

        // GET: Tasks/Create - исправлен
        public async Task<IActionResult> Create()
        {
            var currentUser = await _userManager.GetUserAsync(User);

            // Создаём SelectList для выпадающего списка
            List<Employee> employees = new List<Employee>();

            if (User.IsInRole("Admin") || User.IsInRole("HR"))
            {
                employees = await _context.Employees
                    .Where(e => e.IsActive)
                    .OrderBy(e => e.LastName)
                    .ToListAsync();
            }
            else if (User.IsInRole("Manager") && currentUser != null)
            {
                var subordinates = await _context.Employees
                    .Where(e => e.ManagerId != null && e.ManagerId == currentUser.Id && e.IsActive)
                    .ToListAsync();
                employees = subordinates;
                employees.Add(currentUser);
                employees = employees.OrderBy(e => e.LastName).ToList();
            }
            else if (currentUser != null)
            {
                employees = new List<Employee> { currentUser };
            }

            // Преобразуем в SelectList для удобства в представлении
            ViewBag.EmployeesList = new SelectList(employees, "Id", "FullName");

            return View();
        }

        // POST: Tasks/Create - исправлен
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TaskItem task)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            ModelState.Remove("CreatedBy");
            ModelState.Remove("AssignedTo");

            if (ModelState.IsValid)
            {
                task.CreatedById = currentUser?.Id;
                task.CreatedAt = DateTime.Now;
                task.Status = TaskItemStatus.Pending;

                _context.Add(task);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            // При ошибке повторно загружаем список сотрудников
            List<Employee> employees = new List<Employee>();

            if (User.IsInRole("Admin") || User.IsInRole("HR"))
            {
                employees = await _context.Employees
                    .Where(e => e.IsActive)
                    .OrderBy(e => e.LastName)
                    .ToListAsync();
            }
            else if (User.IsInRole("Manager") && currentUser != null)
            {
                var subordinates = await _context.Employees
                    .Where(e => e.ManagerId != null && e.ManagerId == currentUser.Id && e.IsActive)
                    .ToListAsync();
                employees = subordinates;
                employees.Add(currentUser);
                employees = employees.OrderBy(e => e.LastName).ToList();
            }
            else if (currentUser != null)
            {
                employees = new List<Employee> { currentUser };
            }

            ViewBag.EmployeesList = new SelectList(employees, "Id", "FullName");

            return View(task);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var task = await _context.Tasks.FindAsync(id);
            if (task == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);

            if (!User.IsInRole("Admin") && !User.IsInRole("HR") && task.CreatedById != currentUser?.Id)
            {
                if (!(User.IsInRole("Manager") && task.AssignedTo?.ManagerId == currentUser?.Id))
                {
                    return Forbid();
                }
            }

            ViewBag.EmployeesList = new SelectList(await _context.Employees.Where(e => e.IsActive).ToListAsync(), "Id", "FullName");
            ViewBag.StatusList = Enum.GetValues(typeof(TaskItemStatus)).Cast<TaskItemStatus>();
            ViewBag.PriorityList = Enum.GetValues(typeof(TaskPriority)).Cast<TaskPriority>();

            return View(task);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, TaskItem task)
        {
            if (id != task.Id) return NotFound();

            var existing = await _context.Tasks.FindAsync(id);
            if (existing == null) return NotFound();

            if (ModelState.IsValid)
            {
                existing.Title = task.Title;
                existing.Description = task.Description;
                existing.AssignedToId = task.AssignedToId;
                existing.Deadline = task.Deadline;
                existing.Priority = task.Priority;
                existing.Status = task.Status;

                if (task.Status == TaskItemStatus.Completed)
                {
                    existing.CompletedAt = DateTime.Now;
                }

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.EmployeesList = new SelectList(await _context.Employees.Where(e => e.IsActive).ToListAsync(), "Id", "FullName");
            ViewBag.StatusList = Enum.GetValues(typeof(TaskItemStatus)).Cast<TaskItemStatus>();
            ViewBag.PriorityList = Enum.GetValues(typeof(TaskPriority)).Cast<TaskPriority>();

            return View(task);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, TaskItemStatus status)
        {
            var task = await _context.Tasks.FindAsync(id);
            if (task == null) return NotFound();

            task.Status = status;
            if (status == TaskItemStatus.Completed)
            {
                task.CompletedAt = DateTime.Now;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}