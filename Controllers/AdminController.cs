using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using DersProgramiMVC.Models;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.EntityFrameworkCore; // Required for ToListAsync()
using DersProgramiMVC.Models.ViewModels; // Add this using directive
using System.Collections.Generic; // Required for List

namespace DersProgramiMVC.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager; // Inject RoleManager later if needed for role management

        public AdminController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        { 
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // Action to list users with their roles
        public async Task<IActionResult> Index()
        {
            var users = await _userManager.Users.ToListAsync();
            var userViewModels = new List<UserViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                userViewModels.Add(new UserViewModel
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    AdSoyad = user.AdSoyad,
                    Roles = roles.ToList()
                });
            }

            return View(userViewModels); // Pass the list of ViewModels to the view
        }

        public async Task<IActionResult> EditUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var userRoles = await _userManager.GetRolesAsync(user);
            var allRoles = await _roleManager.Roles.ToListAsync();

            // Define the standard roles to display
            var standardRoles = new List<string> { "Admin", "Ogretmen", "Ogrenci" }; // Use Turkish names

            // Filter the roles fetched from the database
            var filteredDisplayRoles = allRoles
                                         .Where(r => r.Name != null && standardRoles.Contains(r.Name))
                                         .Select(r => r.Name!) // Select non-null names
                                         .ToList();

            var model = new EditUserViewModel
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                AdSoyad = user.AdSoyad,
                Bolum = user.Bolum,
                StudentNumber = user.StudentNumber ?? string.Empty,
                UserType = user.UserType,
                SelectedRoles = userRoles.ToList(),
                AllRoles = filteredDisplayRoles // Use the filtered list here
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(string id, EditUserViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByIdAsync(id);
                if (user == null)
                {
                    return NotFound();
                }

                user.Email = model.Email;
                user.UserName = model.Email;
                user.AdSoyad = model.AdSoyad;
                user.Bolum = model.Bolum;
                user.StudentNumber = model.StudentNumber;
                user.UserType = model.UserType;

                var result = await _userManager.UpdateAsync(user);
                if (result.Succeeded)
                {
                    var currentRoles = await _userManager.GetRolesAsync(user);
                    var rolesToAdd = model.SelectedRoles.Except(currentRoles);
                    var rolesToRemove = currentRoles.Except(model.SelectedRoles);

                    await _userManager.AddToRolesAsync(user, rolesToAdd);
                    await _userManager.RemoveFromRolesAsync(user, rolesToRemove);

                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return RedirectToAction(nameof(Index));
        }

        // Action to list pending teacher approvals
        [HttpGet]
        public async Task<IActionResult> PendingTeachers()
        {
            var pendingTeachers = await _userManager.Users
                                        .Where(u => u.UserType == UserType.Ogretmen && !u.IsApproved)
                                        .ToListAsync();

            var userViewModels = pendingTeachers.Select(user => new UserViewModel
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                AdSoyad = user.AdSoyad,
                // Roles list will be empty for pending users
            }).ToList();

            return View(userViewModels); // Pass the list to a new PendingTeachers view
        }

        // Action to approve a pending teacher
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveTeacher(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null || user.UserType != UserType.Ogretmen || user.IsApproved)
            {
                // Kullanıcı bulunamazsa, öğretmen değilse veya zaten onaylıysa NotFound dön
                return NotFound();
            }

            user.IsApproved = true;
            var updateResult = await _userManager.UpdateAsync(user);

            if (updateResult.Succeeded)
            {
                // Teacher rolünü ata
                var addToRoleResult = await _userManager.AddToRoleAsync(user, "Ogretmen");
                if (!addToRoleResult.Succeeded)
                {
                    // Rol atama başarısız olursa logla ve hata mesajı göster (opsiyonel)
                    // Belki kullanıcıyı manuel olarak düzeltmesi için bir mesaj gösterilebilir
                    ModelState.AddModelError(string.Empty, "Kullanıcı onaylandı ancak Ogretmen rolü atanamadı.");
                    // Hata durumunda Index'e yönlendirebiliriz veya PendingTeachers'a?
                    // Şimdilik Pending'e yönlendirelim ki admin tekrar deneyebilsin.
                     var pendingTeachers = await _userManager.Users
                                        .Where(u => u.UserType == UserType.Ogretmen && !u.IsApproved)
                                        .ToListAsync();
                    var userViewModels = pendingTeachers.Select(u => new UserViewModel
                    { Id = u.Id, Email = u.Email ?? string.Empty, AdSoyad = u.AdSoyad }).ToList();
                     return View("PendingTeachers", userViewModels);
                }
                 TempData["StatusMessage"] = $"{user.AdSoyad} adlı öğretmenin kaydı başarıyla onaylandı.";
            }
            else
            {
                 // Kullanıcı güncelleme başarısız olursa
                 TempData["ErrorMessage"] = $"{user.AdSoyad} adlı öğretmenin kaydı onaylanırken bir hata oluştu.";
                 // Hata detayları loglanabilir
            }

            return RedirectToAction(nameof(PendingTeachers));
        }

        // Action to reject a pending teacher
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectTeacher(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null || user.UserType != UserType.Ogretmen || user.IsApproved)
            {
                 // Kullanıcı bulunamazsa, öğretmen değilse veya zaten onaylıysa NotFound dön
                return NotFound();
            }

            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                TempData["StatusMessage"] = $"{user.AdSoyad} adlı öğretmenin kaydı başarıyla reddedildi ve kullanıcı silindi.";
            }
            else
            {
                TempData["ErrorMessage"] = $"{user.AdSoyad} adlı öğretmenin kaydı reddedilirken bir hata oluştu.";
                 // Hata detayları loglanabilir
                 // Örneğin: ModelState.AddModelError(string.Empty, "Kullanıcı silinirken hata oluştu.");
                 // Hata durumunda belki kullanıcıyı silmeden listeye geri dönmek daha iyi olabilir?
                 // Şimdilik yine listeye dönelim.
            }

            return RedirectToAction(nameof(PendingTeachers));
        }

        // Placeholder for future actions like ManageUserRoles
    }
} 