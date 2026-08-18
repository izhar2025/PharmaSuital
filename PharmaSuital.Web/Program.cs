// ============================================================================
// 2. Program.cs Configuration
// ============================================================================

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PharmaSuital.Data;
using PharmaSuital.Models.Entities;
using PharmaSuital.Services.Implementations;
using PharmaSuital.Web.Services.Implementations;
using PharmaSuital.Web.Services.Interfaces;
using QuestPDF.Infrastructure;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json.Serialization;

var cultureInfo = new CultureInfo("en-PK");

CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(cultureInfo);
    options.SupportedCultures = new[] { cultureInfo };
    options.SupportedUICultures = new[] { cultureInfo };
});


QuestPDF.Settings.License = LicenseType.Community;

// Add services to the container
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// Database Context
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Identity Configuration
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Password settings
    options.Password.RequireDigit = builder.Configuration.GetValue<bool>("IdentitySettings:PasswordRequireDigit");
    options.Password.RequiredLength = builder.Configuration.GetValue<int>("IdentitySettings:PasswordRequiredLength");
    options.Password.RequireNonAlphanumeric = builder.Configuration.GetValue<bool>("IdentitySettings:PasswordRequireNonAlphanumeric");
    options.Password.RequireUppercase = builder.Configuration.GetValue<bool>("IdentitySettings:PasswordRequireUppercase");
    options.Password.RequireLowercase = builder.Configuration.GetValue<bool>("IdentitySettings:PasswordRequireLowercase");

    // Lockout settings
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(
        builder.Configuration.GetValue<int>("IdentitySettings:LockoutDefaultLockoutTimeSpan"));
    options.Lockout.MaxFailedAccessAttempts = builder.Configuration.GetValue<int>("IdentitySettings:LockoutMaxFailedAttempts");
    options.Lockout.AllowedForNewUsers = true;

    // User settings
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedEmail = builder.Configuration.GetValue<bool>("IdentitySettings:RequireConfirmedEmail");
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Cookie Configuration
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(24);
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
});

// Register Application Services
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IStockService, StockService>();
builder.Services.AddScoped<ILocationService, LocationService>();
builder.Services.AddScoped<IClientService, ClientService>();
builder.Services.AddScoped<ISaleService, SaleService>(); 
builder.Services.AddScoped<ILoanService, LoanService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IAlertService, AlertService>();
builder.Services.AddScoped<ITransferService, TransferService>();
builder.Services.AddScoped<IPdfService, PdfService>();
builder.Services.AddScoped<IFileService, FileService>();

// Add Controllers and Views
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    }); builder.Services.AddRazorPages();

// Session support for cart functionality
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

var localizationOptions = app.Services
    .GetService<IOptions<RequestLocalizationOptions>>()?.Value;

app.UseRequestLocalization(localizationOptions);


// Seed Database with Roles and Admin User
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    await SeedDatabase(services);
}

// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.UseSession();

app.MapControllers(); // This enables API routes

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.MapRazorPages();

app.Run();

// Database Seeding Method
async Task SeedDatabase(IServiceProvider serviceProvider)
{
    var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var logger = serviceProvider.GetRequiredService<ILogger<Program>>();

    // Seed Roles
    string[] roleNames = { "Admin", "Pharmacist", "StoreManager", "WarehouseStaff" };
    foreach (var roleName in roleNames)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }

    // Seed Admin User
    var adminEmail = configuration["AppSettings:SeedAdminEmail"] ?? "admin@pharmasuital.com";
    var adminUser = await userManager.FindByEmailAsync(adminEmail);

    if (adminUser == null)
    {
        adminUser = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            FirstName = "System",
            LastName = "Administrator",
            Role = "Admin",
            IsActive = true,
            EmailConfirmed = true
        };

        var generatedPassword = GenerateRandomPassword();
        var result = await userManager.CreateAsync(adminUser, generatedPassword);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
            logger.LogWarning(
                "Seeded default admin account {Email} with a randomly generated password: {Password} " +
                "— log in and change this password immediately. This message will not be shown again.",
                adminEmail, generatedPassword);
        }
        else
        {
            logger.LogError("Failed to seed default admin account {Email}: {Errors}",
                adminEmail, string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }
}

// Generates a random password that satisfies a strong policy (upper/lower/digit/symbol, 16 chars).
static string GenerateRandomPassword()
{
    const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    const string lower = "abcdefghijkmnpqrstuvwxyz";
    const string digits = "23456789";
    const string symbols = "!@#$%^&*-_=+";
    const string all = upper + lower + digits + symbols;

    Span<char> chars = stackalloc char[16];
    chars[0] = upper[RandomNumberGenerator.GetInt32(upper.Length)];
    chars[1] = lower[RandomNumberGenerator.GetInt32(lower.Length)];
    chars[2] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
    chars[3] = symbols[RandomNumberGenerator.GetInt32(symbols.Length)];

    for (int i = 4; i < chars.Length; i++)
    {
        chars[i] = all[RandomNumberGenerator.GetInt32(all.Length)];
    }

    // Shuffle so the guaranteed-category characters aren't always in the first four positions.
    for (int i = chars.Length - 1; i > 0; i--)
    {
        int j = RandomNumberGenerator.GetInt32(i + 1);
        (chars[i], chars[j]) = (chars[j], chars[i]);
    }

    return new string(chars);
}