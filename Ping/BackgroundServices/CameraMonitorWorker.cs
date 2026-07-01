using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ping.Data;
using Ping.Models;
using Ping.Services.Interfaces;
using SQLitePCL;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;


namespace Ping.BackgroundServices
{
    public class CameraMonitorWorker:BackgroundService
    {
        
        private readonly ILogger<CameraMonitorWorker> _logger;
        private readonly IMemoryCache _memoryCache;
        private readonly IServiceProvider _serviceProvider;
        private readonly IHubContext<CameraHub> _hubContext;

        private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(2);

        private const int MaxConcurrentChecks = 50;
        private readonly ConcurrentDictionary<int, CameraStatus> _lastStatuses = new();
        private readonly ConcurrentBag<CameraStatusLog> _logs = new();
        private static readonly TimeSpan CleanupInterval = TimeSpan.FromDays(7);
        private DateTime _lastCleanup = DateTime.UtcNow;

        public CameraMonitorWorker(ILogger<CameraMonitorWorker>logger,IMemoryCache memoryCache
            ,IServiceProvider serviceProvider, IHubContext<CameraHub> hubContext)
        {
            _logger = logger;
            _memoryCache = memoryCache;
            _serviceProvider = serviceProvider;
            _hubContext = hubContext;
           
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Camera Monitor Worker started.");
            using var timer = new PeriodicTimer(CheckInterval);
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await InspectCameraAsync(stoppingToken);

                    if (DateTime.UtcNow - _lastCleanup >= CleanupInterval)
                    {
                        await CleanupOldLogs();
                        _lastCleanup = DateTime.UtcNow;
                    }
                }
                catch(Exception ex)
                {
                    _logger.LogError(ex, "Unexpected error occurred during inspection cycle.");
                }
                try
                {
                    await timer.WaitForNextTickAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
            _logger.LogInformation("Camera Monitor Worker stopped.");
        }
        private async Task InspectCameraAsync(CancellationToken stoppingToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var cameraService = scope.ServiceProvider.GetRequiredService<ICameraService>();
            var activeCameras = (await cameraService.GetActiveCamerasAsync()).ToList();
            if (!activeCameras.Any())
                return;
            _logger.LogInformation("Inspection cycle started. Cameras count: {Count}", activeCameras.Count);

            using var semaphore = new SemaphoreSlim(MaxConcurrentChecks);
            var tasks = activeCameras.Select(async camera =>
            {
                await semaphore.WaitAsync(stoppingToken);
                try
                {
                    CameraStatus currentStatus = await CheckCameraConnectionAsync(
                        camera.IpAddress,
                        camera.RtspPort,
                        stoppingToken
                        );
                    var status = new CameraStatusModel
                    {
                        CameraId = camera.Id,
                        Status = currentStatus,
                        LastCheckTime = DateTime.UtcNow
                    };
                    string cachekey = $"Camera_Status_{camera.Id}";
                    _memoryCache.Set(
                        cachekey
                        , status
                        , new MemoryCacheEntryOptions
                        {
                            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2)
                        });
                    if (_lastStatuses.TryGetValue(camera.Id, out CameraStatus previousStatus))
                    {
                        if (previousStatus != currentStatus)
                        {
                            _logger.LogWarning(
                                "Camera [{IpAddress}] changed status: {OldStatus} -> {NewStatus}",
                                //camera.Name,
                                camera.IpAddress,
                                previousStatus,
                                currentStatus);
                            // 🎯 البث المباشر الفوري عند تغير الحالة الفعلي
                            await _hubContext.Clients.All.SendAsync("ReceiveCameraStatus", new
                            {
                                cameraId = camera.Id,
                                status = currentStatus.ToString()
                            }, stoppingToken);

                            var log = new CameraStatusLog
                            {
                                CameraId = camera.Id,
                                IpAddress = camera.IpAddress,
                                NewStatus = currentStatus,
                                ChangedAt = DateTime.UtcNow
                            };
                            _logs.Add(log);
                        }
                    }
                    else
                    {
                        _logger.LogInformation(
                              "Camera [{IpAddress}] initial status: {Status}",
                              //camera.Name,
                              camera.IpAddress,
                              currentStatus);
                        if (currentStatus != CameraStatus.Online)
                        {
                            await _hubContext.Clients.All.SendAsync("ReceiveCameraStatus", new
                            {
                                cameraId = camera.Id,
                                status = currentStatus.ToString()
                            }, stoppingToken);

                            var log = new CameraStatusLog
                            {
                                CameraId= camera.Id,
                                IpAddress = camera.IpAddress,
                                NewStatus = currentStatus,
                                ChangedAt = DateTime.UtcNow
                            };
                            _logs.Add(log);
                        }
                    }
                    _lastStatuses.AddOrUpdate(camera.Id, currentStatus, (_, _) => currentStatus);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while checking camera {CameraId}", camera.Id);
                }
                finally
                {
                    semaphore.Release();
                }
            });
            await Task.WhenAll(tasks);
            if (_logs.Any())
            {
                using var dbscope = _serviceProvider.CreateScope();
                var context = dbscope.ServiceProvider.GetRequiredService<AppDbContext>();

                context.CameraStatusLogs.AddRange(_logs);
                await context.SaveChangesAsync();

                _logs.Clear();
            }
            _logger.LogInformation("Inspection cycle completed.");
        }

