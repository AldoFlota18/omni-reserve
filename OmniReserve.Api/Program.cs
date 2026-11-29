using System.Reflection;
using System.Text;
using FluentValidation;
using HealthChecks.UI.Client;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OmniReserve.API.Middlewares;
using OmniReserve.Application;
using OmniReserve.Application.Common.Behaviors;
using OmniReserve.Application.Rooms.Commands.CreateRoom;
using OmniReserve.Infrastructure;
using OmniReserve.Infrastructure.Persistence;
using OmniReserve.Infrastructure.Security;
using Serilog;
using Serilog.Formatting.Compact;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(new RenderedCompactJsonFormatter())
    .CreateLogger();

try
{
    Log.Information("Iniciando la aplicación OmniReserve...");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog();

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();

    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "OmniReserve.Api",
            Version = "v1"
        });

        var xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFilename));

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Description = "JWT Authorization header usando el esquema Bearer.\r\n\r\nEscribe 'Bearer' [espacio] y luego tu token.",
            Name = "Authorization",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.ApiKey,
            Scheme = "Bearer"
        });

        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    },
                    Scheme = "oauth2",
                    Name = "Bearer",
                    In = ParameterLocation.Header
                },
                new List<string>()
            }
        });
    });

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    builder.Services.AddMediatR(cfg =>
    {
        cfg.RegisterServicesFromAssembly(typeof(CreateRoomCommand).Assembly);
        cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
    });

    builder.Services.AddValidatorsFromAssembly(typeof(CreateRoomCommand).Assembly);

    var jwtSection = builder.Configuration.GetSection("JwtSettings");
    var jwtSettings = jwtSection.Get<JwtSettings>() ?? new JwtSettings();
    builder.Services.Configure<JwtSettings>(jwtSection);

    if (!string.IsNullOrWhiteSpace(jwtSettings.Secret))
    {
        var keyBytes = Encoding.UTF8.GetBytes(jwtSettings.Secret);

        builder.Services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(keyBytes)
                };
            });
    }

    builder.Services.AddAuthorization();

    var redisConnectionString = builder.Configuration.GetConnectionString("RedisConnection");
    if (!string.IsNullOrWhiteSpace(redisConnectionString))
    {
        builder.Services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnectionString;
        });
    }

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        options.AddFixedWindowLimiter("GlobalLimit", limiterOptions =>
        {
            limiterOptions.PermitLimit = 100;
            limiterOptions.Window = TimeSpan.FromMinutes(1);
            limiterOptions.QueueLimit = 0;
        });

        options.AddFixedWindowLimiter("AuthLimit", limiterOptions =>
        {
            limiterOptions.PermitLimit = 3;
            limiterOptions.Window = TimeSpan.FromSeconds(30);
            limiterOptions.QueueLimit = 0;
        });
    });

    var dbConnectionString = builder.Configuration.GetConnectionString("OmniReserveDb");

    var healthChecksBuilder = builder.Services.AddHealthChecks();

    if (!string.IsNullOrWhiteSpace(dbConnectionString))
    {
        healthChecksBuilder.AddNpgSql(
            dbConnectionString,
            name: "postgres_db",
            tags: ["db", "sql"]);
    }

    if (!string.IsNullOrWhiteSpace(redisConnectionString))
    {
        healthChecksBuilder.AddRedis(
            redisConnectionString,
            name: "redis_cache",
            tags: ["cache", "redis"]);
    }

    var app = builder.Build();

    app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseHttpsRedirection();

    app.UseRateLimiter();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
    });

    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "La aplicación crasheó al arrancar.");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }