using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OnlineMarket.Application.Common.Interfaces;
using OnlineMarket.Application.Services;
using OnlineMarket.Infrastructure.Auth;
using OnlineMarket.Infrastructure.Persistence;
using OnlineMarket.Infrastructure.Services;

namespace OnlineMarket.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(config.GetConnectionString("DefaultConnection")));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        services.Configure<CloudinaryOptions>(config.GetSection("Cloudinary"));
        services.Configure<JwtOptions>(config.GetSection("Jwt"));

        services.AddSingleton<ICloudinaryService, CloudinaryService>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();

        var pushMode = config["Push:Mode"] ?? "expo";
        if (string.Equals(pushMode, "null", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IPushSender, NullPushSender>();
        }
        else
        {
            services.AddHttpClient<IPushSender, ExpoPushSender>(c =>
            {
                c.Timeout = TimeSpan.FromSeconds(10);
                c.DefaultRequestHeaders.Add("Accept", "application/json");
                c.DefaultRequestHeaders.Add("Accept-Encoding", "gzip, deflate");
            });
        }

        return services;
    }
}
