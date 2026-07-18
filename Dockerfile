FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY InventoryModule.sln ./
COPY Inventory.Domain/Inventory.Domain.csproj Inventory.Domain/
COPY Inventory.Application/Inventory.Application.csproj Inventory.Application/
COPY Inventory.Infrastructure/Inventory.Infrastructure.csproj Inventory.Infrastructure/
COPY Inventory.API/Inventory.API.csproj Inventory.API/
COPY Inventory.Tests/Inventory.Tests.csproj Inventory.Tests/

# تصحيح: عمل الـ Restore للـ Solution بالكامل
RUN dotnet restore InventoryModule.sln

COPY . .

# خطوة إضافية احترافية: تشغيل التست تلقائياً للتأكد من نجاح اختبار التزامن المطلوبة في الـ Task
RUN dotnet test Inventory.Tests/Inventory.Tests.csproj -c Release

RUN dotnet publish Inventory.API/Inventory.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Inventory.API.dll"]