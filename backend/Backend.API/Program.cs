using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.OpenApi;
using RepairShop.API.Hubs;
using RepairShop.API.Middleware;
using RepairShop.Application;
using RepairShop.Application.Modules.Notifications.Contracts;
using RepairShop.Infrastructure;
using RepairShop.Infrastructure.Modules.AIAdvisory;
using RepairShop.Infrastructure.Modules.Appointments;
using RepairShop.Infrastructure.Modules.Billing;
using RepairShop.Infrastructure.Modules.Catalog;
using RepairShop.Infrastructure.Modules.Content;
using RepairShop.Infrastructure.Modules.Customers;
using RepairShop.Infrastructure.Modules.Devices;
using RepairShop.Infrastructure.Modules.Diagnostics;
using RepairShop.Infrastructure.Modules.Identity;
using RepairShop.Infrastructure.Modules.Inspections;
using RepairShop.Infrastructure.Modules.Inventory;
using RepairShop.Infrastructure.Modules.Notifications;
using RepairShop.Infrastructure.Modules.Quotes;
using RepairShop.Infrastructure.Modules.Reports;
using RepairShop.Infrastructure.Modules.Reviews;
using RepairShop.Infrastructure.Modules.SLA;
using RepairShop.Infrastructure.Modules.Tickets;
using RepairShop.Infrastructure.Modules.Warranty;
using Serilog;
using RepairShop.Infrastructure.Persistence.Seeders;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Đang khởi động RepairShop API...");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) =>
        configuration.ReadFrom.Configuration(context.Configuration));

    builder.Services.AddApplicationBuildingBlocks();
    builder.Services.AddSharedInfrastructure(builder.Configuration, builder.Environment.IsDevelopment());
    builder.Services.AddIdentityModule();
    builder.Services.AddContentModule();
    builder.Services.AddCatalogModule();
    builder.Services.AddDiagnosticsModule();
    builder.Services.AddNotificationsModule();
    builder.Services.AddInventoryModule();
    builder.Services.AddCustomersModule();
    builder.Services.AddDevicesModule();
    builder.Services.AddSlaModule();
    builder.Services.AddInspectionsModule();
    builder.Services.AddBillingModule();
    builder.Services.AddReviewsModule();
    builder.Services.AddQuotesModule();
    builder.Services.AddAppointmentsModule();
    builder.Services.AddWarrantyModule();
    builder.Services.AddTicketsModule();
    builder.Services.AddReportsModule();
    builder.Services.AddAiAdvisoryModule(builder.Configuration);
    builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
    {
        options.MultipartBodyLengthLimit = 5 * 1024 * 1024; // 5MB
    });
    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Nhập JWT token."
        });

        options.AddSecurityRequirement(document =>
            new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
    });

    builder.Services.AddRateLimiter(options =>
    {
        var isIntegrationTest = builder.Configuration["IntegrationTesting"] == "true";
        var testingLimit = isIntegrationTest ? 1_000_000 : 20;

        options.AddFixedWindowLimiter("PublicTrackingPolicy", opt =>
        {
            opt.PermitLimit = testingLimit;   // không làm cạn quota khi chạy integration test
            opt.Window = TimeSpan.FromMinutes(1);
            opt.QueueLimit = 0;               // vượt quá -> từ chối ngay, không xếp hàng
        });
        options.AddPolicy("PublicAppointmentLookupPolicy", context =>
            RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = isIntegrationTest ? 1_000_000 : 5,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
        // Task 4.1: endpoint tư vấn MAS mở cho Guest nhưng phải chặn lạm dụng (mỗi IP 10 req/phút).
        options.AddPolicy("PublicAiConsultPolicy", context =>
            RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = isIntegrationTest ? 1_000_000 : 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    });

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowFrontend", policy =>
            policy.WithOrigins("http://localhost:5174",
                "http://localhost:5173")
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials());
    });

    builder.Services.AddSignalR();
    builder.Services.AddSingleton<INotificationPusher, SignalRNotificationPusher>();


    var app = builder.Build();

    app.UseMiddleware<ExceptionHandlingMiddleware>();

    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    });

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    using (var scope = app.Services.CreateScope())
    {
        var initialiser = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContextInitialiser>();

        await initialiser.InitialiseAsync();
        await initialiser.SeedAsync();
    }

    app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseCors("AllowFrontend");
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.UseRateLimiter();
    app.MapHub<NotificationHub>("/hubs/notifications");
    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "RepairShop API dừng đột ngột do lỗi khởi động");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
