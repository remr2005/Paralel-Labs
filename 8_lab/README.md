# Лаба 8: Мультиплеерный пинг-понг (TCP + параллелизм)

## Суть лабы

Простой **мультиплеерный пинг-понг** для двух игроков: сервер считает физику, клиенты отправляют input и рисуют состояние. Акцент — **параллельные вычисления** и разделение потоков.

Сеть — **TCP-сокеты** (не Remoting): для realtime-игры проще и быстрее, плюс Remoting недоступен в современном .NET.

## Как работает программа

- **Pong.Server** — authoritative-сервер на порту **9100**.
- **Pong.Client** — WinForms-клиент с полем 800×600.
- Первый клиент — **Left** (W/S), второй — **Right** (↑/↓).
- На поле **3 мяча** одновременно (чтобы `Parallel.For` имел смысл).
- Победа до **5** очков.

## Протокол (текстовые строки)

Client → Server:

- `JOIN:PlayerName`
- `INPUT:Up` / `INPUT:Down` / `INPUT:Stop`

Server → Client:

- `ASSIGN:Left` / `ASSIGN:Right` / `ASSIGN:None`
- `STATE:balls...,paddleL,paddleR,scoreL,scoreR,timestamp,gameOver,winner`

## Архитектура потоков

```
Pong.Server:
  AcceptThread        — принимает TCP-подключения
  ClientReadThread    — по одному на клиента, читает INPUT в ConcurrentQueue
  InputLoopThread     — сливает очереди input в GameEngine
  GameLoopThread      — ~60 FPS, физика, Parallel.For по мячам
  BroadcastLoopThread — Parallel.ForEach отправка STATE клиентам

Pong.Client:
  UI Thread           — WinForms, клавиши, Timer 16ms
  ReceiveThread       — читает STATE/ASSIGN с сервера
  Parallel.For        — отрисовка bitmap по строкам
```

## Где используется параллелизм

| Место | API |
|---|---|
| Game loop | `Thread` (~60 FPS) |
| Приём клиентов | `Thread` (Accept) + `Thread` на чтение |
| Очередь команд | `ConcurrentQueue<InputDirection>` |
| Физика мячей | `Parallel.For` по массиву из 3 мячей |
| Счёт голов | `Interlocked.Increment` (локальные счётчики в parallel-цикле) |
| Broadcast state | `Parallel.ForEach` по клиентам |
| Отрисовка | `Parallel.For` по строкам bitmap-буфера |
| Синхронизация state | `lock` на snapshot |

## Сборка и запуск

```bash
cd 8_lab
dotnet build Pong.sln
```

Сервер:

```bash
cd Pong.Server
mono bin/Debug/net48/Pong.Server.exe
```

Клиент (2 окна):

```bash
cd Pong.Client
mono bin/Debug/net48/Pong.Client.exe
```

## Что важно в теории

- **Authoritative server** — клиент не двигает мяч сам, только шлёт input; это убирает рассинхрон.
- **Parallel.For** на 3 мячах — учебная демонстрация; на большем N выигрыш заметнее.
- **ConcurrentQueue** — producer (network thread) / consumer (input loop) без блокировки UI.
- TCP vs UDP: TCP проще для лабы; для соревновательных игр часто берут UDP.

## Что могут спросить и как ответить

- **Вопрос:** Почему не Remoting, как в лабе 7?  
  **Ответ:** Remoting тяжёлый для 60 FPS state sync; TCP проще; в net8 Remoting нет.

- **Вопрос:** Зачем 3 мяча?  
  **Ответ:** Чтобы показать `Parallel.For` на независимых объектах физики.

- **Вопрос:** Зачем отдельный game loop thread?  
  **Ответ:** Стабильный tick rate независимо от сетевых задержек и UI клиента.

- **Вопрос:** Почему `Parallel.For` на отрисовке?  
  **Ответ:** Каждая строка пикселей считается независимо — тот же паттерн, что в лабе 5.

- **Вопрос:** Зачем `lock` если есть Parallel?  
  **Ответ:** Shared state (snapshot, score apply) нужно защищать; Parallel только там, где данные независимы.
