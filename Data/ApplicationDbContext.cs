using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Models;

namespace TripPlanner.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Calatorie> Calatorii => Set<Calatorie>();
        public DbSet<ParticipantCalatorie> ParticipantiCalatorii => Set<ParticipantCalatorie>();
        public DbSet<Activitate> Activitati => Set<Activitate>();
        public DbSet<Comentariu> Comentarii => Set<Comentariu>();

        public DbSet<ActivitateMedia> ActivitatiMedia => Set<ActivitateMedia>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<ParticipantCalatorie>()
                .HasKey(pc => new { pc.CalatorieId, pc.UtilizatorId });

            modelBuilder.Entity<ParticipantCalatorie>()
                .HasOne(pc => pc.Calatorie)
                .WithMany(c => c.Participanti)
                .HasForeignKey(pc => pc.CalatorieId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ParticipantCalatorie>()
                .HasOne(pc => pc.Utilizator)
                .WithMany(u => u.ParticipantiCalatorii)
                .HasForeignKey(pc => pc.UtilizatorId)
                .OnDelete(DeleteBehavior.Restrict);


            modelBuilder.Entity<Calatorie>()
                .HasOne(c => c.Autor)
                .WithMany(u => u.Calatorii)
                .HasForeignKey(c => c.AutorId)
                .OnDelete(DeleteBehavior.Restrict);


            modelBuilder.Entity<Activitate>()
                .HasOne(a => a.Calatorie)
                .WithMany(c => c.Activitati)
                .HasForeignKey(a => a.CalatorieId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Activitate>()
                .HasOne(a => a.UtilizatorAtribuit)
                .WithMany(u => u.Activitati)
                .HasForeignKey(a => a.UtilizatorAtribuitId)
                .OnDelete(DeleteBehavior.Restrict);


            modelBuilder.Entity<Comentariu>()
                .HasOne(cm => cm.Activitate)
                .WithMany(a => a.Comentarii)
                .HasForeignKey(cm => cm.ActivitateId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Comentariu>()
                .HasOne(cm => cm.Autor)
                .WithMany(u => u.Comentarii)
                .HasForeignKey(cm => cm.AutorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ActivitateMedia>()
                .HasOne(am => am.Activitate)
                .WithMany(a => a.MediaItems)
                .HasForeignKey(am => am.ActivitateId)
                .OnDelete(DeleteBehavior.Cascade);

        }
    }
}
