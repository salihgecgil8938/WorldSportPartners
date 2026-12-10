# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY global.json ./
COPY WorldSportPartners.sln ./
COPY src/WorldSportPartners.Domain/WorldSportPartners.Domain.csproj src/WorldSportPartners.Domain/
COPY src/WorldSportPartners.Application/WorldSportPartners.Application.csproj src/WorldSportPartners.Application/
COPY src/WorldSportPartners.Infrastructure/WorldSportPartners.Infrastructure.csproj src/WorldSportPartners.Infrastructure/
COPY services/api/WorldSportPartners.Api.csproj services/api/
RUN dotnet restore services/api/WorldSportPartners.Api.csproj
COPY src/ src/
COPY services/api/ services/api/
RUN dotnet publish services/api/WorldSportPartners.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "WorldSportPartners.Api.dll"]
