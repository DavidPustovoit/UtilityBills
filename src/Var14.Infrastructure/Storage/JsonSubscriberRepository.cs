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
/// Файловий довідник абонентів у форматі JSON.
/// </summary>
public sealed class JsonSubscriberRepository : ISubscriberRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly Dictionary<string, Subscriber> _subscribers =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Завантажує довідник абонентів із JSON-файлу.
    /// </summary>
    /// <param name="filePath">Шлях до JSON-файлу абонентів.</param>
    public JsonSubscriberRepository(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        Load(filePath);
    }

    /// <inheritdoc />
    public Subscriber? GetById(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        return _subscribers.GetValueOrDefault(id.Trim());
    }

    /// <inheritdoc />
    public IReadOnlyList<Subscriber> GetByBuilding(string buildingNumber)
    {
        if (string.IsNullOrWhiteSpace(buildingNumber))
        {
            return Array.Empty<Subscriber>();
        }

        string target = buildingNumber.Trim();
        return _subscribers.Values
            .Where(s => string.Equals(s.Address.BuildingNumber, target, StringComparison.OrdinalIgnoreCase))
            .OrderBy(s => s.Address.ApartmentNumber)
            .ToList();
    }

    /// <inheritdoc />
    public IReadOnlyList<Subscriber> GetAll()
        => _subscribers.Values.OrderBy(s => s.Id, StringComparer.OrdinalIgnoreCase).ToList();

    private static Subscriber MapSubscriber(SubscriberDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Id)
            || string.IsNullOrWhiteSpace(dto.FullName)
            || string.IsNullOrWhiteSpace(dto.BuildingNumber)
            || dto.ApartmentNumber <= 0)
        {
            throw new InvalidDataException("Некоректний запис абонента у файлі довідника.");
        }

        if (!Enum.TryParse(dto.Privilege, ignoreCase: true, out PrivilegeCategory privilege)
            || !Enum.IsDefined(privilege))
        {
            throw new InvalidDataException($"Невідома категорія пільги '{dto.Privilege}'.");
        }

        var address = new Address(dto.BuildingNumber.Trim(), dto.ApartmentNumber);
        return new Subscriber(dto.Id.Trim(), dto.FullName.Trim(), address, privilege);
    }

    private void Load(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return;
        }

        string json = File.ReadAllText(filePath, Encoding.UTF8);
        List<SubscriberDto>? dtos = JsonSerializer.Deserialize<List<SubscriberDto>>(json, JsonOptions);
        if (dtos is null)
        {
            return;
        }

        foreach (var dto in dtos)
        {
            Subscriber subscriber = MapSubscriber(dto);
            _subscribers[subscriber.Id] = subscriber;
        }
    }

    private sealed class SubscriberDto
    {
        public string Id { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string BuildingNumber { get; set; } = string.Empty;

        public int ApartmentNumber { get; set; }

        public string Privilege { get; set; } = string.Empty;
    }
}
