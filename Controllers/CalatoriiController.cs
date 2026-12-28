using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;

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

            var isAdmin = User.IsInRole("Admin");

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

            var isAdmin = User.IsInRole("Admin");
            var isMember = calatorie.AutorId == userId || calatorie.Participanti.Any(p => p.UtilizatorId == userId);

            if (!isAdmin && !isMember)
                return Forbid();

            ViewBag.CanManage = CanManageTrip(calatorie, userId, isAdmin);
            return View(calatorie);
        }

        public IActionResult Create()
        {
            var today = DateTime.Today;
            var model = new Calatorie
            {
                DataInceput = today,
                DataSfarsit = today.AddDays(3)
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            [Bind("Titlu, Destinatie, Descriere, DataInceput, DataSfarsit, UrlMedia, Media")] Calatorie calatorie)
        {
            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            calatorie.AutorId = userId;
            ModelState.Remove(nameof(Calatorie.AutorId));

            ValidateDates(calatorie);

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

            if (!CanManageTrip(calatorie, userId, User.IsInRole("Admin")))
                return Forbid();

            return View(calatorie);
        }

        [HttpPost]
        public async Task <IActionResult> Edit(
            int id, [Bind("Id, Titlu, Destinatie, Descriere, DataInceput, DataSfarsit, UrlMedia, Media")] Calatorie formModel)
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

            if (!CanManageTrip(existing, userId, User.IsInRole("Admin")))
                return Forbid();

            formModel.AutorId = existing.AutorId;
            ModelState.Remove(nameof(Calatorie.AutorId));

            ValidateDates(formModel);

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

            if (!CanManageTrip(calatorie, userId, User.IsInRole("Admin")))
                return Forbid();

            return View(calatorie);
        }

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

            if (!CanManageTrip(calatorie, userId, User.IsInRole("Admin")))
                return Forbid();

            db.Calatorii.Remove(calatorie);
            await db.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private static bool CanManageTrip(Calatorie calatorie, string userId, bool isAdmin)
        {
            if (isAdmin || calatorie.AutorId == userId)
                return true;

            return calatorie.Participanti.Any(p => p.UtilizatorId == userId && string.Equals(p.Rol, "Organizator", StringComparison.OrdinalIgnoreCase));
        }

        private void ValidateDates(Calatorie calatorie)
        {
            if (calatorie.DataSfarsit.Date < calatorie.DataInceput.Date)
            {
                ModelState.AddModelError(
                    nameof(Calatorie.DataSfarsit),
                    "The trip did not start yet.");
            }
        }
    }
}
