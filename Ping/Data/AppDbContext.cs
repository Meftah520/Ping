using Microsoft.EntityFrameworkCore;
using Ping.Models;

namespace Ping.Data
{
    public class AppDbContext:DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {

        }
        public DbSet<Camera> Cameras { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<CameraStatusLog> CameraStatusLogs { get; set; }
    }
}
