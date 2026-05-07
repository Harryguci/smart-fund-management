// ── Benchmark Indices ────────────────────────────────────────
export interface BenchmarkIndexData {
  key: string;
  symbol: string;
  displayName: string;
  lastPrice: number;
  changePercent: number;
  sparklinePoints: number[];
}

export const BENCHMARK_INDICES: BenchmarkIndexData[] = [
  {
    key: "vnindex",
    symbol: "VNINDEX",
    displayName: "VN-Index",
    lastPrice: 1287.45,
    changePercent: 0.82,
    sparklinePoints: [
      1268, 1272, 1265, 1270, 1278, 1283, 1279, 1285, 1287.45,
    ],
  },
  {
    key: "hnxindex",
    symbol: "HNXINDEX",
    displayName: "HNX-Index",
    lastPrice: 243.16,
    changePercent: -0.31,
    sparklinePoints: [
      246, 245, 244.2, 243.8, 244.5, 243.2, 242.8, 243.5, 243.16,
    ],
  },
  {
    key: "sp500",
    symbol: "SP500",
    displayName: "S&P 500",
    lastPrice: 5721.3,
    changePercent: 1.24,
    sparklinePoints: [
      5630, 5650, 5640, 5660, 5680, 5700, 5715, 5720, 5721.3,
    ],
  },
  {
    key: "dowjones",
    symbol: "DJI",
    displayName: "Dow Jones",
    lastPrice: 42185.9,
    changePercent: 0.56,
    sparklinePoints: [
      41920, 41950, 42010, 42080, 42100, 42150, 42160, 42180, 42185.9,
    ],
  },
];

// ── Public Fund Snapshots ────────────────────────────────────
export interface FundSnapshot {
  fundId: string;
  name: string;
  code: string;
  currency: string;
  nav: number;
  navDate: string;
  aum: number;
  aumChange1d: number;
  cashPercentage: number;
  investorCount: number;
  status: "active" | "closed" | "pending";
  category: string;
  navHistory: { date: string; nav: number }[];
}

export const PUBLIC_FUNDS: FundSnapshot[] = [
  {
    fundId: "fund-alpha-growth",
    name: "Alpha Growth Fund",
    code: "AGF",
    currency: "USD",
    nav: 24.56,
    navDate: "2026-05-06",
    aum: 842_000_000,
    aumChange1d: 1.24,
    cashPercentage: 12.5,
    investorCount: 3421,
    status: "active",
    category: "Equity Growth",
    navHistory: [
      { date: "2025-11", nav: 21.8 },
      { date: "2025-12", nav: 22.3 },
      { date: "2026-01", nav: 22.1 },
      { date: "2026-02", nav: 22.9 },
      { date: "2026-03", nav: 23.5 },
      { date: "2026-04", nav: 24.1 },
      { date: "2026-05", nav: 24.56 },
    ],
  },
  {
    fundId: "fund-liquid-value",
    name: "Liquid Value Fund",
    code: "LVF",
    currency: "USD",
    nav: 18.32,
    navDate: "2026-05-06",
    aum: 1_240_000_000,
    aumChange1d: 0.45,
    cashPercentage: 8.2,
    investorCount: 5123,
    status: "active",
    category: "Value Equity",
    navHistory: [
      { date: "2025-11", nav: 17.4 },
      { date: "2025-12", nav: 17.6 },
      { date: "2026-01", nav: 17.8 },
      { date: "2026-02", nav: 17.5 },
      { date: "2026-03", nav: 18.0 },
      { date: "2026-04", nav: 18.2 },
      { date: "2026-05", nav: 18.32 },
    ],
  },
  {
    fundId: "fund-asia-pac",
    name: "Asia-Pacific Opportunities",
    code: "APO",
    currency: "USD",
    nav: 32.78,
    navDate: "2026-05-06",
    aum: 420_000_000,
    aumChange1d: -0.38,
    cashPercentage: 15.0,
    investorCount: 1876,
    status: "active",
    category: "Regional Equity",
    navHistory: [
      { date: "2025-11", nav: 33.5 },
      { date: "2025-12", nav: 33.8 },
      { date: "2026-01", nav: 33.2 },
      { date: "2026-02", nav: 32.9 },
      { date: "2026-03", nav: 33.1 },
      { date: "2026-04", nav: 32.5 },
      { date: "2026-05", nav: 32.78 },
    ],
  },
  {
    fundId: "fund-fixed-income",
    name: "Stable Income Bond Fund",
    code: "SIB",
    currency: "USD",
    nav: 10.84,
    navDate: "2026-05-06",
    aum: 680_000_000,
    aumChange1d: 0.12,
    cashPercentage: 5.8,
    investorCount: 2894,
    status: "active",
    category: "Fixed Income",
    navHistory: [
      { date: "2025-11", nav: 10.6 },
      { date: "2025-12", nav: 10.65 },
      { date: "2026-01", nav: 10.7 },
      { date: "2026-02", nav: 10.72 },
      { date: "2026-03", nav: 10.78 },
      { date: "2026-04", nav: 10.82 },
      { date: "2026-05", nav: 10.84 },
    ],
  },
];

