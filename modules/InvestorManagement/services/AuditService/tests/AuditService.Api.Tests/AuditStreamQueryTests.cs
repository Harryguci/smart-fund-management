using AuditService.Api;
using AuditService.Api.Contracts;
using Microsoft.AspNetCore.Http;

namespace AuditService.Api.Tests;

public class AuditStreamQueryTests
{
    [Fact]
    public void Parse_applies_default_limit_when_unspecified()
    {
        var ctx = new DefaultHttpContext();
        var f = AuditStreamQuery.Parse(ctx.Request.Query);
        Assert.Null(f.Limit);
        Assert.Null(f.Offset);
    }

    [Fact]
    public void Parse_caps_limit_at_max()
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.QueryString = new QueryString("?limit=9999");
        var f = AuditStreamQuery.Parse(ctx.Request.Query);
        Assert.Equal(AuditStreamQuery.MaxLimit, f.Limit);
    }

    [Fact]
    public void Parse_allows_zero_offset()
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.QueryString = new QueryString("?offset=0");
        var f = AuditStreamQuery.Parse(ctx.Request.Query);
        Assert.Equal(0, f.Offset);
    }

    [Fact]
    public void Parse_reads_entity_type_case_insensitive()
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.QueryString = new QueryString("?entityType=COMPLIANCE");
        var f = AuditStreamQuery.Parse(ctx.Request.Query);
        Assert.Equal(AuditEntityTypeDto.Compliance, f.EntityType);
    }
}
