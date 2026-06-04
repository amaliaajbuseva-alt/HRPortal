using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HRPortal.Data;
using HRPortal.Models;
using HRPortal.Services;  // Добавляем для AccessService
using Microsoft.AspNetCore.Identity;

namespace HRPortal.Controllers
{
    [Authorize]
    public class EmployeesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAccessService _accessService;
        private readonly UserManager<Employee> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public EmployeesController(ApplicationDbContext context, IAccessService accessService, UserManager<Employee> userManager, RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _accessService = accessService;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // GET: Employees - список всех сотрудников с поиском
        // GET: Employees - список всех сотрудников с поиском
        public async Task<IActionResult> Index(string searchString)
        {
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
            {
                return Challenge();
            }

            var employees = _context.Employees
                .Include(e => e.Department)
                .Include(e => e.Manager)
                .AsQueryable();

            // Поиск по сотрудникам
            if (!string.IsNullOrEmpty(searchString))
            {
                employees = employees.Where(e =>
                    e.LastName.Contains(searchString) ||
                    e.FirstName.Contains(searchString) ||
                    (e.Patronymic != null && e.Patronymic.Contains(searchString)) ||
                    (e.Position != null && e.Position.Contains(searchString)) ||
                    (e.Department != null && e.Department.Name.Contains(searchString)));
            }

            // Фильтрация по правам доступа
            if (!User.IsInRole("Admin") && !User.IsInRole("HR"))
            {
                if (User.IsInRole("Manager") && currentUser.DepartmentId != null)
                {
                    int deptId = currentUser.DepartmentId.Value;
                    employees = employees.Where(e => e.DepartmentId == deptId);
                }
                else if (!User.IsInRole("Manager"))
                {
                    string userId = currentUser.Id;
                    employees = employees.Where(e => e.Id == userId);
                }
            }

            ViewBag.SearchString = searchString;
            return View(await employees.ToListAsync());
        }

        // GET: Employees/Details/5 - карточка сотрудника
        public async Task<IActionResult> Details(string id)
        {
            if (id == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            var employee = await _context.Employees
                .Include(e => e.Department)
                .Include(e => e.Manager)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null) return NotFound();

            // Проверка прав на просмотр
            if (!_accessService.CanViewEmployee(currentUser, employee))
                return Forbid();

            // Передаём информацию о правах в представление
            ViewBag.CanViewPersonalData = _accessService.CanViewPersonalData(currentUser, employee);
            ViewBag.CanEdit = _accessService.CanEditEmployee(currentUser, employee);
            ViewBag.IsOwnProfile = currentUser?.Id == employee.Id;

            // Добавляем флаг для руководителя
            ViewBag.IsManager = User.IsInRole("Manager");
            ViewBag.IsHR = User.IsInRole("HR");
            ViewBag.IsAdmin = User.IsInRole("Admin");

            return View(employee);
        }

        // GET: Employees/Edit/5 - редактирование сотрудника
        public async Task<IActionResult> Edit(string id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var employee = await _context.Employees.FindAsync(id);

            if (employee == null) return NotFound();

            if (!_accessService.CanEditEmployee(currentUser, employee))
                return Forbid();

            // Загружаем отделы
            ViewBag.Departments = await _context.Departments
                .OrderBy(d => d.Name)
                .ToListAsync();

            // Загружаем ТОЛЬКО РУКОВОДИТЕЛЕЙ (сотрудники, у которых есть подчинённые ИЛИ роль Manager)
            var allEmployees = await _context.Employees
                .Where(e => e.IsActive && e.Id != employee.Id)
                .ToListAsync();

            // Находим ID сотрудников, у которых есть подчинённые
            var employeesWithSubordinates = await _context.Employees
                .Where(e => e.ManagerId != null && e.IsActive)
                .Select(e => e.ManagerId)
                .Distinct()
                .ToListAsync();

            // Получаем пользователей с ролью Manager
            var usersInManagerRole = new List<string>();
            if (User.IsInRole("Admin") || User.IsInRole("HR"))
            {
                var managers = await _userManager.GetUsersInRoleAsync("Manager");
                usersInManagerRole = managers.Select(m => m.Id).ToList();
            }

            // Фильтруем: только те, у кого есть подчинённые ИЛИ роль Manager
            var potentialManagers = allEmployees
                .Where(e => employeesWithSubordinates.Contains(e.Id) || usersInManagerRole.Contains(e.Id))
                .OrderBy(e => e.LastName)
                .ThenBy(e => e.FirstName)
                .Select(e => new {
                    e.Id,
                    FullName = e.LastName + " " + e.FirstName + " " + (e.Patronymic ?? ""),
                    Position = e.Position ?? ""
                })
                .ToList();

            ViewBag.Managers = potentialManagers;

            return View(employee);
        }

        // POST: Employees/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, Employee employee)
        {
            if (id != employee.Id) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            var existing = await _context.Employees.FindAsync(id);

            if (existing == null) return NotFound();
            if (!_accessService.CanEditEmployee(currentUser, existing)) return Forbid();

            if (ModelState.IsValid)
            {
                try
                {
                    // ===== ОСНОВНЫЕ ПОЛЯ (доступны всем, кто может редактировать) =====
                    existing.FirstName = employee.FirstName;
                    existing.LastName = employee.LastName;
                    existing.Patronymic = employee.Patronymic;
                    existing.Position = employee.Position;
                    existing.WorkPhone = employee.WorkPhone;

                    // ===== КОНТАКТЫ (сотрудник может редактировать сам) =====
                    if (currentUser.Id == existing.Id || User.IsInRole("Admin") || User.IsInRole("HR"))
                    {
                        existing.PersonalPhone = employee.PersonalPhone;
                        existing.Telegram = employee.Telegram;
                    }

                    // ===== ТОЛЬКО ADMIN/HR МОГУТ РЕДАКТИРОВАТЬ (личные и трудовые данные) =====
                    if (User.IsInRole("Admin") || User.IsInRole("HR"))
                    {
                        existing.BirthDate = employee.BirthDate;
                        existing.PassportData = employee.PassportData;
                        existing.Snils = employee.Snils;
                        existing.Inn = employee.Inn;
                        existing.MaritalStatus = employee.MaritalStatus;
                        existing.Address = employee.Address;
                        existing.HireDate = employee.HireDate;
                        existing.TerminationDate = employee.TerminationDate;
                        existing.PersonnelNumber = employee.PersonnelNumber;
                        existing.WorkSchedule = employee.WorkSchedule;
                        existing.Rate = employee.Rate;
                        existing.EmploymentType = employee.EmploymentType;
                        existing.DepartmentId = employee.DepartmentId;
                        existing.ManagerId = employee.ManagerId;
                        existing.IsActive = employee.IsActive;
                        existing.Comment = employee.Comment;
                    }
                    // ===== РУКОВОДИТЕЛЬ МОЖЕТ МЕНЯТЬ ДОЛЖНОСТЬ И ОТДЕЛ ПОДЧИНЁННЫМ =====
                    else if (User.IsInRole("Manager") && existing.ManagerId == currentUser.Id)
                    {
                        existing.Position = employee.Position;
                        existing.DepartmentId = employee.DepartmentId;
                    }

                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Details), new { id = existing.Id });
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EmployeeExists(employee.Id)) return NotFound();
                    throw;
                }
            }

            ViewBag.Departments = await _context.Departments.ToListAsync();
            ViewBag.Managers = await _context.Employees
                .Where(e => e.IsActive && e.Id != employee.Id)
                .ToListAsync();
            return View(employee);
        }

        // GET: Employees/Create - создание нового сотрудника (только Admin/HR)
        [Authorize(Roles = "Admin,HR")]
        public IActionResult Create()
        {
            ViewBag.Departments = _context.Departments.ToList();
            ViewBag.Managers = _context.Employees.Where(e => e.IsActive).ToList();
            return View();
        }

        // POST: Employees/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,HR")]
        public async Task<IActionResult> Create([Bind("FirstName,LastName,Patronymic,Position,Email,WorkPhone,DepartmentId,ManagerId,HireDate,IsActive")] Employee employee, string password)
        {
            if (ModelState.IsValid)
            {
                employee.UserName = employee.Email;
                employee.EmailConfirmed = true;

                var result = await _userManager.CreateAsync(employee, password);
                if (result.Succeeded)
                {
                    // Назначаем роль "Employee" по умолчанию
                    await _userManager.AddToRoleAsync(employee, "Employee");
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            ViewBag.Departments = _context.Departments.ToList();
            ViewBag.Managers = _context.Employees.Where(e => e.IsActive).ToList();
            return View(employee);
        }

        // GET: Employees/EditProfile - редактирование своего профиля (только контакты)
        public async Task<IActionResult> EditProfile()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            return View(currentUser);
        }

        // POST: Employees/EditProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(Employee model)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            if (ModelState.IsValid)
            {
                // Обновляем только контактные данные (сотрудник может редактировать только это)
                currentUser.WorkPhone = model.WorkPhone;
                currentUser.PersonalPhone = model.PersonalPhone;
                currentUser.Telegram = model.Telegram;

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Ваши контактные данные успешно обновлены!";
                return RedirectToAction(nameof(Details), new { id = currentUser.Id });
            }

            return View(model);
        }

        private bool EmployeeExists(string id)
        {
            return _context.Employees.Any(e => e.Id == id);
        }

        // GET: Employees/ManageRoles/id - управление ролями сотрудника
        [Authorize(Roles = "Admin,HR")]
        public async Task<IActionResult> ManageRoles(string id)
        {
            var employee = await _userManager.FindByIdAsync(id);
            if (employee == null) return NotFound();

            var allRoles = await _roleManager.Roles.ToListAsync();
            var userRoles = await _userManager.GetRolesAsync(employee);

            var model = new ManageRolesViewModel
            {
                UserId = employee.Id,
                UserName = employee.Email,
                AllRoles = allRoles.Select(r => new RoleCheckbox
                {
                    RoleId = r.Id,
                    RoleName = r.Name,
                    IsSelected = userRoles.Contains(r.Name)
                }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,HR")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManageRoles(ManageRolesViewModel model)
        {
            var employee = await _userManager.FindByIdAsync(model.UserId);
            if (employee == null) return NotFound();

            var userRoles = await _userManager.GetRolesAsync(employee);
            var rolesToAdd = model.AllRoles.Where(r => r.IsSelected && !userRoles.Contains(r.RoleName)).Select(r => r.RoleName).ToList();
            var rolesToRemove = model.AllRoles.Where(r => !r.IsSelected && userRoles.Contains(r.RoleName)).Select(r => r.RoleName).ToList();

            await _userManager.AddToRolesAsync(employee, rolesToAdd);
            await _userManager.RemoveFromRolesAsync(employee, rolesToRemove);

            return RedirectToAction(nameof(Details), new { id = model.UserId });
        }



        // ViewModel для управления ролями
        public class ManageRolesViewModel
        {
            public string UserId { get; set; }
            public string UserName { get; set; }
            public List<RoleCheckbox> AllRoles { get; set; }
        }

        public class RoleCheckbox
        {
            public string RoleId { get; set; }
            public string RoleName { get; set; }
            public bool IsSelected { get; set; }
        }
    }
}