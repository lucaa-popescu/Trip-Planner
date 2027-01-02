using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using TripPlanner.Models;
using TripPlanner.Models.ViewModels;
using TripPlanner.Models.Enums;
using TripPlanner.Services;

namespace TripPlanner.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            var model = new LandingPageViewModel
            {
                Titlu = "Plan your trip, skip the stress!",
                Subtitlu = "Discover new destinations, organize stops and tasks, and keep group notes in one shared notebook.",
                Avantaje = new List<AvantajePlatforma>
                {
                    new()
                    {
                        Titlu = "Clear itinerary",
                        Descriere = "Group activities by day and track their progress at a glance."
                    },
                    new()
                    {
                        Titlu = "Real collaboration",
                        Descriere = "Add participants with clear roles and assign ownership to every stop."
                    },
                    new()
                    {
                        Titlu = "Focused discussions",
                        Descriere = "Keep comments attached to each activity instead of losing details in group chats."
                    }
                },

                Exemple = new List<ExempluCalatorie> 
                { 
                    new() {
                        Titlu = "Adventure in the Alps",
                        Destinatie = "Swiss Alps, Switzerland",
                        Perioada = "15-22 July 2024",
                        Status = Status.DeFacut,
                        NumarActivitati = 5,
                        NumarParticipanti = 8
                    },
                    new() {
                        Titlu = "Exploring Bali",
                        Destinatie = "Bali, Indonesia",
                        Perioada = "1-10 September 2024",
                        Status = Status.InDesfasurare,
                        NumarActivitati = 7,
                        NumarParticipanti = 12
                    },
                    new() {
                        Titlu = "Valencia City-Break",
                        Destinatie = "Valencia, Spain",
                        Perioada = "18-21 December 2026",
                        Status = Status.Finalizata,
                        NumarActivitati = 4,
                        NumarParticipanti = 4
                    }
                },

                Testimoniale = new List<Testimonial>
                {
                    new()
                    {
                        Autor = "Luca Popescu", 
                        Rol = "Frequent travaler",
                        Mesaj = "It is very easy to track every activity on a trip, so we no longer argue over scattered group messages."
                    },
                    new()
                    {
                        Autor = "Teodora Grecioiu",
                        Rol = "Group organizer",
                        Mesaj = "We finally got rid of the coordination headache thanks to a notebook that everyone actually uses."
                    }
                }
            };
            return View(model);
        }

#if DEBUG
        [HttpGet("/dev/test-ai-summary")]
        public async Task<IActionResult> TestAiSummary(
            [FromServices] IAiSummaryService aiSummaryService,
            CancellationToken ct)
        {
            var activities = new List<TripActivityPromptItem>
            {
                new(
                    Titlu: "Vizită Muzeul Luvru",
                    Descriere: "Bilete rezervate dimineața",
                    DataReferinta: new DateTime(2027, 5, 10),
                    DataInceput: new DateTime(2027, 5, 10, 9, 30, 0),
                    DataSfarsit: new DateTime(2027, 5, 10, 12, 0, 0),
                    Status: "Planificat"),
                new(
                    Titlu: "Croazieră pe Sena",
                    Descriere: null,
                    DataReferinta: new DateTime(2027, 5, 11),
                    DataInceput: new DateTime(2027, 5, 11, 18, 0, 0),
                    DataSfarsit: new DateTime(2027, 5, 11, 19, 30, 0),
                    Status: "Confirmat"),
                new(
                    Titlu: "Check-in hotel",
                    Descriere: "Bagaje",
                    DataReferinta: new DateTime(2027, 5, 10),
                    DataInceput: new DateTime(2027, 5, 10, 14, 0, 0),
                    DataSfarsit: null,
                    Status: "Completat")
            };

            var result = await aiSummaryService.GenerateTripSummaryAsync(
                tripTitle: "City break Paris",
                destination: "Paris, Franța",
                startDate: new DateTime(2027, 5, 10),
                endDate: new DateTime(2027, 5, 12),
                activities: activities,
                cancellationToken: ct);

            return Json(result);
        }
#endif

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
