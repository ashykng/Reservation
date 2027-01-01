FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props Directory.Packages.net10.0.props global.json backend.slnx ./
COPY src ./src
COPY docs ./docs

RUN dotnet restore backend.slnx
RUN dotnet publish src/Web/Web.csproj -c Release -o /out/web --no-restore
RUN dotnet publish src/Gateway/Gateway.csproj -c Release -o /out/gateway --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS web
WORKDIR /app
COPY --from=build /out/web .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "backend.Web.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS gateway
WORKDIR /app
COPY --from=build /out/gateway .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "backend.Gateway.dll"]
