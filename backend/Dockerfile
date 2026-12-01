# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Courseway.Api/Courseway.Api.csproj Courseway.Api/
RUN dotnet restore Courseway.Api/Courseway.Api.csproj
COPY Courseway.Api/ Courseway.Api/
RUN dotnet publish Courseway.Api/Courseway.Api.csproj -c Release -o /out --no-restore

# ---- run ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
# curl is used by Docker Compose to query the API readiness endpoint.
RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
# Keep the port the compose files, nginx and the health checks already use.
ENV ASPNETCORE_URLS=http://+:8000
USER $APP_UID
EXPOSE 8000
ENTRYPOINT ["dotnet", "Courseway.Api.dll"]
