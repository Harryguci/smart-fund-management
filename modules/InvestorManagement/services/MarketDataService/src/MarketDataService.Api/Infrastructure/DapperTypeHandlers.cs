using System.Data;
using Dapper;

namespace MarketDataService.Api.Infrastructure;

public sealed class TimeOnlyTypeHandler : SqlMapper.TypeHandler<TimeOnly>
{
    public override void SetValue(IDbDataParameter parameter, TimeOnly value)
    {
        parameter.Value = value;
    }

    public override TimeOnly Parse(object value)
    {
        if (value is TimeOnly timeOnly)
            return timeOnly;

        if (value is TimeSpan span)
            return TimeOnly.FromTimeSpan(span);

        return TimeOnly.FromDateTime((DateTime)value);
    }
}

public sealed class DateOnlyTypeHandler : SqlMapper.TypeHandler<DateOnly>
{
    public override void SetValue(IDbDataParameter parameter, DateOnly value)
    {
        parameter.Value = value;
    }

    public override DateOnly Parse(object value)
    {
        if (value is DateOnly dateOnly)
            return dateOnly;

        if (value is DateTime dateTime)
            return DateOnly.FromDateTime(dateTime);

        if (value is string str && DateOnly.TryParse(str, out var parsed))
            return parsed;

        return DateOnly.FromDateTime(Convert.ToDateTime(value));
    }
}

