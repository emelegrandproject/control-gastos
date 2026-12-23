using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ControlGastos.Application.Abstractions;
using ControlGastos.Infrastructure.Persistence;
using ControlGastos.Infrastructure.Security;
using ControlGastos.Infrastructure.Email;
using ControlGastos.Infrastructure.Catalogos;

namespace ControlGastos.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("No se encontró la cadena de conexión 'DefaultConnection'.");

        services.AddDbContext<ControlGastosDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.Configure<JwtSettings>(configuration.GetSection("Jwt"));
        services.AddScoped<IPasswordHasher, BCryptPasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
		services.AddScoped<IAuthService, AuthService>();
		services.AddScoped<IUsuarioService, UsuarioService>();
		services.AddScoped<IEmailSender, SendGridEmailSender>();
		services.AddScoped<ICatalogoService, CatalogoService>();
        return services;
    }
}