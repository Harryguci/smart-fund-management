using MarketDataService.Api.Infrastructure;
using MarketDataService.Api.Providers;
using Xunit;

namespace MarketDataService.Tests;

public sealed class EodDataSoapParsingTests
{
    [Fact]
    public void ParseLoginToken_reads_LoginResult_Token_attribute()
    {
        var xml = """
            <?xml version="1.0"?>
            <soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
              <soap:Body>
                <LoginResponse xmlns="https://ws.eoddata.com/Data">
                  <LoginResult Token="abc123token" />
                </LoginResponse>
              </soap:Body>
            </soap:Envelope>
            """;

        var token = EodDataSoapParsing.ParseLoginToken(xml);
        Assert.Equal("abc123token", token);
    }

    [Fact]
    public void HasSoapFault_true_when_Fault_present()
    {
        var xml = """
            <soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
              <soap:Body>
                <soap:Fault><faultstring>bad</faultstring></soap:Fault>
              </soap:Body>
            </soap:Envelope>
            """;

        Assert.True(EodDataSoapParsing.HasSoapFault(xml));
    }

    [Fact]
    public void ParseQuotes_maps_QUOTE_attributes_to_rows()
    {
        var xml = """
            <?xml version="1.0"?>
            <soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
              <soap:Body>
                <SymbolHistoryPeriodByDateRangeResponse xmlns="https://ws.eoddata.com/Data">
                  <SymbolHistoryPeriodByDateRangeResult Message="Success">
                    <QUOTE Symbol="AAPL" DateTime="2024-01-02" Open="100.5" High="101" Low="99" Close="100.25" Volume="1000" />
                    <QUOTE Symbol="AAPL" DateTime="2024-01-03" Open="100.25" High="102" Low="100" Close="101.5" Volume="2000" />
                  </SymbolHistoryPeriodByDateRangeResult>
                </SymbolHistoryPeriodByDateRangeResponse>
              </soap:Body>
            </soap:Envelope>
            """;

        var rows = EodDataSoapParsing.ParseQuotes(xml, "eoddata", "NASDAQ", "AAPL", "USD");
        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.Equal("AAPL", r.Symbol));
        Assert.All(rows, r => Assert.Equal("NASDAQ", r.Exchange));
        Assert.Equal(100.5m, rows[0].Open);
        Assert.Equal(101.5m, rows[1].Close);
        Assert.Equal(2000L, rows[1].Volume);
        Assert.Equal("USD", rows[0].Currency);
    }

    [Fact]
    public void ParseQuotes_skips_row_when_OHLC_invalid()
    {
        var xml = """
            <root>
              <QUOTE Symbol="X" DateTime="2024-01-02" Open="bad" High="1" Low="1" Close="1" />
              <QUOTE Symbol="X" DateTime="2024-01-03" Open="1" High="2" Low="0.5" Close="1.5" />
            </root>
            """;

        var rows = EodDataSoapParsing.ParseQuotes(xml, "p", "EX", "X", null);
        Assert.Single(rows);
        Assert.Equal(1.5m, rows[0].Close);
    }
}
