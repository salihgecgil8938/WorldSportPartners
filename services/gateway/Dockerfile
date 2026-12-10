# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY global.json ./
COPY WorldSportPartners.sln ./
COPY services/gateway/WorldSportPartners.Gateway.csproj services/gateway/
RUN dotnet restore services/gateway/WorldSportPartners.Gateway.csproj
COPY services/gateway/ services/gateway/
RUN dotnet publish services/gateway/WorldSportPartners.Gateway.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "WorldSportPartners.Gateway.dll"]
