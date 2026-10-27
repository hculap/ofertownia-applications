FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the package layer is cached until a project file changes.
COPY global.json nuget.config Directory.Build.props Directory.Packages.props ./
COPY src/Ofertownia.Applications.Api/Ofertownia.Applications.Api.csproj src/Ofertownia.Applications.Api/
COPY src/Ofertownia.Applications/Ofertownia.Applications.csproj src/Ofertownia.Applications/
COPY src/Ofertownia.Applications.Database/Ofertownia.Applications.Database.csproj src/Ofertownia.Applications.Database/
COPY src/Ofertownia.Applications.Contracts/Ofertownia.Applications.Contracts.csproj src/Ofertownia.Applications.Contracts/
RUN dotnet restore src/Ofertownia.Applications.Api/Ofertownia.Applications.Api.csproj

COPY src/ src/
RUN dotnet publish src/Ofertownia.Applications.Api/Ofertownia.Applications.Api.csproj \
    --configuration Release --no-restore --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=true
WORKDIR /app

COPY --from=build /app/publish ./
COPY seed/ ./seed/

USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Ofertownia.Applications.Api.dll"]
