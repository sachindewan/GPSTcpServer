using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using static Grpc.Core.Metadata;

namespace Tcp.Server.Data
{
    public class ApplicationDbContext : DbContext
    {
        public DbSet<Vehicle> Vehicles => Set<Vehicle>();
        public DbSet<VehiclePosition> VehiclePositions => Set<VehiclePosition>();
        public DbSet<VehicleLastPosition> VehicleLastPositions => Set<VehicleLastPosition>();
        public DbSet<Trip> Trips => Set<Trip>();
        public DbSet<Stop> Stops => Set<Stop>();
        public DbSet<Event> Events => Set<Event>();
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> dbContextOptions) : base(dbContextOptions)
        {

        }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // vehicles
            modelBuilder.Entity<Vehicle>()
                .HasIndex(v => v.DeviceId)
                .IsUnique();

            // vehicle_positions (Timescale hypertable will be configured in migration)
            modelBuilder.Entity<VehiclePosition>()
                .HasIndex(vp => new { vp.VehicleId, vp.Time });

            modelBuilder.Entity<VehiclePosition>().HasOne(vlp => vlp.Vehicle)
                                                     .WithMany(v => v.Positions)
                                                     .HasForeignKey(vlp => vlp.VehicleId)
                                                     .OnDelete(DeleteBehavior.Cascade);

            // vehicle_last_position (PK = VehicleId)
            //modelBuilder.Entity<VehicleLastPosition>(entity =>
            //{
            //    entity.HasKey(vlp => vlp.VehicleId);

            //    entity.HasOne(vlp => vlp.Vehicle)
            //          .WithOne(v => v.LastPosition)
            //          .HasForeignKey<VehicleLastPosition>(vlp => vlp.VehicleId);
            //});

            // trips
            modelBuilder.Entity<Trip>()
                .HasIndex(t => new { t.VehicleId, t.StartTime, t.EndTime });

            modelBuilder.Entity<Trip>().HasOne(vlp => vlp.Vehicle)
                                                     .WithMany(v => v.Trips)
                                                   .HasForeignKey(vlp => vlp.VehicleId)
                                                   .OnDelete(DeleteBehavior.Cascade);

            // stops
            modelBuilder.Entity<Stop>()
                .HasIndex(s => new { s.VehicleId, s.StartTime, s.EndTime });

            modelBuilder.Entity<Stop>().HasOne(vlp => vlp.Vehicle)
                                                    .WithMany(v => v.Stops)
                                                  .HasForeignKey(vlp => vlp.VehicleId)
                                                  .OnDelete(DeleteBehavior.Cascade);

            // events
            modelBuilder.Entity<Event>()
                .HasIndex(e => new { e.VehicleId, e.EventTime, e.Type });

            modelBuilder.Entity<Event>().HasOne(vlp => vlp.Vehicle)
                                                    .WithMany(v => v.Events)
                                                  .HasForeignKey(vlp => vlp.VehicleId)
                                                  .OnDelete(DeleteBehavior.Cascade);

            // jsonb mappings via string or JsonDocument; see below
        }

    }
}
