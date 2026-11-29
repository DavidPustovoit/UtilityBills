# Архітектура рішення UtilityBills (Варіант № 14)

## 2.1. Розподіл на шари

| Шар | Проєкт | Що містить | Що йому заборонено |
| :--- | :--- | :--- | :--- |
| **Домен** | `Var14.Domain` | Сутності (`UtilityBill`, `Subscriber`, `ServiceTariff`, `ArchivedUtilityBill`), об'єкти-значення (`Address`, `MeterReading`, `BillLine`, `BillStateSnapshot`), перелічення станів (`UtilityBillStatus`, `PrivilegeCategory`), власний виняток `DomainRuleException` | Знати про файли, JSON, консоль, логування чи будь-які зовнішні шари |
| **Прикладний** | `Var14.Application` | Сервіси сценаріїв (`UtilityBillService`, `BuildingReportService`), інтерфейси сховищ/годинника/логера, барикада валідації (`InputBarricade`), профільна політика розрахунку (`TieredPrivilegePricingPolicy`), моделі звітів і пошуку, контейнер `Result<T>` | Знати про конкретний формат зберігання (JSON/CSV), файлову систему й консоль |
| **Інфраструктура** | `Var14.Infrastructure` | JSON-сховища (`JsonUtilityBillRepository`, `JsonSubscriberRepository`, `JsonTariffCatalog`) із власними DTO серіалізації, файловий 3-рівневий логер `FileAppLogger`, системний годинник `SystemClock` | Містити бізнес-правила домену або обчислення платежів |
| **Застосунок** | `Var14.App` | Точка входу й композиційний корінь (`Program.Main`), інтерактивне консольне меню (`ConsoleMenu`), зчитування вводу й форматований вивід таблиць | Містити бізнес-логіку розрахунків і пряму роботу з правилами переходів станів |

## 2.2. Схема залежностей проєктів

```text
Var14.App (Console) ──▶ Var14.Application ──▶ Var14.Domain
        │                        ▲
        ▼                        │
Var14.Infrastructure ────────────┘