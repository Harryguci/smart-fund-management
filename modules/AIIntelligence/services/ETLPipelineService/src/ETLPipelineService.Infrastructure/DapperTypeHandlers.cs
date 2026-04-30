using System.Data;
using Dapper;

namespace ETLPipelineService.Infrastructure;

public class DateOnlyTypeHandler : SqlMapper.TypeHandler<DateOnly>
{
    public override void SetValue(IDbDataParameter parameter, DateOnly value)
    {
        parameter.Value = value.ToDateTime(TimeOnly.MinValue);
    }

    public override DateOnly Parse(Object value)
    {
        if (value is DateTime dt)
        {
            return DateOnly.FromDateTime(dt);
        }
        
        if (value is DateOnly d)
        {
            return d;
        }

        return DateOnly.FromDateTime(Convert.ToDateTime(value));
    }
}
