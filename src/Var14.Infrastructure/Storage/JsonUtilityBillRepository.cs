using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Var14.Application.Abstractions;
using Var14.Domain;

namespace Var14.Infrastructure.Storage;

/// <summary>
/// Файлове сховище комунальних рахунків у форматі JSON.
/// </summary>
public sealed class JsonUtilityBillRepository : IUtilityBillRepository
{
    private const string ScenarioStorage = "UC-06";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _filePath;
    private readonly IAppLogger _logger;
    private readonly Dictionary<int, UtilityBill> _bills = new();

    /// <summary>
    /// Ініціалізує сховище та завантажує рахунки з файлу JSON, якщо він існує.
    /// </summary>
    /// <param name="filePath">Шлях до JSON-файлу рахунків.</param>
    /// <param name="logger">Журнал подій для фіксації стану сховища.</param>
    public JsonUtilityBillRepository(string filePath, IAppLogger logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        LoadFromFile();
    }

    /// <inheritdoc />
    public void Add(UtilityBill bill)
    {
        ArgumentNullException.ThrowIfNull(bill);
        if (!_bills.TryAdd(bill.Id, bill))
        {
            throw new InvalidOperationException(
                string.Create(CultureInfo.InvariantCulture, $"Рахунок #{bill.Id} вже існує."));
        }
    }

    /// <inheritdoc />
    public void Update(UtilityBill bill)
    {
        ArgumentNullException.ThrowIfNull(bill);
        if (!_bills.ContainsKey(bill.Id))
        {
            throw new InvalidOperationException(
                string.Create(CultureInfo.InvariantCulture, $"Рахунок #{bill.Id} не знайдено для оновлення."));
        }

        _bills[bill.Id] = bill;
    }

    /// <inheritdoc />
    public UtilityBill? GetById(int id) => _bills.GetValueOrDefault(id);

    /// <inheritdoc />
    public IReadOnlyList<UtilityBill> GetAll() => _bills.Values.OrderBy(b => b.Id).ToList();

    /// <inheritdoc />
    public int GetNextId() => _bills.Count == 0 ? 1 : _bills.Keys.Max() + 1;

    /// <inheritdoc />
    public void SaveChanges()
    {
        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        List<BillDto> payload = _bills.Values.OrderBy(b => b.Id).Select(ToDto).ToList();
        string json = JsonSerializer.Serialize(payload, JsonOptions);
        File.WriteAllText(_filePath, json, Encoding.UTF8);
    }

    private static BillDto ToDto(UtilityBill bill)
    {
        return new BillDto
        {
            Id = bill.Id,
            SubscriberId = bill.SubscriberId,
            CreatedAt = bill.CreatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Status = bill.Status.ToString(),
            TotalAmount = bill.TotalAmount,
            Lines = bill.Lines.Select(l => new BillLineDto
            {
                ServiceCode = l.ServiceCode,
                ServiceName = l.ServiceName,
                Volume = l.Volume,
                BaseTariff = l.BaseTariff
            }).ToList()
        };
    }

    private static UtilityBill FromDto(BillDto dto)
    {
        if (dto.Id <= 0 || string.IsNullOrWhiteSpace(dto.SubscriberId))
        {
            throw new InvalidDataException("Некоректні реквізити рахунку у файлі JSON.");
        }

        if (!DateOnly.TryParseExact(
            dto.CreatedAt,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateOnly createdAt))
        {
            throw new InvalidDataException("Некоректний формат дати рахунку у файлі JSON.");
        }

        if (!Enum.TryParse(dto.Status, ignoreCase: true, out UtilityBillStatus status)
            || !Enum.IsDefined(status))
        {
            throw new InvalidDataException($"Невідомий стан рахунку '{dto.Status}' у файлі JSON.");
        }

        List<BillLine> lines = MapLines(dto.Lines);
        var snapshot = new BillStateSnapshot(status, dto.TotalAmount, lines);
        return UtilityBill.Restore(dto.Id, dto.SubscriberId.Trim(), createdAt, snapshot);
    }

    private static List<BillLine> MapLines(List<BillLineDto>? rawLines)
    {
        var lines = new List<BillLine>();
        if (rawLines is null)
        {
            return lines;
        }

        foreach (var item in rawLines)
        {
            if (string.IsNullOrWhiteSpace(item.ServiceCode)
                || string.IsNullOrWhiteSpace(item.ServiceName)
                || item.Volume < 0m
                || item.BaseTariff < 0m)
            {
                throw new InvalidDataException("Невалідна позиція рахунку у файлі JSON.");
            }

            lines.Add(new BillLine(
                item.ServiceCode.Trim(),
                item.ServiceName.Trim(),
                item.Volume,
                item.BaseTariff));
        }

        return lines;
    }

    private void LoadFromFile()
    {
        if (!File.Exists(_filePath))
        {
            _logger.LogWarning(ScenarioStorage, "Файл рахунків не знайдено, створено порожнє сховище.");
            return;
        }

        try
        {
            string json = File.ReadAllText(_filePath, Encoding.UTF8);
            List<BillDto>? dtos = JsonSerializer.Deserialize<List<BillDto>>(json, JsonOptions);
            if (dtos is null)
            {
                return;
            }

            foreach (var dto in dtos)
            {
                UtilityBill bill = FromDto(dto);
                _bills[bill.Id] = bill;
            }

            _logger.LogInformation(
                ScenarioStorage,
                string.Create(CultureInfo.InvariantCulture, $"Завантажено рахунків: {_bills.Count}."));
        }
        catch (JsonException ex)
        {
            _logger.LogError(ScenarioStorage, "Пошкоджений формат JSON у файлі рахунків.", ex);
            throw new InvalidDataException("Файл рахунків має пошкоджений формат JSON.", ex);
        }
        catch (IOException ex)
        {
            _logger.LogError(ScenarioStorage, "Помилка читання файлу рахунків.", ex);
            throw;
        }
    }

    private sealed class BillDto
    {
        public int Id { get; set; }

        public string SubscriberId { get; set; } = string.Empty;

        public string CreatedAt { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public decimal TotalAmount { get; set; }

        public List<BillLineDto> Lines { get; set; } = new();
    }

    private sealed class BillLineDto
    {
        public string ServiceCode { get; set; } = string.Empty;

        public string ServiceName { get; set; } = string.Empty;

        public decimal Volume { get; set; }

        public decimal BaseTariff { get; set; }
    }
}
