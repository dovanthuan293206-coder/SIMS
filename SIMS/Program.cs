using Microsoft.EntityFrameworkCore;
using SIMS.Factories;
using SIMS.Interfaces;
using SIMS.Models;
using SIMS.Repositories;
using SIMS.Rules;
using SIMS.Security;
using SIMS.Services;
using SIMS.SimsDB;
using SIMS.Validators;

namespace SIMS
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // config connect to database
            builder.Services.AddDbContext<SimsDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultSqlServer")));

            // repositories (data access)
            builder.Services.AddScoped<IUserRepository, UserRepository>();
            builder.Services.AddScoped<IStudentRepository, StudentRepository>();
            builder.Services.AddScoped<ICourseRepository, CourseRepository>();
            builder.Services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();

            builder.Services.AddScoped<IAccountRepository, AccountRepository>();
            builder.Services.AddScoped<IAccountService, AccountService>();
            builder.Services.AddScoped<IFacultyService, FacultyService>();
            builder.Services.AddScoped<IScheduleRepository, ScheduleRepository>();
            builder.Services.AddScoped<IAttendanceRepository, AttendanceRepository>();
            builder.Services.AddScoped<IScheduleService, ScheduleService>();
            builder.Services.AddScoped<ITeachingAssignmentService, TeachingAssignmentService>();
            builder.Services.AddScoped<IAttendanceService, AttendanceService>();
            builder.Services.AddScoped<IProgramRepository, ProgramRepository>();
            builder.Services.AddScoped<IProgramService, ProgramService>();

            // security
            builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
            builder.Services.AddSingleton<ITokenProvider, TokenProvider>();

            // validators + factory
            builder.Services.AddSingleton<IValidator<StudentFormViewModel>, StudentValidator>();
            builder.Services.AddSingleton<IValidator<CourseFormViewModel>, CourseValidator>();
            builder.Services.AddScoped<IStudentFactory, StudentFactory>();

            // enrollment rules (checked in this order). Add a new rule here without touching EnrollmentService (OCP).
            builder.Services.AddSingleton<IEnrollmentRule, ActiveStudentRule>();
            builder.Services.AddSingleton<IEnrollmentRule, ProgramMatchRule>();
            builder.Services.AddSingleton<IEnrollmentRule, CourseCapacityRule>();
            builder.Services.AddSingleton<IEnrollmentRule, DuplicateEnrollmentRule>();

            // application services
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<IStudentService, StudentService>();
            builder.Services.AddScoped<ICourseService, CourseService>();
            builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
            builder.Services.AddScoped<IDashboardService, DashboardService>();

            // login = cookie authentication; the role claim drives [Authorize(Roles = ...)]
            builder.Services
                .AddAuthentication(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.LoginPath = "/Login";
                    options.AccessDeniedPath = "/Login/AccessDenied";
                    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                    options.SlidingExpiration = true;
                    options.Cookie.Name = "SIMS.Auth";
                    options.Cookie.HttpOnly = true;
                    // sign out at once if the account was deleted, locked or changed
                    options.Events.OnValidatePrincipal = async context =>
                    {
                        var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
                        var idText = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                        var user = int.TryParse(idText, out var id) ? await users.GetUserById(id) : null;
                        if (user is null || user.Status != 0 || !context.Principal!.IsInRole(user.Role) ||
                            context.Principal.FindFirst("StudentId")?.Value != user.StudentId)
                        {
                            context.RejectPrincipal();
                        }
                    };
                });
            builder.Services.AddAuthorization();

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            var app = builder.Build();

            // load the majors added by administrators; keep the built-in list if the table does not exist yet
            using (var scope = app.Services.CreateScope())
            {
                try { scope.ServiceProvider.GetRequiredService<IProgramService>().RefreshAsync().GetAwaiter().GetResult(); }
                catch (Exception ex) { app.Logger.LogWarning(ex, "Could not load programs from the database; using the default list."); }
            }

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Login}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
