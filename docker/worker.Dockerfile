FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish StockFlow.Worker/StockFlow.Worker.csproj -c Release -o /app
FROM mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app
COPY --from=build /app .
# The worker writes report files; the directory must belong to the non-root app user.
RUN mkdir -p /app/reports && chown "$APP_UID" /app/reports
USER $APP_UID
ENTRYPOINT ["dotnet","StockFlow.Worker.dll"]
