using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HRPortal.Data;
using HRPortal.Models;

namespace HRPortal.Controllers
{
    public class RegistrationController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<Employee> _userManager;
        private readonly SignInManager<Employee> _signInManager;

        public RegistrationController(ApplicationDbContext context, UserManager<Employee> userManager, SignInManager<Employee> signInManager)
        {
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // GET: Registration/Register
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // POST: Registration/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegistrationRequest model)
        {
            if (ModelState.IsValid)
            {
                // Проверяем, не зарегистрирован ли уже такой email
                var existingUser = await _userManager.FindByEmailAsync(model.Email);
                if (existingUser != null)
                {
                    ModelState.AddModelError("Email", "Пользователь с таким email уже существует");
                    return View(model);
                }

                // Сохраняем заявку
                model.CreatedAt = DateTime.Now;
                model.Status = RequestStatus.Pending;
                _context.RegistrationRequests.Add(model);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Ваша заявка на регистрацию отправлена! HR-менеджер рассмотрит её в ближайшее время.";
                return RedirectToAction("Index", "Home");
            }

            return View(model);
        }

        // GET: Registration/PendingRequests - для HR
        [Authorize(Roles = "Admin,HR")]
        public async Task<IActionResult> PendingRequests()
        {
            var requests = await _context.RegistrationRequests
                .Where(r => r.Status == RequestStatus.Pending)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(requests);
        }

        // POST: Registration/Approve
        [HttpPost]
        [Authorize(Roles = "Admin,HR")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var request = await _context.RegistrationRequests.FindAsync(id);
            if (request == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);

            // Создаём сотрудника
            var employee = new Employee
            {
                UserName = request.Email,
                Email = request.Email,
                FirstName = request.FirstName,
                LastName = request.LastName,
                Patronymic = request.Patronymic,
                Position = request.Position,
                WorkPhone = request.WorkPhone,
                PersonalPhone = request.PersonalPhone,
                Telegram = request.Telegram,
                BirthDate = request.BirthDate,
                PassportData = request.PassportData,
                Snils = request.Snils,
                Inn = request.Inn,
                MaritalStatus = request.MaritalStatus,
                Address = request.Address,
                HireDate = request.HireDate ?? DateTime.Now,
                WorkSchedule = request.WorkSchedule,
                EmploymentType = request.EmploymentType,
                RegistrationDate = DateTime.Now,
                IsApproved = true,
                IsActive = true,
                EmailConfirmed = true
            };

            // Создаём пользователя
            var result = await _userManager.CreateAsync(employee, request.Password);
            if (result.Succeeded)
            {
                // Назначаем роль Employee
                await _userManager.AddToRoleAsync(employee, "Employee");

                // Обновляем статус заявки
                request.Status = RequestStatus.Approved;
                request.ProcessedAt = DateTime.Now;
                request.ProcessedByHrId = currentUser?.Id;
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Сотрудник {employee.LastName} {employee.FirstName} успешно зарегистрирован!";
                return RedirectToAction(nameof(PendingRequests));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return RedirectToAction(nameof(PendingRequests));
        }

        // POST: Registration/Reject
        [HttpPost]
        [Authorize(Roles = "Admin,HR")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string reason)
        {
            var request = await _context.RegistrationRequests.FindAsync(id);
            if (request == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);

            request.Status = RequestStatus.Rejected;
            request.RejectionReason = reason;
            request.ProcessedAt = DateTime.Now;
            request.ProcessedByHrId = currentUser?.Id;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Заявка от {request.Email} отклонена";
            return RedirectToAction(nameof(PendingRequests));
        }

        // GET: Registration/AllRequests - история всех заявок
        [Authorize(Roles = "Admin,HR")]
        public async Task<IActionResult> AllRequests()
        {
            var requests = await _context.RegistrationRequests
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(requests);
        }
    }
}