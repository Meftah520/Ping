using Ping.Models;

namespace Ping.Dtos
{
    public class CameraStatusLogDto
    {
        public int Id { get; set; }
        public int CameraId { get; set; }
        public string IpAddress { get; set; }
        public CameraStatus NewStatus { get; set; }
        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    }
}
