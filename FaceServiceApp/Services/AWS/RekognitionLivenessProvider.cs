using Amazon.Rekognition;
using Amazon.Rekognition.Model;
using FaceServiceApp.Constants;
using FaceServiceApp.Data;
using FaceServiceApp.Dtos.Requests;
using FaceServiceApp.Dtos.Responses;
using FaceServiceApp.Interfaces;
using FaceServiceApp.Models;
using Microsoft.EntityFrameworkCore;

namespace FaceServiceApp.Services.AWS
{
    public class RekognitionLivenessProvider : ILivenessProvider
    {
        private readonly IAmazonRekognition _rekognitionClient;
        private readonly ILogger<RekognitionLivenessProvider> _logger;
        private readonly FaceServiceDbContext _db;

        public RekognitionLivenessProvider(
            IAmazonRekognition rekognitionClient,
            ILogger<RekognitionLivenessProvider> logger,
            FaceServiceDbContext db)
        {
            _rekognitionClient = rekognitionClient;
            _logger = logger;
            _db = db;
        }

        public async Task<LivenessSessionResponse> CreateSessionAsync()
        {
            _logger.LogInformation("Creating AWS Rekognition liveness session");

            var response = await _rekognitionClient.CreateFaceLivenessSessionAsync(
                new CreateFaceLivenessSessionRequest()
            );

            _logger.LogInformation("Session created: {SessionId}", response.SessionId);

            // Save initial session to VerificationLogs
            await _db.VerificationLogs.AddAsync(new VerificationLog
            {
                RequestId = Guid.NewGuid().ToString(),
                SessionId = response.SessionId,
                Provider = "AWS",
                IsLive = false,
                Confidence = 0,
                Status = LivenessSessionStatus.CREATED,
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();

            return new LivenessSessionResponse
            {
                SessionId = response.SessionId,
                Token = string.Empty
            };
        }
        public async Task<LivenessResultResponse> VerifyAsync(
            LivenessVerificationRequest request)
        {
            _logger.LogInformation(
                "Fetching liveness result for SessionId: {SessionId}",
                request.SessionId);

            var response = await _rekognitionClient.GetFaceLivenessSessionResultsAsync(
                new GetFaceLivenessSessionResultsRequest
                {
                    SessionId = request.SessionId
                }
            );

            var result = new LivenessResultResponse
            {
                IsLive = response.Status == LivenessSessionStatus.SUCCEEDED,
                Confidence = response.Confidence ?? 0,
                Provider = "AWS"
            };

            // Find existing record and update it
            var existing = await _db.VerificationLogs.FirstOrDefaultAsync(v => v.SessionId == request.SessionId);

            if (existing != null)
            {
                existing.IsLive = response.Status == LivenessSessionStatus.SUCCEEDED;
                existing.Confidence = response.Confidence ?? 0;
                existing.Status = response.Status;
                _db.VerificationLogs.Update(existing);
            }
            else
            {
                // Fallback — create new if session record not found
                await _db.VerificationLogs.AddAsync(new VerificationLog
                {
                    RequestId = Guid.NewGuid().ToString(),
                    SessionId = request.SessionId,
                    Provider = "AWS",
                    IsLive = result.IsLive,
                    Confidence = result.Confidence,
                    Status = response.Status,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();

            return result;
        }
    }
}