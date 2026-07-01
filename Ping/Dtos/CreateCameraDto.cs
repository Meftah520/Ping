namespace Ping.Dtos
{
    public class CreateCameraDto
    {
        public string IpAddress { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int? RtspPort { get; set; }
    }
}
