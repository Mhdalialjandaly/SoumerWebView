using DataAccess.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection;
using System.Reflection.Emit;

namespace DataAccess
{
    public partial class ApplicationDbContext : IdentityDbContext<User>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }
        public ApplicationDbContext() { }
     
        public DbSet<Teacher> Teachers { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<TeacherCourse> TeacherCourses { get; set; }
        public DbSet<CourseRegistration> CourseRegistrations { get; set; }
        public DbSet<Balance> Balances { get; set; }
        public DbSet<BalanceTransaction> BalanceTransactions { get; set; }
        public DbSet<TeacherGradeAssignment> TeacherGradeAssignments { get; set; }
        public DbSet<CourseVideo> CourseVideos { get; set; }
        public DbSet<PointsCode> PointsCodes { get; set; }
        public DbSet<CoursePdf> CoursePdfs { get; set; }

        public DbSet<Conversation> Conversations { get; set; }
        public DbSet<ConversationParticipant> ConversationParticipants { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<MessageRead> MessageReads { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<IdentityUserRole<string>>()
                .HasKey(ur => new { ur.UserId, ur.RoleId });
            // 1. ExamAttempt → Exam (Cascade)
            modelBuilder.Entity<ExamAttempt>()
                .HasOne(a => a.Exam)
                .WithMany(e => e.Attempts)
                .HasForeignKey(a => a.ExamId)
                .OnDelete(DeleteBehavior.Cascade);

            // 2. ExamQuestion → Exam (Cascade)
            modelBuilder.Entity<ExamQuestion>()
                .HasOne(q => q.Exam)
                .WithMany(e => e.Questions)
                .HasForeignKey(q => q.ExamId)
                .OnDelete(DeleteBehavior.Cascade);

            // 3. ExamOption → ExamQuestion (Cascade)
            modelBuilder.Entity<ExamOption>()
                .HasOne(o => o.ExamQuestion)
                .WithMany(q => q.Options)
                .HasForeignKey(o => o.ExamQuestionId)
                .OnDelete(DeleteBehavior.Cascade);

            // 4. ExamAnswer → ExamAttempt (Cascade)
            modelBuilder.Entity<ExamAnswer>()
                .HasOne(a => a.ExamAttempt)
                .WithMany(t => t.Answers)
                .HasForeignKey(a => a.ExamAttemptId)
                .OnDelete(DeleteBehavior.Cascade);

            // ✅ 5. ExamAnswer → ExamQuestion (NoAction) — حل مشكلة Cascade Cycle
            modelBuilder.Entity<ExamAnswer>()
                .HasOne(a => a.ExamQuestion)
                .WithMany()
                .HasForeignKey(a => a.ExamQuestionId)
                .OnDelete(DeleteBehavior.NoAction);

            // ✅ 6. ExamAnswer → ExamOption (NoAction) — لتجنب مسار ثالث
            modelBuilder.Entity<ExamAnswer>()
                .HasOne(a => a.SelectedOption)
                .WithMany()
                .HasForeignKey(a => a.SelectedOptionId)
                .OnDelete(DeleteBehavior.NoAction);
            OnModelCreatingPartial(modelBuilder);

            // ============ Chat Configurations ============

            modelBuilder.Entity<ConversationParticipant>(entity =>
            {
                entity.HasOne(p => p.Conversation)
                    .WithMany(c => c.Participants)
                    .HasForeignKey(p => p.ConversationId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(p => p.User)
                    .WithMany()
                    .HasForeignKey(p => p.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                // فهرس فريد: مستخدم واحد في محادثة مرة واحدة
                entity.HasIndex(p => new { p.ConversationId, p.UserId }).IsUnique();
            });

            modelBuilder.Entity<Message>(entity =>
            {
                entity.HasOne(m => m.Conversation)
                    .WithMany(c => c.Messages)
                    .HasForeignKey(m => m.ConversationId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(m => m.Sender)
                    .WithMany()
                    .HasForeignKey(m => m.SenderId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(m => m.ReplyToMessage)
                    .WithMany()
                    .HasForeignKey(m => m.ReplyToMessageId)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasIndex(m => new { m.ConversationId, m.SentAt });
            });

            modelBuilder.Entity<MessageRead>(entity =>
            {
                entity.HasOne(mr => mr.Message)
                    .WithMany(m => m.Reads)
                    .HasForeignKey(mr => mr.MessageId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(mr => mr.User)
                    .WithMany()
                    .HasForeignKey(mr => mr.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(mr => new { mr.MessageId, mr.UserId }).IsUnique();
            });

            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
    }
}