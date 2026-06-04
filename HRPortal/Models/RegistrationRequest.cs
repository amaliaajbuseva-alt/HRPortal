using System.ComponentModel.DataAnnotations;

namespace HRPortal.Models
{
    public class RegistrationRequest
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Email")]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Пароль")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        // ===== ОСНОВНАЯ ИНФОРМАЦИЯ =====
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

        // ===== КОНТАКТЫ =====
        [Display(Name = "Рабочий телефон")]
        [Phone]
        public string? WorkPhone { get; set; }

        [Display(Name = "Личный телефон")]
        [Phone]
        public string? PersonalPhone { get; set; }

        [Display(Name = "Telegram")]
        public string? Telegram { get; set; }

        // ===== ПЕРСОНАЛЬНЫЕ ДАННЫЕ =====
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

        // ===== ТРУДОВАЯ ИНФОРМАЦИЯ =====
        [Display(Name = "Дата приема на работу")]
        [DataType(DataType.Date)]
        public DateTime? HireDate { get; set; }

        [Display(Name = "Желаемый отдел")]
        public string? DesiredDepartment { get; set; }

        [Display(Name = "График работы")]
        public string? WorkSchedule { get; set; }

        [Display(Name = "Форма занятости")]
        public string? EmploymentType { get; set; }

        // ===== СТАТУС ЗАЯВКИ =====
        public RequestStatus Status { get; set; } = RequestStatus.Pending;

        public string? RejectionReason { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? ProcessedAt { get; set; }

        public string? ProcessedByHrId { get; set; }
        public Employee? ProcessedByHr { get; set; }
    }

    public enum RequestStatus
    {
        [Display(Name = "Ожидает проверки")]
        Pending,
        [Display(Name = "Одобрена")]
        Approved,
        [Display(Name = "Отклонена")]
        Rejected
    }
}