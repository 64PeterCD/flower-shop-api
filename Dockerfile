# API Sắc Hoa chạy trên hosting (Railway, Render, VPS...). Xem docs/DUA-LEN-MANG.md.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY FlowerShop.Api.csproj ./
RUN dotnet restore FlowerShop.Api.csproj
COPY . .
RUN dotnet publish FlowerShop.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# Ảnh hoa và ảnh QR phải nằm trên ổ đĩa được giữ lại: gắn volume vào /data.
ENV ASPNETCORE_ENVIRONMENT=Production \
    Uploads__Path=/data/uploads \
    Proxy__Enabled=true
# Hosting cấp cổng qua biến PORT.
CMD ["sh", "-c", "exec dotnet FlowerShop.Api.dll --urls http://0.0.0.0:${PORT:-8080}"]
