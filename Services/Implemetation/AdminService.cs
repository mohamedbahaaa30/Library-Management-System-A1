using Library_Management_System.Models.VM.Admin;
using Library_Management_System.Models.VM.ApplicationUser;
using Library_Management_System.Services.Common;

namespace Library_Management_System.Services.Implemetation
{
    public class AdminService : IAdminService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        public AdminService( UserManager<ApplicationUser> userManager)
        {
            this._userManager = userManager;
        }

        //get active 
        private async Task<List<ApplicationUser>> GetActive() => (await _userManager.GetUsersInRoleAsync("Admin")).Where(u => !u.IsDeleted).ToList(); 

        public async Task<ServiceResult<DisplayAdminVM>> CreateAsync(RegisterVM model)
        {
            var email = model.Email.Trim();
            var phone = model.Phone.Trim();

            if (await _userManager.FindByEmailAsync(email) != null)
                return ServiceResult<DisplayAdminVM>.Fail("This email is already in use.");
            if (await _userManager.Users.AnyAsync(u => u.PhoneNumber == phone))
                return ServiceResult<DisplayAdminVM>.Fail("This phone number is already in use.");

            var admin = new ApplicationUser
            {
                UserName = email,          
                Email = email,
                EmailConfirmed = true,
                FullName = model.Name.Trim(),
                PhoneNumber = phone,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(admin,model.Password);
            if (!result.Succeeded)
                return ServiceResult<DisplayAdminVM>.Fail(
                    string.Join(", ", result.Errors.Select(e => e.Description)));

            var roleResult = await _userManager.AddToRoleAsync(admin, "Admin");
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(admin);
                return ServiceResult<DisplayAdminVM>.Fail("failed to add admin");
            }

            var vm = new DisplayAdminVM
            {
                Id = admin.Id,
                Name = admin.UserName,
                Phone = admin.PhoneNumber,
                Email = admin.Email,
                CreatedAt = admin.CreatedAt
            };
            return ServiceResult<DisplayAdminVM>.Ok(vm);
        }

        public async Task<ServiceResult<string>> DeleteAsync(string id , string currentUserId)
        {
            if (id == currentUserId)
                return ServiceResult<string>.Fail("You cannot delete your own account");

            var admin = await _userManager.FindByIdAsync(id);
            if (admin == null) return ServiceResult<string>.Fail("there is no admin with this id");

            if ((await GetActive()).Where(u => u.Id == id).FirstOrDefault() == null)
                return ServiceResult<string>.Fail("there is no ctive admin with this id");

            if ((await GetActive()).Count() <=1)
                return ServiceResult<string>.Fail("You cannot delete the last admin.");

            admin.IsDeleted = true;
            admin.DeletedAt = DateTime.UtcNow;
            admin.UpdatedAt = DateTime.UtcNow;

            var result = await _userManager.UpdateAsync(admin);
            return (!result.Succeeded)
                ? ServiceResult<string>.Fail(string.Join(", ", result.Errors.Select(e => e.Description)))
                : ServiceResult<string>.Ok("admin deleted successfully");
        }

        public async Task<ServiceResult<List<DisplayAdminVM>>> GetAllAsync()
        {
            var result =(await GetActive()).OrderBy(u => u.FullName).Select(u => new DisplayAdminVM
            {
                Id = u.Id,
                Name = u.FullName,
                Phone = u.PhoneNumber,
                Email = u.Email,
                CreatedAt = u.CreatedAt
            }).ToList();
            return ServiceResult<List<DisplayAdminVM>>.Ok(result);
        }

        public async Task<ServiceResult<DisplayAdminVM>> GetByIdAsync(string id)
        {
            var admin = (await GetActive()).Where(u => u.Id == id).Select(u => new DisplayAdminVM
            {
                Id = u.Id,
                Name = u.FullName,
                Phone = u.PhoneNumber,
                Email = u.Email,
                CreatedAt = u.CreatedAt
            }).FirstOrDefault();
            return admin == null ? ServiceResult<DisplayAdminVM>.Fail("there is no admin with this id") : ServiceResult<DisplayAdminVM>.Ok(admin);
        }

        public async Task<ServiceResult<DisplayAdminVM>> UpdateAsync(EditUserVM model)
        {
            var admin = await _userManager.FindByIdAsync(model.Id);
            if (admin == null)
                return ServiceResult<DisplayAdminVM>.Fail("there is no admin with this id");

            var name = model.Name.Trim();
            var email = model.Email.Trim();
            var phone = model.Phone.Trim();

            //name , email , phone must be unique 
            if (await _userManager.Users.AnyAsync(u => u.Email == model.Email && u.Id != model.Id))
                return ServiceResult<DisplayAdminVM>.Fail("This email is already in use.");
            if (await _userManager.Users.AnyAsync(u => u.Email == model.Name && u.Id != model.Id))
                return ServiceResult<DisplayAdminVM>.Fail("This email is already in use.");
            if (await _userManager.Users.AnyAsync(u => u.Email == model.Phone && u.Id != model.Id))
                return ServiceResult<DisplayAdminVM>.Fail("This email is already in use.");

            admin.FullName = name;
            admin.Email = email;
            admin.PhoneNumber = phone;
            var result = await _userManager.UpdateAsync(admin);
            if (!result.Succeeded)
                return ServiceResult<DisplayAdminVM>.Fail("adding rule failed");

            var vm = new DisplayAdminVM
            {
                Id = admin.Id,
                Name = admin.UserName,
                Phone = admin.PhoneNumber,
                Email = admin.Email,
                CreatedAt = admin.CreatedAt
            };
            return ServiceResult<DisplayAdminVM>.Ok(vm);
        }
    }
}
