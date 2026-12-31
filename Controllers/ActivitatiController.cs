using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.Models.Enums;
using TripPlanner.Services;

namespace TripPlanner.Controllers
{
    [Authorize]
    public class ActivitatiController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly UserManager<Utilizator> userdb;
        private readonly IFileStorageService fileStorageService;
        private readonly IMediaEmbedService mediaEmbedService;

        public ActivitatiController(
            ApplicationDbContext context,
            UserManager<Utilizator> userManager,
            IFileStorageService fileStorageService,
            IMediaEmbedService mediaEmbedService)
        {
            db = context;
            userdb = userManager;
            this.fileStorageService = fileStorageService;
            this.mediaEmbedService = mediaEmbedService;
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
            ViewBag.IsImageMedia = mediaEmbedService.IsImagePath(activitate.MediaPath);
            ViewBag.IsVideoMedia = mediaEmbedService.IsVideoPath(activitate.MediaPath);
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
            [Bind("CalatorieId,Titlu,Descriere,DataInceput,DataFinalizare,Status,UtilizatorAtribuitId,MediaEmbedUrl")] Activitate activitate,
            IFormFile? mediaFile,
            CancellationToken cancellationToken = default)
        {
            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var calatorie = await db.Calatorii
                .Include(c => c.Participanti)
                .FirstOrDefaultAsync(c => c.Id == activitate.CalatorieId, cancellationToken);

            if (calatorie == null)
                return NotFound();

            if (!CanManageTrip(calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            string? savedMediaPath = null;

            if (mediaFile is not null && mediaFile.Length > 0)
            {
                try
                {
                    savedMediaPath = await fileStorageService.SaveFileAsync(mediaFile, cancellationToken);
                    activitate.MediaPath = savedMediaPath;
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError(nameof(mediaFile), ex.Message);
                }
            }

            if (!string.IsNullOrWhiteSpace(activitate.MediaEmbedUrl))
            {
                if (mediaEmbedService.TryNormalizeEmbedUrl(activitate.MediaEmbedUrl, out var normalizedEmbed, out var embedError))
                {
                    activitate.MediaEmbedUrl = normalizedEmbed;
                }
                else
                {
                    ModelState.AddModelError(nameof(activitate.MediaEmbedUrl), embedError ?? "Linkul embed nu este valid.");
                }
            }
            else
            {
                activitate.MediaEmbedUrl = null;
            }

            if (!ModelState.IsValid)
            {
                if (!string.IsNullOrWhiteSpace(savedMediaPath))
                {
                    await fileStorageService.DeleteFileAsync(savedMediaPath, cancellationToken);
                }

                await PopulateFormSelectListsAsync(activitate.CalatorieId, activitate.UtilizatorAtribuitId, activitate.Status);
                return View(activitate);
            }

            activitate.DataActivitate = activitate.DataInceput;
            activitate.DataUltimeiModificari = DateTime.UtcNow;

            db.Activitati.Add(activitate);
            await db.SaveChangesAsync(cancellationToken);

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
            [Bind("Id,CalatorieId,Titlu,Descriere,DataInceput,DataFinalizare,Status,UtilizatorAtribuitId,MediaEmbedUrl")] Activitate formModel,
            IFormFile? mediaFile,
            bool removeMedia = false,
            CancellationToken cancellationToken = default)
        {
            if (id != formModel.Id)
                return NotFound();

            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var existing = await db.Activitati
                .Include(a => a.Calatorie)
                    .ThenInclude(c => c!.Participanti)
                .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

            if (existing == null || existing.Calatorie == null)
                return NotFound();

            if (!CanManageTrip(existing.Calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            formModel.CalatorieId = existing.CalatorieId;

            string? newlySavedPath = null;
            if (mediaFile is not null && mediaFile.Length > 0)
            {
                try
                {
                    newlySavedPath = await fileStorageService.SaveFileAsync(mediaFile, cancellationToken);
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError(nameof(mediaFile), ex.Message);
                }
            }

            string? nextEmbedUrl = null;
            if (!string.IsNullOrWhiteSpace(formModel.MediaEmbedUrl))
            {
                if (mediaEmbedService.TryNormalizeEmbedUrl(formModel.MediaEmbedUrl, out var normalizedEmbed, out var embedError))
                {
                    nextEmbedUrl = normalizedEmbed;
                }
                else
                {
                    ModelState.AddModelError(nameof(formModel.MediaEmbedUrl), embedError ?? "Linkul embed nu este valid.");
                }
            }

            var nextMediaPath = newlySavedPath is not null
                ? newlySavedPath
                : (removeMedia ? null : existing.MediaPath);

            if (!ModelState.IsValid)
            {
                if (!string.IsNullOrWhiteSpace(newlySavedPath))
                {
                    await fileStorageService.DeleteFileAsync(newlySavedPath, cancellationToken);
                }

                formModel.MediaPath = existing.MediaPath;
                await PopulateFormSelectListsAsync(existing.CalatorieId, formModel.UtilizatorAtribuitId, formModel.Status);
                return View(formModel);
            }

            if (newlySavedPath is not null)
            {
                await fileStorageService.DeleteFileAsync(existing.MediaPath, cancellationToken);
                existing.MediaPath = newlySavedPath;
            }
            else if (removeMedia)
            {
                await fileStorageService.DeleteFileAsync(existing.MediaPath, cancellationToken);
                existing.MediaPath = null;
            }

            existing.MediaEmbedUrl = nextEmbedUrl;
            existing.Titlu = formModel.Titlu;
            existing.Descriere = formModel.Descriere;
            existing.DataInceput = formModel.DataInceput;
            existing.DataFinalizare = formModel.DataFinalizare;
            existing.DataActivitate = formModel.DataInceput;
            existing.Status = formModel.Status;
            existing.UtilizatorAtribuitId = formModel.UtilizatorAtribuitId;
            existing.DataUltimeiModificari = DateTime.UtcNow;

            await db.SaveChangesAsync(cancellationToken);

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
        public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken = default)
        {
            var userId = userdb.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var activitate = await db.Activitati
                .Include(a => a.Calatorie)
                    .ThenInclude(c => c!.Participanti)
                .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

            if (activitate == null || activitate.Calatorie == null)
                return NotFound();

            if (!CanManageTrip(activitate.Calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            var calatorieId = activitate.CalatorieId;
            var mediaPath = activitate.MediaPath;

            db.Activitati.Remove(activitate);
            await db.SaveChangesAsync(cancellationToken);
            await fileStorageService.DeleteFileAsync(mediaPath, cancellationToken);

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