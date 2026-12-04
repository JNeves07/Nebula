using Microsoft.EntityFrameworkCore;
using Nebula.Application.Abstractions;
using Nebula.Application.Academic;
using Nebula.Application.Agenda;
using Nebula.Application.Identity;
using Nebula.Domain.Evaluation;
using Nebula.Domain.Identity;
using Nebula.Domain.Marketplace;

namespace Nebula.Application.Dashboard;

/// <summary>
/// Costura os seis contextos em uma visão única — o que transforma o Nebula
/// em produto, e não em seis CRUDs soltos.
/// </summary>
public sealed class DashboardService
{
    private readonly IApplicationDbContext _db;
    private readonly IdentityService _identity;
    private readonly AcademicService _academic;
    private readonly AgendaService _agenda;

    public DashboardService(
        IApplicationDbContext db,
        IdentityService identity,
        AcademicService academic,
        AgendaService agenda)
    {
        _db = db;
        _identity = identity;
        _academic = academic;
        _agenda = agenda;
    }

    public async Task<DashboardResponse> BuildAsync(
        Guid accountId,
        string role,
        CancellationToken ct = default)
    {
        var account = await _identity.GetAsync(accountId, ct);
        var academic = await _academic.SummaryAsync(accountId, ct);
        var agenda = await _agenda.StatsAsync(accountId, ct);
        var nextTasks = (await _agenda.ListAsync(accountId, includeCompleted: false, ct)).Take(5).ToList();

        var groups = await _db.StudyGroups.CountAsync(g => g.Memberships.Any(m => m.AccountId == accountId), ct);

        var activeListings = await _db.Listings.CountAsync(
            l => l.SellerId == accountId &&
                 (l.Status == ListingStatus.Available || l.Status == ListingStatus.Reserved),
            ct);

        var isStudent = role == nameof(AccountRole.Student);
        var pendingReports = isStudent
            ? await _db.Reports.CountAsync(
                r => r.StudentId == accountId &&
                     (r.Status == ReportStatus.Submitted || r.Status == ReportStatus.UnderReview ||
                      r.Status == ReportStatus.ChangesRequested || r.Status == ReportStatus.Draft),
                ct)
            : await _db.Reports.CountAsync(
                r => r.Status == ReportStatus.Submitted || r.Status == ReportStatus.UnderReview,
                ct);

        return new DashboardResponse(account, academic, agenda, groups, activeListings, pendingReports, nextTasks);
    }
}
