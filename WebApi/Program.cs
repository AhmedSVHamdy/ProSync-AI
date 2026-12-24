using Application;
using Application.Features.AiTasks.ServiceContracts;
using Application.Features.Sla.ServiceContracts;
using FluentValidation.AspNetCore;
using Hangfire;
using Infrastructure;
using Infrastructure.Services;
using Infrastructure.SignalR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using WebApi.Controllers;
using WebApi.Filters;
using WebApi.Middlewares;

var builder = WebApplication.CreateBuilder(args);
// أ) البنية التحتية (Database, Identity, Repositories, SignalR)
builder.Services.AddInfrastructureServices(builder.Configuration);

// ب) قلب المشروع (Services, AutoMapper, Validators) 👈 2. ضيفنا السطر المهم ده
builder.Services.AddCoreServices(builder.Configuration);
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddEndpointsApiExplorer();


// ) Swagger/OpenAPI
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ProSync API",
        Version = "v1",
        Description = "Multi-tenant SaaS Project Management Platform"
    });

    // ربط ملف الـ XML Documentation
    var xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFilename);
    options.IncludeXmlComments(xmlPath);

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token in the text box below.\r\n\r\nExample: '12345abcdef'"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
    });
    options.UseInlineDefinitionsForEnums();
});


// ) Authentication & Authorization
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    // قواعد التحقق من التوكن (زي ما هي عندك)
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],

        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"],

        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!)),

        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    // الجديد: SignalR في المتصفح بيبعت التوكن في الـ URL مش في الـ Header، فنقراه من هناك
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;

            // نقبل التوكن من الـ URL لمسار الـ Hub بس، مش لأي Endpoint تاني
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/SignalR/kanban"))
                context.Token = accessToken;

            return Task.CompletedTask;
        }
    };
});
builder.Services.AddAuthorization();


// ) Rate Limiting
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // 1) صارم: للـ Auth (لكل IP)
    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    // 2) عام: للـ API (لكل Tenant، أو IP لو مفيش)
    options.AddPolicy("api", context =>
    {
        var key = Application.Common.MultiTenancy.TenantProviderAccessor.TenantId?.ToString()
                  ?? context.Connection.RemoteIpAddress?.ToString()
                  ?? "unknown";

        var permit = builder.Configuration.GetValue<int?>("RateLimit:ApiPermitPerMinute") ?? 100;

        return RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = permit,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6,
            QueueLimit = 0
        });
    });

    // 3) صارم جداً: للـ AI (لكل Tenant)
    options.AddPolicy("ai", context =>
    {
        var key = Application.Common.MultiTenancy.TenantProviderAccessor.TenantId?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });
});


// ) Redis Cache
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration["Redis:ConnectionString"] ?? "localhost:6379";
    options.InstanceName = "ProSync_";
});

// ) OpenTelemetry & Serilog

builder.Host.UseSerilog((context, services, config) => config
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "ProSync"));

builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("ProSync"))
    .WithTracing(t => t
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSqlClientInstrumentation()
        .AddEntityFrameworkCoreInstrumentation()
        .AddOtlpExporter())          // يبعت لـ Jaeger
    .WithMetrics(m => m
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddPrometheusExporter()); // يعرض /metrics
    


// ) Controllers & JSON Options
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// قبل builder.Build(): سياسة CORS بأصول محددة من الإعدادات (مش AllowAnyOrigin)
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());   // لازم للـ SignalR
});


// ) Health Checks
builder.Services.AddHealthChecks()
    .AddSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")!, name: "sql-server")
    .AddRedis(builder.Configuration["Redis:ConnectionString"] ?? "localhost:6379", name: "redis");

// ) Gemini AI Task Breakdown Service
builder.Services.AddHttpClient<IAiTaskBreakdownService, GeminiTaskBreakdownService>();

builder.Services.AddOpenApi();

// Configure the HTTP request pipeline.
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<Infrastructure.ApplicationDbContext.ProSyncContext>();
    await db.Database.MigrateAsync();
}

//Serve static files from wwwroot
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "ProSync API v1");
        options.DocumentTitle = "ProSync API Docs";
    });
}
app.UseRequestLogging();
app.UseExceptionHandlingMiddleware();
app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseTenantResolutionMiddleware();
app.UseLogContextEnrichment();
app.UseRateLimiter();
app.UseAuthorization();
app.MapPrometheusScrapingEndpoint();
app.MapHub<KanbanHub>("/SignalR/kanban");
app.MapHealthChecks("/health");
app.UseHangfireDashboard("/hangfire");
app.MapControllers();
// كل ساعة: يدوّر على المهام اللي عدّى موعدها ويبعت تذكير مرة واحدة
// كل ساعة: يدوّر على المهام اللي عدّى موعدها ويبعت تذكير مرة واحدة بس
// كل ساعتين: يدوّر على المهام الحرجة الراكدة ويصعّدها للمدراء
RecurringJob.AddOrUpdate<ISlaEscalationService>(
    "sla-escalation-check",                          // اسم الـ Job في الـ Dashboard
    service => service.CheckForOverdueCriticalTasksAsync(),
    "0 */2 * * *");                                  // أول كل ساعتين                             // أول كل ساعة
app.Run();
        