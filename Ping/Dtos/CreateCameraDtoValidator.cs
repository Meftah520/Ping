using FluentValidation;

namespace Ping.Dtos
{
    public class CreateCameraDtoValidator: AbstractValidator<CreateCameraDto>
    {
        public CreateCameraDtoValidator()
        {
            // 1. IP Address Validation
            RuleFor(x => x.IpAddress)
                .NotEmpty().WithMessage("IP Address is required.")
                .Matches(@"^((25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)\.){3}(25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)$")
                .WithMessage("Invalid IP Address format. It must be a valid IPv4 address.");
            // 2. Camera Name Validation
            RuleFor(x => x.Name)
                .MaximumLength(100).WithMessage("Camera name cannot exceed 100 characters.");
            // 3. RTSP Port Validation
            RuleFor(x => x.RtspPort)
               .InclusiveBetween(1, 65535)
               .When(x => x.RtspPort.HasValue);

        }
    }

    
}
