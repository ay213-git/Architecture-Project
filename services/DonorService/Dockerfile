FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["services/DonorService/DonorService.csproj", "services/DonorService/"]
WORKDIR /src/services/DonorService
RUN dotnet restore "DonorService.csproj"
COPY ["services/DonorService/.", "."]
RUN rm -rf /src/services/DonorService/obj /src/services/DonorService/bin && dotnet publish "DonorService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "DonorService.dll"]