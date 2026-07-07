FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# copy shared kernel and service project to preserve solution layout
COPY SharedKernel/ SharedKernel/
COPY services/IdentityService/ services/IdentityService/

WORKDIR /src/services/IdentityService
RUN dotnet restore IdentityService.csproj
RUN dotnet publish IdentityService.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "IdentityService.dll"]
