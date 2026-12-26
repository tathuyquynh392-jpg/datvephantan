# Giai đoạn 1: Build ứng dụng
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy project files
COPY src/Booking.Contracts/Booking.Contracts.csproj src/Booking.Contracts/
COPY src/Audit.Service/Audit.Service.csproj src/Audit.Service/

# Restore packages
RUN dotnet restore src/Audit.Service/Audit.Service.csproj

# Copy source code
COPY src/ src/

# Publish
RUN dotnet publish src/Audit.Service/Audit.Service.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# Giai đoạn 2: Runtime
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final

WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Audit.Service.dll"]