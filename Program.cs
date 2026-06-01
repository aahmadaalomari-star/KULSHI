using KULSHI.Models;
using KULSHI.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SharpDX.DXGI;
using System.Data.Common;
using System.Globalization;
using System.Globalization;
namespace KULSHI
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddHttpClient();
            builder.Services.AddScoped<PayPalService>();
            // Add services to the container.
            builder.Services.AddControllersWithViews();

            #region Language
            builder.Services.AddLocalization(options => options.ResourcesPath = "Resource");
            builder.Services.Configure<RequestLocalizationOptions>(options =>
            {
                var supported_Languages = new[]
                {
                    new CultureInfo("en"),
                    new CultureInfo("ar"),
                };
                options.DefaultRequestCulture = new RequestCulture("en");
                options.SupportedCultures = supported_Languages;
                options.SupportedUICultures = supported_Languages;
            });
            #endregion

            #region database
            builder.Services.AddDbContext<AppDbContext>(option =>
                    option.UseSqlServer(builder.Configuration.GetConnectionString("DbConnection")));
            #endregion

            #region Identity

            _ = builder.Services.AddIdentity<IdentityUser, IdentityRole>(
                Option =>
                {
                    Option.Password.RequireDigit = true;
                    Option.Password.RequiredLength = 8;
                    Option.Password.RequireNonAlphanumeric = false;
                    Option.Password.RequireUppercase = true;
                    Option.Password.RequireLowercase = true;
                    Option.User.RequireUniqueEmail = true;
                    Option.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(1); 
                    Option.Lockout.MaxFailedAccessAttempts = 20;                       
                    Option.Lockout.AllowedForNewUsers = true;                        

                }
                ).AddEntityFrameworkStores<AppDbContext>();
            builder.Services.AddSession();
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddMemoryCache();
            builder.Services.ConfigureApplicationCookie(
                options =>
                {
                    options.AccessDeniedPath = "/User/AccessDenied";
                    options.LoginPath = "/User/Login";
                    options.Cookie.Name = "Cookie";
                    options.Cookie.HttpOnly = true;
                    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                    options.ReturnUrlParameter = CookieAuthenticationDefaults.ReturnUrlParameter;

                }

                );

            #endregion
            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }
            app.UseRequestLocalization(app.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value);

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();
            app.UseSession();

            app.UseAuthentication();
            app.UseAuthorization();

            var loc = app.Services.GetService<IOptions<RequestLocalizationOptions>>();
            app.UseRequestLocalization(loc.Value);

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
