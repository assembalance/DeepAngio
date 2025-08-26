using DeepAngio.Services;
using DeepAngio.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add Entity Framework with SQLite
builder.Services.AddDbContext<DeepAngioDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register custom services
builder.Services.AddScoped<IDicomProcessingService, DicomProcessingService>();
builder.Services.AddScoped<IMediaProcessingService, MediaProcessingService>();
builder.Services.AddScoped<IAIAnalysisService, AIAnalysisService>();
builder.Services.AddScoped<IReportGenerationService, ReportGenerationService>();

// Configure file upload limits for Kestrel
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 100 * 1024 * 1024; // 100MB
});

// Configure URLs
builder.WebHost.UseUrls("http://localhost:5000", "https://localhost:5001");

// Configure form options for file uploads
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 100 * 1024 * 1024; // 100MB
    options.ValueLengthLimit = int.MaxValue;
    options.ValueCountLimit = int.MaxValue;
    options.KeyLengthLimit = int.MaxValue;
});

var app = builder.Build();

// Ensure database is created and migrated
try
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<DeepAngioDbContext>();
    var dbLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    dbLogger.LogInformation("Creating database if it doesn't exist...");
    await context.Database.EnsureCreatedAsync();
    dbLogger.LogInformation("Database ready.");
}
catch (Exception ex)
{
    var dbLogger = app.Services.GetRequiredService<ILogger<Program>>();
    dbLogger.LogError(ex, "An error occurred while creating the database.");
    // Don't stop the application, continue without database for now
}

// Configure the HTTP request pipeline.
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

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Add some logging to see if the app is starting
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("DeepAngio application is starting...");
logger.LogInformation("Navigate to: https://localhost:5001 (HTTPS) or http://localhost:5000 (HTTP)");

app.Run();
