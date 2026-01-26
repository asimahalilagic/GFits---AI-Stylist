using System.IO;
using System.Text;
using System.Text.Json;
using GFits.StylistAgent.Infrastructure;
using GFits.StylistAgent.Web;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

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

builder.Services.AddScoped<GFits.StylistAgent.Application.ProductImportService>();

builder.Services.AddScoped<GFits.StylistAgent.Application.EnvironmentMonitoringService>();
builder.Services.AddScoped<GFits.StylistAgent.Application.MannequinService>();
builder.Services.AddScoped<GFits.StylistAgent.Application.OutfitRecommendationService>();
builder.Services.AddScoped<GFits.StylistAgent.Application.EnvironmentSimulator>();
builder.Services.AddScoped<GFits.StylistAgent.Application.StylingAgentRunner>();
builder.Services.AddScoped<GFits.StylistAgent.Application.IUserFeedbackRepository, EfUserFeedbackRepository>();

builder.Services.AddSingleton<GFits.StylistAgent.Application.LearnedPatternsCache>(sp =>
{

    return new GFits.StylistAgent.Application.LearnedPatternsCache(null);
});
builder.Services.AddScoped<GFits.StylistAgent.Application.LearningService>(sp =>
{
    var feedbackRepo = sp.GetRequiredService<GFits.StylistAgent.Application.IUserFeedbackRepository>();
    var userProfileRepo = sp.GetRequiredService<GFits.StylistAgent.Application.IUserProfileRepository>();
    var recommendationRepo = sp.GetRequiredService<GFits.StylistAgent.Application.IOutfitRecommendationRepository>();
    var productCatalog = sp.GetRequiredService<GFits.StylistAgent.Application.IProductCatalog>();
    var aiClient = sp.GetRequiredService<GFits.StylistAgent.Application.IPythonAiClient>();
    var patternsCache = sp.GetRequiredService<GFits.StylistAgent.Application.LearnedPatternsCache>();
    return new GFits.StylistAgent.Application.LearningService(feedbackRepo, userProfileRepo, recommendationRepo, productCatalog, aiClient, patternsCache);
});
builder.Services.AddScoped<GFits.StylistAgent.Application.IOutfitRecommendationRepository, EfOutfitRecommendationRepository>();

builder.Services.AddScoped<GFits.StylistAgent.Application.IAuthService, AuthService>();
builder.Services.AddScoped<GFits.StylistAgent.Application.ISavedOutfitRepository, EfSavedOutfitRepository>();

builder.Services.AddScoped<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.ContentBasedRecommendationAlgorithm>();
builder.Services.AddScoped<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.RuleBasedRecommendationAlgorithm>(sp =>
{
    var feedbackRepo = sp.GetRequiredService<GFits.StylistAgent.Application.IUserFeedbackRepository>();
    var patternsCache = sp.GetRequiredService<GFits.StylistAgent.Application.LearnedPatternsCache>();
    return new GFits.StylistAgent.Application.MultiAlgorithmRecommendation.RuleBasedRecommendationAlgorithm(feedbackRepo, patternsCache);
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
    var feedbackRepository = sp.GetRequiredService<GFits.StylistAgent.Application.IUserFeedbackRepository>();
    var patternsCache = sp.GetRequiredService<GFits.StylistAgent.Application.LearnedPatternsCache>();
    return new GFits.StylistAgent.Application.MultiAlgorithmRecommendation.MultiAlgorithmRecommendationOrchestrator(algorithms, productCatalog, feedbackRepository, patternsCache);
});

builder.Services.AddScoped<GFits.StylistAgent.Application.MultiAlgorithmRecommendation.MultiAlgorithmRecommendationService>();

builder.Services.AddHttpClient<GFits.StylistAgent.Application.IPythonAiClient, GFits.StylistAgent.Infrastructure.PythonAiClient>();

var geminiApiKey = builder.Configuration["Gemini:ApiKey"] ?? string.Empty;
builder.Services.AddHttpClient();
builder.Services.AddScoped<GFits.StylistAgent.Application.IGeminiAiClient>(sp =>
{
    var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
    var httpClient = httpClientFactory.CreateClient();
    return new GFits.StylistAgent.Infrastructure.GeminiAiClient(httpClient, geminiApiKey);
});

