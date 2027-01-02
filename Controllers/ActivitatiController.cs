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
                .Include(a => a.MediaItems.OrderBy(m => m.DataAdaugarii))
                .FirstOrDefaultAsync(a => a.Id == id);

            if (activitate == null || activitate.Calatorie == null)
                return NotFound();

            var isAdmin = User.IsInRole("Administrator");
            var isMember = activitate.Calatorie.AutorId == userId ||
                           activitate.Calatorie.Participanti.Any(p => p.UtilizatorId == userId);

            if (!isAdmin && !isMember)
                return Forbid();

            ViewBag.CanManage = CanManageTrip(activitate.Calatorie, userId, isAdmin);
            ViewBag.CanUpdateStatus = ViewBag.CanManage || activitate.UtilizatorAtribuitId == userId;
            ViewBag.IsImageMedia = mediaEmbedService.IsImagePath(activitate.MediaPath);
            ViewBag.IsVideoMedia = mediaEmbedService.IsVideoPath(activitate.MediaPath);
            ViewBag.MediaTypeMap = activitate.MediaItems.ToDictionary(
                m => m.Id,
                m => (
                    IsImage: mediaEmbedService.IsImagePath(m.MediaPath),
                    IsVideo: mediaEmbedService.IsVideoPath(m.MediaPath)
                ));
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
            List<IFormFile>? mediaFiles,
            string? mediaEmbedUrls,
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

            var newMediaItems = new List<ActivitateMedia>();
            var savedPaths = new List<string>();

            if (mediaFiles is { Count: > 0 })
            {
                foreach (var file in mediaFiles.Where(f => f.Length > 0))
                {
                    try
                    {
                        var savedPath = await fileStorageService.SaveFileAsync(file, cancellationToken);
                        savedPaths.Add(savedPath);
                        newMediaItems.Add(new ActivitateMedia
                        {
                            MediaPath = savedPath,
                            DataAdaugarii = DateTime.UtcNow
                        });
                    }
                    catch (InvalidOperationException ex)
                    {
                        ModelState.AddModelError(nameof(mediaFiles), $"{file.FileName}: {ex.Message}");
                    }
                }
            }

            var rawEmbeds = SplitEmbedInputs(activitate.MediaEmbedUrl, mediaEmbedUrls);
            foreach (var rawEmbed in rawEmbeds)
            {
                if (mediaEmbedService.TryNormalizeEmbedUrl(rawEmbed, out var normalizedEmbed, out var embedError))
                {
                    newMediaItems.Add(new ActivitateMedia
                    {
                        MediaEmbedUrl = normalizedEmbed,
                        DataAdaugarii = DateTime.UtcNow
                    });
                }
                else
                {
                    ModelState.AddModelError(nameof(mediaEmbedUrls), embedError ?? $"Linkul embed nu este valid: {rawEmbed}");
                }
            }

            if (!string.IsNullOrWhiteSpace(activitate.UtilizatorAtribuitId) && !await IsTripParticipantAsync(activitate.CalatorieId, activitate.UtilizatorAtribuitId, cancellationToken))
            {
                ModelState.AddModelError(nameof(activitate.UtilizatorAtribuitId),
                    "You can only assign an activity to a participant of the trip.");
            }

            if (!ModelState.IsValid)
            {
                foreach (var path in savedPaths)
                {
                    await fileStorageService.DeleteFileAsync(path, cancellationToken);
                }

                ViewBag.MediaEmbedUrlsInput = mediaEmbedUrls;
                await PopulateFormSelectListsAsync(activitate.CalatorieId, activitate.UtilizatorAtribuitId, activitate.Status);
                return View(activitate);
            }

            activitate.MediaEmbedUrl = null;
            activitate.DataActivitate = activitate.DataInceput;
            activitate.DataUltimeiModificari = DateTime.UtcNow;
            activitate.MediaItems = newMediaItems;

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
                .Include(a => a.MediaItems.OrderBy(m => m.DataAdaugarii))
                .FirstOrDefaultAsync(a => a.Id == id);

            if (activitate == null || activitate.Calatorie == null)
                return NotFound();

            if (!CanManageTrip(activitate.Calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            ViewBag.MediaTypeMap = activitate.MediaItems.ToDictionary(
                m => m.Id,
                m => (
                    IsImage: mediaEmbedService.IsImagePath(m.MediaPath),
                    IsVideo: mediaEmbedService.IsVideoPath(m.MediaPath)
                ));
            await PopulateFormSelectListsAsync(activitate.CalatorieId, activitate.UtilizatorAtribuitId, activitate.Status);
            return View(activitate);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,CalatorieId,Titlu,Descriere,DataInceput,DataFinalizare,Status,UtilizatorAtribuitId,MediaEmbedUrl")] Activitate formModel,
            List<IFormFile>? mediaFiles,
            string? mediaEmbedUrls,
            List<int>? removeMediaIds,
            bool removeLegacyMedia = false,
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
                .Include(a => a.MediaItems)
                .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

            if (existing == null || existing.Calatorie == null)
                return NotFound();

            if (!CanManageTrip(existing.Calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            formModel.CalatorieId = existing.CalatorieId;

            var newlySavedItems = new List<ActivitateMedia>();
            var newlySavedPaths = new List<string>();

            if (mediaFiles is { Count: > 0 })
            {
                foreach (var file in mediaFiles.Where(f => f.Length > 0))
                {
                    try
                    {
                        var savedPath = await fileStorageService.SaveFileAsync(file, cancellationToken);
                        newlySavedPaths.Add(savedPath);
                        newlySavedItems.Add(new ActivitateMedia
                        {
                            ActivitateId = existing.Id,
                            MediaPath = savedPath,
                            DataAdaugarii = DateTime.UtcNow
                        });
                    }
                    catch (InvalidOperationException ex)
                    {
                        ModelState.AddModelError(nameof(mediaFiles), $"{file.FileName}: {ex.Message}");
                    }
                }
            }

            var rawEmbeds = SplitEmbedInputs(formModel.MediaEmbedUrl, mediaEmbedUrls);
            foreach (var rawEmbed in rawEmbeds)
            {
                if (mediaEmbedService.TryNormalizeEmbedUrl(rawEmbed, out var normalizedEmbed, out var embedError))
                {
                    newlySavedItems.Add(new ActivitateMedia
                    {
                        ActivitateId = existing.Id,
                        MediaEmbedUrl = normalizedEmbed,
                        DataAdaugarii = DateTime.UtcNow
                    });
                }
                else
                {
                    ModelState.AddModelError(nameof(mediaEmbedUrls), embedError ?? $"Linkul embed nu este valid: {rawEmbed}");
                }
            }

            if (!string.IsNullOrWhiteSpace(formModel.UtilizatorAtribuitId) && !await IsTripParticipantAsync(existing.CalatorieId, formModel.UtilizatorAtribuitId, cancellationToken))
            {
                ModelState.AddModelError(nameof(formModel.UtilizatorAtribuitId),
                    "You can only assign an activity to a participant of the trip.");
            }

            if (!ModelState.IsValid)
            {
                foreach (var path in newlySavedPaths)
                {
                    await fileStorageService.DeleteFileAsync(path, cancellationToken);
                }

                formModel.MediaPath = existing.MediaPath;
                formModel.MediaItems = existing.MediaItems.OrderBy(m => m.DataAdaugarii).ToList();
                ViewBag.MediaEmbedUrlsInput = mediaEmbedUrls;
                ViewBag.MediaTypeMap = existing.MediaItems.ToDictionary(
                    m => m.Id,
                    m => (
                        IsImage: mediaEmbedService.IsImagePath(m.MediaPath),
                        IsVideo: mediaEmbedService.IsVideoPath(m.MediaPath)
                    ));
                await PopulateFormSelectListsAsync(existing.CalatorieId, formModel.UtilizatorAtribuitId, formModel.Status);
                return View(formModel);
            }

            var idsToRemove = removeMediaIds?.ToHashSet() ?? new HashSet<int>();
            var itemsToDelete = existing.MediaItems.Where(m => idsToRemove.Contains(m.Id)).ToList();
            var pathsToDeleteAfterSave = new List<string>();

            foreach (var item in itemsToDelete)
            {
                if (!string.IsNullOrWhiteSpace(item.MediaPath))
                    pathsToDeleteAfterSave.Add(item.MediaPath);

                existing.MediaItems.Remove(item);
                db.ActivitatiMedia.Remove(item);
            }

            if (removeLegacyMedia && !string.IsNullOrWhiteSpace(existing.MediaPath))
            {
                pathsToDeleteAfterSave.Add(existing.MediaPath);
                existing.MediaPath = null;
            }

            foreach (var item in newlySavedItems)
            {
                existing.MediaItems.Add(item);
            }

            existing.Titlu = formModel.Titlu;
            existing.Descriere = formModel.Descriere;
            existing.DataInceput = formModel.DataInceput;
            existing.DataFinalizare = formModel.DataFinalizare;
            existing.DataActivitate = formModel.DataInceput;
            existing.Status = formModel.Status;
            existing.UtilizatorAtribuitId = formModel.UtilizatorAtribuitId;
            existing.DataUltimeiModificari = DateTime.UtcNow;

            await db.SaveChangesAsync(cancellationToken);

            foreach (var path in pathsToDeleteAfterSave)
            {
                await fileStorageService.DeleteFileAsync(path, cancellationToken);
            }

            return RedirectToAction(nameof(Details), new { id = existing.Id });
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, Status status, CancellationToken cancellationToken = default)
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

            var isAdmin = User.IsInRole("Administrator");
            var canManage = CanManageTrip(activitate.Calatorie, userId, isAdmin);
            var isAssignedToUser = activitate.UtilizatorAtribuitId == userId;

            if (!canManage && !isAssignedToUser)
                return Forbid();

            if (!Enum.IsDefined(status))
                return BadRequest();

            activitate.Status = status;
            activitate.DataUltimeiModificari = DateTime.UtcNow;

            await db.SaveChangesAsync(cancellationToken);

            TempData["StatusMessage"] = "Status updated.";

            return RedirectToAction(nameof(Details), new { id = activitate.Id });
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
                .Include(a => a.MediaItems)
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
                .Include(a => a.MediaItems)
                .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

            if (activitate == null || activitate.Calatorie == null)
                return NotFound();

            if (!CanManageTrip(activitate.Calatorie, userId, User.IsInRole("Administrator")))
                return Forbid();

            var calatorieId = activitate.CalatorieId;
            var pathsToDelete = activitate.MediaItems
                .Select(m => m.MediaPath)
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Cast<string>()
                .ToList();

            if (!string.IsNullOrWhiteSpace(activitate.MediaPath))
                pathsToDelete.Add(activitate.MediaPath);

            db.Activitati.Remove(activitate);
            await db.SaveChangesAsync(cancellationToken);

            foreach (var path in pathsToDelete.Distinct())
            {
                await fileStorageService.DeleteFileAsync(path, cancellationToken);
            }

            return RedirectToAction("Details", "Calatorii", new { id = calatorieId });
        }

        private static List<string> SplitEmbedInputs(string? singleInput, string? multiInput)
        {
            var result = new List<string>();
            var sources = new[] { singleInput, multiInput };

            foreach (var src in sources)
            {
                if (string.IsNullOrWhiteSpace(src))
                    continue;

                var parts = src.Split(new[] { '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                result.AddRange(parts);
            }

            return result;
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

            var statusItems = Enum.GetValues<Status>()
                .Select(s => new SelectListItem
                {
                 Value = s.ToString(),
                 Text = s switch
                {
                    Status.DeFacut => "To Do",
                    Status.InDesfasurare => "In Progress",
                    Status.Finalizata => "Done",
                    _ => s.ToString()
                }
                })
                .ToList();

            ViewBag.StatusList = new SelectList(statusItems, "Value", "Text", selectedStatus.ToString());

            ViewBag.Utilizatori = new SelectList(participants, "Value", "Text", selectedUserId);
        }

        private static bool CanManageTrip(Calatorie calatorie, string userId, bool isAdmin)
        {
            if (isAdmin || calatorie.AutorId == userId)
                return true;

            return calatorie.Participanti.Any(p =>
                p.UtilizatorId == userId &&
                string.Equals(p.Rol, "Organizator", StringComparison.OrdinalIgnoreCase));
        }

        private async Task<bool> IsTripParticipantAsync(int calatorieId, string? utilizatorId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(utilizatorId))
                return true;

            return await db.ParticipantiCalatorii
                .AsNoTracking()
                .AnyAsync(p => p.CalatorieId == calatorieId && p.UtilizatorId == utilizatorId, cancellationToken);
        }
    }
}