# === Vorka Backend — Multi-stage Docker Build ===
# Минимальный образ для быстрого развёртывания на любой платформе

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Копируем файлы проекта и восстанавливаем зависимости
COPY Vorka.Shared/Vorka.Shared.csproj Vorka.Shared/
COPY Vorka.Backend/Vorka.Backend.csproj Vorka.Backend/
RUN dotnet restore Vorka.Backend/Vorka.Backend.csproj

# Копируем исходники и публикуем
COPY Vorka.Shared/ Vorka.Shared/
COPY Vorka.Backend/ Vorka.Backend/
RUN dotnet publish Vorka.Backend/Vorka.Backend.csproj -c Release -o /app/publish --no-restore

# === Runtime image ===
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Создаём непривилегированного пользователя
RUN groupadd -r vorka && useradd -r -g vorka vorka

COPY --from=build /app/publish .

# Устанавливаем порт и окружение
ENV ASPNETCORE_URLS=http://+:5000
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 5000

# Запуск от непривилегированного пользователя
USER vorka
ENTRYPOINT ["dotnet", "Vorka.Backend.dll"]
