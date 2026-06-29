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
        private readonly float _confidenceThreshold;
        private readonly float _faceMatchThreshold;


        public RekognitionLivenessProvider(
            IAmazonRekognition rekognitionClient,
            ILogger<RekognitionLivenessProvider> logger,
            FaceServiceDbContext db,
            IConfiguration config)
        {
            _rekognitionClient = rekognitionClient;
            _logger = logger;
            _db = db;
            _confidenceThreshold = config.GetValue<float>("AWS:LivenessConfidenceThreshold");
            _faceMatchThreshold = config.GetValue<float>("AWS:FaceMatchThreshold");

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
                IsLive = response.Status == LivenessSessionStatus.SUCCEEDED
                && (response.Confidence ?? 0) >= _confidenceThreshold,
                Confidence = response.Confidence ?? 0,
                Provider = "AWS"
            };

            // Find existing record and update it
            var existing = await _db.VerificationLogs.FirstOrDefaultAsync(v => v.SessionId == request.SessionId);

            if (existing != null)
            {
                existing.IsLive = response.Status == LivenessSessionStatus.SUCCEEDED
                                  && (response.Confidence ?? 0) >= _confidenceThreshold; existing.Confidence = response.Confidence ?? 0;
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

        public async Task<FaceComparisonResponse> CompareFacesAsync(
            FaceComparisonRequest request)
        {
            using var sourceStream = new MemoryStream();
            using var targetStream = new MemoryStream();

            await request.ReferenceImage.CopyToAsync(sourceStream);
            await request.LiveImage.CopyToAsync(targetStream);

            var response = await _rekognitionClient.CompareFacesAsync(
                new CompareFacesRequest
                {
                    SourceImage = new Image { Bytes = sourceStream },
                    TargetImage = new Image { Bytes = targetStream },
                    SimilarityThreshold = _faceMatchThreshold
                }
            );

            var isMatch = response.FaceMatches.Any();
            var confidence = response.FaceMatches.FirstOrDefault()?.Similarity ?? 0;

            _logger.LogInformation(
                "Face comparison result: IsMatch={IsMatch}, Confidence={Confidence}",
                isMatch, confidence);

            return new FaceComparisonResponse
            {
                IsMatch = isMatch,
                Confidence = confidence,
                Provider = "AWS"
            };
        }

    }
}