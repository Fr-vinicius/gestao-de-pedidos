# Contexto de build: raiz do repositório.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

COPY global.json Directory.Build.props ./
COPY src/Pedidos.Domain/Pedidos.Domain.csproj src/Pedidos.Domain/
COPY src/Pedidos.Application/Pedidos.Application.csproj src/Pedidos.Application/
COPY src/Pedidos.Infrastructure/Pedidos.Infrastructure.csproj src/Pedidos.Infrastructure/
COPY src/Pedidos.Migrator/Pedidos.Migrator.csproj src/Pedidos.Migrator/
RUN dotnet restore src/Pedidos.Migrator/Pedidos.Migrator.csproj

COPY .editorconfig ./
COPY src/ src/
RUN dotnet publish src/Pedidos.Migrator/Pedidos.Migrator.csproj -c Release -o /app --no-restore -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app ./

USER $APP_UID

ENTRYPOINT ["dotnet", "Pedidos.Migrator.dll"]
