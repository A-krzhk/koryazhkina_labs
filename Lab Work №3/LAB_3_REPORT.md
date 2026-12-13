# Лабораторная работа №3. Принципы проектирования на уровне методов и классов

## Титульный блок

| Поле | Значение |
|---|---|
| **Учащаяся** | Коряжкина Алёна Витальевна |
| **Группа** | РИС-23-2 |
| **Вариант** | №12. Система заказов сети магазинов сэндвичей |
| **Ссылка на работу №1** | [ЛР №1](https://github.com/A-krzhk/koryazhkina_labs/blob/185fd384f8b4c6db371ca72f4ab605772b6c11de/Lab%20Work%20%E2%84%961/docs/LAB_1_REPORT.md) |
| **Ссылка на работу №2** | [ЛР №2](https://github.com/A-krzhk/koryazhkina_labs/blob/3d0d9b9a874c230e8843638a2c2c19692c5c0bda/Lab%20Work%20%E2%84%962/docs/LAB_2_REPORT.md) |
| **Хранилище** | [A-krzhk/koryazhkina_labs](https://github.com/A-krzhk/koryazhkina_labs) |
| **Выбранный вариант использования** | UC-01 [FR-01] Оформить заказ |

**Тема:** Использование принципов проектирования на уровне методов и классов.

**Цель:** Получить опыт проектирования и реализации модулей с использованием принципов KISS, YAGNI, DRY, SOLID и других.

## Краткое описание выбранного варианта использования

Реализован основной поток UC-01: клиент оформляет заказ в одном магазине с самовывозом и оплатой при получении. Сценарий включает проверку корзины, доступности позиций и выбор выгодной национальной или местной акции, поэтому подходит для выделения прикладной службы и предметных правил. В обработке участвуют API Layer, OrderApplicationService, Domain Model / Rules и Repositories / Unit of Work из ЛР №2.

## Оглавление

1. [Диаграмма контейнеров](#1-диаграмма-контейнеров)
2. [Диаграмма компонентов](#2-диаграмма-компонентов)
3. [Диаграмма последовательностей](#3-диаграмма-последовательностей)
4. [Модель базы данных](#4-модель-базы-данных)
5. [Применение основных принципов разработки](#5-применение-основных-принципов-разработки)
6. [Дополнительные принципы разработки](#6-дополнительные-принципы-разработки)

## 1. Диаграмма контейнеров

На диаграмме из ЛР №2 оранжевым выделен детализируемый Backend API. Для реализации на C# стек API уточнён до ASP.NET Core и EF Core; учебный запуск использует SQLite, а подключение PostgreSQL выбирается настройками `Database:Provider=PostgreSql` и `ConnectionStrings:Orders`.

![Диаграмма контейнеров](./docs/c4/02-containers.png)

[Исходник draw.io](./docs/c4/02-containers.drawio).

## 2. Диаграмма компонентов

Оранжевым выделены четыре компонента, реализованные в выбранном срезе; номера совпадают с таблицей и диаграммой последовательностей.

![Диаграмма компонентов](./docs/c4/03-components.png)

[Исходник draw.io](./docs/c4/03-components.drawio).

| № | Компонент | Роль | Функциональное требование | Файл с кодом |
|---|---|---|---|---|
| [1] | API Layer - OrdersController | Принимает HTTP-запрос и формирует ответ | FR-01 | [OrdersController.cs](./src/SandwichOrders.Api/Api/OrdersController.cs) |
| [2] | OrderApplicationService | Выполняет сценарий оформления | FR-01, FR-08, расчёт цены FR-11 | [OrderApplicationService.cs](./src/SandwichOrders.Api/Application/OrderApplicationService.cs) |
| [3] | Domain Model / Rules - OrderRules, PricingService | Проверяет корзину, выбирает акцию и рассчитывает сумму | FR-01, расчёт цены FR-11 | [OrderRules.cs](./src/SandwichOrders.Api/Domain/OrderRules.cs), [Pricing.cs](./src/SandwichOrders.Api/Domain/Pricing.cs) |
| [4] | Repositories / Unit of Work - EfOrderRepository, OrdersDbContext | Читает каталог, сохраняет заказ и позиции одной транзакцией | Хранение данных сценария | [EfOrderRepository.cs](./src/SandwichOrders.Api/Infrastructure/EfOrderRepository.cs), [OrdersDbContext.cs](./src/SandwichOrders.Api/Infrastructure/OrdersDbContext.cs) |

## 3. Диаграмма последовательностей

Показан полный путь запроса `POST /api/orders` для UC-01 и альтернативная ветвь с недоступной позицией.

![Диаграмма последовательностей](./docs/sequence.png)

[Исходник draw.io](./docs/sequence.drawio).

**Пояснения к сценарию:** контроллер передаёт запрос прикладной службе, которая проверяет входные данные и через репозиторий загружает магазин, меню и акции. OrderRules проверяет принадлежность и доступность позиций, а PricingService выбирает минимальную цену без суммирования скидок; при равенстве предпочтительна национальная акция. В ветви `alt` недоступная позиция приводит к HTTP 400, сохранение не вызывается. При успехе EF Core сохраняет заказ и его позиции одной транзакцией, после чего клиент получает HTTP 201 с номером и итоговой суммой.

## 4. Модель базы данных

![ER-диаграмма базы данных](./docs/db-classes.png)

[Исходник draw.io](./docs/db-classes.drawio).

**Пояснения:** модель содержит шесть сущностей: Store, MenuItem, Promotion, PromotionMenuItem, Order и OrderItem. Заказ принадлежит одному магазину и содержит `1..*` позиций; непустую корзину проверяет OrderRules. Связь меню и акций `*..*` реализована промежуточной таблицей, а позиция заказа ссылается на `0..1` применённую акцию. Цена и название сохраняются в позиции заказа как снимок, поэтому последующее изменение меню не меняет оформленный заказ.

## 5. Применение основных принципов разработки

| Принцип | Где применён | Фрагмент кода | Что даёт |
|---|---|---|---|
| KISS | [OrderApplicationService.cs](./src/SandwichOrders.Api/Application/OrderApplicationService.cs) | `var order = rules.Create(input, snapshot, clock.GetUtcNow());` | Линейный сценарий: проверка, загрузка, создание, сохранение; без универсального конвейера |
| YAGNI | [OrderRules.cs](./src/SandwichOrders.Api/Domain/OrderRules.cs) | `input.PaymentMethod == "PayOnReceipt"` | Реализован выбранный основной поток; интеграции онлайн-оплаты, карт и уведомлений не добавляются к этому срезу |
| DRY | [Pricing.cs](./src/SandwichOrders.Api/Domain/Pricing.cs) | `(long)((decimal)item.PriceMinor * (100 - promotion.DiscountPercent) / 100)` | Одна формула процентной скидки применяется к национальным и местным акциям |
| SRP | [OrdersController.cs](./src/SandwichOrders.Api/Api/OrdersController.cs), [OrderRules.cs](./src/SandwichOrders.Api/Domain/OrderRules.cs), [EfOrderRepository.cs](./src/SandwichOrders.Api/Infrastructure/EfOrderRepository.cs) | `await service.CreateAsync(input, cancellationToken)` | Контроллер отвечает за HTTP, правила - за предметную логику, репозиторий - за БД |
| OCP | [Pricing.cs](./src/SandwichOrders.Api/Domain/Pricing.cs) | `rules.SelectMany(rule => rule.GetQuotes(item, promotions))` | Новое правило цены добавляется реализацией IPriceRule и регистрацией в DI без изменения PricingService |
| LSP | [PricingTests.cs](./tests/SandwichOrders.Tests/PricingTests.cs) | `IPriceRule rule = promotional ? new PercentagePromotionRule() : new BasePriceRule();` | Оба правила принимают одинаковые входные данные и возвращают цены в диапазоне от нуля до базовой; общий контракт проверяется тестом |
| ISP | [Ports.cs](./src/SandwichOrders.Api/Application/Ports.cs) | `ICatalogReader` и `IOrderWriter` | Чтение каталога и запись заказа имеют отдельные узкие интерфейсы без лишних CRUD-операций |
| DIP | [OrderApplicationService.cs](./src/SandwichOrders.Api/Application/OrderApplicationService.cs), [Program.cs](./src/SandwichOrders.Api/Program.cs) | `ICatalogReader catalog, IOrderWriter orders` | Прикладная служба зависит от интерфейсов; EF-реализация подставляется контейнером DI |

**Сборка и запуск** из папки `Lab Work №3`, требуется .NET SDK 9:

```powershell
dotnet restore Lab3.sln
dotnet test Lab3.sln
dotnet run --project src/SandwichOrders.Api -- --urls http://localhost:5083
```

Примеры успешного и ошибочного запроса: [requests.http](./src/SandwichOrders.Api/requests.http). Учебные данные создаются при первом запуске: два сэндвича по 300 рублей со скидкой 15% дают `totalMinor = 51000` копеек. Проверено: сборка без ошибок и предупреждений, 20 пройденных тестов, HTTP 201 при успехе и HTTP 400 для недоступной позиции; запуск и тесты выполнены на SQLite.
