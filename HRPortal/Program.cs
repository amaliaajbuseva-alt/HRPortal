using HRPortal.Data;
using HRPortal.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using HRPortal.Services;

var builder = WebApplication.CreateBuilder(args);

// Добавляем контроллеры с представлениями
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// Регистрируем контекст базы данных
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// РЕГИСТРАЦИЯ IDENTITY - ЭТО САМОЕ ВАЖНОЕ!
builder.Services.AddIdentity<Employee, IdentityRole>(options =>
{
    // Настройки пароля (упрощаем для диплома)
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 3;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;

    // Настройки пользователя
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Добавляем сервисы для работы с cookie и аутентификацией
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAccessService, AccessService>();

var app = builder.Build();

// Настройка конвейера HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();  // ВАЖНО: сначала аутентификация
app.UseAuthorization();   // потом авторизация

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
//app.MapRazorPages();  // Нужно для страниц Identity

// Временное заполнение отделов (потом удалим или перенесём в DbInitializer)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (!db.Departments.Any())
    {
        db.Departments.AddRange(
            new Department { Name = "IT отдел" },
            new Department { Name = "Отдел продаж" },
            new Department { Name = "Бухгалтерия" },
            new Department { Name = "HR отдел" }
        );
        await db.SaveChangesAsync();
    }
}

// ВРЕМЕННО: добавляем тестовые данные (потом удалим или перенесём в отдельный файл)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    // Добавляем отделы, если их нет
    if (!db.Departments.Any())
    {
        db.Departments.AddRange(
            new Department { Name = "IT отдел" },
            new Department { Name = "Отдел продаж" },
            new Department { Name = "Бухгалтерия" },
            new Department { Name = "HR отдел" }
        );
        await db.SaveChangesAsync();
    }

    // Добавляем тестового сотрудника (если нет)
    if (!db.Employees.Any(e => e.Email == "ivan@company.com"))
    {
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Employee>>();
        var employee = new Employee
        {
            UserName = "ivan@company.com",
            Email = "ivan@company.com",
            FirstName = "Иван",
            LastName = "Петров",
            Position = "Разработчик",
            DepartmentId = db.Departments.First(d => d.Name == "IT отдел").Id,
            HireDate = new DateTime(2022, 1, 15)
        };
        await userManager.CreateAsync(employee, "Qq123456!");
    }
}

// Инициализация ролей и администратора
using (var scope = app.Services.CreateScope())
{
    await DbInitializer.InitializeAsync(scope.ServiceProvider);
}

app.Run();