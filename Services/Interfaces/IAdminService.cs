using Library_Management_System.Models.VM.Admin;
using Library_Management_System.Models.VM.ApplicationUser;
using Library_Management_System.Services.Common;

namespace Library_Management_System.Services.Interfaces
{
    public interface IAdminService
    {
        Task<ServiceResult<DisplayAdminVM>> CreateAsync(RegisterVM model);
        Task <ServiceResult<DisplayAdminVM>> UpdateAsync(EditUserVM model);
        Task <ServiceResult<List<DisplayAdminVM>>> GetAllAsync();
        Task <ServiceResult<DisplayAdminVM>> GetByIdAsync(string id);
        Task<ServiceResult<string>> DeleteAsync(string id, string currentUserId);
    }
}
