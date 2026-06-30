# Chess Galnoros — Server

Серверная часть онлайн-игры в 3D-шахматы. Authoritative-сервер на **ASP.NET Core (.NET 8)**: управляет игровыми сессиями, синхронизирует состояние между игроками в реальном времени через WebSocket и отвечает за авторизацию.

Клиент (Unity) — в отдельном репозитории: [chess_galnoros_client](https://github.com/Fossa2016/chess_galnoros_client).

## Стек

- **C# / .NET 8**, ASP.NET Core
- **WebSocket** — real-time обмен игровыми событиями
- **JWT** — аутентификация и авторизация
- **PostgreSQL** + **Entity Framework Core** — хранение пользователей
- Многопоточность: `ConcurrentDictionary`, потокобезопасное хранение сессий

## Возможности

- **Authoritative-сервер.** Очередность ходов проверяется на сервере; завершение партии (мат/сдача/ничья/дисконнект) фиксирует сервер, а не клиент.
- **Игровые комнаты и матчмейкинг.** Создание комнаты, подключение второго игрока, старт партии по готовности.
- **Real-time синхронизация.** Передача ходов и трансляция перетаскивания фигур противника (drag) в реальном времени.
- **Обработка дисконнектов.** При обрыве соединения партия корректно завершается, противнику засчитывается результат.
- **Аутентификация на JWT.** Регистрация и логин через REST API (`AuthController`), выдача токенов.

## Архитектура

Логика разнесена по специализированным менеджерам с событийной развязкой между ними:

| Компонент | Ответственность |
|-----------|-----------------|
| `ConnectionManager` | Жизненный цикл WebSocket-подключений, отправка пакетов клиентам |
| `RoomManager` | Комнаты, событие старта игры |
| `GameManager` | Игровые сессии, обработка ходов, завершение партий |
| `MessageRouter` | Маршрутизация входящих пакетов по типам |
| `WebSocketMiddleware` | Точка входа WebSocket-соединений в pipeline ASP.NET Core |

Обмен с клиентом построен на типизированных пакетах (`BasePacket` → `GamePackets` / `RoomPackets`), сериализуемых в JSON.

```
Клиент (Unity) ──WebSocket──> WebSocketMiddleware ──> MessageRouter
                                                          │
                          ┌───────────────────────────────┼───────────────┐
                          ▼                               ▼               ▼
                   ConnectionManager              RoomManager       GameManager
```

## Структура проекта

```
ChessGalnorosServer/
├── Controllers/      # REST API (авторизация)
├── Services/         # TokenService, ConnectionMonitorService
├── WebSocket/        # ConnectionManager, RoomManager, GameManager, MessageRouter, middleware
│   └── Models/       # Пакеты обмена (Base / Game / Room)
├── Models/           # ClientConnection, GameSession, Room
│   └── DB/           # AppDBContext, UserDB (EF Core)
├── Program.cs / Startup.cs / Config.cs
```

## Запуск

```bash
# строка подключения к PostgreSQL берётся из переменной окружения
export DB_CONNECTION="Host=localhost;Port=5432;Database=chess;Username=postgres;Password=***"
export JWT_SECRET_KEY="some_key"

dotnet restore
dotnet ef database update   # применить миграции
dotnet run
```

