using FaceServiceApp.Data;
using FaceServiceApp.Models;
using Microsoft.AspNetCore.Http.Extensions;
using System.Diagnostics;

namespace FaceServiceApp.Middleware
{
    public class AuditLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<AuditLoggingMiddleware> _logger;
        private const string RequestIdHeaderName = "X-Request-Id";

        public AuditLoggingMiddleware(
            RequestDelegate next,
            ILogger<AuditLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.Value?.ToLowerInvariant() ?? "";

            // Skip logging for these paths
            var excludedPaths = new[]
            {
                "/swagger",
                "/openapi",
                "/favicon.ico",
                "/health",
            };

            if (excludedPaths.Any(p => path.StartsWith(p)))
            {
                await _next(context);
                return; // skip logging entirely
            }
            context.Request.EnableBuffering();

            // Get or generate RequestId
            var requestId = context.Request.Headers[RequestIdHeaderName].FirstOrDefault()
                ?? Guid.NewGuid().ToString();

            var log = new AuditLog
            {
                RequestId = requestId,
                RequestPath = context.Request.GetDisplayUrl(),
                RequestMethod = context.Request.Method,
                IpAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                CreatedAt = DateTime.UtcNow
            };

            var stopwatch = Stopwatch.StartNew();

            // Read request body
            context.Request.Body.Position = 0;
            using (var reader = new StreamReader(context.Request.Body, leaveOpen: true))
            {
                var rawBody = await reader.ReadToEndAsync();
                log.RequestPayload = rawBody;
                context.Request.Body.Position = 0;
            }

            // Capture response
            var originalBodyStream = context.Response.Body;
            using var memoryStream = new MemoryStream();
            context.Response.Body = memoryStream;

            try
            {
                await _next(context);

                // Read response body
                memoryStream.Position = 0;
                var rawResponseBody = await new StreamReader(memoryStream).ReadToEndAsync();
                log.ResponsePayload = rawResponseBody;
                memoryStream.Position = 0;

                await memoryStream.CopyToAsync(originalBodyStream);
                context.Response.Body = originalBodyStream;

                log.Status = context.Response.StatusCode.ToString();
            }
            catch (Exception ex)
            {
                log.Status = "500";
                _logger.LogError(ex, "Unhandled exception for RequestId: {RequestId}", requestId);
                throw;
            }
            finally
            {
                stopwatch.Stop();
                log.ExecutionTimeMs = stopwatch.ElapsedMilliseconds;
                _logger.LogInformation(
                    "HTTP {Method} {Path} responded {Status} in {Duration}ms | RequestId: {RequestId} | IP: {IP}",
                    log.RequestMethod,
                    log.RequestPath,
                    log.Status,
                    stopwatch.ElapsedMilliseconds,
                    log.RequestId,
                    log.IpAddress
                );
                var db = context.RequestServices.GetRequiredService<FaceServiceDbContext>();
                await db.AuditLogs.AddAsync(log);
                await db.SaveChangesAsync();

                /*try
                {
                    var db = context.RequestServices
                    .GetRequiredService<FaceServiceDbContext>();

                    await db.AuditLogs.AddAsync(log);

                    await db.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex,
                        "Failed to save audit log for RequestId: {RequestId}", requestId);
                }*/
            }
        }
    }

    public static class AuditLoggingMiddlewareExtensions
    {
        public static IApplicationBuilder UseAuditLogging(
            this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<AuditLoggingMiddleware>();
        }
    }
}
