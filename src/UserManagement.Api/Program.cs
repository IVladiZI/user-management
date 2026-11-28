using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Serilog;
using UserManagement.Api.Abstractions;
using UserManagement.Api.Configuration;
using UserManagement.Api.Filters;
using UserManagement.Api.Middlewares;
using UserManagement.Api.Observability;
using UserManagement.Api.ProblemHandling;
using UserManagement.Application.Common.Mediator;
using UserManagement.Application.Users.Commands.RegisterUser;
using UserManagement.Domain.Repositories;
using UserManagement.Infrastructure.Data;
using UserManagement.Infrastructure.Mediator;
using UserManagement.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

// ============================================================
// 1. LOGGING (Serilog)
// ============================================================
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();
builder.Host.UseSerilog();

// ============================================================
// 2. API: Controllers, Routing y Swagger
// ============================================================
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ResultToActionResultFilter>();
});

builder.Services.AddRouting(options =>
{
    options.LowercaseUrls = true;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "User Management API", Version = "v1" });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
});

// ============================================================
// 3. INFRAESTRUCTURA: Base de datos (PostgreSQL + EF Core)
// ============================================================
builder.Services.Configure<DatabaseNpgsqlOptions>(
    builder.Configuration.GetSection(DatabaseNpgsqlOptions.SectionName));

builder.Services.AddDbContext<UserManagementDbContext>((sp, options) =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var dbOpts = sp.GetRequiredService<IOptions<DatabaseNpgsqlOptions>>().Value;
    var connString = configuration.GetConnectionString("DefaultConnection");

    options.UseNpgsql(connString, npgsql =>
    {
        npgsql.CommandTimeout(dbOpts.CommandTimeoutSeconds);

        if (dbOpts.EnableRetryOnFailure)
        {
            npgsql.EnableRetryOnFailure(
                maxRetryCount: dbOpts.MaxRetryCount,
                maxRetryDelay: TimeSpan.FromSeconds(dbOpts.MaxRetryDelaySeconds),
                errorCodesToAdd: null);
        }
    });

    options.EnableDetailedErrors(dbOpts.EnableDetailedErrors);
    options.EnableSensitiveDataLogging(dbOpts.EnableSensitiveDataLogging);
});

// ============================================================
// 4. INFRAESTRUCTURA: Repositorios y Unit of Work
// ============================================================
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// ============================================================
// 5. APPLICATION: Mediator propio + Handlers
// ============================================================
builder.Services.AddScoped<ISender, Mediator>();

var handlerInterface = typeof(IRequestHandler<,>);
var applicationAssembly = typeof(RegisterUserCommandHandler).Assembly;

foreach (var type in applicationAssembly.GetTypes()
             .Where(t => t is { IsClass: true, IsAbstract: false }))
{
    var handlerInterfaces = type.GetInterfaces()
        .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == handlerInterface);

    foreach (var @interface in handlerInterfaces)
    {
        builder.Services.AddTransient(@interface, type);
    }
}

// ============================================================
// 6. API: Manejo de errores y observabilidad
// ============================================================
builder.Services.AddSingleton<IExceptionToProblemDetailsMapper, ExceptionToProblemDetailsMapper>();
builder.Services.AddSingleton<IErrorResponseWriter, ErrorResponseWriter>();
builder.Services.AddScoped<IRequestResponseLogger, RequestResponseLogger>();
builder.Services.AddTransient<ProblemDetailsMiddleware>();

// ============================================================
// PIPELINE HTTP (el orden importa)
// ============================================================
var app = builder.Build();

app.UseMiddleware<ProblemDetailsMiddleware>(); // primero, para capturar errores de todo lo siguiente

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "User Management API v1");
        options.RoutePrefix = string.Empty;
        options.DisplayOperationId(); // muestra CreateUser, GetUserById, GetAllUsers
    });
}

app.UseHttpsRedirection();
app.MapControllers();

// ============================================================
// ARRANQUE
// ============================================================
try
{
    Log.Information("Starting User Management API");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "API terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}