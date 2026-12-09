using DataAccess;
using DataAccess.Entities;
using DataAccess.Setup;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using SoumerMVCView.Hubs;
using SoumerMVCView.Services.BalanceService;
using SoumerMVCView.Services.Conversation;
using SoumerMVCView.Services.CourseService;
using SoumerMVCView.Services.Email;
using SoumerMVCView.Services.ExamService;
using SoumerMVCView.Services.TeacherAssignmentService;
using SoumerMVCView.ViewComponents;

namespace SoumerMVCView
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllersWithViews(options =>
            {
                var policy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();
                options.Filters.Add(new AuthorizeFilter(policy));
            });
      
            builder.Services.AddIInjectableDependencies(builder.Configuration);
            // Other Services
            builder.Services.AddScoped<ITeacherAssignmentService, TeacherAssignmentService>();
            builder.Services.AddScoped<IBalanceService, BalanceService>();
            builder.Services.AddScoped<ICourseService, CourseService>();
            builder.Services.AddScoped<ICourseVideoService, CourseVideoService>();
            builder.Services.AddScoped<UserHeaderViewComponent>();
            builder.Services.AddScoped<IExamService, ExamService>();
            // ثانياً: تسجيل Identity
            builder.Services.AddIdentity<User, IdentityRole>(options =>
            {
                // إعدادات كلمة المرور
                options.Password.RequireDigit = true;
                options.Password.RequiredLength = 6;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;

                // إعدادات المستخدم
                options.User.RequireUniqueEmail = true;

                // إعدادات تسجيل الدخول
                options.SignIn.RequireConfirmedAccount = false;
                options.SignIn.RequireConfirmedEmail = false;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            // ثالثاً: إعدادات الـ Controllers مع الـ Authorization
            builder.Services.AddControllersWithViews(options =>
            {
                var policy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();
                options.Filters.Add(new AuthorizeFilter(policy));
            });

            // رابعاً: إضافة Razor Pages إذا لزم الأمر
            builder.Services.AddRazorPages();

            builder.Services.AddMemoryCache();
            builder.Services.Configure<SmtpEmailOptions>(builder.Configuration.GetSection("Smtp"));
            builder.Services.AddTransient<IAppEmailSender, SmtpEmailSender>();

            builder.Services.AddSignalR(options =>
            {
                options.EnableDetailedErrors = true;
                options.MaximumReceiveMessageSize = 32 * 1024;
            });

            builder.Services.AddScoped<IChatService, ChatService>();

            var app = builder.Build();

            using (var context = new ApplicationDbContext())
            {
                context.Database.MigrateAsync();
            }

            using (var scope = app.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                dbContext.Database.Migrate();
            }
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

            app.MapControllerRoute(
                name: "account",
                pattern: "Account/{action=Login}/{id?}",
                defaults: new { controller = "Account" })
                .AllowAnonymous();

            app.MapHub<ChatHub>("/hubs/chat");

            app.Run();
        }
    }
}
