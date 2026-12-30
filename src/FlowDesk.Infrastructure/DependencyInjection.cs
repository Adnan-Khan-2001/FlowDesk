using FlowDesk.Application.Accounts;
using FlowDesk.Application.Common;
using FlowDesk.Application.Dashboard;
using FlowDesk.Application.Notifications;
using FlowDesk.Application.Requests;
using FlowDesk.Application.Templates;
using FlowDesk.Infrastructure.Identity;
using FlowDesk.Infrastructure.Persistence;
using FlowDesk.Infrastructure.Queries;
using FlowDesk.Infrastructure.Seeding;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FlowDesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<FlowDeskDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("FlowDesk")
                ?? throw new InvalidOperationException("Connection string 'FlowDesk' is not configured.");
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure());
        });

        services
            .AddIdentity<AppUser, IdentityRole<Guid>>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // Length and lockout protect accounts; forced symbols mostly make passwords harder to remember.
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<FlowDeskDbContext>();

        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IUserDirectory, UserDirectory>();
        services.AddScoped<IWorkflowStore, WorkflowStore>();
        services.AddScoped<IRequestQueries, RequestQueries>();
        services.AddScoped<IRequestTypeQueries, RequestTypeQueries>();
        services.AddScoped<INotificationQueries, NotificationQueries>();
        services.AddScoped<IDashboardQueries, DashboardQueries>();
        services.AddScoped<RequestService>();
        services.AddScoped<RequestTypeService>();
        services.AddScoped<NotificationService>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<SampleRequests>();
        services.AddScoped<DemoSeeder>();
        services.AddHealthChecks().AddDbContextCheck<FlowDeskDbContext>("database");

        return services;
    }
}
