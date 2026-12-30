using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace TripPlanner.Controllers
{
    [Authorize]
    public class CalatoriiController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly UserManager<Utilizator> userdb;

        public CalatoriiController(ApplicationDbContext context, UserManager<Utilizator> userManager)
        {
            db = context;
            userdb = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var isAdmin = User.IsInRole("Administrator");

            IQueryable<Calatorie> query = db.Calatorii
                .AsNoTracking()
                .Include(c => c.Autor)
                .Include(c => c.Participanti);

            if (!isAdmin)
                query = query.Where(c => c.AutorId == userId || c.Participanti.Any(p => p.UtilizatorId == userId));

            var calatorii = await query
                .OrderBy(c => c.DataInceput)
                .ToListAsync();

            return View(calatorii);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var calatorie = await db.Calatorii
                .AsNoTracking()
                .Include(c => c.Autor)
                .Include(c => c.Participanti)
                    .ThenInclude(p => p.Utilizator)
                .Include(c => c.Activitati)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (calatorie == null)
                return NotFound();

            var isAdmin = User.IsInRole("Administrator");
            var isMember = calatorie.AutorId == userId || calatorie.Participanti.Any(p => p.UtilizatorId == userId);

            if (!isAdmin && !isMember)
                return Forbid();

            var canManage = CanManageTrip(calatorie, userId, isAdmin);
            ViewBag.CanManage = canManage;

            if (canManage)
            {
                var existingUserIds = calatorie.Participanti
                    .Select(p => p.UtilizatorId)
                    .ToHashSet();

                var availableUsers = await userdb.Users
                    .AsNoTracking()
                    .Where(u => !existingUserIds.Contains(u.Id))
                    .OrderBy(u => u.UserName)
                    .Select(u => new SelectListItem
                    {
                        Value = u.Id,
                        Text = u.UserName ?? u.Email ?? u.Id
                    })
                    .ToListAsync();

                ViewBag.AvailableUsers = availableUsers;
            }

            return View(calatorie);
        }

        public IActionResult Create()
        {
            return View();
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Create(
            [Bind("Titlu,Destinatie,Descriere,DataInceput,DataSfarsit,UrlMedia,Media")] Calatorie calatorie)
        {
            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            calatorie.AutorId = userId;
            ModelState.Remove(nameof(Calatorie.AutorId));
            TryValidateModel(calatorie);

            if (!ModelState.IsValid)
                return View(calatorie);

            await using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                db.Calatorii.Add(calatorie);
                await db.SaveChangesAsync();

                var organizerParticipant = new ParticipantCalatorie
                {
                    CalatorieId = calatorie.Id,
                    UtilizatorId = userId,
                    Rol = "Organizator"
                };

                db.ParticipantiCalatorii.Add(organizerParticipant);
                await db.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            return RedirectToAction(nameof(Details), new { id = calatorie.Id });
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var calatorie = await db.Calatorii
                .Include(c => c.Participanti)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (calatorie == null)
                return NotFound();

            if (!CanManageTrip(calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            return View(calatorie);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task <IActionResult> Edit(
            int id, [Bind("Id,Titlu,Destinatie,Descriere,DataInceput,DataSfarsit,UrlMedia,Media")] Calatorie formModel)
        {
            if (id != formModel.Id)
                return NotFound();

            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var existing = await db.Calatorii
                .Include(c => c.Participanti)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (existing == null)
                return NotFound();

            if (!CanManageTrip(existing, userId, User.IsInRole("Administrator")))
                return Forbid();

            formModel.AutorId = existing.AutorId;
            ModelState.Remove(nameof(Calatorie.AutorId));
            TryValidateModel(formModel);

            if (!ModelState.IsValid)
                return View(formModel);

            existing.Titlu = formModel.Titlu;
            existing.Destinatie = formModel.Destinatie;
            existing.Descriere = formModel.Descriere;
            existing.DataInceput = formModel.DataInceput;
            existing.DataSfarsit = formModel.DataSfarsit;
            existing.UrlMedia = formModel.UrlMedia;
            existing.Media = formModel.Media;

            await db.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = existing.Id });
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var calatorie = await db.Calatorii
                .AsNoTracking()
                .Include(c => c.Autor)
                .Include(c => c.Participanti)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (calatorie == null)
                return NotFound();

            if (!CanManageTrip(calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            return View(calatorie);
        }

        [ValidateAntiForgeryToken]
        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var calatorie = await db.Calatorii
                .Include(c => c.Participanti)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (calatorie == null)
                return NotFound();

            if (!CanManageTrip(calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            db.Calatorii.Remove(calatorie);
            await db.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> AddParticipant(int calatorieId, string utilizatorId)
        {
            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty (userId))
                return Challenge();

            var calatorie = await db.Calatorii
                .Include(c => c.Participanti)
                .FirstOrDefaultAsync(c => c.Id == calatorieId);

            if (calatorie == null)
                return NotFound();

            if (!CanManageTrip(calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            if (string.IsNullOrWhiteSpace (utilizatorId))
            {
                TempData["Error"] = "Select a user to add.";
                return RedirectToAction(nameof(Details), new { id = calatorieId });
            }

            var userExists = await userdb.Users.AnyAsync(u => u.Id == utilizatorId);
            if (!userExists)
            {
                TempData["Error"] = "The selected user does not exist.";
                return RedirectToAction(nameof(Details), new { id = calatorieId });
            }

            var alreadyParticipant = calatorie.Participanti.Any(p => p.UtilizatorId == utilizatorId);
            if (alreadyParticipant)
            {
                TempData["Error"] = "The user is already a participant in this trip.";
                return RedirectToAction(nameof(Details), new { id = calatorieId });
            }

            db.ParticipantiCalatorii.Add(new ParticipantCalatorie
            {
                CalatorieId = calatorieId,
                UtilizatorId = utilizatorId,
                Rol = "Participant"
            });

            await db.SaveChangesAsync();
            TempData["Success"] = "Participant added";
            return RedirectToAction(nameof(Details), new { id = calatorieId });
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> RemoveParticipant(int calatorieId, string utilizatorId)
        {
            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var calatorie = await db.Calatorii
                .Include(c => c.Participanti)
                .Include(c => c.Activitati)
                .FirstOrDefaultAsync(c => c.Id == calatorieId);

            if (calatorie == null)
                return NotFound();

            if (!CanManageTrip(calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            var participant = calatorie.Participanti
                .FirstOrDefault(p => p.UtilizatorId == utilizatorId);

            if (participant == null)
            {
                TempData["Error"] = "Participant not found in this trip";
                return RedirectToAction(nameof(Details), new { id = calatorieId });
            }

            var isOrganizer = participant.UtilizatorId == calatorie.AutorId || string.Equals(participant.Rol, "Organizator", StringComparison.OrdinalIgnoreCase);

            if (isOrganizer)
            {
                TempData["Error"] = "The organizer of the trip cannot be removed";
                return RedirectToAction(nameof(Details), new {id = calatorieId});
            }

            await using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                var assignedActivities = calatorie.Activitati
                    .Where(a => a.UtilizatorAtribuitId == utilizatorId)
                    .ToList();

                foreach (var act in assignedActivities)
                {
                    act.UtilizatorAtribuitId = null;
                }

                db.ParticipantiCalatorii.Remove(participant);
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            TempData["Success"] = "Participant removed, any of his assigned activities became unassigned";
            return RedirectToAction(nameof(Details), new { id = calatorieId });
        }

        private static bool CanManageTrip(Calatorie calatorie, string userId, bool isAdmin)
        {
            if (isAdmin || calatorie.AutorId == userId)
                return true;

            return calatorie.Participanti.Any(p => p.UtilizatorId == userId && string.Equals(p.Rol, "Organizator", StringComparison.OrdinalIgnoreCase));
        }
    }
}