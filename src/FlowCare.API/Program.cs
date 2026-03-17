using DotNetEnv;
using FlowCare.API.Middleware;
using FlowCare.Application;
using FlowCare.Infrastructure;
using FlowCare.Infrastructure.Persistence;
using FlowCare.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Serilog;

Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
builder.Host.UseSerilog(
    (context, configuration) =>
        configuration.ReadFrom.Configuration(context.Configuration).WriteTo.Console()
);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// CORS — allow any origin for development and evaluation
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

var app = builder.Build();

// Run migrations and seed data
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    await dbContext.Database.MigrateAsync();
    await SeedDataImporter.SeedAsync(dbContext, logger);
}

// Configure the HTTP request pipeline
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseCors();

app.UseMiddleware<BasicAuthMiddleware>();

app.UseHttpsRedirection();

app.MapOpenApi().AllowAnonymous();
app.MapScalarApiReference().AllowAnonymous();

app.MapControllers();

app.MapGet(
    "/health",
    () => Results.Ok(new { status = "healthy", timestamp = DateTimeOffset.UtcNow })
);

app.Run();
