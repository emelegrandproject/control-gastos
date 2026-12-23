// ============================================================
// REEMPLAZA: ControlGastos.Api/Program.cs
// Único cambio: AddControllers() ahora configura JsonStringEnumConverter,
// para que TODOS los enums (Estado, TipoTransaccion,
// TipoDiferenciaComprobacion, TipoComprobante, etc.) se serialicen como
// texto ("Aprobada", "SolicitudDinero"...) en vez de números (4, 1...).
// Esto es lo que causaba el error en Angular "estado.toLowerCase is not
// a function": el frontend esperaba un string y recibía el número crudo
// del enum. Todo lo demás del archivo queda exactamente igual.
// ============================================================

using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using ControlGastos.Application.Abstractions;
using ControlGastos.Infrastructure;
using ControlGastos.Infrastructure.Security;
using ControlGastos.Infrastructure.Transacciones;
using ControlGastos.Infrastructure.Notificaciones;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddScoped<ITransaccionService, TransaccionService>();
builder.Services.AddScoped<IEmailService, EmailServiceLog>();

// Job automático mensual (día 4): marca como Descuento las transacciones
// cuyo remanente no se comprobó dentro del mes del depósito. Mismo
// proceso que el endpoint manual POST /transacciones/jobs/aplicar-descuentos
// (acordado 18-20 nov 2026).
builder.Services.AddHostedService<DescuentosMensualesJob>();

var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
    ?? throw new InvalidOperationException("Falta la sección 'Jwt' en appsettings.json.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
		options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey))

        };
    });

builder.Services.AddAuthorization();

	builder.Services.AddCors(options =>
	{
		options.AddPolicy("FrontendAngular", policy =>
		{
			policy.WithOrigins("http://localhost:4200")
				.AllowAnyHeader()
				.AllowAnyMethod();
		});
	});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";

        var exceptionFeature = context.Features.Get<IExceptionHandlerPathFeature>();
        var mensaje = exceptionFeature?.Error.Message ?? "Ocurrió un error inesperado en el servidor.";

        await context.Response.WriteAsJsonAsync(new { mensaje });
    });
});

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseCors("FrontendAngular");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");


app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
