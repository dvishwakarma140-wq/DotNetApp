using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.Tokens;
using MyApp.Api.Configuration;
using MyApp.Api.Middleware;
using MyApp.Application;
using MyApp.Application.Auth;
using MyApp.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddOptions<JwtSettings>()
    .BindConfiguration(JwtSettings.SectionName)
    .ValidateDataAnnotations()
    .Validate(settings => settings.HasValidSigningKey,
        "Jwt:SigningKey must be a non-placeholder key containing at least 32 UTF-8 bytes.")
    .ValidateOnStart();

builder.Services
    .AddOptions<RefreshCookieSettings>()
    .BindConfiguration(RefreshCookieSettings.SectionName)
    .ValidateDataAnnotations()
    .Validate(settings =>
            settings.HttpOnly &&
            settings.Secure &&
            settings.SameSite == SameSiteMode.Strict &&
            settings.Name == "refreshToken",
        "The refresh cookie must be named refreshToken and use HttpOnly, Secure, and SameSite=Strict.")
    .ValidateOnStart();

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwtSettings = builder.Configuration
            .GetSection(JwtSettings.SectionName)
            .Get<JwtSettings>() ?? new JwtSettings();
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SigningKey)),
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.Zero
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program
{
}
