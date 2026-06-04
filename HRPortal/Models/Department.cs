namespace HRPortal.Models
{
    public class Department
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        // Навигационное свойство: в одном отделе много сотрудников
        public ICollection<Employee> Employees { get; set; } = new List<Employee>();
    }
}