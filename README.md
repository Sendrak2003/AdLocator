# AdLocator

Сервис подбора рекламных площадок по локации. Написан на C# / .NET 8 (минимальные API).

- Данные хранятся только в оперативной памяти (in‑memory)
- Загрузка полного справочника из текстового файла и быстрый поиск
- Swagger UI подключён и открывается автоматически
- Есть юнит‑тесты на ключевую логику

## Требования
- .NET SDK 8.0+
- Windows / macOS / Linux

## Быстрый старт
```bash
# из корня репозитория
 dotnet build
 dotnet run --project src/AdLocator.Api/AdLocator.Api.csproj
```
По умолчанию API слушает:
- HTTPS: https://localhost:51590
- HTTP:  http://localhost:51591

Откройте Swagger UI: https://localhost:51590/swagger

## Запуск в Visual Studio 2022
1. Откройте решение `AdLocator.sln` в Visual Studio 2022.
2. В обозревателе решений кликните правой кнопкой по проекту `AdLocator.Api` → Set as Startup Project.
3. Профиль запуска: `AdLocator.Api` (не IIS Express), конфигурация `Debug`, платформа `Any CPU`.
4. Нажмите F5 (Debug) или Ctrl+F5 (Run). По умолчанию запустится `https://localhost:51590/swagger`.
5. Для живого тестирования используйте эндпоинты `POST /load`, `POST /load-file`, `GET /ads`, `GET /all`.

## Формат файла данных
Каждая строка — площадка и список локаций через запятую:
```
<Название площадки>:/path1,/path2/sub
```
Пример:
```
Яндекс.Директ:/ru
Ревдинский рабочий:/ru/svrd/revda,/ru/svrd/pervik
Газета уральских москвичей:/ru/msk,/ru/permobl,/ru/chelobl
Крутая реклама:/ru/svrd
```
Правила:
- Локации иерархические: `/ru/svrd/ekb` вложена в `/ru/svrd`, которое вложено в `/ru`.
- Площадка действует во всех перечисленных локациях и их дочерних.
- Пустые строки и лишние пробелы игнорируются; локации нормализуются (добавляется ведущий `/`).

## REST API
Минимальные эндпоинты:

- POST `/load`
  - Загружает справочник из сырого текстового тела запроса
  - Content-Type: `text/plain`
  - Полностью перезаписывает текущие данные

- POST `/load-file`
  - Загружает справочник из файла (multipart/form-data)
  - Поле формы: `file`
  - Полностью перезаписывает текущие данные

- GET `/ads?location=/ru/...`
  - Возвращает массив названий площадок, подходящих для локации (с учётом вложенности)

- GET `/all`
  - Возвращает текущую карту `площадка → [локации]`

Swagger UI: `/swagger`

## Примеры запросов
Загрузка текста (raw body):
```bash
curl -X POST "https://localhost:51590/load" \
  -H "Content-Type: text/plain; charset=utf-8" \
  --data-binary @data/sample_ads.txt -k
```
Загрузка файла:
```bash
curl -X POST "https://localhost:51590/load-file" \
  -F "file=@data/sample_ads.txt" -k
```
Поиск площадок:
```bash
curl "https://localhost:51590/ads?location=/ru/svrd/revda" -k
```
Получить все загруженные данные:
```bash
curl "https://localhost:51590/all" -k
```

## Структура проекта
```
AdLocator.sln
src/
  AdLocator.Domain/
  AdLocator.Application/            # интерфейсы и сервисы приложения
  AdLocator.Infrastructure/         # in-memory хранилище и парсер текстового файла
  AdLocator.Api/                    # минимальный Web API (Swagger, endpoints)
tests/
  AdLocator.Application.Tests/      # юнит‑тесты сервисов
  AdLocator.Infrastructure.Tests/   # юнит‑тесты инфраструктуры
```
Ключевые файлы:
- `AdLocator.Application/Interfaces/IFileLoader.cs` — контракт парсера
- `AdLocator.Infrastructure/TextFileLoader.cs` — реализация парсера
- `AdLocator.Application/Interfaces/IAdvertisingStore.cs` — интерфейс хранилища
- `AdLocator.Infrastructure/InMemoryAdvertisingStore.cs` — trie‑хранилище + обратная карта
- `AdLocator.Application/Services/AdvertisingService.cs` — фасад загрузки и поиска
- `AdLocator.Api/Program.cs` — минимальные эндпоинты

## Используемые паттерны и подходы
- Dependency Injection: все зависимости регистрируются в контейнере (`IAdvertisingStore`, `IFileLoader`, `AdvertisingService`).
- Strategy: парсер файла скрыт за интерфейсом `IFileLoader` (реализация `TextFileLoader`) и может быть заменён.
- Facade/Application Service: `AdvertisingService` инкапсулирует загрузку и поиск, упрощая работу для слоя API.
- In‑Memory Store: `InMemoryAdvertisingStore` — специализированное хранилище в памяти процесса.
- Trie (префиксное дерево): структура для быстрого поиска площадок по сегментам пути.
- Normalization: единообразие локаций (добавление ведущего `/`, обрезка пробелов).
- Fail‑fast parsing: пропуск пустых/битых строк, ошибки парсинга возвращаются как 400 (Bad Request).
- Minimal APIs: компактная настройка эндпоинтов без контроллеров, с явным `Consumes("text/plain")` там, где важно.
- Thread‑safety при загрузке: на замену данных берётся lock, чтобы обновление структуры было атомарным.

### Чистая загрузка (Clean Load)
- Редкая операция загрузки полностью пересобирает состояние: `AdvertisingService.LoadFromStream` парсит вход и вызывает `IAdvertisingStore.ReplaceAll(...)`.
- `ReplaceAll` очищает и заново строит структуру (trie + обратная карта), после чего атомарно заменяет данные под `lock`. Читатели никогда не видят полу‑состояние.

### SOLID вкратце
- S: `TextFileLoader` — только парсинг; `InMemoryAdvertisingStore` — хранение/поиск; `AdvertisingService` — координация.
- O: легко добавить новый `IFileLoader` (CSV/JSON) без правок в сервисе/хранилище.
- L: любые реализации интерфейсов взаимозаменяемы.
- I: маленькие целевые интерфейсы (`IFileLoader`, `IAdvertisingStore`).
- D: зависимости через абстракции, внедрение через DI.

### Почему trie
- Поиск по пути выполняется за O(depth) по числу сегментов; это критично, потому что чтения частые.
- При загрузке заранее расставляем площадки на узлах дерева, чтобы на чтении лишь идти по префиксам и объединять результаты.

## Дизайн и производительность
- Хранилище строится как префиксное дерево (trie) по сегментам пути → быстрый поиск O(depth).
- Загрузка редкая — пересборка структуры; поиск частый — чтение без блокировок.
- Данные только в памяти процесса. Перезапуск очищает состояние.

## Обработка ошибок
- Пустые/битые строки пропускаются.
- Для `/load` используйте `text/plain` (в Swagger выберите соответствующий Content-Type).
- На ошибки парсинга эндпоинты возвращают 400 с текстом причины.

## Разработка и тесты
- Swagger UI включён всегда, стартует автоматически (`launchSettings.json`).
- Запуск тестов:
```bash
 dotnet test
```
