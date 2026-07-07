FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["SharedKernel/", "SharedKernel/"]
COPY ["services/OrderService/OrderService.csproj", "services/OrderService/"]
WORKDIR /src/services/OrderService
RUN dotnet restore "OrderService.csproj"
COPY ["services/OrderService/.", "."]
RUN rm -rf /src/services/OrderService/obj /src/services/OrderService/bin && dotnet publish "OrderService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "OrderService.dll"]
