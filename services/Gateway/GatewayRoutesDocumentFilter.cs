using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

public class GatewayRoutesDocumentFilter : IDocumentFilter
{
    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        // ProductCatalogService - Catalog
        AddProxyPath(swaggerDoc, "/api/catalog/categories", OperationType.Get, "List categories.", "Proxy to ProductCatalogService categories endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/catalog", OperationType.Get, "List catalog items.", "Proxy to ProductCatalogService catalog list endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/catalog", OperationType.Post, "Create a catalog item.", "Proxy to ProductCatalogService item creation endpoint. Requires authentication.", requestBodyDescription: "Catalog item payload.");
        AddProxyPath(swaggerDoc, "/api/catalog/{id}", OperationType.Get, "Get a catalog item by ID.", "Proxy to ProductCatalogService item retrieval endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/catalog/{id}", OperationType.Put, "Update a catalog item by ID.", "Proxy to ProductCatalogService item update endpoint. Requires authentication.", requestBodyDescription: "Catalog item payload.");
        AddProxyPath(swaggerDoc, "/api/catalog/{id}", OperationType.Delete, "Delete a catalog item by ID.", "Proxy to ProductCatalogService item delete endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/catalog/filter/category", OperationType.Get, "Filter catalog items by category.", "Proxy to ProductCatalogService category filtering endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/catalog/filter/name", OperationType.Get, "Filter catalog items by name.", "Proxy to ProductCatalogService name filtering endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/catalog/filter/donor", OperationType.Get, "Filter catalog items by donor.", "Proxy to ProductCatalogService donor filtering endpoint. Requires authentication.");

        // IdentityService - Auth
        AddProxyPath(swaggerDoc, "/api/auth/login", OperationType.Post, "Log in a user.", "Proxy to IdentityService login endpoint. Does not require authentication.", requestBodyDescription: "Login credentials.");
        AddProxyPath(swaggerDoc, "/api/auth/register", OperationType.Post, "Register a new user.", "Proxy to IdentityService register endpoint. Does not require authentication.", requestBodyDescription: "Registration details.");

        // DonorService - Donors
        AddProxyPath(swaggerDoc, "/api/donors", OperationType.Get, "List donors.", "Proxy to DonorService donor list endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/donors/{id}", OperationType.Get, "Get a donor by ID.", "Proxy to DonorService donor retrieval endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/donors", OperationType.Post, "Create a donor.", "Proxy to DonorService donor creation endpoint. Requires authentication.", requestBodyDescription: "Donor payload.");
        AddProxyPath(swaggerDoc, "/api/donors/{id}", OperationType.Put, "Update a donor by ID.", "Proxy to DonorService donor update endpoint. Requires authentication.", requestBodyDescription: "Donor payload.");
        AddProxyPath(swaggerDoc, "/api/donors/{id}", OperationType.Delete, "Delete a donor by ID.", "Proxy to DonorService donor delete endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/donors/filter/name", OperationType.Get, "Filter donors by name.", "Proxy to DonorService name filtering endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/donors/filter/email", OperationType.Get, "Filter donors by email.", "Proxy to DonorService email filtering endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/donors/filter/gift", OperationType.Get, "Filter donors by gift.", "Proxy to DonorService gift filtering endpoint. Requires authentication.");

        // OrderService - Orders
        AddProxyPath(swaggerDoc, "/api/orders", OperationType.Get, "List orders.", "Proxy to OrderService order list endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/orders/{id}", OperationType.Get, "Get order by ID.", "Proxy to OrderService order retrieval endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/orders", OperationType.Post, "Create an order.", "Proxy to OrderService order creation endpoint. Requires authentication.", requestBodyDescription: "Order payload.");
        AddProxyPath(swaggerDoc, "/api/orders/{id}/confirm", OperationType.Put, "Confirm an order.", "Proxy to OrderService order confirmation endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/orders/{id}/cancel", OperationType.Put, "Cancel an order.", "Proxy to OrderService order cancellation endpoint. Requires authentication.");

