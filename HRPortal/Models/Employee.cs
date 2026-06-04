using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace HRPortal.Models
{
    public class Employee : IdentityUser
    {
        // ===== ОСНОВНАЯ ИНФОРМАЦИЯ (видят все) =====
        [Required]
        [Display(Name = "Фамилия")]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Имя")]
        public string FirstName { get; set; } = string.Empty;

        [Display(Name = "Отчество")]
        public string? Patronymic { get; set; }

        [Display(Name = "Должность")]
        public string? Position { get; set; }

        // ===== КОНТАКТЫ (сотрудник может редактировать сам) =====
        [Display(Name = "Рабочий телефон")]
        [Phone]
        public string? WorkPhone { get; set; }

        [Display(Name = "Личный телефон")]
        [Phone]
        public string? PersonalPhone { get; set; }

        [Display(Name = "Telegram")]
        public string? Telegram { get; set; }

        // ===== ПЕРСОНАЛЬНЫЕ ДАННЫЕ (только Admin/HR) =====
        [Display(Name = "Дата рождения")]
        [DataType(DataType.Date)]
        public DateTime? BirthDate { get; set; }

        [Display(Name = "Паспортные данные")]
        public string? PassportData { get; set; }

        [Display(Name = "СНИЛС")]
        public string? Snils { get; set; }

        [Display(Name = "ИНН")]
        public string? Inn { get; set; }

        [Display(Name = "Семейное положение")]
        public string? MaritalStatus { get; set; }

        [Display(Name = "Адрес регистрации")]
        public string? Address { get; set; }

        // ===== ТРУДОВАЯ ИНФОРМАЦИЯ (доступна руководителям и выше) =====
        [Display(Name = "Дата приема на работу")]
        [DataType(DataType.Date)]
        public DateTime? HireDate { get; set; }

        [Display(Name = "Дата увольнения")]
        [DataType(DataType.Date)]
        public DateTime? TerminationDate { get; set; }

        [Display(Name = "Табельный номер")]
        public string? PersonnelNumber { get; set; }

        [Display(Name = "График работы")]
        public string? WorkSchedule { get; set; }  // 5/2, 2/2, гибкий и т.д.

        [Display(Name = "Ставка")]
        [Range(0, 2)]
        public decimal? Rate { get; set; }  // 1.0 = полная ставка, 0.5 = полставки

        [Display(Name = "Форма занятости")]
        public string? EmploymentType { get; set; }  // Полная, частичная, удалённая

        // ===== ОРГАНИЗАЦИОННАЯ СТРУКТУРА =====
        [Display(Name = "Отдел")]
        public int? DepartmentId { get; set; }
        public Department? Department { get; set; }

        [Display(Name = "Непосредственный руководитель")]
        public string? ManagerId { get; set; }
        public Employee? Manager { get; set; }

        // Подчинённые
        public ICollection<Employee>? Subordinates { get; set; }

        // ===== СТАТУС =====
        [Display(Name = "Активен")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Аватар")]
        public string? AvatarUrl { get; set; }

        // ===== ВСПОМОГАТЕЛЬНЫЕ ПОЛЯ =====
        [Display(Name = "Комментарий")]
        public string? Comment { get; set; }

        [Display(Name = "Подтверждён HR")]
        public bool IsApproved { get; set; } = false;

        [Display(Name = "Дата регистрации")]
        public DateTime? RegistrationDate { get; set; }

        [Display(Name = "Комментарий HR")]
        public string? HrComment { get; set; }

        // Полное имя
        [Display(Name = "ФИО")]
        public string FullName => $"{LastName} {FirstName} {Patronymic}".Trim();
    }
}