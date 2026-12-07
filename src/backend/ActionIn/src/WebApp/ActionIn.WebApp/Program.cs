using ActionIn.WebApp.Exceptions;
using ActionIn.WebApp.Extensions;
using ActionIn.WebApp.Settings;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpLogging;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddProblemDetails();

string? connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

builder.Services.AddDbInterceptor();

builder.Services.AddAuthenticationModule(connectionString, builder.Configuration);

string? mediatRLicenseKey = builder.Configuration.GetValue<string>("MediatR:LicenseKey");

builder.Services.Mediator(mediatRLicenseKey, AuthenticationModule.ApplicationAssembly);

builder.Services.AddExceptionHandler<CustomExceptionHandler>();

builder.Services.HealthChecks();

builder.Services.AddCorsPolicy(builder.Configuration);

builder.Services.AddJwt(builder.Configuration);

builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields = HttpLoggingFields.RequestMethod
                          | HttpLoggingFields.RequestPath
                          | HttpLoggingFields.ResponseStatusCode
                          | HttpLoggingFields.Duration;
    options.CombineLogs = true;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
app.UseHttpLogging();
app.UseExceptionHandler();

app.UseStatusCodePages();

app.UseHttpsRedirection();

app.UseCors(CorsSettings.PolicyName);

app.UseAuthentication();
app.UseAuthorization();

const string routePrefix = "/api/v1";

var apiGroup = app.MapGroup(routePrefix)
                  .RequireAuthorization();
apiGroup.MapControllers();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("sample")
}).WithHttpLogging(HttpLoggingFields.None).AllowAnonymous();

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
}).WithHttpLogging(HttpLoggingFields.None).AllowAnonymous();



app.Run();
