namespace Ping.Models
{
    public class CameraStatusModel
    {
        public int CameraId { get; set; }
        public CameraStatus Status { get; set; }
        public DateTime LastCheckTime { get; set; }
    }
}
