using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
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

    private static readonly char[] InvisibleHeaderChars = ['\uFEFF', '\u200B', '\u200C', '\u200D', '\u2060'];

    public async Task<CsvParseResult> ParseAndValidateAsync(
        Stream csvStream,
        string importType,
        Guid tenantId,
        Guid importJobId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(csvStream);

        Stream workingStream = csvStream;
        MemoryStream? bufferedStream = null;
        if (!csvStream.CanSeek)
        {
            bufferedStream = new MemoryStream();
            await csvStream.CopyToAsync(bufferedStream, cancellationToken);
            bufferedStream.Position = 0;
            workingStream = bufferedStream;
        }

        try
        {
            var rows = await ReadRowsAsync(workingStream, importType, tenantId, importJobId, cancellationToken);
            if (rows.ErrorResult is not null)
            {
                return rows.ErrorResult;
            }

            return ValidateParsedRows(rows.Rows!, importType, tenantId, importJobId, cancellationToken);
        }
        finally
        {
            if (bufferedStream is not null)
            {
                await bufferedStream.DisposeAsync();
            }
        }
    }

    private static async Task<(List<List<string>>? Rows, CsvParseResult? ErrorResult)> ReadRowsAsync(
        Stream stream,
        string importType,
        Guid tenantId,
        Guid importJobId,
        CancellationToken cancellationToken)
    {
        if (IsZipArchiveStream(stream))
        {
            return ReadXlsxRows(stream, importType, tenantId, importJobId);
        }

        return await ReadCsvRowsAsync(stream, tenantId, importJobId, cancellationToken);
    }

    private static bool IsZipArchiveStream(Stream stream)
    {
        var startPosition = stream.Position;
        Span<byte> header = stackalloc byte[4];
        var bytesRead = stream.Read(header);
        stream.Position = startPosition;
        return bytesRead == 4 && header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04;
    }

    private static async Task<(List<List<string>>? Rows, CsvParseResult? ErrorResult)> ReadCsvRowsAsync(
        Stream stream,
        Guid tenantId,
        Guid importJobId,
        CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var lines = new List<string>();

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (line.Length > MaxLineLength)
            {
                return (null, new CsvParseResult(lines.Count, [], [
                    CreateError(tenantId, importJobId, lines.Count + 1, "File", "LINE_TOO_LONG",
                        $"Line {lines.Count + 1} exceeds maximum allowed length of {MaxLineLength} characters.")
                ]));
            }

            if (!string.IsNullOrWhiteSpace(line))
            {
                lines.Add(line);
                if (lines.Count > MaxAllowedRows + 1)
                {
                    return (null, new CsvParseResult(MaxAllowedRows + 1, [], [
                        CreateError(tenantId, importJobId, 1, "File", "MAX_ROWS_EXCEEDED",
                            $"File exceeds maximum limit of {MaxAllowedRows} rows.")
                    ]));
                }
            }
        }

        if (lines.Count == 0)
        {
            return (null, CreateEmptyFileResult(tenantId, importJobId));
        }

        var delimiter = DetectDelimiter(lines[0]);
        var parsedRows = new List<List<string>>(lines.Count);
        foreach (var line in lines)
        {
            parsedRows.Add(ParseCsvLine(line, delimiter));
        }

        return (parsedRows, null);
    }

    private static CsvParseResult ValidateParsedRows(
        List<List<string>> rows,
        string importType,
        Guid tenantId,
        Guid importJobId,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0)
        {
            return CreateEmptyFileResult(tenantId, importJobId);
        }

        var headers = rows[0].Select(CleanHeader).ToList();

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
            return new CsvParseResult(rows.Count - 1, [], errors);
        }

        var headerMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headers.Count; i++)
        {
            if (!string.IsNullOrEmpty(headers[i]))
            {
                headerMap[headers[i]] = i;
            }
        }

        var dataRowCount = rows.Count - 1;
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

        for (var rowIndex = 1; rowIndex < rows.Count; rowIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var lineTokens = rows[rowIndex];
            var rowData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var kvp in headerMap)
            {
                var val = kvp.Value < lineTokens.Count ? lineTokens[kvp.Value] : string.Empty;
                // Neutralize spreadsheet formula injection per TEN-008
                rowData[kvp.Key] = CsvSanitizer.Neutralize(val);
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

    private static CsvParseResult CreateEmptyFileResult(Guid tenantId, Guid importJobId)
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

    private static string CleanHeader(string header)
    {
        if (string.IsNullOrEmpty(header))
        {
            return string.Empty;
        }

        return header.Trim().Trim(InvisibleHeaderChars).Trim();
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

    private static char DetectDelimiter(string headerLine)
    {
        var inQuotes = false;
        var commaCount = 0;
        var semicolonCount = 0;
        var tabCount = 0;

        for (var i = 0; i < headerLine.Length; i++)
        {
            var c = headerLine[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < headerLine.Length && headerLine[i + 1] == '"')
                {
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (!inQuotes)
            {
                if (c == ',') commaCount++;
                else if (c == ';') semicolonCount++;
                else if (c == '\t') tabCount++;
            }
        }

        if (commaCount > 0)
        {
            return ',';
        }

        if (semicolonCount > 0 || tabCount > 0)
        {
            return semicolonCount >= tabCount ? ';' : '\t';
        }

        return ',';
    }

    private static List<string> ParseCsvLine(string line, char delimiter = ',')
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
            else if (c == delimiter && !inQuotes)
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

    private static (List<List<string>>? Rows, CsvParseResult? ErrorResult) ReadXlsxRows(
        Stream stream,
        string importType,
        Guid tenantId,
        Guid importJobId)
    {
        try
        {
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            var worksheetPath = ResolveWorksheetPath(archive, importType);
            if (worksheetPath is null)
            {
                return (null, new CsvParseResult(0, [], [
                    CreateError(tenantId, importJobId, 0, "File", "INVALID_FILE",
                        "Could not find a valid worksheet in the uploaded Excel (.xlsx) file.")
                ]));
            }

            var sheetEntry = archive.GetEntry(worksheetPath);
            if (sheetEntry is null)
            {
                return (null, new CsvParseResult(0, [], [
                    CreateError(tenantId, importJobId, 0, "File", "INVALID_FILE",
                        "The target worksheet could not be read from the uploaded Excel (.xlsx) file.")
                ]));
            }

            var sharedStrings = ReadSharedStrings(archive);
            using var sheetStream = sheetEntry.Open();
            var sheetDoc = LoadSafeXml(sheetStream);
            var ns = sheetDoc.Root?.Name.Namespace ?? XNamespace.None;

            var rows = new List<List<string>>();
            foreach (var rowElement in sheetDoc.Descendants(ns + "row"))
            {
                var rowValues = ExtractXlsxRowValues(rowElement, ns, sharedStrings);
                if (rowValues.All(string.IsNullOrWhiteSpace))
                {
                    continue;
                }

                rows.Add(rowValues);
                if (rows.Count > MaxAllowedRows + 1)
                {
                    return (null, new CsvParseResult(MaxAllowedRows + 1, [], [
                        CreateError(tenantId, importJobId, 1, "File", "MAX_ROWS_EXCEEDED",
                            $"File exceeds maximum limit of {MaxAllowedRows} rows.")
                    ]));
                }
            }

            if (rows.Count == 0)
            {
                return (null, CreateEmptyFileResult(tenantId, importJobId));
            }

            return (rows, null);
        }
        catch (Exception ex) when (ex is InvalidDataException or XmlException)
        {
            return (null, new CsvParseResult(0, [], [
                CreateError(tenantId, importJobId, 0, "File", "INVALID_FILE",
                    "The uploaded file is not a valid CSV or Excel (.xlsx) file.")
            ]));
        }
    }

    private static string? ResolveWorksheetPath(ZipArchive archive, string importType)
    {
        var workbookEntry = archive.GetEntry("xl/workbook.xml");
        var relsEntry = archive.GetEntry("xl/_rels/workbook.xml.rels");
        if (workbookEntry is null || relsEntry is null)
        {
            return archive.GetEntry("xl/worksheets/sheet1.xml") is not null
                ? "xl/worksheets/sheet1.xml"
                : null;
        }

        using var relsStream = relsEntry.Open();
        var relsDoc = LoadSafeXml(relsStream);
        var relMap = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var rel in relsDoc.Root?.Elements() ?? [])
        {
            var id = rel.Attribute("Id")?.Value;
            var target = rel.Attribute("Target")?.Value;
            if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(target))
            {
                var normalized = target.TrimStart('/');
                if (!normalized.StartsWith("xl/", StringComparison.OrdinalIgnoreCase))
                {
                    normalized = $"xl/{normalized}";
                }

                relMap[id] = normalized;
            }
        }

        using var wbStream = workbookEntry.Open();
        var wbDoc = LoadSafeXml(wbStream);
        var ns = wbDoc.Root?.Name.Namespace ?? XNamespace.None;
        XNamespace rNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

        var sheets = wbDoc.Descendants(ns + "sheet")
            .Select(s => (
                Name: s.Attribute("name")?.Value ?? string.Empty,
                RelId: s.Attribute(rNs + "id")?.Value ?? string.Empty))
            .Where(s => relMap.ContainsKey(s.RelId))
            .ToList();

        if (sheets.Count == 0)
        {
            return null;
        }

        var exactMatch = sheets.FirstOrDefault(s =>
            s.Name.Equals(importType, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(exactMatch.RelId))
        {
            return relMap[exactMatch.RelId];
        }

        var firstDataSheet = sheets.FirstOrDefault(s =>
            !s.Name.Equals("Instructions", StringComparison.OrdinalIgnoreCase));
        var chosen = !string.IsNullOrEmpty(firstDataSheet.RelId) ? firstDataSheet : sheets[0];
        return relMap[chosen.RelId];
    }

    private static List<string> ReadSharedStrings(ZipArchive archive)
    {
        var sharedStrings = new List<string>();
        var entry = archive.GetEntry("xl/sharedStrings.xml");
        if (entry is null)
        {
            return sharedStrings;
        }

        using var stream = entry.Open();
        var doc = LoadSafeXml(stream);
        var ns = doc.Root?.Name.Namespace ?? XNamespace.None;
        foreach (var si in doc.Descendants(ns + "si"))
        {
            var text = string.Concat(si.Descendants(ns + "t").Select(t => t.Value));
            sharedStrings.Add(text);
        }

        return sharedStrings;
    }

    private static List<string> ExtractXlsxRowValues(XElement rowElement, XNamespace ns, List<string> sharedStrings)
    {
        var rowValues = new List<string>();
        var nextColumnIndex = 0;

        foreach (var cell in rowElement.Elements(ns + "c"))
        {
            var cellRef = cell.Attribute("r")?.Value;
            var colIndex = !string.IsNullOrEmpty(cellRef)
                ? GetColumnIndexFromCellRef(cellRef)
                : nextColumnIndex;

            while (rowValues.Count <= colIndex)
            {
                rowValues.Add(string.Empty);
            }

            rowValues[colIndex] = ReadCellValue(cell, ns, sharedStrings).Trim();
            nextColumnIndex = colIndex + 1;
        }

        return rowValues;
    }

    private static string ReadCellValue(XElement cell, XNamespace ns, List<string> sharedStrings)
    {
        var cellType = cell.Attribute("t")?.Value;
        if (cellType == "inlineStr")
        {
            return string.Concat(cell.Descendants(ns + "t").Select(t => t.Value));
        }

        var rawValue = cell.Element(ns + "v")?.Value ?? string.Empty;
        if (cellType == "s" && int.TryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index))
        {
            return index >= 0 && index < sharedStrings.Count ? sharedStrings[index] : string.Empty;
        }

        if (cellType == "b")
        {
            return rawValue == "1" ? "TRUE" : "FALSE";
        }

        return rawValue;
    }

    private static int GetColumnIndexFromCellRef(string cellReference)
    {
        var index = 0;
        foreach (var c in cellReference)
        {
            if (c is >= 'A' and <= 'Z')
            {
                index = (index * 26) + (c - 'A' + 1);
            }
            else if (c is >= 'a' and <= 'z')
            {
                index = (index * 26) + (c - 'a' + 1);
            }
            else
            {
                break;
            }
        }

        return Math.Max(0, index - 1);
    }

    private static XDocument LoadSafeXml(Stream stream)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };
        using var reader = XmlReader.Create(stream, settings);
        return XDocument.Load(reader);
    }

    [GeneratedRegex(@"^(\+91)?[6-9]\d{9}$")]
    private static partial Regex IndianPhoneRegex();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();
}
