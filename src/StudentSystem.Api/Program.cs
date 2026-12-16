using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using StudentSystem.Api;
using StudentSystem.Api.Authorization;
using StudentSystem.Api.Middleware;
using StudentSystem.Application;
using StudentSystem.Application.Abstractions.Security;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Infrastructure;
using StudentSystem.Infrastructure.Persistence;
using StudentSystem.Infrastructure.Security;

// Load local .env file (Neon DB URL, JWT Secret, CORS, etc.) before building configuration
EnvFileLoader.LoadFromRepoRootOrCurrentDir();

var builder = WebApplication.CreateBuilder(args);

// Render / Cloud platforms inject PORT env var (e.g. 10000); bind automatically when present
var cloudPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(cloudPort))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{cloudPort}");
}

// 1. Clean Architecture DI Registration
builder.Services.AddHttpContextAccessor();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// 2. Controllers & JSON Enum String Serialization
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// 3. JWT Authentication (bound via IOptions<JwtOptions> so test/runtime overrides stay in sync)
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<Microsoft.Extensions.Options.IOptions<JwtOptions>>((options, jwtOpts) =>
    {
        var jwt = jwtOpts.Value;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

// 4. Role-based Authorization Policies
builder.Services.AddAuthorization(AuthorizationPolicies.Configure);

// 5. CORS
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5173", "http://localhost:3000"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// 6. Health Checks
builder.Services.AddHealthChecks();

// 7. Swagger / OpenAPI with JWT Bearer Authorize Button & Role Documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Student Internship Management System API",
        Version = "v1",
        Description = """
            RESTful API theo kiến trúc **Clean Architecture + DDD** (4 tầng: Domain, Application, Infrastructure, Api).

            ### Tài khoản Demo có sẵn để kiểm thử trên Swagger:
            | Vai trò | Email | Mật khẩu |
            |---|---|---|
            | **SystemAdministrator** | `admin@university.edu.vn` | `Admin@123` |
            | **InternshipCoordinator** | `coordinator@university.edu.vn` | `Coord@123` |
            | **Student (SV 1)** | `student1@university.edu.vn` | `Student@123` |
            | **Student (SV 2)** | `student2@university.edu.vn` | `Student@123` |
            | **CompanySupervisor** | `supervisor@fpt.com.vn` | `Super@123` |
            | **LecturerSupervisor** | `lecturer@university.edu.vn` | `Lecturer@123` |

            ### Cách kiểm thử phân quyền trên Swagger:
            1. Gọi `POST /api/v1/auth/login` với tài khoản tương ứng vai trò muốn thử.
            2. Copy `accessToken` trong kết quả trả về.
            3. Bấm nút **Authorize** (biểu tượng ổ khóa ở góc trên phải) và dán `accessToken` vào ô Value.
            4. Gọi các endpoint theo đúng vai trò (gọi sai vai trò sẽ nhận `403 Forbidden`).
            """
    });

    var jwtScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Nhập JWT Access Token (không cần gõ chữ 'Bearer ').",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = JwtBearerDefaults.AuthenticationScheme
        }
    };

    options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, jwtScheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { jwtScheme, Array.Empty<string>() }
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

var app = builder.Build();

// Initialize Database & Seed Demo Data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<StudentSystemDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    var clock = scope.ServiceProvider.GetRequiredService<IClock>();

    if (app.Environment.IsDevelopment() && args.Contains("--reset-db"))
    {
        await DbInitializer.ResetSchemaAsync(db);
    }

    await DbInitializer.InitializeAndSeedAsync(db, hasher, clock);
}

// Middleware Pipeline
app.UseCors("FrontendPolicy");
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Enable Swagger UI (always enabled in Development, or when Swagger:Enabled = true)
var enableSwagger = app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled");
if (enableSwagger)
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Student Internship Management API v1");
        options.RoutePrefix = "swagger";
        options.DocumentTitle = "SIMS API — Swagger UI";
        options.DisplayRequestDuration();
        options.EnablePersistAuthorization();
    });

    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

public partial class Program { }
