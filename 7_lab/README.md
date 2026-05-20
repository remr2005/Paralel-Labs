# Лаба 7: Чат между клиентами через .NET Remoting

## Суть лабы

Нужно сделать приложение для переписки между несколькими клиентами, подключёнными к одному серверу, используя **.NET Remoting**.

По заданию UI — WPF; в этом репозитории используется **WinForms** для стабильной работы под Mono/Linux. Архитектура Remoting та же.

## Как работает программа

- **Chat.Server** — консольный сервер на `net48`, слушает `TcpChannel` на порту **9000**.
- **Chat.Client** — WinForms-клиент: ник, адрес сервера, список сообщений, поле ввода.
- Сервер хранит зарегистрированных клиентов и рассылает сообщения через **обратные вызовы** (`IChatClientCallback`).
- Клиент регистрирует свой `ClientCallback : MarshalByRefObject` на сервере при подключении.
- Сообщения доставляются всем участникам чата.

## Архитектура Remoting

```
Client 1  ──►  IChatServer (proxy)  ──►  ChatService (сервер)
                    ▲                           │
                    └── IChatClientCallback ◄───┘ (обратный вызов)
Client 2  ──►  ...
```

- `ChatService : MarshalByRefObject, IChatServer` — объект на сервере.
- `ClientCallback : MarshalByRefObject, IChatClientCallback` — объект на клиенте, сервер держит прокси.
- `InitializeLifetimeService() → null` — бессрочная аренда объектов.

## Где используется параллелизм

- `ConcurrentDictionary<string, IChatClientCallback>` — потокобезопасный реестр клиентов.
- **`Parallel.ForEach`** при broadcast сообщений и событий join/leave.
- Фоновый **`Thread`** на сервере — ping клиентов каждые 30 сек (проверка живых соединений).
- Клиент: **`Task.Run`** для подключения и отправки, чтобы UI не блокировался.
- UI обновляется через **`Control.Invoke` / `BeginInvoke`** (callbacks приходят не из UI-потока).

## Сборка и запуск

```bash
cd 7_lab
dotnet build Chat.sln
```

Сервер:

```bash
cd Chat.Server
mono bin/Debug/net48/Chat.Server.exe
```

Клиент (открыть 2+ окна):

```bash
cd Chat.Client
mono bin/Debug/net48/Chat.Client.exe
```

Адрес сервера по умолчанию: `tcp://localhost:9000/ChatService`

### Windows (.NET Framework 4.8)

```bash
dotnet build Chat.sln
Chat.Server\bin\Debug\net48\Chat.Server.exe
Chat.Client\bin\Debug\net48\Chat.Client.exe
```

## Что важно в теории

- .NET Remoting работает **только на .NET Framework** (`net48`). В .NET Core / .NET 5+ удалён.
- `MarshalByRefObject` — объект живёт на одной машине, вызовы идут через прокси.
- Singleton vs SingleCall: здесь один `ChatService` на всех клиентов.
- Для малого числа клиентов (2–3) `Parallel.ForEach` может быть медленнее последовательной рассылки из-за overhead — это нормально для демонстрации.

## Что могут спросить и как ответить

- **Вопрос:** Почему не WPF?  
  **Ответ:** WinForms выбран для совместимости с Mono/Linux; Remoting-слой идентичен.

- **Вопрос:** Зачем обратный вызов (callback)?  
  **Ответ:** Сервер должен сам инициировать доставку сообщений клиентам, а не только принимать запросы.

- **Вопрос:** Почему Remoting нельзя в net8?  
  **Ответ:** Технология deprecated и удалена из современного .NET; заменяют gRPC, WCF (Core), REST, SignalR.

- **Вопрос:** Зачем `Parallel.ForEach` при рассылке?  
  **Ответ:** Независимые вызовы разным клиентам можно выполнять параллельно; при большом N это ускоряет доставку.

- **Вопрос:** Почему UI не зависает при подключении?  
  **Ответ:** Сетевые операции вынесены в `Task.Run`, UI-поток только рисует форму.
