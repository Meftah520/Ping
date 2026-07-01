using Ping.Models;

namespace Ping.Dtos
{
    public class CameraDto
    {
        public int Id { get; set; }
        public string IpAddress { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int RtspPort { get; set; } = 554;
        public bool IsActive { get; set; } = true;

        // 💡 قمنا بتغييرها من bool إلى CameraStatus لتستوعب الحالات الأربع
        public CameraStatus Status { get; set; }
    }

    }
