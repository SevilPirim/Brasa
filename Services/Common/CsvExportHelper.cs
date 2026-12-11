// File: Services/Common/CsvExportHelper.cs
using System;
using System.Collections.Generic;
using System.Text;

namespace Brasa.Services.Common;

/// <summary>
/// Shared UTF-8 BOM CSV formatting utilities with spreadsheet formula-injection protection.
/// </summary>
public static class CsvExportHelper
{
    /// <summary>
    /// Escapes a single CSV cell value and prefixes potentially executable leading characters
    /// (<c>=</c>, <c>+</c>, <c>-</c>, <c>@</c>, tab, CR, LF, or whitespace-prefixed formulas)
    /// with an apostrophe to prevent spreadsheet formula injection.
    /// </summary>
    public static string EscapeCell(string? rawValue)
    {
        string value = rawValue ?? string.Empty;
        string trimmedStart = value.TrimStart();
        if (value.Length > 0 &&
            (value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' or '\n' ||
             (trimmedStart.Length > 0 && trimmedStart[0] is '=' or '+' or '-' or '@')))
        {
            value = "'" + value;
        }

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    /// <summary>
    /// Renders a CSV table with UTF-8 Byte Order Mark preamble for clean Excel/LibreOffice UTF-8 import.
    /// </summary>
    public static byte[] BuildUtf8BomCsv(
        IReadOnlyList<string> headers,
        IEnumerable<IReadOnlyList<string?>> rows)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(rows);

        var sb = new StringBuilder();
        for (int i = 0; i < headers.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(',');
            }
            sb.Append(EscapeCell(headers[i]));
        }
        sb.AppendLine();

        foreach (IReadOnlyList<string?> row in rows)
        {
            for (int i = 0; i < row.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(',');
                }
                sb.Append(EscapeCell(row[i]));
            }
            sb.AppendLine();
        }

        byte[] preamble = Encoding.UTF8.GetPreamble();
        byte[] content = Encoding.UTF8.GetBytes(sb.ToString());
        byte[] result = new byte[preamble.Length + content.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(content, 0, result, preamble.Length, content.Length);
        return result;
    }
}