        private async Task<CameraStatus> CheckCameraConnectionAsync(
        string ipAddress,
        int port,
        CancellationToken cancellationToken)
        {
            bool pingOk = false;
            bool rtspOk = false;

            // Ping
            try
            {
                using var ping = new System.Net.NetworkInformation.Ping();
                var reply = await ping.SendPingAsync(ipAddress, 1000);
                pingOk = reply.Status == IPStatus.Success;
            }
            catch
            {
                pingOk = false;
            }

            // RTSP
            try
            {
                using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeoutCts.CancelAfter(ConnectionTimeout);

                using var tcpClient = new TcpClient();
                await tcpClient.ConnectAsync(ipAddress, port, timeoutCts.Token);

                using var stream = tcpClient.GetStream();

                string request = $"DESCRIBE rtsp://{ipAddress}:{port}/cam/realmonitor?channel=1&subtype=0 RTSP/1.0\r\n" +
                                 $"CSeq: 1\r\n" +
                                 $"Accept: application/sdp\r\n\r\n"; 
                byte[] requestBytes = Encoding.ASCII.GetBytes(request);
                await stream.WriteAsync(requestBytes, timeoutCts.Token);

                byte[] buffer = new byte[4096];
                int bytesRead = await stream.ReadAsync(buffer, timeoutCts.Token);

                if (bytesRead > 0)
                {
                    string response = Encoding.ASCII.GetString(buffer, 0, bytesRead);

                    string firstLine = response
                        .Split("\r\n", StringSplitOptions.RemoveEmptyEntries)
                        .FirstOrDefault() ?? "";

                    var parts = firstLine.Split(' ');

                    if (parts.Length >= 2 && int.TryParse(parts[1], out int statusCode))
                    {
                        // 200 تعني البث شغال، و 401 تعني البث حي ولكنه محمي بكلمة مرور (وكلاهما نجاح للـ RTSP)
                        rtspOk = statusCode == 200 || statusCode == 401;
                    }
                }
            }
            catch
            {
                rtspOk = false;
            }

            // النتيجة مباشرة
            if (pingOk && rtspOk)
                return CameraStatus.Online;

            if (pingOk && !rtspOk)
                return CameraStatus.StreamDown;
            if (!pingOk && rtspOk)
                return CameraStatus.PingDown;

            return CameraStatus.Offline;
        }
        private async Task CleanupOldLogs()
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var limitDate = DateTime.UtcNow.AddDays(-28);

                var oldLogs = context.CameraStatusLogs
                    .Where(x => x.ChangedAt < limitDate);

                var count = oldLogs.Count();

                if (count == 0)
                    return;

                context.CameraStatusLogs.RemoveRange(oldLogs);
                await context.SaveChangesAsync();

                _logger.LogInformation("Cleanup completed. Deleted {Count} old logs", count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while cleaning old logs");
            }
        }

    }
}
