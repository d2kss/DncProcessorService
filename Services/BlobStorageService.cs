using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DncProcessorService.Models;
using Microsoft.Extensions.Logging;

namespace DncProcessorService.Services;

public class BlobStorageService : IBlobStorageService
{
    private readonly ILogger<BlobStorageService> _logger;

    public BlobStorageService(ILogger<BlobStorageService> logger)
    {
        _logger = logger;
    }

    public async Task<List<DncRecord>> ParseBlobFileAsync(Stream blobStream, string fileName, CancellationToken cancellationToken = default)
    {
        var records = new List<DncRecord>();

        try
        {
            _logger.LogInformation("Parsing file: {FileName}", fileName);

            using var reader = new StreamReader(blobStream, Encoding.UTF8);
            var lineNumber = 0;

            // Read file asynchronously line by line
            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                cancellationToken.ThrowIfCancellationRequested();
                lineNumber++;

                // Skip empty lines and header row
                if (string.IsNullOrWhiteSpace(line) || lineNumber == 1)
                    continue;

                var record = ParsePipeSeparatedLine(line, fileName);
                if (record != null)
                {
                    records.Add(record);
                }
            }

            _logger.LogInformation("Parsed {Count} records from {FileName}", records.Count, fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing file {FileName}", fileName);
            throw;
        }

        return records;
    }

    private DncRecord? ParsePipeSeparatedLine(string line, string fileName)
    {
        try
        {
            // Split by pipe delimiter
            var fields = line.Split('|', StringSplitOptions.None)
                             .Select(f => f.Trim())
                             .ToArray();

            if (fields.Length < 2)
            {
                _logger.LogWarning("Invalid line format in {FileName}: {Line}", fileName, line);
                return null;
            }

            // Determine if it's state or federal DNC based on number of fields or filename
            var isStateDnc = IsStateDncFile(fileName) || fields.Length >= 3;

            if (isStateDnc && fields.Length >= 3)
            {
                // State DNC format: PhoneNumber|StateCode|RegistrationDate|RegistrationType (optional)
                var stateRecord = new StateDncRecord
                {
                    PhoneNumber = NormalizePhoneNumber(fields[0]),
                    StateCode = fields.Length > 1 ? fields[1] : ExtractStateFromFileName(fileName),
                    RegistrationDate = ParseDate(fields.Length > 2 ? fields[2] : null),
                    RegistrationType = fields.Length > 3 ? fields[3] : null,
                    Source = "State"
                };

                if (string.IsNullOrWhiteSpace(stateRecord.PhoneNumber))
                    return null;

                return stateRecord;
            }
            else
            {
                // Federal DNC format: PhoneNumber|RegistrationDate|RegistrationType (optional)
                var federalRecord = new FederalDncRecord
                {
                    PhoneNumber = NormalizePhoneNumber(fields[0]),
                    RegistrationDate = ParseDate(fields.Length > 1 ? fields[1] : null),
                    RegistrationType = fields.Length > 2 ? fields[2] : null,
                    Source = "Federal"
                };

                if (string.IsNullOrWhiteSpace(federalRecord.PhoneNumber))
                    return null;

                return federalRecord;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse line in {FileName}: {Line}", fileName, line);
            return null;
        }
    }

    private bool IsStateDncFile(string fileName)
    {
        var fileNameLower = fileName.ToLowerInvariant();
        return fileNameLower.Contains("state") || 
               fileNameLower.Contains("state-dnc") ||
               fileNameLower.Contains("state_dnc");
    }

    private string NormalizePhoneNumber(string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
            return string.Empty;

        // Remove all non-digit characters
        var digits = new string(phoneNumber.Where(char.IsDigit).ToArray());

        // Ensure 10-digit format (remove country code if present)
        if (digits.Length == 11 && digits.StartsWith("1"))
            digits = digits.Substring(1);

        return digits.Length == 10 ? digits : phoneNumber; // Return original if invalid
    }

    private DateTime ParseDate(string? dateString)
    {
        if (string.IsNullOrWhiteSpace(dateString))
            return DateTime.UtcNow;

        // Try various date formats
        var formats = new[]
        {
            "yyyy-MM-dd",
            "MM/dd/yyyy",
            "dd/MM/yyyy",
            "yyyy/MM/dd",
            "MM-dd-yyyy",
            "dd-MM-yyyy"
        };

        foreach (var format in formats)
        {
            if (DateTime.TryParseExact(dateString, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                return date;
        }

        // Fallback to standard parsing
        if (DateTime.TryParse(dateString, out var parsedDate))
            return parsedDate;

        return DateTime.UtcNow;
    }

    private string ExtractStateFromFileName(string fileName)
    {
        // Try to extract state code from filename (e.g., "CA_dnc.txt" -> "CA")
        var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
        var parts = fileNameWithoutExtension.Split('_', '-', ' ');
        
        foreach (var part in parts)
        {
            if (part.Length == 2 && char.IsLetter(part[0]) && char.IsLetter(part[1]))
            {
                return part.ToUpperInvariant();
            }
        }

        return string.Empty;
    }
}
