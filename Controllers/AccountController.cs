using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using DersProgramiMVC.Models;
using DersProgramiMVC.Models.ViewModels;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using System;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using DersProgramiMVC.Data;

namespace DersProgramiMVC.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IEmailSender _emailSender;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly ApplicationDbContext _identityContext;
        private readonly DersProgramiContext _context;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IEmailSender emailSender,
            RoleManager<IdentityRole> roleManager,
            IWebHostEnvironment webHostEnvironment,
            ApplicationDbContext identityContext,
            DersProgramiContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailSender = emailSender;
            _roleManager = roleManager;
            _webHostEnvironment = webHostEnvironment;
            _identityContext = identityContext;
            _context = context;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (ModelState.IsValid)
            {
                ApplicationUser? user = null; // Initialize user as null

                // 1. Try finding by Email
                // Check if input looks like an email before querying by email
                if (model.Email.Contains('@'))
                {
                     user = await _userManager.FindByEmailAsync(model.Email);
                }

                // 2. If not found by email (or input wasn't an email), try finding by Student Number
                if (user == null && !string.IsNullOrWhiteSpace(model.Email))
                {
                    user = await _userManager.Users.FirstOrDefaultAsync(u => u.StudentNumber == model.Email);
                }

                // 3. (Optional) If still not found, you could try by UserName
                if (user == null && !model.Email.Contains('@')) // Avoid re-checking if it looked like email
                {
                     user = await _userManager.FindByNameAsync(model.Email);
                }

                // Check if user was found by any method
                if (user == null)
                {
                    ModelState.AddModelError(string.Empty, "Geçersiz giriş denemesi.");
                    return View(model);
                }

                // Check if the found user is a teacher and not approved
                if (user.UserType == UserType.Ogretmen && !user.IsApproved)
                {
                    ModelState.AddModelError(string.Empty, "Hesabınız henüz yönetici tarafından onaylanmamıştır.");
                    return View(model);
                }

                // Attempt password sign-in
                var result = await _signInManager.PasswordSignInAsync(
                    user, // Use the found user object
                    model.Password,
                    model.RememberMe,
                    lockoutOnFailure: false);

                if (result.Succeeded)
                {
                    return RedirectToLocal(returnUrl);
                }
                else // Handle different sign-in failures if needed (e.g., lockout, 2FA)
                {
                     ModelState.AddModelError(string.Empty, "Geçersiz giriş denemesi.");
                     // Optionally log specific sign-in failures
                }
            }

            // If we got this far, something failed, redisplay form
            return View(model);
        }


        [HttpGet]
        public IActionResult Register(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            // Create the ViewModel
            var model = new RegisterViewModel
            {
                // Populate the dropdown list, excluding Admin
                AvailableUserTypes = Enum.GetValues(typeof(UserType))
                                         .Cast<UserType>()
                                         .Where(ut => ut != UserType.Admin) // Exclude Admin
                                         .Select(ut => new SelectListItem
                                         {
                                             Value = ((int)ut).ToString(),
                                             Text = ut.ToString() // Or use a display name function if needed
                                         })
                                         .ToList()
            };

            return View(model); // Pass the model with the populated list to the view
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            // Manual Validation for Bolum based on UserType
            if (model.UserType == UserType.Ogretmen && string.IsNullOrWhiteSpace(model.Bolum))
            {
                ModelState.AddModelError(nameof(model.Bolum), "Öğretmen kaydı için Bölüm alanı zorunludur.");
            }

            if (ModelState.IsValid)
            {
                string? profilePictureUrl = null;
                string? generatedStudentNumber = null;

                // Handle profile picture upload
                if (model.ProfilePictureFile != null && model.ProfilePictureFile.Length > 0)
                {
                    string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "profilepictures");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }
                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(model.ProfilePictureFile.FileName);
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.ProfilePictureFile.CopyToAsync(fileStream);
                    }
                    profilePictureUrl = "/images/profilepictures/" + uniqueFileName;
                }

                var user = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    AdSoyad = model.AdSoyad,
                    UserType = model.UserType,
                    Bolum = model.Bolum,
                    ProfilePictureUrl = profilePictureUrl,
                    IsApproved = model.UserType != UserType.Ogretmen // Öğretmenler için false, diğerleri için true
                };

                var result = await _userManager.CreateAsync(user, model.Password);
                if (result.Succeeded)
                {
                    // Rol ataması
                    string role = model.UserType.ToString();
                    await _userManager.AddToRoleAsync(user, role);

                    if (model.UserType == UserType.Ogretmen)
                    {
                        // Öğretmenler tablosuna kayıt ekle
                        var ogretmen = new Ogretmen
                        {
                            AdSoyad = model.AdSoyad,
                            Bolum = model.Bolum,
                            Email = model.Email
                        };

                        // Önce aynı e-posta ile kayıt var mı kontrol et
                        var existingOgretmen = await _context.Ogretmenler
                            .FirstOrDefaultAsync(o => o.Email == model.Email);

                        if (existingOgretmen == null)
                        {
                            _context.Ogretmenler.Add(ogretmen);
                            await _context.SaveChangesAsync();
                        }

                        // Öğretmen kaydı için onay bekliyor mesajı
                        TempData["StatusMessage"] = "Öğretmen kaydınız alınmıştır. Hesabınız yönetici onayı bekliyor.";
                        return RedirectToAction(nameof(Login));
                    }
                    else
                    {
                        // Diğer kullanıcılar için normal giriş
                        await _signInManager.SignInAsync(user, isPersistent: false);
                        return RedirectToLocal(returnUrl);
                    }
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
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(HomeController.Index), "Home");
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user == null /*|| !(await _userManager.IsEmailConfirmedAsync(user))*/)
                {
                    return View("ForgotPasswordConfirmation");
                }

                var code = await _userManager.GeneratePasswordResetTokenAsync(user);
                var callbackUrl = Url.Action(
                    "ResetPassword",
                    "Account",
                    new { userId = user.Id, code = code },
                    protocol: Request.Scheme);

                await _emailSender.SendEmailAsync(
                    model.Email,
                    "Şifre Sıfırlama",
                    $"Şifrenizi sıfırlamak için lütfen <a href='{callbackUrl}'>buraya tıklayın</a>.");

                return View("ForgotPasswordConfirmation");
            }
            return View(model);
        }

        [HttpGet]
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }

        [HttpGet]
        public IActionResult ResetPassword(string? code = null)
        {
            if (code == null)
            {
                return BadRequest("Şifre sıfırlama için bir kod gereklidir.");
            }

            var model = new ResetPasswordViewModel { Code = code };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                return View("ResetPasswordConfirmation");
            }

            var result = await _userManager.ResetPasswordAsync(user, model.Code, model.Password);
            if (result.Succeeded)
            {
                return View("ResetPasswordConfirmation");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        [HttpGet]
        public IActionResult ResetPasswordConfirmation()
        {
            return View();
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            var model = new EditProfileViewModel
            {
                Name = user.AdSoyad,
                Email = user.Email ?? string.Empty,
                Department = user.Bolum ?? string.Empty,
                StudentNumber = user.StudentNumber ?? string.Empty,
                CurrentProfilePicture = user.ProfilePictureUrl
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(EditProfileViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            // Update user information
            user.AdSoyad = model.Name;
            user.Bolum = model.Department;
            user.StudentNumber = model.StudentNumber;

            // Handle email change
            if (user.Email != model.Email)
            {
                var setEmailResult = await _userManager.SetEmailAsync(user, model.Email);
                if (!setEmailResult.Succeeded)
                {
                    foreach (var error in setEmailResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return View(model);
                }
                user.UserName = model.Email; // Update username to match email
            }

            // Handle profile picture upload
            if (model.ProfilePicture != null)
            {
                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "profile-pictures");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // Delete old profile picture if exists
                if (!string.IsNullOrEmpty(user.ProfilePictureUrl))
                {
                    var oldPicturePath = Path.Combine(_webHostEnvironment.WebRootPath, user.ProfilePictureUrl.TrimStart('/'));
                    if (System.IO.File.Exists(oldPicturePath))
                    {
                        System.IO.File.Delete(oldPicturePath);
                    }
                }

                // Save new profile picture
                var uniqueFileName = $"{Guid.NewGuid()}_{model.ProfilePicture.FileName}";
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await model.ProfilePicture.CopyToAsync(fileStream);
                }

                user.ProfilePictureUrl = $"/uploads/profile-pictures/{uniqueFileName}";
            }

            // Handle password change
            if (!string.IsNullOrEmpty(model.CurrentPassword) && !string.IsNullOrEmpty(model.NewPassword))
            {
                var changePasswordResult = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
                if (!changePasswordResult.Succeeded)
                {
                    foreach (var error in changePasswordResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return View(model);
                }
            }

            // Save all changes
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(model);
            }

            // Sign in again to refresh claims
            await _signInManager.RefreshSignInAsync(user);

            TempData["StatusMessage"] = "Profiliniz başarıyla güncellendi.";
            return RedirectToAction(nameof(Profile));
        }

        // Admin onay sayfası
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PendingApprovals()
        {
            var pendingTeachers = await _userManager.Users
                .Where(u => u.UserType == UserType.Ogretmen && !u.IsApproved)
                .ToListAsync();
            return View(pendingTeachers);
        }

        // Öğretmen onaylama işlemi
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveTeacher(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null && user.UserType == UserType.Ogretmen)
            {
                user.IsApproved = true;
                await _userManager.UpdateAsync(user);
                
                // Öğretmenler tablosundaki kaydı kontrol et ve güncelle/ekle
                var ogretmen = await _context.Ogretmenler
                    .FirstOrDefaultAsync(o => o.Email == user.Email);

                if (ogretmen == null)
                {
                    // Öğretmen kaydı yoksa yeni kayıt ekle
                    ogretmen = new Ogretmen
                    {
                        AdSoyad = user.AdSoyad,
                        Bolum = user.Bolum,
                        Email = user.Email
                    };
                    _context.Ogretmenler.Add(ogretmen);
                }
                else
                {
                    // Varolan kaydı güncelle
                    ogretmen.AdSoyad = user.AdSoyad;
                    ogretmen.Bolum = user.Bolum;
                    ogretmen.Email = user.Email;
                }
                
                await _context.SaveChangesAsync();
                
                // E-posta bildirimi gönder
                await _emailSender.SendEmailAsync(
                    user.Email,
                    "Hesabınız Onaylandı",
                    "Öğretmen hesabınız yönetici tarafından onaylanmıştır. Artık sisteme giriş yapabilirsiniz.");
                
                TempData["StatusMessage"] = "Öğretmen hesabı başarıyla onaylandı.";
            }
            return RedirectToAction(nameof(PendingApprovals));
        }

        private IActionResult RedirectToLocal(string? returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            else
            {
                return RedirectToAction(nameof(HomeController.Index), "Home");
            }
        }
    }
}