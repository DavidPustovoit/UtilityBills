using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Var14.Application.Abstractions;
using Var14.Domain;

namespace Var14.Infrastructure.Storage;

/// <summary>
/// Файловий довідник тарифів комунальних послуг у форматі JSON.
/// </summary>
public sealed class JsonTariffCatalog : ITariffCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly Dictionary<string, ServiceTariff> _tariffs =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Завантажує довідник тарифів із JSON-файлу.
    /// </summary>
    /// <param name="filePath">Шлях до JSON-файлу тарифів.</param>
    public JsonTariffCatalog(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        Load(filePath);
    }

    /// <inheritdoc />
    public ServiceTariff? GetByCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        return _tariffs.GetValueOrDefault(code.Trim());
    }

    /// <inheritdoc />
    public IReadOnlyList<ServiceTariff> GetAll()
        => _tariffs.Values.OrderBy(t => t.Code, StringComparer.OrdinalIgnoreCase).ToList();

    private static ServiceTariff MapTariff(TariffDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Code)
            || string.IsNullOrWhiteSpace(dto.Name)
            || string.IsNullOrWhiteSpace(dto.Unit)
            || dto.BaseRate < 0m)
        {
            throw new InvalidDataException("Некоректний запис тарифу у файлі довідника.");
        }

        return new ServiceTariff(dto.Code.Trim(), dto.Name.Trim(), dto.Unit.Trim(), dto.BaseRate);
    }

    private void Load(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return;
        }

        string json = File.ReadAllText(filePath, Encoding.UTF8);
        List<TariffDto>? dtos = JsonSerializer.Deserialize<List<TariffDto>>(json, JsonOptions);
        if (dtos is null)
        {
            return;
        }

        foreach (var dto in dtos)
        {
            ServiceTariff tariff = MapTariff(dto);
            _tariffs[tariff.Code] = tariff;
        }
    }

    private sealed class TariffDto
    {
        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Unit { get; set; } = string.Empty;

        public decimal BaseRate { get; set; }
    }
}