builder.Services.AddScoped<GFits.StylistAgent.Application.IZaraScraperService, GFits.StylistAgent.Infrastructure.ZaraScraperService>();
builder.Services.AddScoped<GFits.StylistAgent.Web.ImageStorageService>();

builder.Services.AddHostedService<StylingAgentBackgroundWorker>();

var dbPath = Path.Combine(builder.Environment.ContentRootPath, "Data", "gfits.db");
var dbDirectory = Path.GetDirectoryName(dbPath);
if (!string.IsNullOrEmpty(dbDirectory) && !Directory.Exists(dbDirectory))
{
    Directory.CreateDirectory(dbDirectory);
}

builder.Services.AddDbContext<GFitsDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath};Cache=Shared")
           .EnableSensitiveDataLogging(builder.Environment.IsDevelopment()));

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.WriteIndented = false;
    });
builder.Services.AddSignalR();

builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 10_000_000;
    options.ValueLengthLimit = 10_000_000;
    options.MemoryBufferThreshold = Int32.MaxValue;
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        policy => policy
            .WithOrigins("http://localhost:5173", "http://localhost:3000")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials()
            .SetIsOriginAllowed(origin =>
            {
                return origin != null &&
                       (origin.StartsWith("http://localhost:") || origin.StartsWith("https://localhost:"));
            })
    );
});

builder.Services.AddOpenApi();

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

try
{
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<GFitsDbContext>();

        if (File.Exists(dbPath))
        {
            var fileInfo = new FileInfo(dbPath);
            if (fileInfo.Length == 0)
            {
                Console.WriteLine("[STARTUP] WARNING: Database file is empty. This may indicate corruption.");
            }
            else
            {

                var backupPath = dbPath + ".backup";
                try
                {
                    File.Copy(dbPath, backupPath, true);
                    Console.WriteLine($"[STARTUP] Database backup created: {backupPath}");
                }
                catch (Exception backupEx)
                {
                    Console.WriteLine($"[STARTUP] WARNING: Failed to create backup: {backupEx.Message}");
                }
            }
        }

        try
        {
            dbContext.Database.OpenConnection();

            dbContext.Database.ExecuteSqlRaw("PRAGMA wal_checkpoint(FULL);");
            dbContext.Database.CloseConnection();
            Console.WriteLine("[STARTUP] WAL checkpoint completed - all pending changes merged to database.");
        }
        catch (Exception walEx)
        {
            Console.WriteLine($"[STARTUP] WARNING: WAL checkpoint failed (may not be in WAL mode): {walEx.Message}");

        }

        try
        {
            dbContext.Database.OpenConnection();
            dbContext.Database.CloseConnection();
            Console.WriteLine("[STARTUP] Database connection test successful.");
        }
        catch (Microsoft.Data.Sqlite.SqliteException sqlEx) when (sqlEx.Message.Contains("malformed") || sqlEx.Message.Contains("corrupt"))
        {
            Console.WriteLine($"[STARTUP] ERROR: Database is corrupted: {sqlEx.Message}");
            Console.WriteLine($"[STARTUP] Attempting to restore from backup...");

            var backupPath = dbPath + ".backup";
            if (File.Exists(backupPath))
            {
                try
                {
                    File.Copy(backupPath, dbPath, true);
                    Console.WriteLine("[STARTUP] Backup restored successfully. Retrying migration...");
                    dbContext.Database.Migrate();
                }
                catch (Exception restoreEx)
                {
                    Console.WriteLine($"[STARTUP] Failed to restore from backup: {restoreEx.Message}");
                    throw;
                }
            }
            else
            {
                Console.WriteLine("[STARTUP] No backup found. Database may need to be recreated.");
                throw;
            }
        }

        dbContext.Database.Migrate();
        Console.WriteLine("[STARTUP] Database migrations applied successfully.");
    }
}
catch (Exception ex)
{
    Console.WriteLine($"[STARTUP] Error applying migrations: {ex.Message}");
    Console.WriteLine($"[STARTUP] Stack trace: {ex.StackTrace}");

}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors("AllowFrontend");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (!app.Environment.IsDevelopment())
{
app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<StylingHub>("/stylingHub");

app.Run();
