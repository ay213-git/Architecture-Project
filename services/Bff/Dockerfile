FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["services/Bff/Bff.csproj", "services/Bff/"]
WORKDIR /src/services/Bff
RUN dotnet restore "Bff.csproj"
COPY ["services/Bff/.", "."]
RUN rm -rf /src/services/Bff/obj /src/services/Bff/bin && dotnet publish "Bff.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Bff.dll"]