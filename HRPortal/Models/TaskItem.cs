using System.ComponentModel.DataAnnotations;

namespace HRPortal.Models
{
    public class TaskItem
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Введите название задачи")]
        [Display(Name = "Название задачи")]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "Описание")]
        [DataType(DataType.MultilineText)]
        public string? Description { get; set; }

        public string? CreatedById { get; set; }
        public Employee? CreatedBy { get; set; }

        [Required(ErrorMessage = "Выберите исполнителя")]
        public string? AssignedToId { get; set; }
        public Employee? AssignedTo { get; set; }

        [Display(Name = "Дедлайн")]
        [DataType(DataType.DateTime)]
        public DateTime? Deadline { get; set; }

        [Display(Name = "Статус")]
        public TaskItemStatus Status { get; set; } = TaskItemStatus.Pending;

        [Display(Name = "Приоритет")]
        public TaskPriority Priority { get; set; } = TaskPriority.Medium;

        [Display(Name = "Дата создания")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "Дата выполнения")]
        public DateTime? CompletedAt { get; set; }
    }

    // Переименовано с TaskStatus на TaskItemStatus
    public enum TaskItemStatus
    {
        [Display(Name = "Ожидает")]
        Pending,
        [Display(Name = "В работе")]
        InProgress,
        [Display(Name = "Выполнена")]
        Completed,
        [Display(Name = "Просрочена")]
        Overdue,
        [Display(Name = "Отменена")]
        Cancelled
    }

    public enum TaskPriority
    {
        [Display(Name = "Низкий")]
        Low,
        [Display(Name = "Средний")]
        Medium,
        [Display(Name = "Высокий")]
        High,
        [Display(Name = "Критический")]
        Critical
    }
}