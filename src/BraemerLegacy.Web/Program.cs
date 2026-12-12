using System;
using System.IO;
using BraemerLegacy.Common;
using BraemerLegacy.Data;

// Global.asax.cs Application_Start equivalent.
var builder = WebApplication.CreateBuilder(args);

ConfigurationManager.Load(Path.Combine(builder.Environment.ContentRootPath, "Web.config"));
Logger.Info("BraemerLegacy starting (" + ConfigurationManager.Get("Environment") + ")");
DbInitializer.EnsureDatabase();

builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(ConfigurationManager.GetInt("SessionTimeoutMinutes", 480));
    options.Cookie.Name = "ASP.NET_SessionId";   // keeps the old cookie name so the F5 load balancer rules still work
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment() && !ConfigurationManager.GetBool("ShowDebugInfo"))
{
    app.UseExceptionHandler("/Home/Error");
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseStaticFiles();
app.UseRouting();
app.UseSession();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
