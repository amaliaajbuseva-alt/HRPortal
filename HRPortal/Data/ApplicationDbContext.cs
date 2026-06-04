using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using HRPortal.Models;

namespace HRPortal.Data
{
    public class ApplicationDbContext : IdentityDbContext<Employee>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // ===== ЭТИ ТРИ СТРОЧКИ ОБЯЗАТЕЛЬНЫ =====
        public DbSet<Employee> Employees { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<LeaveRequest> LeaveRequests { get; set; }
        public DbSet<RegistrationRequest> RegistrationRequests { get; set; }
        // =======================================

        // Если добавили TaskItem, то и его тоже
        public DbSet<TaskItem> Tasks { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Связь: сотрудник - руководитель (БЕЗ каскадного удаления)
            builder.Entity<Employee>()
                .HasOne(e => e.Manager)
                .WithMany(m => m.Subordinates)
                .HasForeignKey(e => e.ManagerId)
                .OnDelete(DeleteBehavior.Restrict);  // Изменено с SetNull на Restrict

            // Связь: сотрудник - отдел (БЕЗ каскадного удаления)
            builder.Entity<Employee>()
                .HasOne(e => e.Department)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);

            // Настройка decimal поля Rate
            builder.Entity<Employee>()
                .Property(e => e.Rate)
                .HasPrecision(5, 2);  // 5 цифр всего, 2 после запятой
        }
    }
}