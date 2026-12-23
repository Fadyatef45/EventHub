using EventHub.Models;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Station> Stations => Set<Station>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<StationMessage> StationMessages => Set<StationMessage>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<Facility> Facilities => Set<Facility>();
}
