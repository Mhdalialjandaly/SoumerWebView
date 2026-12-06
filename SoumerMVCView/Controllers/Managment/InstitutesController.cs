using DataAccess.IRepositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoumerMVCView.Services.TeacherAssignmentService;
using System.Globalization;
using System.Reflection;

namespace SoumerMVCView.Controllers.Managment
{
    [Authorize]
    public class InstitutesController : Controller
    {
        private readonly ILogger<InstitutesController> _logger;
        private readonly ITeacherRepository _teacherRepository;
        private readonly ITeacherAssignmentService _assignmentService;

        public InstitutesController(
            ILogger<InstitutesController> logger,
            ITeacherRepository teacherRepository,
            ITeacherAssignmentService assignmentService)
        {
            _logger = logger;
            _teacherRepository = teacherRepository;
            _assignmentService = assignmentService;
        }

        // صفحة دليل المعاهد
        public async Task<IActionResult> Index()
        {
            try
            {
                var teachers = await _teacherRepository.GetAll();

                var model = new InstituteDirectoryViewModel
                {
                    Institutes = teachers.Select(t => new InstituteCardViewModel
                    {
                        Id = t.Id,
                        Name = t.Name ?? "معهد تعليمي",
                        Subject = t.Subject ?? string.Empty,
                        Description = t.Bio ?? string.Empty,
                        Image = t.Image ?? string.Empty,

                        // الحقول الإضافية اختيارية: تُقرأ فقط إذا كانت موجودة فعلاً في TeacherDto.
                        Location = ReadString(t, "City", "Location", "Address", "Governorate", "Area", "Region", "District"),
                        Phone = ReadString(t, "Phone", "PhoneNumber", "Mobile", "MobileNumber", "ContactNumber"),
                        WhatsApp = ReadString(t, "WhatsApp", "Whatsapp", "WhatsAppNumber", "WhatsappNumber"),
                        Rating = ReadNullableDouble(t, "Rating", "AverageRating", "Rate"),
                        Latitude = ReadNullableDouble(t, "Latitude", "Lat"),
                        Longitude = ReadNullableDouble(t, "Longitude", "Lng", "Lon", "Long")
                    }).ToList()
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading institutes page");
                return View(new InstituteDirectoryViewModel());
            }
        }

        // الحصول على بيانات المعاهد (API)
        [HttpGet]
        public async Task<IActionResult> GetInstitutesData()
        {
            try
            {
                var institutes = await _teacherRepository.GetAll();
                return Json(new { success = true, institutes });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting institutes data");
                return Json(new { success = false, message = "حدث خطأ في تحميل بيانات المعاهد" });
            }
        }

        // الحصول على تفاصيل معهد معين
        [HttpGet]
        public async Task<IActionResult> GetInstituteDetails(int id)
        {
            try
            {
                var teacher = await _teacherRepository.GetById(id);
                if (teacher == null)
                    return Json(new { success = false, message = "المعهد غير موجود" });

                return Json(new { success = true, institute = teacher });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting institute details for ID: {Id}", id);
                return Json(new { success = false, message = "حدث خطأ في تحميل بيانات المعهد" });
            }
        }

        private static string ReadString(object source, params string[] propertyNames)
        {
            if (source == null) return string.Empty;

            foreach (var name in propertyNames)
            {
                var property = source.GetType().GetProperty(
                    name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

                var value = property?.GetValue(source);
                if (value == null) continue;

                var text = Convert.ToString(value, CultureInfo.CurrentCulture);
                if (!string.IsNullOrWhiteSpace(text)) return text.Trim();
            }

            return string.Empty;
        }

        private static double? ReadNullableDouble(object source, params string[] propertyNames)
        {
            var text = ReadString(source, propertyNames);
            if (string.IsNullOrWhiteSpace(text)) return null;

            if (double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var invariant))
                return invariant;

            if (double.TryParse(text, NumberStyles.Any, CultureInfo.CurrentCulture, out var current))
                return current;

            return null;
        }
    }

    public class InstituteDirectoryViewModel
    {
        public List<InstituteCardViewModel> Institutes { get; set; } = new();
    }

    public class InstituteCardViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Image { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string WhatsApp { get; set; } = string.Empty;
        public double? Rating { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
    }
}
