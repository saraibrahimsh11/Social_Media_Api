using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Social_Media.DataAccess;
using Social_Media.Models;

namespace Social_Media.Utilities.DbSeeding
{
    public class DbInitializer : IDbInitializer
    {
        private readonly ApplicationDbContext _context;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<DbInitializer> _logger;

        public DbInitializer(ApplicationDbContext context, RoleManager<IdentityRole> roleManager, UserManager<ApplicationUser> userManager, ILogger<DbInitializer> logger)
        {
            _context = context;
            _roleManager = roleManager;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task InitializeAsync()
        {
            try
            {
                if (_context.Database.GetPendingMigrations().Any())
                {
                    _context.Database.Migrate();
                }
                if (!_roleManager.Roles.Any())
                {
                    await _roleManager.CreateAsync(new IdentityRole(CD.ROLE_ADMIN));
                    await _roleManager.CreateAsync(new IdentityRole(CD.ROLE_USER));

                    await _userManager.CreateAsync(new ApplicationUser
                    {
                        UserName = "Admin",
                        FullName = "Admin",
                        Email = "admin@vype.com",
                        EmailConfirmed = true
                    }, "Admin@123");

                    var user = await _userManager.FindByNameAsync("Admin");
                    await _userManager.AddToRoleAsync(user,CD.ROLE_ADMIN);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
            }
        }
    }
}
