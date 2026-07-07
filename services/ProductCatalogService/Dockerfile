FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# copy shared kernel and service project to preserve solution layout
COPY SharedKernel/ SharedKernel/
COPY services/ProductCatalogService/ services/ProductCatalogService/

WORKDIR /src/services/ProductCatalogService
RUN dotnet restore ProductCatalogService.csproj
COPY ["services/ProductCatalogService/.", "."]
RUN rm -rf /src/services/ProductCatalogService/obj /src/services/ProductCatalogService/bin && dotnet publish ProductCatalogService.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ProductCatalogService.dll"]
