using MealScheme.Api;
using MealScheme.Api.Endpoints;
using MealScheme.Api.Http;
using MealScheme.Api.Logging;
using MealScheme.Application;
using MealScheme.Infrastructure;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddPresentation(builder.Configuration)
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseSerilogRequestLogging(RequestLogging.Configure);
app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseCors();

// Map endpoints only in there, never here: a unit test pins that list (SEC-1).
app.MapEndpoints();

app.Run();
