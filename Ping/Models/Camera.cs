namespace Ping.Models
{
    public class Camera
    {
        public int Id { get; set; }
        public string IpAddress { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        // رقم المنفذ الخاص ببث الـ RTSP/RTCP (افتراضياً 554)
        public int RtspPort { get; set; } = 554;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;

    }
}
