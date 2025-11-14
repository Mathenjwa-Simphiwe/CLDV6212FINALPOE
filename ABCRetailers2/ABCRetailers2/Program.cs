using ABCRetailers2.Services;
using Microsoft.AspNetCore.Http.Features;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Register your services
builder.Services.AddScoped<IAzureStorageService, AzureStorageService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderBridgeService, OrderBridgeService>();
builder.Services.AddScoped<IAdminService, AdminService>();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Configure file upload limits
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 52428800; // 50MB
});
async Task InitializeServices(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    try
    {
        var storageService = scope.ServiceProvider.GetRequiredService<IAzureStorageService>();
        await storageService.InitializeAsync();

        // Create admin user
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var authServiceWithAdmin = authService as AuthService;
        if (authServiceWithAdmin != null)
        {
            await authServiceWithAdmin.CreateAdminUserAsync();
        }

        Console.WriteLine("Services initialized successfully!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Service initialization error: {ex.Message}");
    }
}


var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();