// ── Sector Performance ───────────────────────────────────────
export interface SectorCell {
  id: string;
  label: string;
  changePercent: number;
  gridClass: string;
}

export const PUBLIC_SECTOR_CELLS: SectorCell[] = [
  { id: "fin", label: "Financials", changePercent: 2.1, gridClass: "col-span-1 row-span-1" },
  { id: "tech", label: "Technology", changePercent: 3.4, gridClass: "col-span-1 row-span-1" },
  { id: "energy", label: "Energy", changePercent: -0.8, gridClass: "col-span-1 row-span-1" },
  { id: "prop", label: "Real Estate", changePercent: 1.2, gridClass: "col-span-1 row-span-1" },
  { id: "cons", label: "Consumer", changePercent: 0.5, gridClass: "col-span-2 row-span-1" },
  { id: "util", label: "Utilities", changePercent: -0.3, gridClass: "col-span-1 row-span-1" },
  { id: "ind", label: "Industrials", changePercent: 1.8, gridClass: "col-span-1 row-span-1" },
  { id: "hlth", label: "Healthcare", changePercent: 0.9, gridClass: "col-span-1 row-span-1" },
  { id: "mat", label: "Materials", changePercent: -1.5, gridClass: "col-span-1 row-span-1" },
  { id: "com", label: "Commun.", changePercent: 0.2, gridClass: "col-span-1 row-span-1" },
  { id: "gold", label: "Gold & Min.", changePercent: -2.8, gridClass: "col-span-1 row-span-1" },
];

// ── Finance News ─────────────────────────────────────────────
export interface NewsArticle {
  id: string;
  title: string;
  summary: string;
  source: string;
  author?: string;
  publishedAt: string;
  ticker?: string;
  url: string;
  category: "market" | "economy" | "fund" | "regulation";
}

