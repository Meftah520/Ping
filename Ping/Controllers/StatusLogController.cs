using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ping.Dtos;
using Ping.Models;
using Ping.Services.Interfaces;
using static System.Net.Mime.MediaTypeNames;

namespace Ping.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StatusLogController : ControllerBase
    {

        private readonly IStatusLogService _statuslog;

        public StatusLogController(IStatusLogService statuslog)
        {
            _statuslog = statuslog;
        }
        [HttpGet]
        public async Task<IActionResult> GetAllStatus(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? ipAddress = null,
            [FromQuery] string? status = null,
            [FromQuery] DateTime? fromDate = null, 
            [FromQuery] DateTime? toDate = null )
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 15;

            var statusLog = await _statuslog.GetAllStatusAsync();

            if (statusLog == null || !statusLog.Any())
            {
                return Ok(new { totalCount = 0, page, pageSize, items = new List<CameraStatusLogDto>() });
            }

            var query = statusLog.AsQueryable();

            // IpAddress
            if (!string.IsNullOrWhiteSpace(ipAddress))
            {
                query = query.Where(l => l.IpAddress.Contains(ipAddress));
            }

            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<CameraStatus>(status, true, out var parsedStatus))
            {
                query = query.Where(l => l.NewStatus == parsedStatus);
            }
            //  ChangedAt
            if (fromDate.HasValue)
            {
                query = query.Where(l => l.ChangedAt >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                query = query.Where(l => l.ChangedAt <= toDate.Value.AddDays(1));
            }
            // Pagination
            var totalCount = query.Count();

            var pagedItems = query
                .OrderByDescending(l => l.ChangedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return Ok(new
            {
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                Items = pagedItems
            });
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetStatusById(int id)
        {
            var statusLog = await _statuslog.GetStatusByIdAsync(id);
            if (statusLog == null)
            {
                return NotFound("not found");
            }
            return Ok(statusLog);
        }

        [HttpGet("ip/{IpAddress}")]
        public async Task<IActionResult> GetStatusByIpAddressAsync(string IpAddress)
        {
            var statusLog = await _statuslog.GetLogsByIpAddressAsync(IpAddress);
            if (statusLog == null || !statusLog.Any())
            {
                return NotFound($"No logs found for IP Address: {IpAddress}");
            }
            return Ok(statusLog);
        }

    }
}
