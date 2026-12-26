using System.Text;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.IdentityModel.Tokens;
using NeoArchiveAI.Api.Middleware;
using NeoArchiveAI.Api.Security;
using NeoArchiveAI.Application.DependencyInjection;
using NeoArchiveAI.Application.Documents.Commands.CreateDocument;
using NeoArchiveAI.Infrastructure.Configuration;
using NeoArchiveAI.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

NeoArchiveAI.Api.ConfigurationStartupValidator.Validate(builder.Configuration);

var maxDocumentFileSizeBytes = builder.Configuration.GetValue<long?>(
    "DocumentUpload:MaxFileSizeBytes") ?? DocumentUploadOptions.DefaultMaxFileSizeBytes;
if (maxDocumentFileSizeBytes <= 0)
{
    throw new InvalidOperationException(
        "DocumentUpload:MaxFileSizeBytes must be greater than zero.");
}

const long multipartOverheadBytes = 1024 * 1024;
var maxRequestBodySizeBytes = checked(maxDocumentFileSizeBytes + multipartOverheadBytes);
builder.WebHost.ConfigureKestrel(options =>
    options.Limits.MaxRequestBodySize = maxRequestBodySizeBytes);
builder.Services.Configure<FormOptions>(options =>
    options.MultipartBodyLengthLimit = maxRequestBodySizeBytes);

// Controllers
builder.Services.AddControllers();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins(
    "http://localhost:4200",
    "http://192.168.1.28:4200"
)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// OpenAPI
builder.Services.AddOpenApi();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// JWT
var jwtOptions = builder.Configuration
    .GetSection(JwtOptions.SectionName)
    .Get<JwtOptions>()!;

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                if (context.Principal is null ||
                    !JwtClaimNormalizer.EnsureNameIdentifier(context.Principal))
                {
                    context.Fail("The validated access token has no valid user identifier.");
                    return Task.CompletedTask;
                }

                return Task.CompletedTask;
            }
        };

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            RoleClaimType = ClaimTypes.Role,

            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtOptions.SecretKey))
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy
            .RequireAuthenticatedUser()
            .RequireRole("ADMIN"));
});

// Application
builder.Services.AddApplication(maxDocumentFileSizeBytes);

// Infrastructure
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Middleware
app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwagger();

    app.UseSwaggerUI();
}

//app.UseHttpsRedirection();

app.UseCors("Frontend");

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
