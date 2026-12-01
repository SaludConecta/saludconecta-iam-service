# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY Directory.Build.props Directory.Packages.props ./
COPY src/SaludConecta.Iam.Domain/SaludConecta.Iam.Domain.csproj src/SaludConecta.Iam.Domain/
COPY src/SaludConecta.Iam.Application/SaludConecta.Iam.Application.csproj src/SaludConecta.Iam.Application/
COPY src/SaludConecta.Iam.Infrastructure/SaludConecta.Iam.Infrastructure.csproj src/SaludConecta.Iam.Infrastructure/
COPY src/SaludConecta.Iam.Interfaces/SaludConecta.Iam.Interfaces.csproj src/SaludConecta.Iam.Interfaces/
RUN dotnet restore src/SaludConecta.Iam.Interfaces/SaludConecta.Iam.Interfaces.csproj

COPY src/ src/
RUN dotnet publish src/SaludConecta.Iam.Interfaces/SaludConecta.Iam.Interfaces.csproj \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
RUN mkdir -p /app/keys && chown -R $APP_UID /app/keys
USER $APP_UID
ENTRYPOINT ["dotnet", "SaludConecta.Iam.Interfaces.dll"]
