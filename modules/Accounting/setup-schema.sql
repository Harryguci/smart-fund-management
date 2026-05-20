CREATE SCHEMA IF NOT EXISTS accounting;

-- Funds table
CREATE TABLE IF NOT EXISTS accounting."Funds" (
  "Id" UUID PRIMARY KEY,
  "Code" VARCHAR(32) NOT NULL,
  "Name" VARCHAR(256) NOT NULL,
  "Currency" VARCHAR(3) DEFAULT 'VND',
  "IsActive" BOOLEAN DEFAULT TRUE,
  "ExtraProperties" TEXT DEFAULT '{}',
  "ConcurrencyStamp" VARCHAR(40),
  "CreationTime" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  "CreatorId" UUID,
  "LastModificationTime" TIMESTAMPTZ,
  "LastModifierId" UUID,
  "IsDeleted" BOOLEAN DEFAULT FALSE,
  "DeleterId" UUID,
  "DeletionTime" TIMESTAMPTZ
);

-- FundShareClasses table
CREATE TABLE IF NOT EXISTS accounting."FundShareClasses" (
  "Id" UUID PRIMARY KEY,
  "FundId" UUID NOT NULL REFERENCES accounting."Funds"("Id"),
  "ClassCode" VARCHAR(32) NOT NULL,
  "ClassName" VARCHAR(256),
  "Currency" VARCHAR(3) DEFAULT 'VND',
  "InitialNav" DECIMAL(18,6) DEFAULT 10000,
  "OutstandingShares" BIGINT DEFAULT 0,
  "EffectiveDate" TIMESTAMPTZ NOT NULL,
  "IsActive" BOOLEAN DEFAULT TRUE,
  "ExtraProperties" TEXT DEFAULT '{}',
  "ConcurrencyStamp" VARCHAR(40),
  "CreationTime" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  "CreatorId" UUID,
  "LastModificationTime" TIMESTAMPTZ,
  "LastModifierId" UUID,
  "IsDeleted" BOOLEAN DEFAULT FALSE,
  "DeleterId" UUID,
  "DeletionTime" TIMESTAMPTZ
);

-- Holdings table
CREATE TABLE IF NOT EXISTS accounting."Holdings" (
  "Id" UUID PRIMARY KEY,
  "FundId" UUID NOT NULL REFERENCES accounting."Funds"("Id"),
  "SecuritySymbol" VARCHAR(16) NOT NULL,
  "SecurityType" VARCHAR(32) DEFAULT 'Stock',
  "Quantity" DECIMAL(18,6) NOT NULL DEFAULT 0,
  "CostBasis" DECIMAL(18,6),
  "HoldingDate" TIMESTAMPTZ NOT NULL,
  "ExtraProperties" TEXT DEFAULT '{}',
  "ConcurrencyStamp" VARCHAR(40),
  "CreationTime" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  "CreatorId" UUID,
  "LastModificationTime" TIMESTAMPTZ,
  "LastModifierId" UUID,
  "IsDeleted" BOOLEAN DEFAULT FALSE,
  "DeleterId" UUID,
  "DeletionTime" TIMESTAMPTZ
);

-- Liabilities table
CREATE TABLE IF NOT EXISTS accounting."Liabilities" (
  "Id" UUID PRIMARY KEY,
  "FundId" UUID NOT NULL REFERENCES accounting."Funds"("Id"),
  "LiabilityType" VARCHAR(64) NOT NULL,
  "Amount" DECIMAL(18,6) NOT NULL DEFAULT 0,
  "Currency" VARCHAR(3) DEFAULT 'VND',
  "AccruedDate" TIMESTAMPTZ NOT NULL,
  "DueDate" TIMESTAMPTZ,
  "Status" VARCHAR(32) DEFAULT 'Pending',
  "ExtraProperties" TEXT DEFAULT '{}',
  "ConcurrencyStamp" VARCHAR(40),
  "CreationTime" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  "CreatorId" UUID,
  "LastModificationTime" TIMESTAMPTZ,
  "LastModifierId" UUID,
  "IsDeleted" BOOLEAN DEFAULT FALSE,
  "DeleterId" UUID,
  "DeletionTime" TIMESTAMPTZ
);

-- Fund fee schedules (daily accrual rates)
CREATE TABLE IF NOT EXISTS accounting."FundFeeSchedules" (
  "Id" UUID PRIMARY KEY,
  "FundCode" VARCHAR(32) NOT NULL,
  "FundId" UUID,
  "ManagementFeeRateAnnual" DECIMAL(18,8) NOT NULL DEFAULT 0.0175,
  "CustodianFeeRateAnnual" DECIMAL(18,8) NOT NULL DEFAULT 0.0008,
  "AdminFeeRateAnnual" DECIMAL(18,8) NOT NULL DEFAULT 0,
  "AuditorFeeRateAnnual" DECIMAL(18,8) NOT NULL DEFAULT 0,
  "EffectiveFrom" TIMESTAMPTZ NOT NULL,
  "IsActive" BOOLEAN DEFAULT TRUE,
  "ExtraProperties" TEXT DEFAULT '{}',
  "ConcurrencyStamp" VARCHAR(40),
  "CreationTime" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  "CreatorId" UUID,
  "LastModificationTime" TIMESTAMPTZ,
  "LastModifierId" UUID,
  "IsDeleted" BOOLEAN DEFAULT FALSE,
  "DeleterId" UUID,
  "DeletionTime" TIMESTAMPTZ
);

-- MarketPrices table
CREATE TABLE IF NOT EXISTS accounting."MarketPrices" (
  "Id" UUID PRIMARY KEY,
  "Symbol" VARCHAR(16) NOT NULL,
  "Price" DECIMAL(18,6) NOT NULL,
  "Currency" VARCHAR(3) DEFAULT 'VND',
  "Source" VARCHAR(64),
  "EffectiveDate" TIMESTAMPTZ NOT NULL,
  "RetrievedAt" TIMESTAMPTZ NOT NULL,
  "ExtraProperties" TEXT DEFAULT '{}',
  "ConcurrencyStamp" VARCHAR(40),
  "CreationTime" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  "CreatorId" UUID,
  "LastModificationTime" TIMESTAMPTZ,
  "LastModifierId" UUID,
  "IsDeleted" BOOLEAN DEFAULT FALSE,
  "DeleterId" UUID,
  "DeletionTime" TIMESTAMPTZ
);

-- NavCalculations table
CREATE TABLE IF NOT EXISTS accounting."NavCalculations" (
  "Id" UUID PRIMARY KEY,
  "FundId" UUID NOT NULL REFERENCES accounting."Funds"("Id"),
  "CalculationDate" TIMESTAMPTZ NOT NULL,
  "Status" VARCHAR(32) DEFAULT 'Pending',
  "TotalAssets" DECIMAL(18,6) NOT NULL DEFAULT 0,
  "TotalLiabilities" DECIMAL(18,6) NOT NULL DEFAULT 0,
  "OutstandingShares" BIGINT NOT NULL DEFAULT 0,
  "NavPerShare" DECIMAL(18,6) NOT NULL DEFAULT 0,
  "CalculatedAt" TIMESTAMPTZ NOT NULL,
  "DetailsJson" TEXT,
  "ExtraProperties" TEXT DEFAULT '{}',
  "ConcurrencyStamp" VARCHAR(40),
  "CreationTime" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  "CreatorId" UUID,
  "LastModificationTime" TIMESTAMPTZ,
  "LastModifierId" UUID,
  "IsDeleted" BOOLEAN DEFAULT FALSE,
  "DeleterId" UUID,
  "DeletionTime" TIMESTAMPTZ
);