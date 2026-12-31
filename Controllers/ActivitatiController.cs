using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.Models.Enums;

namespace TripPlanner.Controllers
{
    [Authorize]
    public class ActivitatiController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly UserManager<Utilizator> userdb;

        public ActivitatiController(ApplicationDbContext context, UserManager<Utilizator> userManager)
        {
            db = context;
            userdb = userManager;
        }

        public async Task<IActionResult> Index(int? calatorieId)
        {
            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var isAdmin = User.IsInRole("Administrator");

            IQueryable<Activitate> query = db.Activitati
                .AsNoTracking()
                .Include(a => a.Calatorie)
                    .ThenInclude(c => c!.Participanti)
                .Include(a => a.UtilizatorAtribuit);

            if (calatorieId.HasValue)
                query = query.Where(a => a.CalatorieId == calatorieId.Value);

            if (!isAdmin)
            {
                query = query.Where(a =>
                    a.Calatorie != null &&
                    (a.Calatorie.AutorId == userId ||
                     a.Calatorie.Participanti.Any(p => p.UtilizatorId == userId)));
            }

            var activitati = await query
                .OrderBy(a => a.DataInceput ?? a.DataActivitate)
                .ThenBy(a => a.Titlu)
                .ToListAsync();

            ViewBag.CalatorieId = calatorieId;
            return View(activitati);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var activitate = await db.Activitati
                .AsNoTracking()
                .Include(a => a.Calatorie)
                    .ThenInclude(c => c!.Participanti)
                .Include(a => a.UtilizatorAtribuit)
                .Include(a => a.Comentarii)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (activitate == null || activitate.Calatorie == null)
                return NotFound();

            var isAdmin = User.IsInRole("Administrator");
            var isMember = activitate.Calatorie.AutorId == userId ||
                           activitate.Calatorie.Participanti.Any(p => p.UtilizatorId == userId);

            if (!isAdmin && !isMember)
                return Forbid();

            ViewBag.CanManage = CanManageTrip(activitate.Calatorie, userId, isAdmin);
            return View(activitate);
        }

        public async Task<IActionResult> Create(int calatorieId)
        {
            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var calatorie = await db.Calatorii
                .AsNoTracking()
                .Include(c => c.Participanti)
                .FirstOrDefaultAsync(c => c.Id == calatorieId);

            if (calatorie == null)
                return NotFound();

            if (!CanManageTrip(calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            await PopulateFormSelectListsAsync(calatorieId, null, Status.DeFacut);

            var model = new Activitate
            {
                CalatorieId = calatorieId,
                Status = Status.DeFacut
            };

            return View(model);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Create(
            [Bind("CalatorieId,Titlu,Descriere,DataInceput,DataFinalizare,Status,UtilizatorAtribuitId")] Activitate activitate)
        {
            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var calatorie = await db.Calatorii
                .Include(c => c.Participanti)
                .FirstOrDefaultAsync(c => c.Id == activitate.CalatorieId);

            if (calatorie == null)
                return NotFound();

            if (!CanManageTrip(calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            if (!ModelState.IsValid)
            {
                await PopulateFormSelectListsAsync(activitate.CalatorieId, activitate.UtilizatorAtribuitId, activitate.Status);
                return View(activitate);
            }

            activitate.DataActivitate = activitate.DataInceput;
            activitate.DataUltimeiModificari = DateTime.UtcNow;

            db.Activitati.Add(activitate);
            await db.SaveChangesAsync();

            return RedirectToAction("Details", "Calatorii", new { id = activitate.CalatorieId });
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var activitate = await db.Activitati
                .Include(a => a.Calatorie)
                    .ThenInclude(c => c!.Participanti)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (activitate == null || activitate.Calatorie == null)
                return NotFound();

            if (!CanManageTrip(activitate.Calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            await PopulateFormSelectListsAsync(activitate.CalatorieId, activitate.UtilizatorAtribuitId, activitate.Status);
            return View(activitate);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,CalatorieId,Titlu,Descriere,DataInceput,DataFinalizare,Status,UtilizatorAtribuitId")] Activitate formModel)
        {
            if (id != formModel.Id)
                return NotFound();

            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var existing = await db.Activitati
                .Include(a => a.Calatorie)
                    .ThenInclude(c => c!.Participanti)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (existing == null || existing.Calatorie == null)
                return NotFound();

            if (!CanManageTrip(existing.Calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            formModel.CalatorieId = existing.CalatorieId;

            if (!ModelState.IsValid)
            {
                await PopulateFormSelectListsAsync(existing.CalatorieId, formModel.UtilizatorAtribuitId, formModel.Status);
                return View(formModel);
            }

            existing.Titlu = formModel.Titlu;
            existing.Descriere = formModel.Descriere;
            existing.DataInceput = formModel.DataInceput;
            existing.DataFinalizare = formModel.DataFinalizare;
            existing.DataActivitate = formModel.DataInceput;
            existing.Status = formModel.Status;
            existing.UtilizatorAtribuitId = formModel.UtilizatorAtribuitId;
            existing.DataUltimeiModificari = DateTime.UtcNow;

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

            var activitate = await db.Activitati
                .AsNoTracking()
                .Include(a => a.Calatorie)
                    .ThenInclude(c => c!.Participanti)
                .Include(a => a.UtilizatorAtribuit)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (activitate == null || activitate.Calatorie == null)
                return NotFound();

            if (!CanManageTrip(activitate.Calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            return View(activitate);
        }

        [ValidateAntiForgeryToken]
        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var activitate = await db.Activitati
                .Include(a => a.Calatorie)
                    .ThenInclude(c => c!.Participanti)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (activitate == null || activitate.Calatorie == null)
                return NotFound();

            if (!CanManageTrip(activitate.Calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            var calatorieId = activitate.CalatorieId;
            db.Activitati.Remove(activitate);
            await db.SaveChangesAsync();

            return RedirectToAction("Details", "Calatorii", new { id = calatorieId });
        }

        private async Task PopulateFormSelectListsAsync(int calatorieId, string? selectedUserId, Status selectedStatus)
        {
            var participants = await db.ParticipantiCalatorii
                .AsNoTracking()
                .Where(p => p.CalatorieId == calatorieId)
                .Include(p => p.Utilizator)
                .OrderBy(p => p.Utilizator!.UserName)
                .Select(p => new SelectListItem
                {
                    Value = p.UtilizatorId,
                    Text = p.Utilizator!.UserName ?? p.Utilizator.Email ?? p.UtilizatorId
                })
                .ToListAsync();

            ViewBag.Utilizatori = new SelectList(participants, "Value", "Text", selectedUserId);
            ViewBag.StatusList = new SelectList(Enum.GetValues<Status>(), selectedStatus);
        }

        private static bool CanManageTrip(Calatorie calatorie, string userId, bool isAdmin)
        {
            if (isAdmin || calatorie.AutorId == userId)
                return true;

            return calatorie.Participanti.Any(p =>
                p.UtilizatorId == userId &&
                string.Equals(p.Rol, "Organizator", StringComparison.OrdinalIgnoreCase));
        }
    }
}