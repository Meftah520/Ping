namespace Ping.Models
{
    public class CameraStatusLog
    {
        public int Id { get; set; }
        public int CameraId { get; set; }
        public string IpAddress { get; set; } 
        public CameraStatus NewStatus { get; set; }
        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    }
}
