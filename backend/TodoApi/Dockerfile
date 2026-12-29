# Stage 1: Build & publish
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["TodoApi.csproj", "./"]
RUN dotnet restore "TodoApi.csproj" --use-current-runtime -p:PublishReadyToRun=true

COPY . .
# ReadyToRun precompiles the app so a cold start on a tiny CPU spends far less time in the JIT
RUN dotnet publish "TodoApi.csproj" -c Release -o /app/publish --use-current-runtime --self-contained false --no-restore \
    -p:PublishReadyToRun=true -p:UseAppHost=false

# Stage 2: Runtime (non-root user)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080
ENV PORT=8080

COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080

ENTRYPOINT ["dotnet", "TodoApi.dll"]