export const FINANCE_NEWS: NewsArticle[] = [
  {
    id: "n1",
    title: "Fed Holds Rates Steady, Signals Possible Cut in Q3",
    summary: "The Federal Reserve maintained its benchmark interest rate at 4.25-4.50% during the May meeting, while hinting at potential easing in the third quarter if inflation continues to moderate.",
    source: "Reuters",
    author: "Sarah Chen",
    publishedAt: "2026-05-06T14:30:00Z",
    ticker: "SP500",
    url: "#",
    category: "economy",
  },
  {
    id: "n2",
    title: "Vietnam Manufacturing PMI Expands for Third Consecutive Month",
    summary: "Vietnam's manufacturing sector continued its expansion trajectory with PMI reaching 52.7 in April, driven by strong export orders and increased foreign investment inflows.",
    source: "Bloomberg",
    author: "Minh Nguyen",
    publishedAt: "2026-05-06T09:15:00Z",
    ticker: "VNINDEX",
    url: "#",
    category: "market",
  },
  {
    id: "n3",
    title: "Alpha Growth Fund Reports 8.2% YTD Return",
    summary: "SmartFund's flagship Alpha Growth Fund has delivered an 8.2% year-to-date return, outperforming its benchmark by 210 basis points, the fund manager announced in its monthly fact sheet.",
    source: "SmartFund Research",
    author: "David Park",
    publishedAt: "2026-05-05T16:45:00Z",
    ticker: "AGF",
    url: "#",
    category: "fund",
  },
  {
    id: "n4",
    title: "ASEAN Capital Markets Attract Record Foreign Inflows in April",
    summary: "Foreign investors poured $3.2 billion into ASEAN equity markets in April, the highest monthly figure in three years, with Vietnam and Indonesia leading the charge.",
    source: "Financial Times",
    author: "Lisa Tran",
    publishedAt: "2026-05-05T11:30:00Z",
    url: "#",
    category: "market",
  },
  {
    id: "n5",
    title: "New Circular Enhances Transparency for Open-End Funds",
    summary: "The State Securities Commission issued a new circular requiring enhanced periodic disclosures for open-end funds, including more frequent NAV publications and portfolio holdings reporting.",
    source: "Vietnam Investment Review",
    author: "Anh Le",
    publishedAt: "2026-05-04T08:00:00Z",
    url: "#",
    category: "regulation",
  },
  {
    id: "n6",
    title: "Global Bond Yields Decline as Safe-Haven Demand Rises",
    summary: "Treasury yields fell across the curve as geopolitical uncertainties drove investors toward safe-haven assets, with the 10-year note dropping to 4.12%.",
    source: "Reuters",
    author: "James Wright",
    publishedAt: "2026-05-04T17:20:00Z",
    ticker: "SIB",
    url: "#",
    category: "economy",
  },
];

// ── Published NAV Calendar ───────────────────────────────────
export interface NavScheduleEntry {
  fundCode: string;
  fundName: string;
  nextNavDate: string;
  lastNavDate: string;
  lastNavValue: number;
}

export const NAV_SCHEDULE: NavScheduleEntry[] = [
  { fundCode: "AGF", fundName: "Alpha Growth Fund", nextNavDate: "2026-05-07", lastNavDate: "2026-05-06", lastNavValue: 24.56 },
  { fundCode: "LVF", fundName: "Liquid Value Fund", nextNavDate: "2026-05-07", lastNavDate: "2026-05-06", lastNavValue: 18.32 },
  { fundCode: "APO", fundName: "Asia-Pacific Opportunities", nextNavDate: "2026-05-08", lastNavDate: "2026-05-06", lastNavValue: 32.78 },
  { fundCode: "SIB", fundName: "Stable Income Bond Fund", nextNavDate: "2026-05-07", lastNavDate: "2026-05-06", lastNavValue: 10.84 },
];

// ── Organization Info ────────────────────────────────────────
export interface OrganizationInfo {
  name: string;
  legalName: string;
  address: string;
  phone: string;
  email: string;
  website: string;
  license: string;
  establishedYear: number;
  aum: number;
  fundCount: number;
  investorCount: number;
  description: string;
}

export const ORGANIZATION: OrganizationInfo = {
  name: "SmartFund Management",
  legalName: "SmartFund Management Company Limited",
  address: "72 Nguyen Hue Street, District 1, Ho Chi Minh City, Vietnam",
  phone: "+84 28 3829 8888",
  email: "contact@smartfund.vn",
  website: "https://smartfund.vn",
  license: "SSC License No. 123/GP-UBCK",
  establishedYear: 2020,
  aum: 3_182_000_000,
  fundCount: 4,
  investorCount: 13314,
  description:
    "SmartFund Management is a licensed asset management company dedicated to providing innovative investment solutions. Our team of experienced fund managers combines rigorous fundamental analysis with cutting-edge AI technology to deliver superior risk-adjusted returns for our investors.",

};