        // RaffleService - Purchases and raffles
        AddProxyPath(swaggerDoc, "/api/raffles", OperationType.Post, "Create a raffle purchase.", "Proxy to RaffleService purchase creation endpoint. Requires authentication.", requestBodyDescription: "Purchase payload.");
        AddProxyPath(swaggerDoc, "/api/raffles/{id}", OperationType.Get, "Get raffle purchase details.", "Proxy to RaffleService purchase retrieval endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/raffles/{id}", OperationType.Put, "Update a raffle purchase.", "Proxy to RaffleService purchase update endpoint. Requires authentication.", requestBodyDescription: "Purchase payload.");
        AddProxyPath(swaggerDoc, "/api/raffles/{id}", OperationType.Delete, "Delete a raffle purchase.", "Proxy to RaffleService purchase delete endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/raffles/my/drafts", OperationType.Get, "Get user draft purchases.", "Proxy to RaffleService draft purchase endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/raffles/my/confirmed", OperationType.Get, "Get user confirmed purchases.", "Proxy to RaffleService confirmed purchases endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/raffles/admin/confirmed", OperationType.Get, "Get all confirmed purchases.", "Proxy to RaffleService all confirmed purchases endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/raffles/{id}/confirm", OperationType.Post, "Confirm a raffle purchase.", "Proxy to RaffleService purchase confirmation endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/raffles/draw/{giftId}", OperationType.Post, "Draw a raffle winner.", "Proxy to RaffleService raffle draw endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/raffles/gift-winners-report", OperationType.Get, "Get gift winners report.", "Proxy to RaffleService winners report endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/raffles/admin/revenue-report", OperationType.Get, "Get revenue report.", "Proxy to RaffleService revenue report endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/raffles/grouped-by-gift", OperationType.Get, "Get purchases grouped by gift.", "Proxy to RaffleService grouped purchases endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/raffles/most-expensive-gifts", OperationType.Get, "Get most expensive gifts with purchases.", "Proxy to RaffleService most expensive gifts endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/raffles/most-purchased", OperationType.Get, "Get most purchased gifts.", "Proxy to RaffleService most purchased gifts endpoint. Requires authentication.");

        // InventoryService - Stock
        AddProxyPath(swaggerDoc, "/api/inventory/{productId}", OperationType.Get, "Get product inventory.", "Proxy to InventoryService stock retrieval endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/inventory/{productId}/reserve", OperationType.Post, "Reserve inventory.", "Proxy to InventoryService reservation endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/inventory/{productId}/stock", OperationType.Post, "Update product stock.", "Proxy to InventoryService stock update endpoint. Requires authentication.");

        // NotificationService - Notifications
        AddProxyPath(swaggerDoc, "/api/notifications/email", OperationType.Post, "Send an email notification.", "Proxy to NotificationService email endpoint. Requires authentication.", requestBodyDescription: "Email payload.");

        // BFF - Account aggregation
        AddProxyPath(swaggerDoc, "/api/account/profile", OperationType.Get, "Get account profile.", "Proxy to BFF account profile endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/account/history", OperationType.Get, "Get purchase history.", "Proxy to BFF purchase history endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/account/raffle-summary", OperationType.Get, "Get raffle summary.", "Proxy to BFF raffle summary endpoint. Requires authentication.");
        AddProxyPath(swaggerDoc, "/api/account/catalog/{id}", OperationType.Get, "Get aggregated catalog item details.", "Proxy to BFF catalog/item aggregation endpoint. Requires authentication.");
    }

    private static void AddProxyPath(OpenApiDocument swaggerDoc, string path, OperationType operationType, string summary, string description, string? requestBodyDescription = null)
    {
        var pathItem = swaggerDoc.Paths.ContainsKey(path) ? swaggerDoc.Paths[path] : new OpenApiPathItem();
        if (pathItem.Operations.ContainsKey(operationType))
        {
            return;
        }

        var operation = new OpenApiOperation
        {
            Summary = summary,
            Description = description,
            Responses =
            {
                ["200"] = new OpenApiResponse { Description = "Successful proxy response." },
                ["201"] = new OpenApiResponse { Description = "Created successfully." },
                ["204"] = new OpenApiResponse { Description = "No content." },
                ["400"] = new OpenApiResponse { Description = "Bad request." },
                ["401"] = new OpenApiResponse { Description = "Unauthorized." },
                ["404"] = new OpenApiResponse { Description = "Not found downstream." },
                ["502"] = new OpenApiResponse { Description = "Bad gateway from downstream service." }
            }
        };

        var parameterName = GetPathParameterName(path);
        if (!string.IsNullOrEmpty(parameterName))
        {
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = parameterName,
                In = ParameterLocation.Path,
                Required = true,
                Description = "Resource identifier.",
                Schema = new OpenApiSchema { Type = "string", Example = new OpenApiString("1") }
            });
        }

        if (!string.IsNullOrEmpty(requestBodyDescription))
        {
            operation.RequestBody = new OpenApiRequestBody
            {
                Description = requestBodyDescription,
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    ["application/json"] = new OpenApiMediaType
                    {
                        Schema = new OpenApiSchema { Type = "object" }
                    }
                }
            };
        }

        pathItem.AddOperation(operationType, operation);
        swaggerDoc.Paths[path] = pathItem;
    }

    private static string GetPathParameterName(string path)
    {
        var start = path.IndexOf('{');
        var end = path.IndexOf('}');
        if (start >= 0 && end > start)
        {
            return path.Substring(start + 1, end - start - 1);
        }

        return string.Empty;
    }
}
