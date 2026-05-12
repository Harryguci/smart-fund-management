using System.Globalization;
using System.Text;
using FundBalanceService.Api.Contracts;

namespace FundBalanceService.Api.Services;

public static class NavExportCsvRenderer
{
    public static byte[] Render(IReadOnlyList<NavHistoryEntryDto> history)
    {
        var sb = new StringBuilder();
        // BOM để Excel tương thích UTF-8
        sb.Append('\uFEFF');
        sb.AppendLine("Ngày,Trạng thái,Tổng tài sản,Tổng nợ phải trả,Cổ phần lưu hành,NAV trên mỗi cổ phần");

        foreach (var entry in history)
        {
            var date = entry.CalculationDate.ToString("yyyy-MM-dd");
            var assets = entry.TotalAssets.ToString("F2", CultureInfo.InvariantCulture);
            var liabilities = entry.TotalLiabilities.ToString("F2", CultureInfo.InvariantCulture);
            var shares = entry.OutstandingShares.ToString(CultureInfo.InvariantCulture);
            var nav = entry.NavPerShare.ToString("F6", CultureInfo.InvariantCulture);

            sb.AppendLine($"{date},{entry.Status},{assets},{liabilities},{shares},{nav}");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public static byte[] Render(IReadOnlyList<NavHistoryEntryDto> history, out string csv)
    {
        csv = Encoding.UTF8.GetString(Render(history));
        return Render(history);
    }
}
