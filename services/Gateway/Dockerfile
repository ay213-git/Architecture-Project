FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["services/Gateway/Gateway.csproj", "services/Gateway/"]
WORKDIR /src/services/Gateway
RUN dotnet restore "Gateway.csproj"
COPY ["services/Gateway/.", "."]
RUN rm -rf /src/services/Gateway/obj /src/services/Gateway/bin && dotnet publish "Gateway.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Gateway.dll"]
