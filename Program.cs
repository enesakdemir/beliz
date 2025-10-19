using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using DersProgramiMVC.Data;
using Microsoft.AspNetCore.Identity;
using DersProgramiMVC.Models;
using Microsoft.AspNetCore.Identity.UI.Services;
using System.Runtime.Loader;
using System.IO;
using DinkToPdf;
using DinkToPdf.Contracts;
using DersProgramiMVC.Services;
using DersProgramiMVC;
using Microsoft.Extensions.DependencyInjection; // For CreateScope
using System; // For Exception

var builder = Microsoft.AspNetCore.Builder.WebApplication.CreateBuilder(args);

// --- Load DinkToPdf Native Library ---
var context = new CustomAssemblyLoadContext();
// Use builder.Environment.ContentRootPath in minimal hosting
var wkHtmlToPdfPath = Path.Combine(builder.Environment.ContentRootPath, "native", "x64", "libwkhtmltox.dll");
context.LoadUnmanagedLibrary(wkHtmlToPdfPath);
// ------------------------------------

// Add services to the container.

// --- Register DinkToPdf Service ---
builder.Services.AddSingleton(typeof(IConverter), new SynchronizedConverter(new PdfTools()));
// ----------------------------------

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// Add DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add DersProgramiContext
builder.Services.AddDbContext<DersProgramiMVC.Models.DersProgramiContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// --- Register Email Sender ---
builder.Services.AddTransient<IEmailSender, EmailSender>();
builder.Services.AddTransient<PdfService>();
// -----------------------------

var app = builder.Build();

// ========== Seed Roles Start ========== 
// Uygulama başlangıcında rolleri kontrol et ve oluştur
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        string[] roleNames = { "Admin", "Ogretmen", "Ogrenci" }; // Use Turkish names
        IdentityResult roleResult;

        foreach (var roleName in roleNames)
        {
            var roleExist = await roleManager.RoleExistsAsync(roleName);
            if (!roleExist)
            {
                // Rol yoksa oluştur
                roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
                 if (!roleResult.Succeeded)
                {
                    // Hata loglanabilir
                    Console.WriteLine($"Error creating role {roleName}: {string.Join(", ", roleResult.Errors.Select(e => e.Description))}");
                }
            }
        }
        
        // İsteğe bağlı: Varsayılan Admin Kullanıcısı Atama
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        string adminEmail = "1enesakdemir@gmail.com"; 
        string adminPassword = "7j77hwea"; // User provided password
        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser == null)
        {
            adminUser = new ApplicationUser 
            { 
                UserName = adminEmail, 
                Email = adminEmail, 
                EmailConfirmed = true, // E-posta onayını atla
                AdSoyad = "Admin User", // Varsayılan Ad Soyad
                UserType = UserType.Admin // Kullanıcı Tipini Admin olarak ayarla
            };
            var createUserResult = await userManager.CreateAsync(adminUser, adminPassword);
            if (createUserResult.Succeeded)
            {
                 // Admin rolünü ata
                await userManager.AddToRoleAsync(adminUser, "Admin");
                Console.WriteLine($"Admin user {adminEmail} created successfully.");
            }
            else
            {
                 Console.WriteLine($"Error creating admin user {adminEmail}: {string.Join(", ", createUserResult.Errors.Select(e => e.Description))}");
            }
        }
        else
        {
             // Kullanıcı varsa sadece rolünü kontrol et
            if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
            {
                 await userManager.AddToRoleAsync(adminUser, "Admin");
                 Console.WriteLine($"Added Admin role to existing user {adminEmail}.");
            }
        }
    }
    catch (Exception ex)
    {
        // Seed sırasında hata olursa logla
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database.");
    }
}
// ========== Seed Roles End ========== 

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

app.Run();
