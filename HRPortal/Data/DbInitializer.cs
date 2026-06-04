using Microsoft.AspNetCore.Identity;
using HRPortal.Models;

namespace HRPortal.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<Employee>>();
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

            // ===== 1. СОЗДАНИЕ РОЛЕЙ =====
            string[] roleNames = { "Admin", "HR", "Manager", "Employee" };
            foreach (var roleName in roleNames)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }

            // ===== 2. СОЗДАНИЕ АДМИНИСТРАТОРА =====
            var adminEmail = "admin@hrportal.local";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new Employee
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FirstName = "Администратор",
                    LastName = "Системы",
                    EmailConfirmed = true,
                    HireDate = DateTime.Now,
                    Position = "Администратор",
                    IsActive = true,
                    PersonnelNumber = "000001"
                };
                await userManager.CreateAsync(adminUser, "Admin123!");
                await userManager.AddToRoleAsync(adminUser, "Admin");
                await userManager.AddToRoleAsync(adminUser, "HR");
            }

            // ===== 3. СОЗДАНИЕ ОТДЕЛОВ =====
            if (!context.Departments.Any())
            {
                context.Departments.AddRange(
                    new Department { Name = "IT отдел" },
                    new Department { Name = "Отдел продаж" },
                    new Department { Name = "Бухгалтерия" },
                    new Department { Name = "HR отдел" },
                    new Department { Name = "Отдел маркетинга" },
                    new Department { Name = "Юридический отдел" }
                );
                await context.SaveChangesAsync();
            }

            // ===== 4. СОЗДАНИЕ РУКОВОДИТЕЛЕЙ И СОТРУДНИКОВ =====
            var itDept = context.Departments.FirstOrDefault(d => d.Name == "IT отдел");
            var salesDept = context.Departments.FirstOrDefault(d => d.Name == "Отдел продаж");
            var hrDept = context.Departments.FirstOrDefault(d => d.Name == "HR отдел");

            // Создаём руководителя IT отдела
            var itManagerEmail = "itmanager@hrportal.local";
            var itManager = await userManager.FindByEmailAsync(itManagerEmail);
            if (itManager == null && itDept != null)
            {
                itManager = new Employee
                {
                    UserName = itManagerEmail,
                    Email = itManagerEmail,
                    FirstName = "Сергей",
                    LastName = "Иванов",
                    Position = "Руководитель IT отдела",
                    DepartmentId = itDept.Id,
                    HireDate = DateTime.Now.AddYears(-3),
                    IsActive = true,
                    PersonnelNumber = "000002",
                    WorkPhone = "101"
                };
                await userManager.CreateAsync(itManager, "Manager123!");
                await userManager.AddToRoleAsync(itManager, "Manager");
                await userManager.AddToRoleAsync(itManager, "Employee");
            }

            // Создаём сотрудника IT отдела
            var devEmail = "developer@hrportal.local";
            var developer = await userManager.FindByEmailAsync(devEmail);
            if (developer == null && itDept != null && itManager != null)
            {
                developer = new Employee
                {
                    UserName = devEmail,
                    Email = devEmail,
                    FirstName = "Алексей",
                    LastName = "Петров",
                    Position = "Разработчик",
                    DepartmentId = itDept.Id,
                    ManagerId = itManager.Id,
                    HireDate = DateTime.Now.AddYears(-1),
                    IsActive = true,
                    PersonnelNumber = "000003",
                    WorkPhone = "102",
                    BirthDate = new DateTime(1995, 5, 15),
                    PassportData = "4010 123456",
                    Snils = "123-456-789 01",
                    Inn = "123456789012"
                };
                await userManager.CreateAsync(developer, "User123!");
                await userManager.AddToRoleAsync(developer, "Employee");
            }

            // Создаём HR-менеджера
            var hrEmail = "hr@hrportal.local";
            var hrUser = await userManager.FindByEmailAsync(hrEmail);
            if (hrUser == null && hrDept != null)
            {
                hrUser = new Employee
                {
                    UserName = hrEmail,
                    Email = hrEmail,
                    FirstName = "Елена",
                    LastName = "Смирнова",
                    Position = "HR-менеджер",
                    DepartmentId = hrDept.Id,
                    HireDate = DateTime.Now.AddYears(-2),
                    IsActive = true,
                    PersonnelNumber = "000004"
                };
                await userManager.CreateAsync(hrUser, "Hr123!");
                await userManager.AddToRoleAsync(hrUser, "HR");
                await userManager.AddToRoleAsync(hrUser, "Employee");
            }

            await context.SaveChangesAsync();
        }
    }
}