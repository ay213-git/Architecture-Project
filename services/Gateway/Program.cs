using Microsoft.OpenApi.Models;
using SharedKernel.Observability;
using Swashbuckle.AspNetCore.SwaggerGen;
using Yarp.ReverseProxy.Configuration;

var builder = WebApplication.CreateBuilder(args);
builder.AddSharedObservability("Gateway");

// Bind Gateway to all interfaces on port 80 so Docker port-mapping works
builder.WebHost.UseUrls("http://+:80");

builder.Services.AddReverseProxy()
    .LoadFromMemory(new[] {
        new RouteConfig
        {
            RouteId = "auth_route",
            ClusterId = "identity_cluster",
            Match = new RouteMatch { Path = "/api/auth/{**catch-all}" }
        },
        new RouteConfig
        {
            RouteId = "users_route",
            ClusterId = "userauth_cluster",
            Match = new RouteMatch { Path = "/api/users/{**catch-all}" }
        },
        new RouteConfig
        {
            RouteId = "donors_route",
            ClusterId = "donor_cluster",
            Match = new RouteMatch { Path = "/api/donors/{**catch-all}" }
        },
        new RouteConfig
        {
            RouteId = "catalog_route",
            ClusterId = "product_cluster",
            Match = new RouteMatch { Path = "/api/catalog/{**catch-all}" }
        },
        new RouteConfig
        {
            RouteId = "instance_route",
            ClusterId = "product_cluster",
            Match = new RouteMatch { Path = "/api/instance/{**catch-all}" }
        },
        new RouteConfig
        {
            RouteId = "orders_route",
            ClusterId = "order_cluster",
            Match = new RouteMatch { Path = "/api/orders/{**catch-all}" }
        },
        new RouteConfig
        {
            RouteId = "orders_root_route",
            ClusterId = "order_cluster",
            Match = new RouteMatch { Path = "/api/orders" }
        },
        new RouteConfig
        {
            RouteId = "raffles_route",
            ClusterId = "raffle_cluster",
            Match = new RouteMatch { Path = "/api/raffles/{**catch-all}" }
        },
        new RouteConfig
        {
            RouteId = "inventory_route",
            ClusterId = "inventory_cluster",
            Match = new RouteMatch { Path = "/api/inventory/{**catch-all}" }
        },
        new RouteConfig
        {
            RouteId = "notifications_route",
            ClusterId = "notification_cluster",
            Match = new RouteMatch { Path = "/api/notifications/{**catch-all}" }
        },
        new RouteConfig
        {
            RouteId = "account_route",
            ClusterId = "bff_cluster",
            Match = new RouteMatch { Path = "/api/account/{**catch-all}" }
        }
    }, new[] {
        new ClusterConfig { ClusterId = "identity_cluster", Destinations = new Dictionary<string, DestinationConfig> { { "identity1", new DestinationConfig { Address = "http://identity-service:80/" } } } },
        new ClusterConfig { ClusterId = "donor_cluster", Destinations = new Dictionary<string, DestinationConfig> { { "donor1", new DestinationConfig { Address = "http://donor-service:80/" } } } },
        new ClusterConfig { ClusterId = "product_cluster", Destinations = new Dictionary<string, DestinationConfig> { { "product1", new DestinationConfig { Address = "http://product-catalog-proxy:80/" } } } },
        new ClusterConfig { ClusterId = "raffle_cluster", Destinations = new Dictionary<string, DestinationConfig> { { "raffle1", new DestinationConfig { Address = "http://raffle-service:80/" } } } },
        new ClusterConfig { ClusterId = "inventory_cluster", Destinations = new Dictionary<string, DestinationConfig> { { "inventory1", new DestinationConfig { Address = "http://inventory-service:80/" } } } },
        new ClusterConfig { ClusterId = "notification_cluster", Destinations = new Dictionary<string, DestinationConfig> { { "notification1", new DestinationConfig { Address = "http://notification-service:80/" } } } },
        new ClusterConfig { ClusterId = "order_cluster", Destinations = new Dictionary<string, DestinationConfig> { { "order1", new DestinationConfig { Address = "http://order-service:80/" } } } },
        new ClusterConfig { ClusterId = "userauth_cluster", Destinations = new Dictionary<string, DestinationConfig> { { "userauth1", new DestinationConfig { Address = "http://userauth-service:80/" } } } },
        new ClusterConfig { ClusterId = "bff_cluster", Destinations = new Dictionary<string, DestinationConfig> { { "bff1", new DestinationConfig { Address = "http://bff:80/" } } } }
    });

builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "API Gateway", Version = "v1" });
    // Add JWT Bearer security definition so Swagger UI can Authorize requests
    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter 'Bearer <token>'"
    };
    c.AddSecurityDefinition("bearerAuth", securityScheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { securityScheme, new string[] { } }
    });

    c.DocumentFilter<GatewayRoutesDocumentFilter>();
});

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "API Gateway v1"));
}

app.MapControllers();
app.UseCorrelationIdLogging();
app.MapHealthChecks("/health");
app.MapReverseProxy();
app.Run();
