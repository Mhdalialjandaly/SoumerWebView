using System.ComponentModel.DataAnnotations;

namespace SoumerMVCView.Models
{
    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "يرجى إدخال البريد الإلكتروني")]
        [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة")]
        [Display(Name = "البريد الإلكتروني")]
        public string Email { get; set; }

        [StringLength(6, MinimumLength = 6, ErrorMessage = "رمز التحقق يتكون من 6 أرقام")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "رمز التحقق يجب أن يتكون من 6 أرقام")]
        [Display(Name = "رمز التحقق")]
        public string Code { get; set; }

        [StringLength(100, MinimumLength = 6, ErrorMessage = "كلمة المرور يجب ألا تقل عن 6 محارف")]
        [DataType(DataType.Password)]
        [Display(Name = "كلمة المرور الجديدة")]
        public string NewPassword { get; set; }

        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "كلمتا المرور غير متطابقتين")]
        [Display(Name = "تأكيد كلمة المرور")]
        public string ConfirmPassword { get; set; }
    }
}
