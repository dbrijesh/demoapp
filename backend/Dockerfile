FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY SmartProjectHub.sln .
COPY SmartProjectHub.API/SmartProjectHub.API.csproj SmartProjectHub.API/
COPY SmartProjectHub.Core/SmartProjectHub.Core.csproj SmartProjectHub.Core/
COPY SmartProjectHub.Infrastructure/SmartProjectHub.Infrastructure.csproj SmartProjectHub.Infrastructure/
RUN dotnet restore
COPY . .
RUN dotnet publish SmartProjectHub.API/SmartProjectHub.API.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 80
ENTRYPOINT ["dotnet", "SmartProjectHub.API.dll"]
