using Microsoft.EntityFrameworkCore;
using SIMS.SimsDB.Entities;

namespace SIMS.SimsDB
{
    public class SimsDbContext : DbContext
    {
        public SimsDbContext(DbContextOptions options) : base(options) { }
        public DbSet<User> Users { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<AcademicProgram> Programs { get; set; }
        public DbSet<ClassSession> ClassSessions { get; set; }
        public DbSet<AttendanceRecord> Attendance { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<AcademicProgram>(e =>
            {
                e.ToTable("Programs");
                e.HasKey(p => p.Name);
                e.Property(p => p.Name).HasMaxLength(50);
            });

            modelBuilder.Entity<User>(e =>
            {
                e.ToTable("Users");
                e.HasKey("Id");
                e.HasIndex(u => u.Username).IsUnique();
                e.HasIndex(u => u.Email).IsUnique();
                e.Property(u => u.Role).HasDefaultValue("Student");
                e.Property(u => u.Status).HasDefaultValue(0);
                e.HasOne(u => u.Student).WithMany().HasForeignKey(u => u.StudentId).OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Student>(e =>
            {
                e.ToTable("Students");
                e.HasKey(s => s.StudentId);
                e.Property(s => s.StudentId).HasMaxLength(10);
                e.Property(s => s.IdNumber).HasMaxLength(20);
                e.Property(s => s.FullName).HasMaxLength(100);
                e.Property(s => s.Email).HasMaxLength(150);
                e.Property(s => s.Phone).HasMaxLength(20);
                e.Property(s => s.Program).HasMaxLength(50);
                e.Property(s => s.DateOfBirth).HasColumnType("date");
                e.Property(s => s.Gpa).HasPrecision(3, 2);
                e.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
                e.HasIndex(s => s.Email).IsUnique();
                e.HasIndex(s => s.IdNumber).IsUnique();
            });

            modelBuilder.Entity<Course>(e =>
            {
                e.ToTable("Courses");
                e.HasKey(c => c.CourseId);
                e.Property(c => c.CourseId).HasMaxLength(10);
                e.Property(c => c.Code).HasMaxLength(20);
                e.Property(c => c.Title).HasMaxLength(150);
                e.Property(c => c.Program).HasMaxLength(50);
                e.HasIndex(c => c.Code).IsUnique();
                e.HasOne<User>().WithMany().HasForeignKey(c => c.FacultyId).OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<ClassSession>(e =>
            {
                e.ToTable("ClassSessions");
                e.HasKey(x => x.Id);
                e.Property(x => x.CourseId).HasMaxLength(10);
                e.Property(x => x.StartTime).HasColumnType("time(0)");
                e.Property(x => x.EndTime).HasColumnType("time(0)");
                e.Property(x => x.Room).HasMaxLength(30);
                e.HasIndex(x => x.CourseId);
                e.HasOne(x => x.Course).WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<AttendanceRecord>(e =>
            {
                e.ToTable("Attendance");
                e.HasKey(x => x.Id);
                e.Property(x => x.CourseId).HasMaxLength(10);
                e.Property(x => x.StudentId).HasMaxLength(10);
                e.Property(x => x.Date).HasColumnType("date");
                e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
                e.Property(x => x.Note).HasMaxLength(200);
                e.HasIndex(x => new { x.CourseId, x.StudentId, x.Date }).IsUnique();
                e.HasOne<Course>().WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Enrollment>(e =>
            {
                e.ToTable("Enrollments");
                e.HasKey(x => x.Id);
                e.Property(x => x.StudentId).HasMaxLength(10);
                e.Property(x => x.CourseId).HasMaxLength(10);
                e.Property(x => x.EnrolledDate).HasColumnType("date");
                e.HasIndex(x => new { x.StudentId, x.CourseId }).IsUnique();
                e.HasOne(x => x.Student).WithMany(s => s.Enrollments).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Course).WithMany(c => c.Enrollments).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
