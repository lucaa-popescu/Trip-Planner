using System.Security.Claims;

namespace TripPlanner.Services;

public interface ICalatorieAccessService
{
    Task<bool> EsteAdminAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default);

    Task<bool> EsteOrganizatorAsync(int calatorieId, ClaimsPrincipal user, CancellationToken cancellationToken = default);

    Task<bool> EsteParticipantAsync(int calatorieId, ClaimsPrincipal user, CancellationToken cancellationToken = default);
}