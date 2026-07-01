using AutoMapper;
using Ping.Dtos;
using Ping.Models;

namespace Ping.Mapping
{
    public class CameraProfile:Profile
    {
        public CameraProfile()
        {
            CreateMap<Camera, CameraDto>();
            CreateMap<CreateCameraDto, Camera>();
            CreateMap<CameraStatusLog, CameraStatusLogDto>();
        }
    }
}
