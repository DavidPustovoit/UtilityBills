using System;
using System.Collections.Generic;

namespace Var14.Domain;

/// <summary>
/// Агрегат комунального рахунку з контрольованим життєвим циклом.
/// </summary>
public sealed class UtilityBill
{
    private readonly List<BillLine> _lines = new();

    /// <summary>
    /// Ініціалізує новий рахунок у початковому стані чернетки.
    /// </summary>
    /// <param name="id">Унікальний номер рахунку (додатне ціле).</param>
    /// <param name="subscriberId">Особовий номер абонента.</param>
    /// <param name="createdAt">Дата створення документа.</param>
    /// <exception cref="ArgumentOutOfRangeException">Номер рахунку менший або дорівнює нулю.</exception>
    /// <exception cref="ArgumentException">Ідентифікатор абонента порожній.</exception>
    public UtilityBill(int id, string subscriberId, DateOnly createdAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(subscriberId);

        Id = id;
        SubscriberId = subscriberId;
        CreatedAt = createdAt;
        Status = UtilityBillStatus.Draft;
        TotalAmount = 0m;
    }

    /// <summary>Отримує унікальний номер рахунку.</summary>
    public int Id { get; }

    /// <summary>Отримує особовий номер абонента.</summary>
    public string SubscriberId { get; }

    /// <summary>Отримує дату створення рахунку.</summary>
    public DateOnly CreatedAt { get; }

    /// <summary>Отримує поточний стан рахунку.</summary>
    public UtilityBillStatus Status { get; private set; }

    /// <summary>Отримує нараховану суму до сплати в гривнях.</summary>
    public decimal TotalAmount { get; private set; }

    /// <summary>Отримує колекцію позицій рахунку лише для читання.</summary>
    public IReadOnlyList<BillLine> Lines => _lines;

    /// <summary>
    /// Відновлює агрегат рахунку зі збереженого знімка стану.
    /// </summary>
    /// <param name="id">Номер рахунку.</param>
    /// <param name="subscriberId">Особовий номер абонента.</param>
    /// <param name="createdAt">Дата створення рахунку.</param>
    /// <param name="state">Збережений знімок стану та позицій.</param>
    /// <returns>Відновлений екземпляр <see cref="UtilityBill"/>.</returns>
    /// <exception cref="ArgumentNullException">Параметр <paramref name="state"/> дорівнює null.</exception>
    public static UtilityBill Restore(
        int id,
        string subscriberId,
        DateOnly createdAt,
        BillStateSnapshot state)
    {
        ArgumentNullException.ThrowIfNull(state);

        var bill = new UtilityBill(id, subscriberId, createdAt)
        {
            Status = state.Status,
            TotalAmount = state.TotalAmount
        };

        foreach (var line in state.Lines)
        {
            bill._lines.Add(line);
        }

        return bill;
    }

    /// <summary>
    /// Додає позицію послуги до рахунку, якщо він перебуває у стані чернетки.
    /// </summary>
    /// <param name="line">Валідована позиція послуги.</param>
    /// <exception cref="ArgumentNullException">Позиція дорівнює null.</exception>
    /// <exception cref="DomainRuleException">Рахунок не перебуває у стані <see cref="UtilityBillStatus.Draft"/>.</exception>
    public void AddLine(BillLine line)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (Status != UtilityBillStatus.Draft)
        {
            throw new DomainRuleException(
                "bill.add_line",
                $"Позиції можна додавати лише до чернетки, поточний стан: {Status}.");
        }

        _lines.Add(line);
    }

    /// <summary>
    /// Фіксує нараховану суму та переводить рахунок зі стану чернетки до виставленого стану.
    /// </summary>
    /// <param name="totalAmount">Нарахована сума до сплати (невід'ємна).</param>
    /// <exception cref="ArgumentOutOfRangeException">Сума від'ємна.</exception>
    /// <exception cref="DomainRuleException">Рахунок не є чернеткою або не містить позицій.</exception>
    public void Issue(decimal totalAmount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(totalAmount);

        if (Status != UtilityBillStatus.Draft)
        {
            throw new DomainRuleException(
                "bill.issue",
                $"Тільки чернетку можна виставити, поточний стан: {Status}.");
        }

        if (_lines.Count == 0)
        {
            throw new DomainRuleException(
                "bill.empty",
                "Не можна виставити порожній рахунок без жодної позиції.");
        }

        TotalAmount = totalAmount;
        Status = UtilityBillStatus.Issued;
    }

    /// <summary>
    /// Реєструє оплату виставленого рахунку.
    /// </summary>
    /// <exception cref="DomainRuleException">Рахунок не перебуває у стані <see cref="UtilityBillStatus.Issued"/>.</exception>
    public void Pay()
    {
        if (Status != UtilityBillStatus.Issued)
        {
            throw new DomainRuleException(
                "bill.pay",
                $"Стан {Status} не дозволяє оплату рахунку.");
        }

        Status = UtilityBillStatus.Paid;
    }

    /// <summary>
    /// Скасовує рахунок, якщо він перебуває у стані чернетки або виставлений до оплати.
    /// </summary>
    /// <exception cref="DomainRuleException">Оплачений, скасований чи архівний рахунок не можна скасувати.</exception>
    public void Cancel()
    {
        if (Status is not (UtilityBillStatus.Draft or UtilityBillStatus.Issued))
        {
            throw new DomainRuleException(
                "bill.cancel",
                $"Стан {Status} не дозволяє скасування рахунку.");
        }

        TotalAmount = 0m;
        Status = UtilityBillStatus.Cancelled;
    }

    /// <summary>
    /// Переводить оплачений рахунок в архівний стан та повертає архівне представлення.
    /// </summary>
    /// <param name="archivedAt">Дата передавання рахунку до архіву.</param>
    /// <returns>Незмінне архівне представлення рахунку.</returns>
    /// <exception cref="DomainRuleException">Архівувати можна лише оплачений рахунок.</exception>
    public ArchivedUtilityBill Archive(DateOnly archivedAt)
    {
        if (Status != UtilityBillStatus.Paid)
        {
            throw new DomainRuleException(
                "bill.archive",
                $"Стан {Status} не дозволяє перенесення в архів.");
        }

        Status = UtilityBillStatus.Archived;
        return new ArchivedUtilityBill(this, archivedAt);
    }
}
