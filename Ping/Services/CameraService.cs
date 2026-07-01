using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Ping.Data;
using Ping.Dtos;
using Ping.Models;
using Ping.Services.Interfaces;

namespace Ping.Services
{
    public class CameraService : ICameraService
    {
        private readonly AppDbContext _context;
        private readonly IMapper _mapper;
        private readonly IMemoryCache _memoryCache;

        private const string AllCamerasCacheKey = "All_Cameras";
        private static string CameraCacheKey(int id) => $"Camera_{id}";

        public CameraService(AppDbContext context,IMapper mapper, IMemoryCache memoryCache)
        {
            _context = context;
            _mapper = mapper;
            _memoryCache = memoryCache;
        }
        public async Task<IEnumerable<CameraDto>> GetAllCamerasAsync()
        {
            List<CameraDto> resultList;

            // 1. فحص كاش الكاميرات الثابتة
            if (_memoryCache.TryGetValue(AllCamerasCacheKey, out IEnumerable<CameraDto>? cachedCameras))
            {
                // نقوم بعمل كليشه أو نسخة جديدة من القائمة (Shallow Copy) لتعديل الحالات بأمان
                resultList = cachedCameras!.Select(c => new CameraDto
                {
                    Id = c.Id,
                    IpAddress = c.IpAddress,
                    Name = c.Name,
                    RtspPort = c.RtspPort,
                    IsActive = c.IsActive
                }).ToList();
            }
            else
            {
                // 2. إذا لم تكن في الكاش، نأتي بها من قاعدة البيانات
                var cameras = await _context.Cameras.AsNoTracking().ToListAsync();
                resultList = _mapper.Map<IEnumerable<CameraDto>>(cameras).ToList();

                // حفظ البيانات الأساسية الثابتة في الكاش لمدة 5 دقائق
                _memoryCache.Set(AllCamerasCacheKey, resultList, new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
                });
            }

            
            foreach (var dto in resultList)
            {
                string statusKey = $"Camera_Status_{dto.Id}";
                if (_memoryCache.TryGetValue(statusKey, out CameraStatusModel? statusModel))
                {
                    dto.Status = statusModel.Status;
                }
                else
                {
                    dto.Status = CameraStatus.Online; 
                }
            }

            return resultList;
        }
        public async Task<CameraDto?> GetCameraByIdAsync(int id)
        {
            string cacheKey = CameraCacheKey(id);
            CameraDto? result = null;

           
            if (_memoryCache.TryGetValue(cacheKey, out CameraDto? cachedCamera))
            {
              
                result = new CameraDto
                {
                    Id = cachedCamera!.Id,
                    IpAddress = cachedCamera.IpAddress,
                    Name = cachedCamera.Name,
                    RtspPort = cachedCamera.RtspPort,
                    IsActive = cachedCamera.IsActive
                };
            }
            else
            {
                var camera = await _context.Cameras.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
                if (camera == null) return null;

                result = _mapper.Map<CameraDto>(camera);

                _memoryCache.Set(cacheKey, result, new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
                });
            }

            
            string statusKey = $"Camera_Status_{id}";
            if (_memoryCache.TryGetValue(statusKey, out CameraStatusModel? statusModel))
            {
                result.Status = statusModel.Status;
            }
            else
            {
                result.Status = CameraStatus.Online;
            }

            return result;
        }
        public async Task<CameraDto> AddCameraAsync(CreateCameraDto dto)
        {
            var camera = _mapper.Map<Camera>(dto);
            camera.RtspPort = dto.RtspPort ?? 554;
            _context.Cameras.Add(camera);
            await _context.SaveChangesAsync();
            _memoryCache.Remove(AllCamerasCacheKey);
            return _mapper.Map<CameraDto>(camera);
        }

        public async Task<CameraDto?> UpdateCameraAsync(int id, CreateCameraDto dto)
        {
            var camera = await _context.Cameras.FindAsync(id);
            if(camera == null)
            {
                return null;
            }
            _mapper.Map(dto, camera);
            await _context.SaveChangesAsync();
            _memoryCache.Remove(AllCamerasCacheKey);
            _memoryCache.Remove(CameraCacheKey(id));

            return _mapper.Map<CameraDto>(camera);
        }
        public async Task<bool> DeleteCameraAsync(int id)
        {
            var camera = await _context.Cameras.FindAsync(id);
            if (camera == null)
            {
                return false;
            }
            _context.Cameras.Remove(camera);
            await _context.SaveChangesAsync();
            _memoryCache.Remove(AllCamerasCacheKey);
            _memoryCache.Remove(CameraCacheKey(id));

            return true;
        }

        public async Task<IEnumerable<Camera>> GetActiveCamerasAsync()
        {
            return await _context.Cameras.AsNoTracking().Where(c => c.IsActive).ToListAsync();
        }

        
    }
}
