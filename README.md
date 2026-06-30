## Запуск проекта
Установите PostgreSQL любой версии, включите PgAdmin4.

Скачайте и установите последнюю версию .NET 10.

Создайте сервер базы данных и базу данных WebCompositionDb.

В файле appsettings.json в строке ConnectionStrings пропишите свои Username и Password:

json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=WebCompositionDb;Username=name;Password=password"
}

Если при запуске возникнет ошибка отсутствия миграций, выполните обновление базы данных (например, dotnet ef database update).

К данному API написан клиент:
https://github.com/denis180620/Warehouse-management-service-client

Важно
В API используется JWT-авторизация. Во всех эндпоинтах (кроме авторизации) требуется передавать токен, полученный при входе.


## API Endpoints

Авторизация Jwt

POST /api/auth/register - Регистрация
POST /api/auth/login - Вход
POST /api/auth/refresh - запрос нового токена авторизации
POST /api/auth/logout - выход
GET /api/auth/me - запрос данных себя


Работа со складом ячейки

POST /api/composition/creates - Создание новой ячейки
GET /api/composition/free-name - Получение ячейки в которых не хранится продукция(свободные)
DELETE /api/composition/delete/{name} - Удаление яйчеки по имени name

Работа с продукцией

POST /api/Tourniquest/create - Создание нового жгута
PUT /api/Tourniquest/add-to-stock - Добавление жгутов на склад (увеличение количества)
PUT /api/Tourniquest/remove-from-stock - Списание жгутов со склада (уменьшение количества)
GET /api/Tourniquest/by-name/{name} - Получение информации о жгуте по имени
GET /api/Tourniquest/byget-quantity/{quantity} - Получение жгутов с количеством меньше или равным указанному (с поддержкой пагинации)
DELETE /api/Tourniquest/delete/{name} - Удаление жгута по имени
PUT /api/Tourniquest/update-wires - Добавление заготовок (проволоки) для жгута

Работа с историей операций измения состояния БД

GET /api/history/historys - Получение всей истории(клиент ее уже фильтрует как ему требуется)
DELETE /api/history/delete-history/{id} - удаление истории по id
