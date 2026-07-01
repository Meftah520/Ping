using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Ping.Data;
using Ping.Dtos;
using Ping.Models;
using Ping.Services.Interfaces;
using System.Net;

namespace Ping.Services
{
    public class StatusLogService:IStatusLogService
    {
        private readonly AppDbContext _context;
        private readonly IMapper _mapper;

        public StatusLogService(AppDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<IEnumerable<CameraStatusLogDto>> GetAllStatusAsync()
        {
            var statuslog = await _context.CameraStatusLogs.ToListAsync();
            if (!statuslog.Any())
            {
                return null;
            }

            return _mapper.Map<IEnumerable<CameraStatusLogDto>>(statuslog).ToList();


        }

        public async Task<IEnumerable<CameraStatusLogDto>> GetLogsByIpAddressAsync(string IpAdress)
        {
            var statuslog= await _context.CameraStatusLogs
                .Where(log => log.IpAddress == IpAdress)
                .OrderByDescending(log => log.ChangedAt)
                .ToListAsync();
            if (!statuslog.Any())
            {
                return null;
            }
           
            return _mapper.Map<IEnumerable<CameraStatusLogDto>>(statuslog).ToList();
        }

        public async Task<CameraStatusLogDto?> GetStatusByIdAsync(int id)
        {
            var statuslog = await _context.CameraStatusLogs.FindAsync(id);
            if(statuslog == null)
            {
                return null;
            }
            return _mapper.Map<CameraStatusLogDto>(statuslog);
        }

        
    }
}
