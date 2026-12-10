# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY global.json ./
COPY WorldSportPartners.sln ./
COPY services/identity/WorldSportPartners.Identity.csproj services/identity/
RUN dotnet restore services/identity/WorldSportPartners.Identity.csproj
COPY services/identity/ services/identity/
RUN dotnet publish services/identity/WorldSportPartners.Identity.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "WorldSportPartners.Identity.dll"]
