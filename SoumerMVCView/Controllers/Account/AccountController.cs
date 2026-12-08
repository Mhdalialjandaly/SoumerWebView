using DataAccess.Entities;
using DataAccess.IRepositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Models;
using SoumerMVCView.Models;
using SoumerMVCView.Services.Email;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;
using System.Text;

namespace SoumerMVCView.Controllers.Account
{
    [Authorize]
    public class AccountController : Controller
    {
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly string[] _allowedImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        private const long _maxAvatarSize = 5 * 1024 * 1024; // 5MB
        private readonly SignInManager<User> _signInManager;
        private readonly UserManager<User> _userManager;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<AccountController> _logger;
        private readonly IMemoryCache _memoryCache;
        private readonly IAppEmailSender _emailSender;

        public AccountController(
            SignInManager<User> signInManager,
            UserManager<User> userManager,
            ILogger<AccountController> logger,
            IUserRepository userRepository,
            IWebHostEnvironment webHostEnvironment,
            IMemoryCache memoryCache,
            IAppEmailSender emailSender)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _logger = logger;
            _userRepository = userRepository;
            _webHostEnvironment = webHostEnvironment;
            _memoryCache = memoryCache;
            _emailSender = emailSender;
        }

        [AllowAnonymous]


        [HttpGet]
        public IActionResult Login(string returnUrl = null)
        {
            // إذا كان المستخدم مسجل دخول بالفعل، أعده إلى الصفحة الرئيسية
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [AllowAnonymous]


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // البحث عن المستخدم بالبريد الإلكتروني
                var user = await _userManager.FindByEmailAsync(model.Email);

                if (user == null)
                {
                    ModelState.AddModelError(string.Empty, "البريد الإلكتروني أو كلمة المرور غير صحيحة");
                    return View(model);
                }

                // التحقق من أن الحساب غير محذوف
                if (user.DeletedAt != null)
                {
                    ModelState.AddModelError(string.Empty, "هذا الحساب غير نشط. يرجى التواصل مع الدعم الفني");
                    return View(model);
                }

                // التحقق من أن الحساب نشط
                if (!user.IsActive)
                {
                    ModelState.AddModelError(string.Empty, "هذا الحساب معطل. يرجى التواصل مع الدعم الفني");
                    return View(model);
                }

                // محاولة تسجيل الدخول
                var result = await _signInManager.PasswordSignInAsync(
                    user.UserName,
                    model.Password,
                    model.RememberMe,
                    lockoutOnFailure: true);

                if (result.Succeeded)
                {
                    _logger.LogInformation("User {Email} logged in successfully", model.Email);

                    // تحديث آخر وقت تسجيل دخول
                    user.LastLogin = DateTime.Now;
                    await _userManager.UpdateAsync(user);

                    if (await _userManager.IsInRoleAsync(user, "Admin"))
                        return RedirectToAction("Index", "Admin");

                    // التوجيه إلى الصفحة المطلوبة أو الرئيسية
                    if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                    {
                        return Redirect(model.ReturnUrl);
                    }
                    
                    return RedirectToAction("Index", "Home");
                }

                if (result.IsLockedOut)
                {
                    ModelState.AddModelError(string.Empty, "الحساب مقفل. يرجى المحاولة لاحقاً");
                    return View(model);
                }

                ModelState.AddModelError(string.Empty, "البريد الإلكتروني أو كلمة المرور غير صحيحة");
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login for {Email}", model.Email);
                ModelState.AddModelError(string.Empty, "حدث خطأ أثناء محاولة تسجيل الدخول. يرجى المحاولة لاحقاً");
                return View(model);
            }
        }

        // ==========================================
        // GET: /Account/Register
        // ==========================================
        [AllowAnonymous]

        [HttpGet]
        public IActionResult Register(string returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new RegisterViewModel());
        }

        // ==========================================
        // POST: /Account/Register
        // ==========================================
        [AllowAnonymous]

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model, string returnUrl = null)
        {
            _logger.LogInformation("Register POST received for {Email}, ModelState valid: {IsValid}",
               model?.Email, ModelState.IsValid);

            if (!model.AcceptTerms)
            {
                ModelState.AddModelError(nameof(model.AcceptTerms), "يجب الموافقة على الشروط والأحكام");
            }

            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // التحقق من عدم وجود البريد الإلكتروني مسبقاً
                if (await _userRepository.IsEmailExist(model.Email))
                {
                    ModelState.AddModelError(nameof(model.Email), "البريد الإلكتروني مستخدم بالفعل");
                    return View(model);
                }

                // التحقق من عدم وجود اسم المستخدم مسبقاً
                if (await _userRepository.IsUserNameExist(model.UserName))
                {
                    ModelState.AddModelError(nameof(model.UserName), "اسم المستخدم مستخدم بالفعل");
                    return View(model);
                }

                // إنشاء المستخدم باستخدام الـ Repository
                var createUserDto = new CreateUserDto
                {
                    UserName = model.UserName.Trim(),
                    FullName = model.FullName.Trim(),
                    Email = model.Email.Trim(),
                    Password = model.Password,
                    Description = model.Description,
                    PhoneNumber = model.PhoneNumber,
                    IsActive = true,
                    AvatarUrl = null
                };

                var createdUser = await _userRepository.Create(createUserDto);

                if (createdUser == null)
                {
                    ModelState.AddModelError(string.Empty, "حدث خطأ أثناء إنشاء الحساب. يرجى المحاولة لاحقاً");
                    return View(model);
                }

                // إسناد الدور الافتراضي (Student)
                try
                {
                    await _userRepository.AssignToRole(createdUser.Id, "Student");
                }
                catch (Exception roleEx)
                {
                    _logger.LogWarning(roleEx, "Failed to assign default role for user {Email}", model.Email);
                    // لا نوقف العملية إذا فشل إسناد الدور
                }

                _logger.LogInformation("New user registered: {Email}", model.Email);

                // تسجيل الدخول تلقائياً بعد التسجيل
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user != null)
                {
                    await _signInManager.SignInAsync(user, isPersistent: false);

                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }

                    return RedirectToAction("Index", "Home");
                }

                return RedirectToAction(nameof(Login));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during registration for {Email}", model.Email);
                ModelState.AddModelError(string.Empty, "حدث خطأ أثناء محاولة إنشاء الحساب. يرجى المحاولة لاحقاً");
                return View(model);
            }
        }

        // ==========================================
        // استعادة كلمة المرور عبر رمز بريد إلكتروني
        // ==========================================
        [AllowAnonymous]
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendPasswordResetCode(ForgotPasswordViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Email) ||
                !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(model.Email))
            {
                ModelState.AddModelError(nameof(model.Email), "يرجى إدخال بريد إلكتروني صحيح");
                return View("ForgotPassword", model);
            }

            var normalizedEmail = model.Email.Trim().ToUpperInvariant();
            var genericMessage = "إذا كان البريد مرتبطاً بحساب نشط، فسيصلك رمز التحقق خلال دقائق.";

            // حدّ زمني لإعادة الإرسال: دقيقة واحدة لكل بريد.
            var cooldownKey = $"PasswordResetCooldown:{normalizedEmail}";
            if (_memoryCache.TryGetValue(cooldownKey, out _))
            {
                TempData["ResetMessage"] = "يرجى الانتظار دقيقة قبل طلب رمز جديد.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user == null || user.DeletedAt != null || !user.IsActive)
            {
                // نفس الرد لتجنب كشف وجود البريد في قاعدة البيانات.
                TempData["ResetMessage"] = genericMessage;
                return RedirectToAction(nameof(ForgotPassword));
            }

            var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            var codeHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));
            var cacheKey = $"PasswordResetCode:{user.Id}";

            _memoryCache.Set(cacheKey, new PasswordResetCodeEntry
            {
                CodeHash = codeHash,
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10),
                Attempts = 0
            }, TimeSpan.FromMinutes(10));

            _memoryCache.Set(cooldownKey, true, TimeSpan.FromMinutes(1));

            var safeName = System.Net.WebUtility.HtmlEncode(user.FullName ?? user.UserName ?? "مستخدم سومر");
            var html = $@"
                <div dir='rtl' style='font-family:Arial,sans-serif;line-height:1.9;color:#263238'>
                    <h2 style='color:#210057'>استعادة كلمة المرور - منصة سومر</h2>
                    <p>مرحباً {safeName}،</p>
                    <p>رمز التحقق الخاص بك هو:</p>
                    <div style='font-size:30px;font-weight:bold;letter-spacing:8px;color:#210057;background:#f3efff;padding:14px;text-align:center;border-radius:10px'>{code}</div>
                    <p>الرمز صالح لمدة 10 دقائق، ولا تشاركه مع أي شخص.</p>
                    <p>إذا لم تطلب إعادة تعيين كلمة المرور، يمكنك تجاهل هذه الرسالة.</p>
                    <hr><small>منصة سومر التعليمية</small>
                </div>";

            try
            {
                await _emailSender.SendAsync(user.Email, "رمز استعادة كلمة المرور - منصة سومر", html);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send password reset code to {Email}", user.Email);
                _memoryCache.Remove(cacheKey);
                _memoryCache.Remove(cooldownKey);
                TempData["ResetError"] = "تعذر إرسال البريد حالياً. يرجى المحاولة لاحقاً أو التواصل مع الدعم.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            TempData["ResetMessage"] = genericMessage;
            return RedirectToAction(nameof(ForgotPassword));
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPasswordWithCode(ForgotPasswordViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Email) ||
                !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(model.Email))
            {
                ModelState.AddModelError(nameof(model.Email), "يرجى إدخال بريد إلكتروني صحيح");
                return View("ForgotPassword", model);
            }

            if (string.IsNullOrWhiteSpace(model.Code) ||
                !System.Text.RegularExpressions.Regex.IsMatch(model.Code, @"^\d{6}$"))
                ModelState.AddModelError(nameof(model.Code), "رمز التحقق يجب أن يتكون من 6 أرقام");

            if (string.IsNullOrWhiteSpace(model.NewPassword) || model.NewPassword.Length < 6)
                ModelState.AddModelError(nameof(model.NewPassword), "كلمة المرور يجب ألا تقل عن 6 محارف");

            if (model.NewPassword != model.ConfirmPassword)
                ModelState.AddModelError(nameof(model.ConfirmPassword), "كلمتا المرور غير متطابقتين");

            if (!ModelState.IsValid)
                return View("ForgotPassword", model);

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user == null || user.DeletedAt != null || !user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "رمز التحقق غير صحيح أو منتهي الصلاحية.");
                return View("ForgotPassword", model);
            }

            var cacheKey = $"PasswordResetCode:{user.Id}";
            if (!_memoryCache.TryGetValue<PasswordResetCodeEntry>(cacheKey, out var entry) || entry == null ||
                entry.ExpiresAtUtc <= DateTime.UtcNow)
            {
                _memoryCache.Remove(cacheKey);
                ModelState.AddModelError(string.Empty, "انتهت صلاحية رمز التحقق. اطلب رمزاً جديداً.");
                return View("ForgotPassword", model);
            }

            if (entry.Attempts >= 5)
            {
                _memoryCache.Remove(cacheKey);
                ModelState.AddModelError(string.Empty, "تجاوزت عدد المحاولات المسموح. اطلب رمزاً جديداً.");
                return View("ForgotPassword", model);
            }

            entry.Attempts++;
            var suppliedHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(model.Code)));
            var expectedBytes = Convert.FromHexString(entry.CodeHash);
            var suppliedBytes = Convert.FromHexString(suppliedHash);

            if (!CryptographicOperations.FixedTimeEquals(expectedBytes, suppliedBytes))
            {
                _memoryCache.Set(cacheKey, entry, entry.ExpiresAtUtc - DateTime.UtcNow);
                ModelState.AddModelError(string.Empty, "رمز التحقق غير صحيح.");
                return View("ForgotPassword", model);
            }

            // تغيير كلمة المرور عبر Identity دون تخزين كلمة المرور يدوياً في جدول المستخدم.
            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
            var resetResult = await _userManager.ResetPasswordAsync(user, resetToken, model.NewPassword);

            if (!resetResult.Succeeded)
            {
                foreach (var error in resetResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View("ForgotPassword", model);
            }

            _memoryCache.Remove(cacheKey);
            _memoryCache.Remove($"PasswordResetCooldown:{model.Email.Trim().ToUpperInvariant()}");

            await _signInManager.SignOutAsync();
            TempData["ResetMessage"] = "تم تغيير كلمة المرور بنجاح. يمكنك الآن تسجيل الدخول بكلمة المرور الجديدة.";
            return RedirectToAction(nameof(Login));
        }

        private sealed class PasswordResetCodeEntry
        {
            public string CodeHash { get; set; }
            public DateTime ExpiresAtUtc { get; set; }
            public int Attempts { get; set; }
        }

        [HttpGet]
        public IActionResult Profile()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Settings()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileModel model)
        {
            if (!ModelState.IsValid)
                return BadRequest();

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Unauthorized();

            if (!string.IsNullOrEmpty(model.Username))
                user.UserName = model.Username;

            if (!string.IsNullOrEmpty(model.Email))
                user.Email = model.Email;

            if (!string.IsNullOrEmpty(model.PhoneNumber))
                user.PhoneNumber = model.PhoneNumber;

            if (!string.IsNullOrEmpty(model.Description))
                user.Description = model.Description;

            user.ModifiedAt = DateTime.UtcNow;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
                return Ok();

            return BadRequest(result.Errors);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            _logger.LogInformation("User logged out");
            return RedirectToAction("Index", "Home");
        }

        [AllowAnonymous]


        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadAvatar(IFormFile avatarFile)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                    return Json(new { success = false, message = "المستخدم غير موجود" });

                if (avatarFile == null || avatarFile.Length == 0)
                    return Json(new { success = false, message = "لم يتم اختيار صورة" });

                // التحقق من الصيغة
                var ext = Path.GetExtension(avatarFile.FileName).ToLowerInvariant();
                if (!_allowedImageExtensions.Contains(ext))
                    return Json(new { success = false, message = "صيغة الصورة غير مدعومة (jpg, png, gif, webp فقط)" });

                // التحقق من الحجم
                if (avatarFile.Length > _maxAvatarSize)
                    return Json(new { success = false, message = "حجم الصورة يتجاوز 5 ميجابايت" });

                // حذف الصورة القديمة إن وجدت
                if (!string.IsNullOrEmpty(user.AvatarUrl) && user.AvatarUrl.StartsWith("/uploads/avatars/"))
                {
                    var oldPath = Path.Combine(_webHostEnvironment.WebRootPath, user.AvatarUrl.TrimStart('/'));
                    if (System.IO.File.Exists(oldPath))
                    {
                        try { System.IO.File.Delete(oldPath); } catch { /* تجاهل */ }
                    }
                }

                // إنشاء المجلد إن لم يوجد
                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "avatars");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                // اسم ملف فريد
                var fileName = $"{Guid.NewGuid()}{ext}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await avatarFile.CopyToAsync(stream);
                }

                // تحديث المستخدم
                user.AvatarUrl = $"/uploads/avatars/{fileName}";
                user.ModifiedAt = DateTime.Now;
                var result = await _userManager.UpdateAsync(user);

                if (!result.Succeeded)
                    return Json(new { success = false, message = "فشل تحديث الحساب" });

                return Json(new
                {
                    success = true,
                    message = "تم تحديث الصورة بنجاح",
                    avatarUrl = user.AvatarUrl
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading avatar");
                return Json(new { success = false, message = "حدث خطأ أثناء رفع الصورة" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveAvatar()
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                    return Json(new { success = false, message = "المستخدم غير موجود" });

                if (!string.IsNullOrEmpty(user.AvatarUrl) && user.AvatarUrl.StartsWith("/uploads/avatars/"))
                {
                    var oldPath = Path.Combine(_webHostEnvironment.WebRootPath, user.AvatarUrl.TrimStart('/'));
                    if (System.IO.File.Exists(oldPath))
                    {
                        try { System.IO.File.Delete(oldPath); } catch { /* تجاهل */ }
                    }
                }

                user.AvatarUrl = null;
                user.ModifiedAt = DateTime.Now;
                var result = await _userManager.UpdateAsync(user);

                if (!result.Succeeded)
                    return Json(new { success = false, message = "فشل تحديث الحساب" });

                return Json(new { success = true, message = "تمت إزالة الصورة" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing avatar");
                return Json(new { success = false, message = "حدث خطأ" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveTheme([FromBody] ThemePreference model)
        {
            if (model == null || (model.Theme != "dark" && model.Theme != "light"))
                return BadRequest();

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            // افترض أن لديك حقل Theme في User entity
            user.PreferredTheme = model.Theme;
            await _userManager.UpdateAsync(user);

            return Ok();
        }

        public class ThemePreference
        {
            public string Theme { get; set; } = "light";
        }
    }
}