
# Giai đoạn 1: Build ứng dụng
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy file project và project phụ thuộc
COPY src/Booking.Contracts/Booking.Contracts.csproj src/Booking.Contracts/
COPY src/TicketApi/TicketApi.csproj src/TicketApi/

# Restore các package
RUN dotnet restore src/TicketApi/TicketApi.csproj

# Copy toàn bộ source code
COPY src/ src/

# Publish ứng dụng
RUN dotnet publish src/TicketApi/TicketApi.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# Giai đoạn 2: Tạo image chạy ứng dụng
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "TicketApi.dll"]
