# Contexto de build: raiz do repositório.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

COPY backend/global.json backend/Directory.Build.props ./
COPY backend/src/Pedidos.Domain/Pedidos.Domain.csproj src/Pedidos.Domain/
COPY backend/src/Pedidos.Application/Pedidos.Application.csproj src/Pedidos.Application/
COPY backend/src/Pedidos.Infrastructure/Pedidos.Infrastructure.csproj src/Pedidos.Infrastructure/
COPY backend/src/Pedidos.Api/Pedidos.Api.csproj src/Pedidos.Api/
RUN dotnet restore src/Pedidos.Api/Pedidos.Api.csproj

COPY .editorconfig ./
COPY backend/src/ src/
RUN dotnet publish src/Pedidos.Api/Pedidos.Api.csproj -c Release -o /app --no-restore -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app ./

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID

HEALTHCHECK --interval=10s --timeout=5s --start-period=20s --retries=5 \
    CMD ["dotnet", "Pedidos.Api.dll", "--healthcheck"]

ENTRYPOINT ["dotnet", "Pedidos.Api.dll"]
