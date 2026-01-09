using System.IO;
using System.Text;
using System.Text.Json;
using GFits.StylistAgent.Infrastructure;
using GFits.StylistAgent.Web;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Infrastructure and persistence
//builder.Services.AddDbContext<GFitsDbContext>(options =>
//    options.UseInMemoryDatabase("GFitsDb")
//           .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning)));

// Application and infrastructure services
builder.Services.AddScoped<GFits.StylistAgent.Application.IOutfitRequestQueue, EfOutfitRequestQueue>();
builder.Services.AddScoped<GFits.StylistAgent.Application.IUserProfileRepository, EfUserProfileRepository>();
builder.Services.AddScoped<GFits.StylistAgent.Application.IProductCatalog, EfProductCatalog>();
builder.Services.AddScoped<GFits.StylistAgent.Application.IOutfitRecommendationRepository, EfOutfitRecommendationRepository>();
builder.Services.AddScoped<GFits.StylistAgent.Application.IWardrobeRepository, EfWardrobeRepository>();

builder.Services.AddScoped<GFits.StylistAgent.Application.QueueService>();
builder.Services.AddScoped<GFits.StylistAgent.Application.RecommendationService>();
builder.Services.AddScoped<GFits.StylistAgent.Application.StylingPolicy>();
builder.Services.AddScoped<GFits.StylistAgent.Application.WardrobeService>();
builder.Services.AddScoped<GFits.StylistAgent.Application.WardrobeAgent>();

// Product import service - kept for manual import endpoint if needed, but automatic import is disabled
// Products are added manually through the UI only (no API import)
builder.Services.AddScoped<GFits.StylistAgent.Application.ProductImportService>();

// Environment monitoring service (business logic for queue replenishment)
builder.Services.AddScoped<GFits.StylistAgent.Application.EnvironmentMonitoringService>();
builder.Services.AddScoped<GFits.StylistAgent.Application.MannequinService>();
builder.Services.AddScoped<GFits.StylistAgent.Application.OutfitRecommendationService>();
builder.Services.AddScoped<GFits.StylistAgent.Application.EnvironmentSimulator>();
builder.Services.AddScoped<GFits.StylistAgent.Application.StylingAgentRunner>();
builder.Services.AddScoped<GFits.StylistAgent.Application.IUserFeedbackRepository, EfUserFeedbackRepository>();
builder.Services.AddScoped<GFits.StylistAgent.Application.LearningService>();
builder.Services.AddScoped<GFits.StylistAgent.Application.IOutfitRecommendationRepository, EfOutfitRecommendationRepository>();

// Authentication and User Management
builder.Services.AddScoped<GFits.StylistAgent.Application.IAuthService, AuthService>();
builder.Services.AddScoped<GFits.StylistAgent.Application.ISavedOutfitRepository, EfSavedOutfitRepository>();

// Multi-Algorithm Recommendation System
builder.Services.AddScoped<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.ContentBasedRecommendationAlgorithm>();
builder.Services.AddScoped<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.RuleBasedRecommendationAlgorithm>(sp =>
{
    var feedbackRepo = sp.GetService<GFits.StylistAgent.Application.IUserFeedbackRepository>();
    return new GFits.StylistAgent.Application.MultiAlgorithmRecommendation.RuleBasedRecommendationAlgorithm(feedbackRepo);
});
builder.Services.AddScoped<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.ColorHarmonyRecommendationAlgorithm>();
builder.Services.AddScoped<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.CollaborativeFilteringAlgorithm>();
builder.Services.AddScoped<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.ImageBasedRecommendationAlgorithm>();

builder.Services.AddScoped<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.MultiAlgorithmRecommendationOrchestrator>(sp =>
{
    var algorithms = new List<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.IRecommendationAlgorithm>
    {
        sp.GetRequiredService<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.ContentBasedRecommendationAlgorithm>(),
        sp.GetRequiredService<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.RuleBasedRecommendationAlgorithm>(),
        sp.GetRequiredService<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.ColorHarmonyRecommendationAlgorithm>(),
        sp.GetRequiredService<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.CollaborativeFilteringAlgorithm>(),
        sp.GetRequiredService<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.ImageBasedRecommendationAlgorithm>()
    };
    var productCatalog = sp.GetRequiredService<GFits.StylistAgent.Application.IProductCatalog>();
    var feedbackRepository = sp.GetService<GFits.StylistAgent.Application.IUserFeedbackRepository>();
    return new GFits.StylistAgent.Application.MultiAlgorithmRecommendation.MultiAlgorithmRecommendationOrchestrator(algorithms, productCatalog, feedbackRepository);
});

builder.Services.AddScoped<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.MultiAlgorithmRecommendationService>();

// AI Integration: Connecting .NET Thinking phase to Python ML module.
builder.Services.AddHttpClient<GFits.StylistAgent.Application.IPythonAiClient, GFits.StylistAgent.Infrastructure.PythonAiClient>();
builder.Services.AddScoped<GFits.StylistAgent.Application.IZaraScraperService, GFits.StylistAgent.Infrastructure.ZaraScraperService>();
builder.Services.AddScoped<GFits.StylistAgent.Web.ImageStorageService>();

// Background worker
builder.Services.AddHostedService<StylingAgentBackgroundWorker>();

// Infrastructure and persistence - SQLite database
var dbPath = Path.Combine(builder.Environment.ContentRootPath, "Data", "gfits.db");
var dbDirectory = Path.GetDirectoryName(dbPath);
if (!string.IsNullOrEmpty(dbDirectory) && !Directory.Exists(dbDirectory))
{
    Directory.CreateDirectory(dbDirectory);
}

builder.Services.AddDbContext<GFitsDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}")
           .EnableSensitiveDataLogging(builder.Environment.IsDevelopment()));


// Controllers and SignalR
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase; // Use camelCase for JSON
        options.JsonSerializerOptions.WriteIndented = false;
    });
builder.Services.AddSignalR();

// Configure multipart form options for file uploads
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 10_000_000; // 10MB
    options.ValueLengthLimit = 10_000_000;
    options.MemoryBufferThreshold = Int32.MaxValue;
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        policy => policy
            .WithOrigins("http://localhost:5173", "http://localhost:5174", "http://localhost:3000") // Vite/React default ports
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials()
            .SetIsOriginAllowed(origin => 
                origin != null && 
                (origin.StartsWith("http://localhost:") || origin.StartsWith("https://localhost:"))));
});

builder.Services.AddOpenApi();

// JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"] ?? "YourSuperSecretKeyThatShouldBeAtLeast32CharactersLongForHS256";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "GFits";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "GFitsUsers";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});

builder.Services.AddAuthorization();

var app = builder.Build();

// Apply database migrations (preserves existing data)
try
{
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<GFitsDbContext>();
        dbContext.Database.Migrate(); // Use Migrate() instead of EnsureCreated() to preserve data
        Console.WriteLine("[STARTUP] Database migrations applied successfully.");
    }
}
catch (Exception ex)
{
    Console.WriteLine($"[STARTUP] Error applying migrations: {ex.Message}");
    Console.WriteLine($"[STARTUP] Stack trace: {ex.StackTrace}");
    // Continue anyway - database might already exist
}

app.UseDefaultFiles();
app.UseStaticFiles();

// CORS must be before UseHttpsRedirection
app.UseCors("AllowFrontend");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// In development, skip HTTPS redirection to avoid network errors
// Frontend uses HTTP (localhost:5019), so HTTPS redirection can cause issues
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<StylingHub>("/stylingHub");

app.Run();

