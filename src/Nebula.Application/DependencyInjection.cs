using Microsoft.Extensions.DependencyInjection;
using Nebula.Application.Academic;
using Nebula.Application.Agenda;
using Nebula.Application.Dashboard;
using Nebula.Application.Evaluation;
using Nebula.Application.Groups;
using Nebula.Application.Identity;
using Nebula.Application.Marketplace;

namespace Nebula.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IdentityService>();
        services.AddScoped<PlanoService>();
        services.AddScoped<AssinaturaService>();
        services.AddScoped<AcademicService>();
        services.AddScoped<MarketplaceService>();
        services.AddScoped<StudyGroupService>();
        services.AddScoped<EvaluationService>();
        services.AddScoped<AgendaService>();
        services.AddScoped<DashboardService>();
        return services;
    }
}
