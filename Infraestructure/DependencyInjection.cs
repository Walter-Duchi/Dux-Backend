using Application.Interfaces;
using Infrastructure.Hubs;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace Infraestructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<Data.DuxContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IMessageService, MessageService>();
        services.AddScoped<IChatGroupService, ChatGroupService>();

        services.AddSignalR();

        return services;
    }
}