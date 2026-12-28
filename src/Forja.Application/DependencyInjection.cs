using Forja.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Forja.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuthService>();
        services.AddScoped<StudentService>();
        services.AddScoped<PaymentService>();
        services.AddScoped<DashboardService>();
        services.AddScoped<ExerciseService>();
        services.AddScoped<WorkoutService>();
        services.AddScoped<TenantSettingsService>();
        return services;
    }
}
