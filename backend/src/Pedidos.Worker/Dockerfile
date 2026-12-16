# Contexto de build: raiz do repositório.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

COPY backend/global.json backend/Directory.Build.props ./
COPY backend/src/Pedidos.Domain/Pedidos.Domain.csproj src/Pedidos.Domain/
COPY backend/src/Pedidos.Application/Pedidos.Application.csproj src/Pedidos.Application/
COPY backend/src/Pedidos.Infrastructure/Pedidos.Infrastructure.csproj src/Pedidos.Infrastructure/
COPY backend/src/Pedidos.Worker/Pedidos.Worker.csproj src/Pedidos.Worker/
RUN dotnet restore src/Pedidos.Worker/Pedidos.Worker.csproj

COPY .editorconfig ./
COPY backend/src/ src/
RUN dotnet publish src/Pedidos.Worker/Pedidos.Worker.csproj -c Release -o /app --no-restore -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app ./

USER $APP_UID

HEALTHCHECK --interval=10s --timeout=5s --start-period=15s --retries=3 \
    CMD ["dotnet", "Pedidos.Worker.dll", "--healthcheck"]

ENTRYPOINT ["dotnet", "Pedidos.Worker.dll"]
