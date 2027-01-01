if (args is ["--account", var name, var role] && role is "Writer" or "Admin"
    && System.Text.RegularExpressions.Regex.IsMatch(name, @"^[a-zA-Z0-9_-]{1,50}$"))
{
    Console.Write($"Choose a password for {name} (at least 10 characters): ");
    var password = new System.Text.StringBuilder();
    while (true)
    {
        var key = Console.ReadKey(true);
        if (key.Key == ConsoleKey.Enter) break;
        if (key.Key == ConsoleKey.Backspace && password.Length > 0) password.Length--;
        else if (!char.IsControl(key.KeyChar)) password.Append(key.KeyChar);
    }
    if (password.Length < 10) { Console.WriteLine("Password too short."); return; }
    var hash = new Microsoft.AspNetCore.Identity.PasswordHasher<string>().HashPassword(name, password.ToString());
    foreach (var pair in new[] { ("Hash", hash), ("Role", role) })
    {
        var start = new System.Diagnostics.ProcessStartInfo("dotnet") { UseShellExecute = false };
        foreach (var token in new[] { "user-secrets", "set", $"BlogAccounts:{name}:{pair.Item1}", pair.Item2 })
            start.ArgumentList.Add(token);
        using var cmd = System.Diagnostics.Process.Start(start)!;
        cmd.WaitForExit();
        if (cmd.ExitCode != 0) return;
    }
    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddMemoryCache();
builder.Services.AddScoped<BlogEngine.Repositories.ArticleRepository>();

builder.Services.AddAuthentication("Blog").AddCookie("Blog", options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Login";
    options.Cookie.Name = "BlogEngine.Session";
    options.ExpireTimeSpan = TimeSpan.FromHours(4);
});
var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// SEO Friendly Route
app.MapControllerRoute(
    name: "seo",
    pattern: "articles/{year:int}/{slug}",
    defaults: new
    {
        controller = "Article",
        action = "Category"
    });

// Article Route
app.MapControllerRoute(
    name: "articles",
    pattern: "Article/{action=Index}/{id?}",
    defaults: new
    {
        controller = "Article"
    });

// Default Route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();