using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using School.Tenancy.Application.Common;
using School.Tenancy.Domain.Entities;

namespace School.Tenancy.Infrastructure.Services;

public partial class CsvImportParser : ICsvImportParser
{
    private const int MaxAllowedRows = 5000;
    private const int MaxLineLength = 32_768;
    private readonly ILogger<CsvImportParser> _logger;

    public CsvImportParser(ILogger<CsvImportParser> logger)
    {
        _logger = logger;
    }

    public async Task<CsvParseResult> ParseAndValidateAsync(
        Stream csvStream,
        string importType,
        Guid tenantId,
        Guid importJobId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(csvStream);

        using var reader = new StreamReader(csvStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var lines = new List<string>();

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (line.Length > MaxLineLength)
            {
                return new CsvParseResult(lines.Count, [], [
                    CreateError(tenantId, importJobId, lines.Count + 1, "File", "LINE_TOO_LONG",
                        $"Line {lines.Count + 1} exceeds maximum allowed length of {MaxLineLength} characters.")
                ]);
            }

            if (!string.IsNullOrWhiteSpace(line))
            {
                lines.Add(line);
                if (lines.Count > MaxAllowedRows + 1)
                {
                    return new CsvParseResult(MaxAllowedRows + 1, [], [
                        CreateError(tenantId, importJobId, 1, "File", "MAX_ROWS_EXCEEDED",
                            $"File exceeds maximum limit of {MaxAllowedRows} rows.")
                    ]);
                }
            }
        }

        if (lines.Count == 0)
        {
            return new CsvParseResult(0, [], [
                new ImportRowError
                {
                    TenantId = tenantId,
                    ImportJobId = importJobId,
                    RowNumber = 0,
                    ColumnName = "File",
                    ErrorCode = "EMPTY_FILE",
                    ErrorMessage = "The uploaded CSV file is empty."
                }
            ]);
        }

        var headerTokens = ParseCsvLine(lines[0]);
        var headers = headerTokens.Select(h => h.Trim()).ToList();

        var errors = new List<ImportRowError>();
        var requiredHeaders = GetRequiredHeaders(importType);

        // Verify required headers exist
        foreach (var req in requiredHeaders)
        {
            if (!headers.Any(h => string.Equals(h, req, StringComparison.OrdinalIgnoreCase)))
            {
                errors.Add(new ImportRowError
                {
                    TenantId = tenantId,
                    ImportJobId = importJobId,
                    RowNumber = 1,
                    ColumnName = req,
                    ErrorCode = "MISSING_HEADER",
                    ErrorMessage = $"Required column '{req}' is missing from the header row."
                });
            }
        }

        if (errors.Count > 0)
        {
            return new CsvParseResult(lines.Count - 1, [], errors);
        }

        var headerMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headers.Count; i++)
        {
            headerMap[headers[i]] = i;
        }

        var dataRowCount = lines.Count - 1;
        if (dataRowCount > MaxAllowedRows)
        {
            errors.Add(new ImportRowError
            {
                TenantId = tenantId,
                ImportJobId = importJobId,
                RowNumber = 1,
                ColumnName = "File",
                ErrorCode = "MAX_ROWS_EXCEEDED",
                ErrorMessage = $"File contains {dataRowCount} rows, exceeding maximum limit of {MaxAllowedRows} rows."
            });
            return new CsvParseResult(dataRowCount, [], errors);
        }

        var validRecords = new List<ParsedRecord>();
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var rowIndex = 1; rowIndex < lines.Count; rowIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var lineTokens = ParseCsvLine(lines[rowIndex]);
            var rowData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            for (var col = 0; col < headers.Count; col++)
            {
                var val = col < lineTokens.Count ? lineTokens[col] : string.Empty;
                // Neutralize spreadsheet formula injection per TEN-008
                rowData[headers[col]] = CsvSanitizer.Neutralize(val);
            }

            // Per-row validation
            var rowNumber = rowIndex + 1; // 1-based, including header row
            var rowHasError = ValidateRow(rowData, importType, tenantId, importJobId, rowNumber, seenKeys, errors);

