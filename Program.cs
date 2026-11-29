using Library_Management_System.Models.Options;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add the database context to the services container
builder.Services.AddDbContext<Context>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add Identity services
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<Context>()
    .AddDefaultTokenProviders();

//configure library policies 
builder.Services.Configure<LibraryPolicy>(builder.Configuration.GetSection("LibraryPolicy"));

// NEW: a deleted admin loses his session on the very next request (the default check runs only every 30 minutes)
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);

builder.Services.ConfigureApplicationCookie(o =>
{
    // where to send people
    o.LoginPath = "/User/SignIn";
    o.LogoutPath = "/User/Logout";
    o.AccessDeniedPath = "/User/AccessDenied";

    // cookie identity and security
    o.Cookie.Name = "LibraryAuth";
    o.Cookie.HttpOnly = true;                                   // JavaScript cannot read the cookie
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;          // only sent over HTTPS
    o.Cookie.SameSite = SameSiteMode.Lax;                       // basic protection against cross-site requests

    // lifetime
    o.ExpireTimeSpan = TimeSpan.FromDays(7);                    // how long a persistent login lasts
    o.SlidingExpiration = true;                                 // each visit renews the timer

    // NEW: guests who open an /Admin page go to the admin sign-in, everyone else to the member sign-in
    o.Events.OnRedirectToLogin = ctx =>
    {
        var loginPath = ctx.Request.Path.StartsWithSegments("/Admin") ? "/Admin/SingIn" : "/User/SignIn";
        var returnUrl = Uri.EscapeDataString(ctx.Request.Path + ctx.Request.QueryString);
        ctx.Response.Redirect($"{loginPath}?returnUrl={returnUrl}");
        return Task.CompletedTask;
    };
});

//register loan service 
builder.Services.AddScoped<ILoanService, LoanService>();
//register admin service
builder.Services.AddScoped<IAdminService, AdminService>();

var app = builder.Build();

//seeding the roles
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    string[] roles = { "Admin", "Member" };
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    // seed the first admin (the email and password come from user-secrets, never from appsettings.json)
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var adminEmail = builder.Configuration["AdminSeed:Email"];
    var adminPassword = builder.Configuration["AdminSeed:Password"];

    if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword)
        && await userManager.FindByEmailAsync(adminEmail) == null)
    {
        var admin = new ApplicationUser
        {
            UserName = adminEmail,          // UserName is the email, same as in SignUp
            Email = adminEmail,
            EmailConfirmed = true,
            FullName = "Administrator",
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };

        var created = await userManager.CreateAsync(admin, adminPassword);
        if (created.Succeeded)
            await userManager.AddToRoleAsync(admin, "Admin");
    }
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();