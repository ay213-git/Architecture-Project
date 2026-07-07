using System.Net.Http.Json;
using System.Text.Json;
using Xunit.Abstractions;

namespace Microservices.IntegrationTests;

public class MicroservicesSynchronizationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ITestOutputHelper _output;

    public MicroservicesSynchronizationTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task ProductOrderFlow_ShouldReduceStockAcrossServices()
    {
        var gatewayBaseUrl = Environment.GetEnvironmentVariable("MICROSERVICES_GATEWAY_URL")
            ?? "http://localhost:5000";
        const int initialStock = 10;
        const int orderQuantity = 3;
        const int expectedRemainingStock = initialStock - orderQuantity;
        var generatedProductId = Guid.NewGuid().ToString("N")[..24];

        using var httpClient = new HttpClient
        {
            BaseAddress = new Uri(gatewayBaseUrl),
            Timeout = TimeSpan.FromSeconds(30)
        };

        // STEP 1: Create a new product in Inventory Service with initial stock.
        _output.WriteLine($"STEP 1/6 - Creating product stock in Inventory Service for productId {generatedProductId} with stock {initialStock}...");
        var setStockResponse = await httpClient.PostAsJsonAsync($"/api/inventory/{generatedProductId}/stock", initialStock);
        _output.WriteLine($"Set stock status: {(int)setStockResponse.StatusCode} {setStockResponse.StatusCode}");
        setStockResponse.EnsureSuccessStatusCode();

        // STEP 2: Extract unique Id from JSON response.
        var initialStockResponse = await httpClient.GetAsync($"/api/inventory/{generatedProductId}");
        var initialStockBody = await initialStockResponse.Content.ReadAsStringAsync();
        _output.WriteLine($"Initial get stock status: {(int)initialStockResponse.StatusCode} {initialStockResponse.StatusCode}");
        _output.WriteLine($"Initial get stock response: {initialStockBody}");
        initialStockResponse.EnsureSuccessStatusCode();

        var createdProduct = JsonSerializer.Deserialize<InventoryStockResponse>(initialStockBody, JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize initial inventory response.");

        Assert.False(string.IsNullOrWhiteSpace(createdProduct.ProductId));
        Assert.Equal(initialStock, createdProduct.Stock);
        _output.WriteLine($"STEP 2/6 - Extracted Product Id: {createdProduct.ProductId}");

        // STEP 3: Place an order for that product.
        var placeOrderRequest = new
        {
            UserId = 1001,
            ProductId = createdProduct.ProductId,
            Quantity = orderQuantity,
            TotalPrice = 75.0m
        };

        _output.WriteLine($"STEP 3/6 - Placing order for product {createdProduct.ProductId}, quantity {orderQuantity}...");
        _output.WriteLine("If the order service is still warming up, this step retries automatically.");
        var createOrderResponse = await PostOrderWithRetryAsync(httpClient, placeOrderRequest, _output);
        var createOrderBody = await createOrderResponse.Content.ReadAsStringAsync();

        _output.WriteLine($"Create order status: {(int)createOrderResponse.StatusCode} {createOrderResponse.StatusCode}");
        _output.WriteLine($"Create order response: {createOrderBody}");

        createOrderResponse.EnsureSuccessStatusCode();

        // STEP 4: Wait for asynchronous messaging/DB synchronization.
        _output.WriteLine("STEP 4/6 - Waiting 2 seconds for asynchronous synchronization...");
        await Task.Delay(TimeSpan.FromSeconds(2));

        // STEP 5: Verify stock decreased exactly by ordered quantity.
        _output.WriteLine($"STEP 5/6 - Verifying inventory stock for product {createdProduct.ProductId}...");
        var (stockResponse, stockResponseBody) = await GetStockWithRetryAsync(httpClient, createdProduct.ProductId, expectedRemainingStock, _output);

        _output.WriteLine($"Get stock status: {(int)stockResponse.StatusCode} {stockResponse.StatusCode}");
        _output.WriteLine($"Get stock response: {stockResponseBody}");

        stockResponse.EnsureSuccessStatusCode();

        var stockPayload = JsonSerializer.Deserialize<InventoryStockResponse>(stockResponseBody, JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize inventory stock response.");

        Assert.Equal(createdProduct.ProductId, stockPayload.ProductId);
        Assert.Equal(expectedRemainingStock, stockPayload.Stock);

        // STEP 6: Final proof output.
        _output.WriteLine("STEP 6/6 - Synchronization proof:");
        _output.WriteLine($"Initial stock: {initialStock}");
        _output.WriteLine($"Ordered quantity: {orderQuantity}");
        _output.WriteLine($"Expected stock: {expectedRemainingStock}");
        _output.WriteLine($"Actual stock: {stockPayload.Stock}");
        _output.WriteLine("RESULT: PASS - Microservices are synchronized correctly for this scenario.");
    }

    private static async Task<HttpResponseMessage> PostOrderWithRetryAsync(HttpClient httpClient, object orderPayload, ITestOutputHelper output)
    {
        const int maxAttempts = 6;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            var response = await httpClient.PostAsJsonAsync("/api/orders", orderPayload);

            if (response.IsSuccessStatusCode)
            {
                output.WriteLine($"Order accepted on attempt {attempt}/{maxAttempts}.");
                return response;
            }

            var body = await response.Content.ReadAsStringAsync();
            output.WriteLine($"Order attempt {attempt}/{maxAttempts} failed with {(int)response.StatusCode} {response.StatusCode}. Response: {body}");

            if (attempt == maxAttempts)
            {
                return response;
            }

            response.Dispose();
            await Task.Delay(TimeSpan.FromSeconds(2));
        }

        throw new InvalidOperationException("Unexpected retry loop termination while posting order.");
    }

    private static async Task<(HttpResponseMessage Response, string Body)> GetStockWithRetryAsync(HttpClient httpClient, string productId, int expectedRemainingStock, ITestOutputHelper output)
    {
        const int maxAttempts = 8;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            var response = await httpClient.GetAsync($"/api/inventory/{productId}");
            var body = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var parsed = JsonSerializer.Deserialize<InventoryStockResponse>(body, JsonOptions);
                if (parsed is not null && parsed.Stock == expectedRemainingStock)
                {
                    output.WriteLine($"Inventory reached expected stock on attempt {attempt}/{maxAttempts}.");
                    return (response, body);
                }

                output.WriteLine($"Inventory attempt {attempt}/{maxAttempts} returned stock {parsed?.Stock}, expected {expectedRemainingStock}. Retrying...");
            }
            else
            {
                output.WriteLine($"Inventory attempt {attempt}/{maxAttempts} failed with {(int)response.StatusCode} {response.StatusCode}. Response: {body}");
            }

            if (attempt == maxAttempts)
            {
                return (response, body);
            }

            response.Dispose();
            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        throw new InvalidOperationException("Unexpected retry loop termination while querying inventory.");
    }

    private sealed class InventoryStockResponse
    {
        public string ProductId { get; set; } = string.Empty;
        public int Stock { get; set; }
    }
}