            if (!rowHasError)
            {
                validRecords.Add(new ParsedRecord(rowNumber, rowData));
            }
        }

        return new CsvParseResult(dataRowCount, validRecords, errors);
    }

    private static bool ValidateRow(
        Dictionary<string, string> rowData,
        string importType,
        Guid tenantId,
        Guid importJobId,
        int rowNumber,
        HashSet<string> seenKeys,
        List<ImportRowError> errors)
    {
        var hasError = false;

        if (importType.Equals("Students", StringComparison.OrdinalIgnoreCase))
        {
            hasError |= CheckRequired(rowData, "AdmissionNumber", rowNumber, tenantId, importJobId, errors);
            hasError |= CheckRequired(rowData, "FirstName", rowNumber, tenantId, importJobId, errors);
            hasError |= CheckRequired(rowData, "LastName", rowNumber, tenantId, importJobId, errors);
            hasError |= CheckRequired(rowData, "Class", rowNumber, tenantId, importJobId, errors);
            hasError |= CheckRequired(rowData, "Section", rowNumber, tenantId, importJobId, errors);

            if (rowData.TryGetValue("AdmissionNumber", out var admNo) && !string.IsNullOrWhiteSpace(admNo))
            {
                var cleanAdmNo = CsvSanitizer.StripLeadingApostrophe(admNo);
                if (!seenKeys.Add($"ADMISSION:{cleanAdmNo}"))
                {
                    errors.Add(CreateError(tenantId, importJobId, rowNumber, "AdmissionNumber", "DUPLICATE_IN_FILE",
                        $"Duplicate Admission Number '{cleanAdmNo}' found in file.", admNo));
                    hasError = true;
                }
            }

            if (rowData.TryGetValue("DateOfBirth", out var dob) && !string.IsNullOrWhiteSpace(dob))
            {
                var cleanDob = CsvSanitizer.StripLeadingApostrophe(dob);
                if (!IsValidDate(cleanDob))
                {
                    errors.Add(CreateError(tenantId, importJobId, rowNumber, "DateOfBirth", "INVALID_DATE",
                        $"Date of birth '{cleanDob}' is not a valid date. Expected format: yyyy-MM-dd or dd-MM-yyyy.", dob));
                    hasError = true;
                }
            }

            if (rowData.TryGetValue("GuardianMobile", out var gMobile) && !string.IsNullOrWhiteSpace(gMobile))
            {
                var cleanMobile = CsvSanitizer.StripLeadingApostrophe(gMobile);
                if (!IsValidMobile(cleanMobile))
                {
                    errors.Add(CreateError(tenantId, importJobId, rowNumber, "GuardianMobile", "INVALID_PHONE",
                        $"Guardian mobile '{cleanMobile}' is invalid. Must be a 10-digit number or with +91 country code.", gMobile));
                    hasError = true;
                }
            }
        }
        else if (importType.Equals("Staff", StringComparison.OrdinalIgnoreCase))
        {
            hasError |= CheckRequired(rowData, "EmployeeCode", rowNumber, tenantId, importJobId, errors);
            hasError |= CheckRequired(rowData, "FirstName", rowNumber, tenantId, importJobId, errors);
            hasError |= CheckRequired(rowData, "LastName", rowNumber, tenantId, importJobId, errors);
            hasError |= CheckRequired(rowData, "Email", rowNumber, tenantId, importJobId, errors);
            hasError |= CheckRequired(rowData, "Mobile", rowNumber, tenantId, importJobId, errors);

            if (rowData.TryGetValue("EmployeeCode", out var empCode) && !string.IsNullOrWhiteSpace(empCode))
            {
                var cleanEmpCode = CsvSanitizer.StripLeadingApostrophe(empCode);
                if (!seenKeys.Add($"STAFF_CODE:{cleanEmpCode}"))
                {
                    errors.Add(CreateError(tenantId, importJobId, rowNumber, "EmployeeCode", "DUPLICATE_IN_FILE",
                        $"Duplicate Employee Code '{cleanEmpCode}' found in file.", empCode));
                    hasError = true;
                }
            }

            if (rowData.TryGetValue("Email", out var email) && !string.IsNullOrWhiteSpace(email))
            {
                var cleanEmail = CsvSanitizer.StripLeadingApostrophe(email);
                if (!IsValidEmail(cleanEmail))
                {
                    errors.Add(CreateError(tenantId, importJobId, rowNumber, "Email", "INVALID_EMAIL",
                        $"Email '{cleanEmail}' is not a valid email address.", email));
                    hasError = true;
                }
            }

            if (rowData.TryGetValue("Mobile", out var mobile) && !string.IsNullOrWhiteSpace(mobile))
            {
                var cleanMobile = CsvSanitizer.StripLeadingApostrophe(mobile);
                if (!IsValidMobile(cleanMobile))
                {
                    errors.Add(CreateError(tenantId, importJobId, rowNumber, "Mobile", "INVALID_PHONE",
                        $"Mobile '{cleanMobile}' is invalid. Must be a 10-digit number or with +91 country code.", mobile));
                    hasError = true;
                }
            }
        }
        else if (importType.Equals("Guardians", StringComparison.OrdinalIgnoreCase))
        {
            hasError |= CheckRequired(rowData, "Mobile", rowNumber, tenantId, importJobId, errors);
            hasError |= CheckRequired(rowData, "FirstName", rowNumber, tenantId, importJobId, errors);
            hasError |= CheckRequired(rowData, "LastName", rowNumber, tenantId, importJobId, errors);

            if (rowData.TryGetValue("Mobile", out var mobile) && !string.IsNullOrWhiteSpace(mobile))
            {
                var cleanMobile = CsvSanitizer.StripLeadingApostrophe(mobile);
                if (!IsValidMobile(cleanMobile))
                {
                    errors.Add(CreateError(tenantId, importJobId, rowNumber, "Mobile", "INVALID_PHONE",
                        $"Guardian mobile '{cleanMobile}' is invalid.", mobile));
                    hasError = true;
                }
                else if (!seenKeys.Add($"GUARDIAN_MOBILE:{cleanMobile}"))
                {
                    errors.Add(CreateError(tenantId, importJobId, rowNumber, "Mobile", "DUPLICATE_IN_FILE",
                        $"Duplicate guardian mobile '{cleanMobile}' found in file.", mobile));
                    hasError = true;
                }
            }
        }

        return hasError;
    }

    private static bool CheckRequired(
        Dictionary<string, string> rowData,
        string columnName,
        int rowNumber,
        Guid tenantId,
        Guid importJobId,
        List<ImportRowError> errors)
    {
        if (!rowData.TryGetValue(columnName, out var val) || string.IsNullOrWhiteSpace(val))
        {
            errors.Add(CreateError(tenantId, importJobId, rowNumber, columnName, "MISSING_FIELD",
                $"Required field '{columnName}' is missing or empty."));
            return true;
        }

        return false;
    }

    private static ImportRowError CreateError(
        Guid tenantId,
        Guid importJobId,
        int rowNumber,
        string columnName,
        string errorCode,
        string errorMessage,
        string? rawValue = null)
    {
        return new ImportRowError
        {
            TenantId = tenantId,
            ImportJobId = importJobId,
            RowNumber = rowNumber,
            ColumnName = columnName,
            ErrorCode = errorCode,
            ErrorMessage = errorMessage,
            RawValue = rawValue
        };
    }

    private static string[] GetRequiredHeaders(string importType)
    {
        return importType switch
        {
            "Students" => ["AdmissionNumber", "FirstName", "LastName", "Class", "Section"],
            "Staff" => ["EmployeeCode", "FirstName", "LastName", "Email", "Mobile"],
            "Guardians" => ["Mobile", "FirstName", "LastName"],
            _ => []
        };
    }

    private static bool IsValidDate(string val)
    {
        string[] formats = ["yyyy-MM-dd", "dd-MM-yyyy", "yyyy/MM/dd", "dd/MM/yyyy"];
        return DateTime.TryParseExact(val, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }

    private static bool IsValidMobile(string val)
    {
        var cleaned = val.Replace(" ", "", StringComparison.Ordinal).Replace("-", "", StringComparison.Ordinal);
        return IndianPhoneRegex().IsMatch(cleaned);
    }

    private static bool IsValidEmail(string val)
    {
        return EmailRegex().IsMatch(val);
    }

    private static List<string> ParseCsvLine(string line)
    {
        var tokens = new List<string>();
        var inQuotes = false;
        var token = new StringBuilder();

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];

            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    token.Append('"');
                    i++; // skip escaped quote
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                tokens.Add(token.ToString().Trim());
                token.Clear();
            }
            else
            {
                token.Append(c);
            }
        }

        tokens.Add(token.ToString().Trim());
        return tokens;
    }

    [GeneratedRegex(@"^(\+91)?[6-9]\d{9}$")]
    private static partial Regex IndianPhoneRegex();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();
}
