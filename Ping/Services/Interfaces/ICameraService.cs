using Ping.Dtos;
using Ping.Models;

namespace Ping.Services.Interfaces
{
    public interface ICameraService
    {
        // 1. جلب كاميرا معينة باستخدام الـ int Id الخاص بها
        Task<CameraDto?> GetCameraByIdAsync(int id);

        // 2. جلب جميع الكاميرات (لشحن الـ In-Memory Cache عند إقلاع النظام)
        Task<IEnumerable<CameraDto>> GetAllCamerasAsync();

        // 3. جلب الكاميرات النشطة فقط لتمريرها لمحرك الفحص
        Task<IEnumerable<Camera>> GetActiveCamerasAsync();

        // 4. إضافة كاميرا جديدة
        Task<CameraDto> AddCameraAsync(CreateCameraDto dto);

        // 5. تعديل الكاميرا وتحديث قاعدة البيانات والـ Cache معاً داخلياً
        Task<CameraDto?> UpdateCameraAsync(int id, CreateCameraDto dto);

        // 6. حذف الكاميرا نهائياً من قاعدة البيانات والـ Cache داخلياً
        Task<bool> DeleteCameraAsync(int id);
        
    }
}
