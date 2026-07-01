using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ping.Dtos;
using Ping.Models;
using Ping.Services.Interfaces;

namespace Ping.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CameraController : ControllerBase
    {
        private readonly ICameraService _cameraService;
        private readonly IValidator<CreateCameraDto> _validator;

        public CameraController(ICameraService cameraService, IValidator<CreateCameraDto> validator)
        {
            _cameraService = cameraService;
            _validator = validator;
        }

        [HttpGet]
        public async Task<IActionResult> GetCameras([FromQuery] int page = 1,
                  [FromQuery] int pageSize = 10,
                  [FromQuery] string? name = null,
                  [FromQuery] string? ipAddress = null,
                  [FromQuery] string? status = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 10;

            var cameras = await _cameraService.GetAllCamerasAsync();

            if (cameras == null || !cameras.Any())
            {
                return Ok(new { totalCount = 0, page, pageSize, items = new List<CameraDto>() });
            }

            var query = cameras.AsQueryable();
            //by IpAddress
            if (!string.IsNullOrWhiteSpace(ipAddress))
            {
                query = query.Where(c => c.IpAddress.Contains(ipAddress));
            }
            //by Name
            if (!string.IsNullOrWhiteSpace(name))
            {
                query = query.Where(c => c.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
            }
            //by status
            if (!string.IsNullOrWhiteSpace(status))
            {
                // محاولة تحويل النص القادم من الفرونت إند إلى الـ Enum الخاص بك (مع تجاهل حالة الأحرف)
                if (Enum.TryParse<CameraStatus>(status, true, out var parsedStatus))
                {
                    query = query.Where(c => c.Status == parsedStatus);
                }
                else
                {
                    // إذا أرسل الفرونت إند قيمة نصية خاطئة لا تطابق الـ Enum، نرجع نتيجة فارغة فوراً بدل حدوث كراش
                    return Ok(new { totalCount = 0, page, pageSize, items = new List<CameraDto>() });
                }
            }

            //Count
            var totalCount = query.Count();
            //
            var pagedItems = query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();
            //
            return Ok(new
            {
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                Items = pagedItems
            });

        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetCameraById(int id)
        {
            var camera = await _cameraService.GetCameraByIdAsync(id);
            if(camera == null)
            {
                return NotFound();
            }
            return Ok(camera);
        }
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> AddCamera(CreateCameraDto dto)
        {
            var validationResult = await _validator.ValidateAsync(dto);

            if (!validationResult.IsValid)
            {
                // إرجاع كود 400 مع قائمة الأخطاء بشكل منظم
                return BadRequest(validationResult.ToDictionary());
            }
            var camera = await _cameraService.AddCameraAsync(dto);
            return CreatedAtAction(
               nameof(GetCameraById),
               new { id = camera.Id },
               camera
               );
        }
        [Authorize]
        [HttpPut("{id:int}")]
        public async Task<IActionResult>UpdateCamera(int id,CreateCameraDto dto)
        {
            var camera = await _cameraService.UpdateCameraAsync(id, dto);
            if (camera == null)
            {
                return NotFound();
            }
            return Ok(camera);
        }
        [Authorize]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult>DeleteCamera(int id)
        {
            var camera = await _cameraService.DeleteCameraAsync(id);
            if (!camera)
            {
                return NotFound();
            }
            return NoContent();
        }
    }
}
