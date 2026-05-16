from app.services.structured_context_service import _build_fund_snapshot_context


def test_build_fund_snapshot_context_includes_profit_loss_indicator():
    chunk, source = _build_fund_snapshot_context(
        {
            "fund_id": "fund-a",
            "snapshot_date": "2026-05-15",
            "nav": 101.25,
            "aum": 1000.0,
            "daily_return": 0.02,
            "week_to_date_return": None,
            "month_to_date_return": None,
            "net_fund_flow": 50.0,
            "subscription_amount": 100.0,
            "redemption_amount": 50.0,
            "cash_ratio": 8.5,
            "unrealized_pnl": None,
            "realized_pnl": None,
            "risk_flags": ["net_outflow"],
            "source_metadata": {},
        },
        1,
    )

    assert "Estimated current profit/loss indicator: 20.00" in chunk
    assert "Unrealized profit/loss: n/a" in chunk
    assert source["sourceType"] == "structured"
