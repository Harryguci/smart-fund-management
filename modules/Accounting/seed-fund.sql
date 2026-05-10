-- Seed Fund for VIETNAM-GROWTH-FUND using same aggregate Id
INSERT INTO accounting."Funds" ("Id", "Code", "Name", "Currency", "IsActive", "ExtraProperties", "ConcurrencyStamp", "CreationTime", "CreatorId", "IsDeleted")
VALUES ('09483835-6576-eb5c-8813-d12e884ea788', 'VIETNAM-GROWTH-FUND', 'Vietnam Growth Fund', 'VND', TRUE, '{}', 'a1b2c3d4e5f6a7b8c9d0e1f2a3b4c5d6', NOW(), NULL, FALSE)
ON CONFLICT ("Id") DO UPDATE SET "Code" = EXCLUDED."Code", "Name" = EXCLUDED."Name";

-- Seed a Share Class: Class A with 1,000,000 outstanding shares at initial NAV 10,000
INSERT INTO accounting."FundShareClasses" ("Id", "FundId", "ClassCode", "ClassName", "Currency", "InitialNav", "OutstandingShares", "EffectiveDate", "IsActive", "ExtraProperties", "ConcurrencyStamp", "CreationTime", "CreatorId", "IsDeleted")
VALUES ('f1e2d3c4-b5a6-9780-1c2d-3e4f5a6b7c8d', '09483835-6576-eb5c-8813-d12e884ea788', 'CLASS-A', 'Class A Shares', 'VND', 10000, 1000000, '2025-01-01T00:00:00Z', TRUE, '{}', 'c1d2e3f4a5b6c7d8e9f0a1b2c3d4e5f6', NOW(), NULL, FALSE)
ON CONFLICT ("Id") DO NOTHING;

-- Seed Holdings: Cash position of 50,000,000,000 VND (50 billion)
INSERT INTO accounting."Holdings" ("Id", "FundId", "SecuritySymbol", "SecurityType", "Quantity", "CostBasis", "HoldingDate", "ExtraProperties", "ConcurrencyStamp", "CreationTime", "CreatorId", "IsDeleted")
VALUES ('a1b2c3d4-e5f6-4789-a1b2-c3d4e5f6a7b8', '09483835-6576-eb5c-8813-d12e884ea788', 'CASH-VND', 'Cash', 50000000000, NULL, CURRENT_DATE, '{}', 'b2c3d4e5f6a7b8c9d0e1f2a3b4c5d6e7', NOW(), NULL, FALSE)
ON CONFLICT ("Id") DO NOTHING;

-- Seed Holdings: Stock position 1,000,000 shares of VIC @ 40,000 (market price will come from market data)
INSERT INTO accounting."Holdings" ("Id", "FundId", "SecuritySymbol", "SecurityType", "Quantity", "CostBasis", "HoldingDate", "ExtraProperties", "ConcurrencyStamp", "CreationTime", "CreatorId", "IsDeleted")
VALUES ('b2c3d4e5-f6a7-48b8-c9d0-e1f2a3b4c5d6', '09483835-6576-eb5c-8813-d12e884ea788', 'VIC', 'Stock', 1000000, 40000, CURRENT_DATE, '{}', 'c3d4e5f6a7b8c9d0e1f2a3b4c5d6e7f8', NOW(), NULL, FALSE)
ON CONFLICT ("Id") DO NOTHING;

-- Update fund_admin_summaries with realistic summary values
UPDATE fund_balance.fund_admin_summaries
SET nav = 50000000000.00,
    aum = 100000000000.00
WHERE fund_id = 'VIETNAM-GROWTH-FUND'
  AND is_deleted = false;