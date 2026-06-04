using System.ComponentModel.DataAnnotations;

namespace HRPortal.Models
{
    public class LeaveRequest
    {
        public int Id { get; set; }

        [Required]
        public string EmployeeId { get; set; } = string.Empty;
        public Employee? Employee { get; set; }

        [Required(ErrorMessage = "Укажите дату начала отпуска")]
        [Display(Name = "Дата начала")]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [Required(ErrorMessage = "Укажите дату окончания отпуска")]
        [Display(Name = "Дата окончания")]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; }

        [Display(Name = "Комментарий")]
        [DataType(DataType.MultilineText)]
        public string? Comment { get; set; }

        [Display(Name = "Статус")]
        public LeaveRequestStatus Status { get; set; } = LeaveRequestStatus.Pending;

        [Display(Name = "Дата создания")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Кто согласовал
        public string? ApprovedByManagerId { get; set; }
        public Employee? ApprovedByManager { get; set; }

        public string? ApprovedByHrId { get; set; }
        public Employee? ApprovedByHr { get; set; }

        // Комментарий при отклонении
        public string? RejectionReason { get; set; }
    }

    public enum LeaveRequestStatus
    {
        [Display(Name = "На рассмотрении у руководителя")]
        Pending,
        [Display(Name = "Согласована руководителем")]
        ApprovedByManager,
        [Display(Name = "Утверждена HR")]
        Approved,
        [Display(Name = "Отклонена")]
        Rejected
    }
}