FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy the solution/SharedKernel then the service to preserve project structure
COPY SharedKernel/ SharedKernel/
COPY services/UserAuthService/ services/UserAuthService/

WORKDIR /src/services/UserAuthService
RUN dotnet restore UserAuthService.csproj
RUN dotnet publish UserAuthService.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 80
ENV ASPNETCORE_URLS=http://+:80
ENTRYPOINT ["dotnet", "UserAuthService.dll"]
