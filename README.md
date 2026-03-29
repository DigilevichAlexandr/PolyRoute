# PolyRoute — B2B-полиграфия: единый канал, AI-роутинг, Битрикс24

Модульный монолит на **.NET 8**: приём сообщений (Telegram, веб-чат), классификация через **OpenAI** или **Ollama**, создание лидов и комментариев в **Битрикс24**, очередь и повторы в фоне, **SQLite** (при необходимости заменяется на PostgreSQL).

## Visual Studio 2022

1. Установите рабочую нагрузку **«Разработка классических и мобильных приложений ASP.NET»** и **SDK .NET 8** (или новее — проекты `net8.0` соберутся и на SDK 9/10).
2. Откройте файл **`PolyRoute.sln`** в корне репозитория.
3. В **Обозревателе решений** щёлкните правой кнопкой по проекту **`PolyRoute.Api`** → **«Назначить запускаемым проектом»** (единственная точка входа — веб-приложение).
4. Сборка: меню **Сборка → Собрать решение** (или **Ctrl+Shift+B**).
5. Запуск с отладкой: **F5** (профиль **PolyRoute.Api** в `launchSettings.json`: браузер откроет Swagger на `http://localhost:5088/swagger`). Без отладки: **Ctrl+F5**.
6. Перед первым запуском при необходимости отредактируйте **`src/PolyRoute.Api/appsettings.json`** (Ollama, Telegram, Битрикс). Если запущен **Ollama** в Docker, укажите `Ai:Ollama:BaseUrl` (например `http://localhost:11434`).

Если сборка ругается на «файл занят другим процессом», остановите предыдущий экземпляр API (кнопка «Стоп» в VS или завершите процесс `PolyRoute.Api`).

## Быстрый старт (локально)

1. **Ollama** (рекомендуется для демо без облака):

   ```bash
   docker compose up -d ollama
   docker compose exec ollama ollama pull llama3.2
   ```

2. **API**:

   ```bash
   cd src/PolyRoute.Api
   dotnet run
   ```

   По умолчанию: `http://localhost:5088`, Swagger в Development: `/swagger`.

3. **Настройки** — `src/PolyRoute.Api/appsettings.json`:

   | Секция | Назначение |
   |--------|------------|
   | `Ai:Provider` | `Ollama` или `OpenAI` |
   | `Ai:Ollama` | URL и модель (например `llama3.2`) |
   | `Ai:OpenAi` | `ApiKey`, `Model` (`gpt-4o-mini`), `BaseUrl` |
   | `Telegram` | `Enabled`, `BotToken` |
   | `Bitrix24:WebhookUrl` | полный URL входящего вебхука REST (с `/` на конце или без — код нормализует) |
   | `Bitrix24:DryRun` | `true` — не вызывать портал (удобно без Битрикс на хакатоне) |
   | `ManagerMapping` | Bitrix user id для `operational_print` / `wide_format` / `post_print` |

   База SQLite создаётся автоматически в `src/PolyRoute.Api/Data/polyroute.db` (через `EnsureCreated`; для продакшена лучше миграции EF Core).

## Docker-образ API

Из корня репозитория:

```bash
docker build -t polyroute-api .
docker run --rm -p 8080:8080 -v polyroute-data:/app/Data polyroute-api
```

Переменные окружения можно задать стандартным для ASP.NET Core способом (`Ai__Provider`, `ConnectionStrings__Default`, …).

## Тест веб-чата

Файл `src/PolyRoute.Api/polyroute.http` — запросы для REST Client / VS Code.

Пример тела:

```json
{
  "text": "Нужен срочно баннер 3×6 м для выставки, печать до пятницы",
  "senderId": "demo-web-user",
  "senderName": "Демо Клиент",
  "correlationId": "demo-001"
}
```

Ответ `202` содержит `id` — по `GET /api/chat/messages/{id}` видно состояние, категорию, срочность, назначенного менеджера и `bitrixLeadId`.

## Пример: Telegram и ответ AI

**Сообщение пользователя в Telegram:**

> Добрый день, нужны визитки 500 шт, матовая ламинация, забрать в пятницу. Срочно!

**Ответ бота (после постановки в очередь):**

> Заявка принята (id `a1b2c3d4-e5f6-7890-abcd-ef1234567890`). Обрабатываем…

**Пример JSON классификации (поле `classificationJson` в БД или логах):**

```json
{
  "category": "business_cards",
  "urgency": "high",
  "assigned_manager": "operational_print"
}
```

Промпт и правила категорий лежат в `src/PolyRoute.Infrastructure/Prompts/classification.txt`.

## Архитектура

- `PolyRoute.Domain` — сущности и перечисления.
- `PolyRoute.Application` — контракты, оркестрация очереди (`MessageQueueProcessor`), модели.
- `PolyRoute.Infrastructure` — EF Core (SQLite), AI (OpenAI/Ollama), Битрикс24, Telegram hosted service.
- `PolyRoute.Api` — Minimal API, фоновый воркер, Swagger.

## Опционально: Email

Парсер почты в репозиторий не включён; точка расширения — отдельный `IHostedService` + тот же `IIncomingMessageIngestService`.

---

*Сгенерировано для хакатона, подпись коммитов: Cursor.*
