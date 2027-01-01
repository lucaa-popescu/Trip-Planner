using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Models;
using TripPlanner.Models.Enums;
using static System.Collections.Specialized.BitVector32;

namespace TripPlanner.Data
{
    public class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<Utilizator>>();

            string[] roluri = { "Membru", "Administrator" };
            foreach (var rol in roluri)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            const string adminEmail = "admin@example.com";
            const string adminPassword = "parolaParola123_";
            const string tes2LucaTeoPassword = "Tes2tes2";

            var adminUser = await EnsureUserAsync(userManager, adminEmail, "System admin", adminPassword, "Administrator");
            var luca = await EnsureUserAsync(userManager, "luca@tripplanner.ro", "Luca", tes2LucaTeoPassword, "Membru");
            var teo = await EnsureUserAsync(userManager, "teo@tripplanner.ro", "Teo", tes2LucaTeoPassword, "Membru");
            var tes2 = await EnsureUserAsync(userManager, "tes2@example.com", "tes2", tes2LucaTeoPassword, "Membru");

            var bucharest = await EnsureTripAsync(
                context,
                titlu: "Bucharest Christmas Market",
                autorId: luca.Id,
                destinatie: "Bucharest, Romania",
                descriere: "Festive weekend exploring the main Christmas markets across Bucharest, hot mulled wine, and Old Town lights. ",
                dataInceput: DateTime.UtcNow.Date.AddDays(-14),
                dataSfarsit: DateTime.UtcNow.Date.AddDays(-7));

            var dragasani = await EnsureTripAsync(
                context,
                titlu: "Dragasani Vineyard Weekend",
                autorId: teo.Id,
                destinatie: "Dragasani, Romania",
                descriere: "Relaxing getaway through the Dragasani wine region with cellar tours, local tastings, and Olt Valley views. ",
                dataInceput: DateTime.UtcNow.Date.AddDays(4),
                dataSfarsit: DateTime.UtcNow.Date.AddDays(7));

            var paris = await EnsureTripAsync(
                context,
                titlu: "Classic Winter Escape in Paris",
                autorId: tes2.Id,
                destinatie: "Paris, France",
                descriere: "Museums, cozy cafes in Le Marais, a Seine river cruise, and evening views of the Eiffel Tower. ",
                dataInceput: DateTime.UtcNow.Date.AddDays(10),
                dataSfarsit: DateTime.UtcNow.Date.AddDays(14));

            await EnsureParticipantAsync(context, bucharest.Id, luca.Id, "Organizator");
            await EnsureParticipantAsync(context, bucharest.Id, teo.Id, "Participant");
            await EnsureParticipantAsync(context, bucharest.Id, tes2.Id, "Participant");

            await EnsureParticipantAsync(context, dragasani.Id, teo.Id, "Organizator");
            await EnsureParticipantAsync(context, dragasani.Id, luca.Id, "Participant");
            await EnsureParticipantAsync(context, dragasani.Id, tes2.Id, "Participant");

            await EnsureParticipantAsync(context, paris.Id, tes2.Id, "Organizator");
            await EnsureParticipantAsync(context, paris.Id, luca.Id, "Participant");

            await EnsureActivityAsync(
                context,
                calatorieId: bucharest.Id,
                titlu: "Constitution Square Christmas Market walk",
                descriere: "Visit the main wooden chalets, grab mulled wine, and check out the central tree lights.",
                status: Status.Finalizata,
                start: DateTime.UtcNow.Date.AddDays(-13).AddHours(17),
                end: DateTime.UtcNow.Date.AddDays(-13).AddHours(19).AddMinutes(30),
                assignedUserId: luca.Id,
                mediaPaths: new[] { "/seed-images/bucharest.jpg" });

            await EnsureActivityAsync(
                context,
                calatorieId: bucharest.Id,
                titlu: "Old Town lights & West Side Christmas Market",
                descriere: "Evening stroll along Calea Victoriei followed by dessert and hot chocolate at the market.",
                status: Status.Finalizata,
                start: DateTime.UtcNow.Date.AddDays(-9).AddHours(16).AddMinutes(30),
                end: DateTime.UtcNow.Date.AddDays(-9).AddHours(20),
                assignedUserId: teo.Id);

            await EnsureActivityAsync(
                context,
                calatorieId: dragasani.Id,
                titlu: "Guided winery tour & tasting", 
                descriere: "Book the afternoon tasting session for Cramposie and Negru de Dragasani wines.",
                status: Status.InDesfasurare,
                start: DateTime.UtcNow.Date.AddDays(5).AddHours(14),
                end: DateTime.UtcNow.Date.AddDays(5).AddHours(17),
                assignedUserId: teo.Id);

