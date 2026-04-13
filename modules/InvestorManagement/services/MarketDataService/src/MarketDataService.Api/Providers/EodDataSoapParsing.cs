using System.Globalization;
using System.Xml.Linq;
using MarketDataService.Api.Infrastructure;

namespace MarketDataService.Api.Providers;

internal static class EodDataSoapParsing
{
    internal static string? ParseLoginToken(string xml)
    {
        var doc = XDocument.Parse(xml);
        var login = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "LoginResult")
                    ?? doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "LOGINRESPONSE");
        return login?.Attribute("Token")?.Value;
    }

    internal static string? ParseResultMessage(string xml)
    {
        var doc = XDocument.Parse(xml);
        foreach (var name in new[] { "SymbolHistoryPeriodByDateRangeResult", "SymbolHistoryResult", "SymbolHistoryResponse" })
        {
            var el = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == name);
            var msg = el?.Attribute("Message")?.Value;
            if (!string.IsNullOrWhiteSpace(msg)) return msg;
        }

        return null;
    }

    internal static bool HasSoapFault(string xml) =>
        XDocument.Parse(xml).Descendants().Any(e => e.Name.LocalName == "Fault");

    internal static IReadOnlyList<EodBarRow> ParseQuotes(
        string xml,
        string provider,
        string exchange,
        string symbol,
        string? currency)
    {
        var doc = XDocument.Parse(xml);
        var sym = symbol.Trim().ToUpperInvariant();
        var ex = exchange.Trim().ToUpperInvariant();
        var list = new List<EodBarRow>();

        foreach (var q in doc.Descendants().Where(e => e.Name.LocalName == "QUOTE"))
        {
            var qSym = (q.Attribute("Symbol")?.Value ?? "").Trim().ToUpperInvariant();
            if (qSym.Length > 0 && !string.Equals(qSym, sym, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var dtRaw = q.Attribute("DateTime")?.Value;
            if (string.IsNullOrWhiteSpace(dtRaw)) continue;
            if (!DateTime.TryParse(dtRaw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dt))
            {
                continue;
            }

            var barDate = DateTime.SpecifyKind(dt.Date, DateTimeKind.Utc);
            var sourceTs = new DateTimeOffset(DateTime.SpecifyKind(dt, DateTimeKind.Utc), TimeSpan.Zero);

            if (!TryParseDecimal(q.Attribute("Open")?.Value, out var o)
                || !TryParseDecimal(q.Attribute("High")?.Value, out var h)
                || !TryParseDecimal(q.Attribute("Low")?.Value, out var l)
                || !TryParseDecimal(q.Attribute("Close")?.Value, out var c))
            {
                continue;
            }

            long? vol = null;
            var vRaw = q.Attribute("Volume")?.Value;
            if (!string.IsNullOrWhiteSpace(vRaw) && long.TryParse(vRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var vv))
            {
                vol = vv;
            }

            list.Add(new EodBarRow
            {
                Provider = provider,
                Exchange = ex,
                Symbol = sym,
                BarDate = barDate,
                Open = o,
                High = h,
                Low = l,
                Close = c,
                Volume = vol,
                Currency = currency,
                SourceTsUtc = sourceTs
            });
        }

        return list;
    }

    private static bool TryParseDecimal(string? raw, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        return decimal.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }
}
