FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["SharedKernel/", "SharedKernel/"]
COPY ["services/InventoryService/InventoryService.csproj", "services/InventoryService/"]
WORKDIR /src/services/InventoryService
RUN dotnet restore "InventoryService.csproj"
COPY ["services/InventoryService/.", "."]
RUN rm -rf /src/services/InventoryService/obj /src/services/InventoryService/bin && dotnet publish "InventoryService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "InventoryService.dll"]
