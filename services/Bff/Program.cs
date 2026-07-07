using Microsoft.OpenApi.Models;
using SharedKernel.Observability;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

var builder = WebApplication.CreateBuilder(args);
builder.AddSharedObservability("Bff");
builder.Services.AddControllers().AddNewtonsoftJson();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c => c.SwaggerDoc("v1", new OpenApiInfo { Title = "BFF", Version = "v1" }));
builder.Services.AddHttpClient("gateway", client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCorrelationIdLogging();

var handleOrderDetails = async (string id, IHttpClientFactory http) =>
{
    var client = http.CreateClient("gateway");

    HttpResponseMessage orderResponse;
    try
    {
        orderResponse = await client.GetAsync($"http://gateway/api/orders/{id}");
    }
    catch (TaskCanceledException)
    {
        return Results.StatusCode(StatusCodes.Status504GatewayTimeout);
    }

    if (!orderResponse.IsSuccessStatusCode)
        return Results.StatusCode((int)orderResponse.StatusCode);

    var order = await orderResponse.Content.ReadFromJsonAsync<JsonNode>();
    var productId = order?["productId"]?.GetValue<string>();
    if (string.IsNullOrEmpty(productId))
    {
        return Results.BadRequest(new { Message = "Order does not contain a productId." });
    }

    var productTask = client.GetAsync($"http://gateway/api/catalog/{productId}");
    var inventoryTask = client.GetAsync($"http://gateway/api/inventory/{productId}");

    HttpResponseMessage productResponse;
    HttpResponseMessage inventoryResponse;
    try
    {
        await Task.WhenAll(productTask, inventoryTask);
        productResponse = productTask.Result;
        inventoryResponse = inventoryTask.Result;
    }
    catch (TaskCanceledException)
    {
        return Results.StatusCode(StatusCodes.Status504GatewayTimeout);
    }

    if (!productResponse.IsSuccessStatusCode)
        return Results.StatusCode((int)productResponse.StatusCode);

    if (!inventoryResponse.IsSuccessStatusCode)
        return Results.StatusCode((int)inventoryResponse.StatusCode);

    var product = await productResponse.Content.ReadFromJsonAsync<JsonNode>();
    var inventory = await inventoryResponse.Content.ReadFromJsonAsync<JsonNode>();

    // Return a client-optimized shape rather than raw service payloads.
    return Results.Ok(new
    {
        orderId = order?["id"]?.GetValue<string>() ?? id,
        status = order?["status"]?.GetValue<string>(),
        quantity = order?["quantity"]?.GetValue<int?>(),
        product = new
        {
            id = product?["id"]?.GetValue<string>() ?? productId,
            name = product?["name"]?.GetValue<string>(),
            category = product?["category"]?.GetValue<string>(),
            donor = product?["donor"]?.GetValue<string>()
        },
        inventory = new
        {
            productId = inventory?["productId"]?.GetValue<string>() ?? productId,
            stock = inventory?["stock"]?.GetValue<int?>()
        }
    });
};

app.MapGet("/api/account/order-details/{id}", handleOrderDetails);
app.MapGet("/bff/פרטי הזמנה/{id}", handleOrderDetails);
app.MapHealthChecks("/health");

app.MapControllers();
app.Run();
