using Autofac;
using Autofac.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);

// Use Autofac as the DI container for .NET 8.0
builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());

// ---------------------------------------------------------------------------
// Configuration
// ---------------------------------------------------------------------------
// builder.Configuration already loads appsettings.json and environment
// variables by default in .NET 8. AWS SSM parameters are retrieved at runtime
// via ConfigurationSetup (see App_Start/ConfigurationSetup.cs.bak) when the
// relevant Services/* switches are set to "aws" in appsettings.json.
// Make the resolved IConfiguration available through the static helper that
// the rest of the application uses (replaces the assignment that was in the
// old Startup constructor).
ConfigurationManager.Configuration = builder.Configuration;

// ---------------------------------------------------------------------------
// Services
// ---------------------------------------------------------------------------
builder.Services.AddControllersWithViews(options =>
{
    // Migrated from FilterConfig.RegisterGlobalFilters:
    // HandleErrorAttribute is superseded by UseExceptionHandler middleware
    // below. AuthorizeAttribute is registered as a global filter so that
    // every controller action requires an authenticated user by default.
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter(
        new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build()));
});

// ---------------------------------------------------------------------------
// Build
// ---------------------------------------------------------------------------
var app = builder.Build();

// ---------------------------------------------------------------------------
// Middleware pipeline
// Ordering follows ASP.NET Core conventions:
//   Exception handling → HTTPS redirect → Static files → Routing
//   → Authentication → Authorization → Endpoints
// ---------------------------------------------------------------------------
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    // Migrated from Application_Error / ELMAH / custom error pages.
    // NLog-based structured error logging is wired separately via NLog.config.
    app.UseExceptionHandler("/Home/Error");
    // Default HSTS value is 30 days; adjust for production as needed.
    // See https://aka.ms/aspnetcore-hsts
    app.UseHsts();
}

app.UseHttpsRedirection();

// Serve files from wwwroot (replaces System.Web.Optimization / BundleConfig).
app.UseStaticFiles();

app.UseRouting();

// Authentication middleware must appear after UseRouting and before
// UseAuthorization so that route-based auth policies resolve correctly.
app.UseAuthentication();
app.UseAuthorization();

// ---------------------------------------------------------------------------
// Routing — migrated from RouteConfig.RegisterRoutes and
//           AreaRegistration.RegisterAllAreas
// ---------------------------------------------------------------------------
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}",
    defaults: null,
    constraints: null,
    dataTokens: new { area = "Admin" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// ---------------------------------------------------------------------------
// Static configuration accessor — replaces the class that lived in Startup.cs
// and is referenced throughout the application via ConfigurationManager.Configuration.
// ---------------------------------------------------------------------------
public static class ConfigurationManager
{
    public static IConfiguration Configuration { get; set; } = default!;
}
