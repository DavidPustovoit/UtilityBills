using System;

namespace Var14.Domain;

/// <summary>
/// Виняток, що сигналізує про порушення бізнес-правила або життєвого циклу документа.
/// </summary>
public sealed class DomainRuleException : Exception
{
    /// <summary>
    /// Ініціалізує екземпляр винятку домену з кодом правила та описом.
    /// </summary>
    /// <param name="rule">Ідентифікатор порушеного правила домену.</param>
    /// <param name="message">Пояснення причини порушення.</param>
    public DomainRuleException(string rule, string message)
        : base(message)
    {
        Rule = rule;
    }

    /// <summary>
    /// Ініціалізує екземпляр винятку домену з кодом правила, описом та внутрішнім винятком.
    /// </summary>
    /// <param name="rule">Ідентифікатор порушеного правила домену.</param>
    /// <param name="message">Пояснення причини порушення.</param>
    /// <param name="innerException">Внутрішній виняток, що спричинив помилку.</param>
    public DomainRuleException(string rule, string message, Exception innerException)
        : base(message, innerException)
    {
        Rule = rule;
    }

    /// <summary>
    /// Отримує код порушеного правила домену.
    /// </summary>
    public string Rule { get; }
}
