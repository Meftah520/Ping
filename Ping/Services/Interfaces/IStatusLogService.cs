using Ping.Dtos;
using Ping.Models;

namespace Ping.Services.Interfaces
{
    public interface IStatusLogService
    {
        Task<CameraStatusLogDto?> GetStatusByIdAsync(int id);
        Task<IEnumerable<CameraStatusLogDto>> GetAllStatusAsync();
        Task<IEnumerable<CameraStatusLogDto>> GetLogsByIpAddressAsync(string IpAdress);
    }
}
