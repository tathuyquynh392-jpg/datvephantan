# Giai đoạn 1: Build ứng dụng
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy project files
COPY src/Booking.Contracts/Booking.Contracts.csproj src/Booking.Contracts/
COPY src/Notification.Service/Notification.Service.csproj src/Notification.Service/

# Restore packages
RUN dotnet restore src/Notification.Service/Notification.Service.csproj

# Copy source code
COPY src/ src/

# Publish
RUN dotnet publish src/Notification.Service/Notification.Service.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# Giai đoạn 2: Runtime
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final

WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Notification.Service.dll"]