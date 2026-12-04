using Nebula.Application.Academic;
using Nebula.Application.Agenda;
using Nebula.Application.Identity;

namespace Nebula.Application.Dashboard;

public sealed record DashboardResponse(
    AccountResponse Account,
    AcademicSummary Academic,
    AgendaStats Agenda,
    int Groups,
    int ActiveListings,
    int PendingReports,
    IReadOnlyList<TaskResponse> NextTasks);
