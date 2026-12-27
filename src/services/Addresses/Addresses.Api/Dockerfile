# El contexto de compilación es la raíz del repositorio.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source
COPY . .
RUN dotnet publish src/services/Addresses/Addresses.Api/Addresses.Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
ENV ASPNETCORE_ENVIRONMENT=Development
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Addresses.Api.dll"]
