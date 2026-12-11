# El contexto de compilación es la raíz del repositorio.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source
COPY . .
RUN dotnet publish src/infrastructure/Gateway/Gateway.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
# La imagen base abre HTTP en el 8080; el Gateway solo escucha por HTTPS en el 8443.
ENV ASPNETCORE_HTTP_PORTS=
EXPOSE 8443
USER $APP_UID
ENTRYPOINT ["dotnet", "Gateway.dll"]
