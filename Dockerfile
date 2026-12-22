FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/FIAP.Hackaton.ONG.BFF.Domain/FIAP.Hackaton.ONG.BFF.Domain.csproj src/FIAP.Hackaton.ONG.BFF.Domain/
COPY src/FIAP.Hackaton.ONG.BFF.Application/FIAP.Hackaton.ONG.BFF.Application.csproj src/FIAP.Hackaton.ONG.BFF.Application/
COPY src/FIAP.Hackaton.ONG.BFF.Infrastructure/FIAP.Hackaton.ONG.BFF.Infrastructure.csproj src/FIAP.Hackaton.ONG.BFF.Infrastructure/
COPY src/FIAP.Hackaton.ONG.BFF.Api/FIAP.Hackaton.ONG.BFF.Api.csproj src/FIAP.Hackaton.ONG.BFF.Api/
RUN dotnet restore src/FIAP.Hackaton.ONG.BFF.Api/FIAP.Hackaton.ONG.BFF.Api.csproj

COPY src/ src/
RUN dotnet publish src/FIAP.Hackaton.ONG.BFF.Api/FIAP.Hackaton.ONG.BFF.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
USER app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_gcServer=0
ENTRYPOINT ["dotnet", "FIAP.Hackaton.ONG.BFF.Api.dll"]
