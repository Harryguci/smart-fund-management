from app.services.fund_facts_client import format_fund_admin_payload, format_client_context_dict


def test_format_fund_admin_payload_includes_known_fields():
    text = format_fund_admin_payload(
        {
            "fundId": "FUND-1",
            "name": "Growth Fund",
            "currency": "VND",
            "nav": 12345.67,
            "navDate": "2026-05-01T00:00:00Z",
            "aum": 1_000_000_000,
            "investorCount": 42,
            "status": "active",
        }
    )
    assert "FUND-1" in text
    assert "Growth Fund" in text
    assert "12345.67" in text or "12345" in text
    assert "42" in text


def test_format_client_context_dict_roundtrip():
    s = format_client_context_dict({"portfolioId": "p1", "view": "holdings"})
    assert "p1" in s
    assert "holdings" in s
