using Amazon;
using Amazon.Rekognition;
using Azure;
using Azure.AI.Vision.Face;
using FaceServiceApp.Data;
using FaceServiceApp.Interfaces;
using FaceServiceApp.Middleware;
using FaceServiceApp.Services;
using FaceServiceApp.Services.AWS;
using FaceServiceApp.Services.Azure;
using FaceServiceApp.Services.FaceTek;
using FaceServiceApp.Services.Transport;
using Microsoft.EntityFrameworkCore;
using Serilog;


var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<FaceServiceDbContext>(options => options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .WriteTo.Console()
    .WriteTo.File(
        "Logs/faceservice-.log",
        rollingInterval: RollingInterval.Day)
    .WriteTo.MySQL(connectionString, "Logs")
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container.
builder.Services.AddHttpClient("FaceServiceClient");
builder.Services.AddScoped<IHttpTransport, HttpTransport>();
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        var origins = builder.Configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>()!;

        policy.WithOrigins(origins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});
// Azure Face
var endpoint = new Uri(builder.Configuration["AzureFace:Endpoint"]!);
var credential = new AzureKeyCredential(builder.Configuration["AzureFace:ApiKey"]!);
//Console.WriteLine($"Face Endpoint: {builder.Configuration["AzureFace:Endpoint"]}");
// AWS Rekognition
var awsAccessKey = builder.Configuration["AWS:AccessKey"]!;
var awsSecretKey = builder.Configuration["AWS:SecretKey"]!;
var awsRegion = RegionEndpoint.EUWest1;

builder.Services.AddSingleton<IAmazonRekognition>(
    new AmazonRekognitionClient(awsAccessKey, awsSecretKey, awsRegion)
);

builder.Services.AddSingleton(new FaceSessionClient(endpoint, credential));
builder.Services.AddScoped<ILivenessProvider, RekognitionLivenessProvider>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuditLogging();
app.UseCors("AllowFrontend");
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();