using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;

namespace TripPlanner.Services;

public class CalatorieAccessService : ICalatorieAccessService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<Utilizator> _userManager;

    public CalatorieAccessService(ApplicationDbContext context, UserManager<Utilizator> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<bool> EsteAdminAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (user.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        if (user.IsInRole("Administrator"))
        {
            return true;
        }

        var appUser = await _userManager.GetUserAsync(user);
        return appUser is not null && await _userManager.IsInRoleAsync(appUser, "Administrator");
    }

    public async Task<bool> EsteOrganizatorAsync(int calatorieId, ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (await EsteAdminAsync(user, cancellationToken))
        {
            return true;
        }

        var userId = _userManager.GetUserId(user);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        var esteAutor = await _context.Calatorii
            .AsNoTracking()
            .AnyAsync(c => c.Id == calatorieId && c.AutorId == userId, cancellationToken);

        if (esteAutor)
        {
            return true;
        }

        return await _context.ParticipantiCalatorii
            .AsNoTracking()
            .AnyAsync(
                pc => pc.CalatorieId == calatorieId
                    && pc.UtilizatorId == userId
                    && pc.Rol == "Organizator",
                cancellationToken);
    }

    public async Task<bool> EsteParticipantAsync(int calatorieId, ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (await EsteOrganizatorAsync(calatorieId, user, cancellationToken))
        {
            return true;
        }

        var userId = _userManager.GetUserId(user);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        return await _context.ParticipantiCalatorii
            .AsNoTracking()
            .AnyAsync(
                pc => pc.CalatorieId == calatorieId && pc.UtilizatorId == userId,
                cancellationToken);
    }
}