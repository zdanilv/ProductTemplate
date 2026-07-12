# ProductTemplate

Демонстрационное desktop-приложение упрощённого складского учёта на `.NET 10`, `Avalonia 12`, `ReactiveUI`, `SQLite` и `Dapper`. Проект показывает архитектуру **Modular Clean MVVM Shell** на пяти прикладных модулях: приход, расход, номенклатура, категории и единицы измерения.

## Архитектура

```text
Product.Desktop          Avalonia Views, окна, composition root
        ↓
Product.Presentation     ReactiveUI ViewModels, Shell, диалоги
        ↓
Product.Application      Use cases, DTO, порты, транзакции
        ↓
Product.Domain           Сущности, value objects, бизнес-правила

Product.Infrastructure   SQLite/Dapper реализации портов Application
```

`Domain` не зависит от других проектов. `Application` не знает об Avalonia и SQLite. ViewModel вызывают use cases, а не репозитории. `Product.Desktop` собирает Generic Host и DI-контейнер.

## Запуск

```powershell
dotnet restore ProductTemplate.slnx
dotnet build ProductTemplate.slnx
dotnet test ProductTemplate.slnx
dotnet run --project src/Product.Desktop/Product.Desktop.csproj
```

При запуске из профиля проекта используется окружение `Development`. Новая Development-база получает демонстрационные данные; Release-база создаётся пустой.

## База данных

По умолчанию файл расположен в:

```text
%LOCALAPPDATA%/ProductTemplate/product-template.db
```

Путь и seed переопределяются секцией `Database` в `appsettings*.json`. Схема создаётся миграцией `PRAGMA user_version` и содержит пять бизнес-таблиц и view `current_stock`.

- Приходы и расходы не удаляются.
- Номенклатура, категории и единицы удаляются логически через `is_active` и остаются видимыми.
- Категорию/единицу нельзя отключить при активных зависимостях.
- Товар нельзя отключить при ненулевом остатке.
- Расход сверх остатка и правки, создающие отрицательный остаток, откатываются транзакцией.

## Публикация

Smoke-публикация выполняется скриптом:

```powershell
.\build\publish.ps1
```

Результаты создаются в `artifacts/win-x64`, `artifacts/linux-x64` и `artifacts/osx-arm64`. Упаковка, signing и notarization в этот шаблон не входят.