            await EnsureActivityAsync(
                context,
                calatorieId: dragasani.Id,
                titlu: "Scenic hilltop walk & local lunch",
                descriere: "Short drive along the vineyard hills; left unassigned initially to test activity assignment.",
                status: Status.DeFacut,
                start: DateTime.UtcNow.Date.AddDays(6).AddHours(11),
                end: DateTime.UtcNow.Date.AddDays(6).AddHours(13).AddMinutes(30),
                assignedUserId: null,
                mediaPaths: new[] { "/seed-images/dragasani.jpg" });

            await EnsureActivityAsync(
                context,
                calatorieId: paris.Id,
                titlu: "Louvre Museum morning entry",
                descriere: "Pre-booked timed tickets via the Carousel entrance to avoid long queues.",
                status: Status.InDesfasurare,
                start: DateTime.UtcNow.Date.AddDays(11).AddHours(9).AddMinutes(30),
                end: DateTime.UtcNow.Date.AddDays(11).AddHours(12).AddMinutes(30),
                assignedUserId: tes2.Id);

            await EnsureActivityAsync(
                context,
                calatorieId: paris.Id,
                titlu: "Seine river cruise & Eiffel Tower view",
                descriere: "Sunset boarding near Pont Neuf followed by dinner in the 7th arrondissement.",
                status: Status.DeFacut,
                start: DateTime.UtcNow.Date.AddDays(12).AddHours(17),
                end: DateTime.UtcNow.Date.AddDays(12).AddHours(20),
                assignedUserId: luca.Id,
                mediaPaths: new[] { "/seed-images/paris.webp" });

            await context.SaveChangesAsync();
        }

        private static async Task<Utilizator> EnsureUserAsync(
            UserManager<Utilizator> userManager,
            string email,
            string nume,
            string password,
            string role)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new Utilizator
                {
                    UserName = email,
                    Email = email,
                    Nume = nume,
                    ContActiv = true,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    var errors = string.Join(":", result.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to create user {email}: {errors}");
                }
            }

            if (!await userManager.IsInRoleAsync(user, role))
                await userManager.AddToRoleAsync(user, role);

            return user;
        }

        private static async Task<Calatorie> EnsureTripAsync(
            ApplicationDbContext context,
            string titlu,
            string autorId,
            string destinatie,
            string descriere,
            DateTime dataInceput,
            DateTime dataSfarsit)
        {
            var trip = await context.Calatorii
                .FirstOrDefaultAsync(c => c.Titlu == titlu && c.AutorId == autorId);

            if (trip != null)
                return trip;

            trip = new Calatorie
            {
                Titlu = titlu,
                AutorId = autorId,
                Destinatie = destinatie,
                Descriere = descriere,
                DataInceput = dataInceput,
                DataSfarsit = dataSfarsit
            };

            context.Calatorii.Add(trip);
            await context.SaveChangesAsync();
            return trip;
        }

        private static async Task EnsureParticipantAsync(
            ApplicationDbContext context,
            int calatorieId,
            string utilizatorId,
            string rol)
        {
            var exists = await context.ParticipantiCalatorii
                .AnyAsync(p => p.CalatorieId == calatorieId && p.UtilizatorId == utilizatorId);

            if (!exists)
                context.ParticipantiCalatorii.Add(new ParticipantCalatorie
                {
                    CalatorieId = calatorieId,
                    UtilizatorId = utilizatorId,
                    Rol = rol
                });
        }

        private static async Task EnsureActivityAsync(
            ApplicationDbContext context,
            int calatorieId,
            string titlu,
            string descriere,
            Status status,
            DateTime start,
            DateTime end,
            string? assignedUserId,
            IEnumerable<string>? mediaPaths = null)
        {
            var activity = await context.Activitati
                .Include(a => a.MediaItems)
                .FirstOrDefaultAsync(a => a.CalatorieId == calatorieId && a.Titlu == titlu);

            if (activity == null)
            {
                activity = new Activitate
                {
                    CalatorieId = calatorieId,
                    Titlu = titlu,
                    Descriere = descriere,
                    Status = status,
                    DataInceput = start,
                    DataFinalizare = end,
                    DataActivitate = start,
                    DataUltimeiModificari = DateTime.UtcNow,
                    UtilizatorAtribuitId = assignedUserId
                };

                context.Activitati.Add(activity);
                await context.SaveChangesAsync();
            }
            
            if (mediaPaths == null) 
                return;

            var existingPaths = activity.MediaItems
                .Where(m => !string.IsNullOrWhiteSpace(m.MediaPath))
                .Select(m => m.MediaPath!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var path in mediaPaths.Where(p => !string.IsNullOrWhiteSpace(p)))
            {
                var normalized = path.StartsWith("/") ? path : "/" + path.Replace("\\", "/");
                if (!existingPaths.Contains(normalized))
                {
                    context.ActivitatiMedia.Add(new ActivitateMedia
                    {
                        ActivitateId = activity.Id,
                        MediaPath = normalized,
                        DataAdaugarii = DateTime.UtcNow
                    });
                    existingPaths.Add(normalized);
                }
            }
            await context.SaveChangesAsync();
        }
    }
}