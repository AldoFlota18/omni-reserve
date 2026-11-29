using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OmniReserve.Infrastructure.Persistence;

namespace OmniReserve.IntegrationTests;

public class OmniReserveWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));

            if (descriptor is not null)
            {
                services.Remove(descriptor);
            }

            var configurations = services
                .Where(d => d.ServiceType.Name.Contains("IDbContextOptionsConfiguration"))
                .ToList();

            foreach (var config in configurations)
            {
                services.Remove(config);
            }

            var dbName = Guid.NewGuid().ToString();

            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseInMemoryDatabaseInvalid(dbName);
            });
        });
    }
}