using HRPortal.Models;

namespace HRPortal.Services
{
    public interface IAccessService
    {
        bool CanViewPersonalData(Employee viewer, Employee target);
        bool CanEditEmployee(Employee viewer, Employee target);
        bool CanViewEmployee(Employee viewer, Employee target);
    }

    public class AccessService : IAccessService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AccessService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        // Может ли просматривать ПЕРСОНАЛЬНЫЕ данные (паспорт, СНИЛС, ИНН)
        public bool CanViewPersonalData(Employee viewer, Employee target)
        {
            var user = _httpContextAccessor.HttpContext?.User;

            // Админ и HR видят всё
            if (user?.IsInRole("Admin") == true || user?.IsInRole("HR") == true)
                return true;

            // Если это сам сотрудник
            if (viewer?.Id == target?.Id)
                return false; // Обычный сотрудник НЕ ВИДИТ свои паспортные данные

            return false;
        }

        // Может ли редактировать сотрудника
        public bool CanEditEmployee(Employee viewer, Employee target)
        {
            var user = _httpContextAccessor.HttpContext?.User;

            // Админ и HR могут редактировать
            if (user?.IsInRole("Admin") == true || user?.IsInRole("HR") == true)
                return true;

            // Руководитель может редактировать своих подчинённых (контактные данные, должность)
            if (user?.IsInRole("Manager") == true && viewer?.Id != null)
            {
                // Проверяем, является ли target подчинённым viewer
                if (target?.ManagerId == viewer?.Id)
                    return true;
            }

            // Сам сотрудник может редактировать только свои контакты
            if (viewer?.Id == target?.Id)
                return true;

            return false;
        }

        // Может ли просматривать профиль сотрудника
        public bool CanViewEmployee(Employee viewer, Employee target)
        {
            var user = _httpContextAccessor.HttpContext?.User;

            // Админ и HR видят всех
            if (user?.IsInRole("Admin") == true || user?.IsInRole("HR") == true)
                return true;

            // Руководитель видит своих подчинённых
            if (user?.IsInRole("Manager") == true && viewer?.Id != null)
            {
                if (target?.ManagerId == viewer?.Id)
                    return true;
            }

            // Сотрудник видит себя
            if (viewer?.Id == target?.Id)
                return true;

            return false;
        }
    }
}