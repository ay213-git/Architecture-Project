using Microsoft.OpenApi.Models;
using NotificationService.Services;
using SharedKernel.Authentication;
using SharedKernel.Observability;

var builder = WebApplication.CreateBuilder(args);
builder.AddSharedObservability("NotificationService");

builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Notification Service", Version = "v1" });
});

builder.Services.AddSharedAuthentication(builder.Configuration);
builder.Services.AddSharedAuthorization();

builder.Services.AddScoped<INotificationSender, NotificationSender>();
builder.Services.AddHostedService<PurchaseSagaNotificationConsumer>();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseCorrelationIdLogging();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapControllers();
app.Run();
