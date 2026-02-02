using System;

namespace DncProcessorService.Models;

/// <summary>
/// Base class for DNC records
/// </summary>
public abstract class DncRecord
{
    public string PhoneNumber { get; set; } = string.Empty;
    public DateTime RegistrationDate { get; set; }
    public string Source { get; set; } = string.Empty;
}

/// <summary>
/// State DNC record
/// </summary>
public class StateDncRecord : DncRecord
{
    public string StateCode { get; set; } = string.Empty;
    public string? RegistrationType { get; set; }
}

/// <summary>
/// Federal DNC record
/// </summary>
public class FederalDncRecord : DncRecord
{
    public string? RegistrationType { get; set; }
}

/// <summary>
/// Event data to be published to Event Hub
/// </summary>
public class DncEventData
{
    public string EventType { get; set; } = "DNC_REGISTRATION";
    public string PhoneNumber { get; set; } = string.Empty;
    public DateTime RegistrationDate { get; set; }
    public string Source { get; set; } = string.Empty;
    public string? StateCode { get; set; }
    public string? RegistrationType { get; set; }
    public DateTime ProcessedTimestamp { get; set; } = DateTime.UtcNow;
    public string FileName { get; set; } = string.Empty;
}
