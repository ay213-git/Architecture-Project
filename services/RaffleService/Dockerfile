FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# copy shared kernel and service project to preserve solution layout
COPY SharedKernel/ SharedKernel/
COPY services/RaffleService/ services/RaffleService/

WORKDIR /src/services/RaffleService
RUN dotnet restore RaffleService.csproj
RUN dotnet publish RaffleService.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "RaffleService.dll"]
