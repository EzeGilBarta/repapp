using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using RepApp.Infrastructure.Data;
using RepApp.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Expand environment variables in configuration
ExpandEnvironmentVariables(builder.Configuration);

// Add services to the container.
builder.Services.AddControllers();

builder.Services.AddCors(options =>
{
    options.AddPolicy("DevPolicy", policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register DbContexts for three databases
builder.Services.AddDbContext<MasterDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("MasterDatabase");
    options.UseNpgsql(connectionString, npgsqlOptions =>
    {
        npgsqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorCodesToAdd: null);
        npgsqlOptions.CommandTimeout(30);
    });
});

builder.Services.AddDbContext<SecurityDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("SecurityDatabase");
    options.UseNpgsql(connectionString, npgsqlOptions =>
    {
        npgsqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorCodesToAdd: null);
        npgsqlOptions.CommandTimeout(30);
    });
});

builder.Services.AddDbContext<NegocioDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("NegocioDatabase");
    options.UseNpgsql(connectionString, npgsqlOptions =>
    {
        npgsqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorCodesToAdd: null);
        npgsqlOptions.CommandTimeout(30);
    });
});

// Register MigrationRunner service
builder.Services.AddScoped<RepApp.Infrastructure.Services.MigrationRunner>();

// Register repositories
builder.Services.AddScoped<RepApp.Application.Interfaces.IUsuarioRepository, RepApp.Infrastructure.Repositories.UsuarioRepository>();
builder.Services.AddScoped<RepApp.Application.Interfaces.IRolRepository, RepApp.Infrastructure.Repositories.RolRepository>();
builder.Services.AddScoped<RepApp.Application.Interfaces.IRefreshTokenRepository, RepApp.Infrastructure.Repositories.RefreshTokenRepository>();
builder.Services.AddScoped<RepApp.Application.Interfaces.IHojaDeRutaRepository, RepApp.Infrastructure.Repositories.HojaDeRutaRepository>();

// Register services
builder.Services.AddScoped<RepApp.Application.Interfaces.IJwtTokenService, RepApp.Infrastructure.Services.JwtTokenService>();
builder.Services.AddScoped<RepApp.Application.Interfaces.IPasswordHashingService, RepApp.Infrastructure.Services.PasswordHashingService>();
builder.Services.AddScoped<RepApp.Infrastructure.Services.RetryPolicyService>();

// Register use cases
builder.Services.AddScoped<RepApp.Application.UseCases.Autenticacion.AutenticarUsuarioUseCase>();
builder.Services.AddScoped<RepApp.Application.UseCases.Autenticacion.RefrescarTokenUseCase>();
builder.Services.AddScoped<RepApp.Application.UseCases.Autenticacion.CerrarSesionUseCase>();
builder.Services.AddScoped<RepApp.Application.UseCases.HojaDeRuta.CrearHojaDeRutaUseCase>();
builder.Services.AddScoped<RepApp.Application.UseCases.HojaDeRuta.ModificarHojaDeRutaUseCase>();
builder.Services.AddScoped<RepApp.Application.UseCases.HojaDeRuta.AsignarTecnicoUseCase>();
builder.Services.AddScoped<RepApp.Application.UseCases.HojaDeRuta.ObtenerHojasDeRutaPorTecnicoUseCase>();
builder.Services.AddScoped<RepApp.Application.UseCases.HojaDeRuta.ObtenerTodasHojasDeRutaUseCase>();
builder.Services.AddScoped<RepApp.Application.UseCases.Usuario.CrearUsuarioUseCase>();
builder.Services.AddScoped<RepApp.Application.UseCases.Usuario.ActualizarUsuarioUseCase>();
builder.Services.AddScoped<RepApp.Application.UseCases.Usuario.DesactivarUsuarioUseCase>();
builder.Services.AddScoped<RepApp.Application.UseCases.Usuario.ObtenerUsuariosPorRolUseCase>();
builder.Services.AddScoped<RepApp.Application.UseCases.Rol.ObtenerTodosRolesUseCase>();

var app = builder.Build();

app.UseCors("DevPolicy");

// Run database migrations on startup (optional - can be disabled for production)
// Uncomment the following line to enable automatic migrations on startup:
await app.Services.RunDatabaseMigrationsAsync();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// Add global exception handling middleware (must be first)
app.UseMiddleware<RepApp.API.Middleware.GlobalExceptionHandlingMiddleware>();

// Add API version header to all responses
app.UseMiddleware<RepApp.API.Middleware.ApiVersionMiddleware>();

// Validate client version header
app.UseMiddleware<RepApp.API.Middleware.ClientVersionValidationMiddleware>();

// Add rate limiting middleware (must be before authentication)
app.UseMiddleware<RepApp.API.Middleware.RateLimitingMiddleware>();

// Add JWT authentication middleware
app.UseMiddleware<RepApp.API.Middleware.JwtAuthenticationMiddleware>();

app.UseAuthorization();

app.MapControllers();

app.Run();

// Helper method to expand environment variables in configuration
static void ExpandEnvironmentVariables(IConfiguration configuration)
{
    foreach (var section in configuration.GetChildren())
    {
        if (section.Value != null)
        {
            var expandedValue = Regex.Replace(section.Value, @"\$\{([^:}]+)(?::([^}]*))?\}", match =>
            {
                var envVar = match.Groups[1].Value;
                var defaultValue = match.Groups[2].Value;
                return Environment.GetEnvironmentVariable(envVar) ?? defaultValue;
            });
            section.Value = expandedValue;
        }
        else
        {
            ExpandEnvironmentVariables(section);
        }
    }
}
