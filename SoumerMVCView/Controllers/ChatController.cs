using DataAccess.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Models;
using SoumerMVCView.Hubs;
using SoumerMVCView.Services;
using SoumerMVCView.Services.Conversation;

namespace SoumerMVCView.Controllers
{
    [Authorize]
    public class ChatController : Controller
    {
        private readonly IChatService _chatService;
        private readonly UserManager<User> _userManager;
        private readonly IWebHostEnvironment _env;

        public ChatController(IChatService chatService, UserManager<User> userManager, IWebHostEnvironment env)
        {
            _chatService = chatService;
            _userManager = userManager;
            _env = env;
        }

        public async Task<IActionResult> Index(int? conversationId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var model = new ChatViewModel
            {
                CurrentUserId = user.Id,
                CurrentUserName = user.FullName,
                Conversations = await _chatService.GetUserConversationsAsync(user.Id)
            };

            if (conversationId.HasValue)
            {
                var isParticipant = await _chatService.UserIsParticipantAsync(conversationId.Value, user.Id);
                if (isParticipant)
                {
                    model.ActiveConversation = model.Conversations
                        .FirstOrDefault(c => c.Id == conversationId.Value);
                    model.Messages = await _chatService.GetMessagesAsync(conversationId.Value, user.Id);
                }
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> GetMessages(int conversationId, int skip = 0, int take = 50)
        {
            var user = await _userManager.GetUserAsync(User);
            if (!await _chatService.UserIsParticipantAsync(conversationId, user.Id))
                return Forbid();

            var messages = await _chatService.GetMessagesAsync(conversationId, user.Id, skip, take);
            return Json(new { success = true, messages });
        }

        [HttpPost]
        public async Task<IActionResult> StartConversation([FromBody] StartConversationRequest req)
        {
            if (string.IsNullOrEmpty(req?.UserId)) return BadRequest();

            var user = await _userManager.GetUserAsync(User);
            var conv = await _chatService.GetOrCreateDirectConversationAsync(user.Id, req.UserId);
            return Json(new { success = true, conversationId = conv.Id });
        }

        [HttpGet]
        public async Task<IActionResult> SearchUsers(string query)
        {
            if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
                return Json(new { success = true, users = new List<object>() });

            var user = await _userManager.GetUserAsync(User);
            var users = await _chatService.SearchUsersAsync(query, user.Id);
            return Json(new { success = true, users });
        }

        [HttpPost]
        [RequestSizeLimit(10 * 1024 * 1024)]
        public async Task<IActionResult> UploadAttachment(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("لم يتم اختيار ملف");
            if (file.Length > 10 * 1024 * 1024) return BadRequest("الحجم الأقصى 10MB");

            var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".pdf", ".doc", ".docx", ".mp3", ".mp4" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext)) return BadRequest("نوع الملف غير مدعوم");

            var folder = Path.Combine(_env.WebRootPath, "uploads", "chat");
            Directory.CreateDirectory(folder);

            var fileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(folder, fileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
                await file.CopyToAsync(stream);

            return Json(new
            {
                success = true,
                url = $"/uploads/chat/{fileName}",
                name = file.FileName,
                size = file.Length
            });
        }

        [HttpGet]
        public IActionResult CheckOnline(string userId)
        {
            return Json(new
            {
                isOnline = ChatHub.IsUserOnline(userId),
                lastSeen = ChatHub.GetLastSeen(userId)
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetUnreadCount()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();
            var count = await _chatService.GetTotalUnreadCountAsync(user.Id);
            return Json(new { success = true, count });
        }
    }

    public class StartConversationRequest
    {
        public string UserId { get; set; }
    }
}