"use client";

import * as React from "react";
import dynamic from "next/dynamic";
import { useTranslations } from "next-intl";
import { Select, Switch, Slider, Button, Tag, Space, Card } from "antd";
import { useFundsSummary } from "@/features/admin-ops/queries/use-funds-summary";
import { useFundRagDocuments } from "@/features/admin-ops/queries/use-fund-rag";
import {
  Play,
  Square,
  RotateCcw,
  Maximize,
  Layers,
  Settings,
  Activity,
  FileText,
  Database,
  Search,
  BrainCircuit,
  Info,
  TrendingUp,
  ShieldCheck,
  Globe,
  Compass
} from "lucide-react";

const EtlSimulatorGraph = dynamic(
  () => import("@/features/admin-ops/components/etl-simulator-graph"),
  { ssr: false }
);

// Helper: Cosine Similarity between two numeric vectors
function cosineSimilarity(a: number[], b: number[]): number {
  if (a.length !== b.length) return 0;
  let dotProduct = 0;
  let normA = 0;
  let normB = 0;
  for (let i = 0; i < a.length; i++) {
    dotProduct += a[i] * b[i];
    normA += a[i] * a[i];
    normB += b[i] * b[i];
  }
  if (normA === 0 || normB === 0) return 0;
  return dotProduct / (Math.sqrt(normA) * Math.sqrt(normB));
}

// Colors matching our custom graph
const COLORS = {
  liquidity: "#10b981",   // Teal (Finance & Flows)
  compliance: "#f59e0b",  // Amber (Compliance & Risk)
  market: "#3b82f6",      // Blue (Market & News)
  strategy: "#8b5cf6",    // Violet (Strategy & Advisory)
  document: "#06b6d4",    // Cyan (Source PDF Document)
  system: "#94a3b8"       // Gray (System logs/config)
};

// Generate base cluster centroids (32-dimensions)
const CENTROIDS = {
  liquidity: [1, 1, 0, 0, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 1, 0, 1, 0, 0, 0, 0, 1],
  compliance: [0, 0, 1, 1, 0, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0],
  market: [0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 1, 0, 1, 0, 0, 0, 0, 0, 0],
  strategy: [0, 0, 0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0, 1, 1, 0, 0, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 0],
  system: [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]
};

// Generates a 32-dim vector for a node based on its topic with small randomized noise
function generateVector(topic: keyof typeof CENTROIDS): number[] {
  const base = CENTROIDS[topic];
  return base.map((val) => {
    // Add tiny noise so nodes in the same cluster are extremely close but not identical
    const noise = (Math.random() - 0.5) * 0.28;
    return Math.max(-1.0, Math.min(1.0, val + noise));
  });
}

function generateEmbeddingSpace(documents: any[] = []) {
  // Pre-loaded embedding nodes representing standard business documents/data
  const nodes: any[] = [
    // Topic: Liquidity & Cash Flows (liquidity)
    {
      id: "liq_1",
      name: "Cash Flow Forecasting",
      topic: "liquidity",
      content: "Predictive engine analyzes cash inflows, subscriptions, and redemptions to generate a 30-day liquidity horizon alert checklist.",
      vector: generateVector("liquidity"),
      isActive: true
    },
    {
      id: "liq_2",
      name: "Liquidity Alert Thresholds",
      topic: "liquidity",
      content: "Triggers automated Slack and SMS warnings when the fund's liquid assets drop below 15% of AUM.",
      vector: generateVector("liquidity"),
      isActive: true
    },
    {
      id: "liq_3",
      name: "NAV Calculation Engine",
      topic: "liquidity",
      content: "Nightly scheduler aggregates portfolio balances, interest accruals, and transaction logs to compute Net Asset Value per share.",
      vector: generateVector("liquidity"),
      isActive: true
    },
    {
      id: "liq_4",
      name: "Illiquid Valuations Update",
      topic: "liquidity",
      content: "Allows specialists to manually upload appraisals for illiquid properties and private shares to adjust fund capital balances.",
      vector: generateVector("liquidity"),
      isActive: true
    },

    // Topic: Compliance & Risk (compliance)
    {
      id: "comp_1",
      name: "Concentration Limit Rules",
      topic: "compliance",
      content: "Compliance rules restrict single-issuer exposure to 10% of total fund value. Triggers immediate breach alert to risk managers.",
      vector: generateVector("compliance"),
      isActive: true
    },
    {
      id: "comp_2",
      name: "Risk Audit Trails",
      topic: "compliance",
      content: "System maintains immutable database logs of all manual transaction overrides, sign-offs, and compliance breach resolutions.",
      vector: generateVector("compliance"),
      isActive: true
    },
    {
      id: "comp_3",
      name: "Specialist Registration Gate",
      topic: "compliance",
      content: "Requires identity document verification and background check approval prior to granting specialist credentials.",
      vector: generateVector("compliance"),
      isActive: true
    },

    // Topic: Market & News (market)
    {
      id: "mkt_1",
      name: "Federal Reserve Rates",
      topic: "market",
      content: "FOMC announces interest rate cuts of 25 basis points, boosting bond yield curves and influencing treasury calculations.",
      vector: generateVector("market"),
      isActive: true
    },
    {
      id: "mkt_2",
      name: "S&P Index Adjustments",
      topic: "market",
      content: "Global market index shows heavy tech stock adjustments after earnings reports from major AI and microchip developers.",
      vector: generateVector("market"),
      isActive: true
    },
    {
      id: "mkt_3",
      name: "Alpha Vantage Data Feed",
      topic: "market",
      content: "Cron job retrieves 15-minute delayed stock quotes and historical close prices to update market asset spreadsheets.",
      vector: generateVector("market"),
      isActive: true
    },

    // Topic: Strategy & Advisory (strategy)
    {
      id: "strat_1",
      name: "High Growth Portfolio",
      topic: "strategy",
      content: "Investment recommendation engine suggests allocating 65% in tech equities and 35% in high-yield liquid corporate bonds.",
      vector: generateVector("strategy"),
      isActive: true
    },
    {
      id: "strat_2",
      name: "Vanguard ETF Allocator",
      topic: "strategy",
      content: "Rebalancing wizard automatically executes buy orders of Vanguard S&P 500 ETF to match target fund index weights.",
      vector: generateVector("strategy"),
      isActive: true
    },
    {
      id: "strat_3",
      name: "Tax-Lot Allocation Math",
      topic: "strategy",
      content: "System optimizes portfolio sales utilizing FIFO or Weighted Average Cost to minimize capital gains tax liabilities.",
      vector: generateVector("strategy"),
      isActive: true
    },

    // Topic: System Config / Logs (system)
    {
      id: "sys_1",
      name: "YARP Gateway Routes",
      topic: "system",
      content: "Reverse proxy routes /api/sentiment/v1/ and /api/rag/v1/ traffic directly to their respective backend services.",
      vector: generateVector("system"),
      isActive: true
    },
    {
      id: "sys_2",
      name: "Celery Task Broker",
      topic: "system",
      content: "Redis acts as the broker queue directing news crawling and vectorization background workers in SentimentAnalysisService.",
      vector: generateVector("system"),
      isActive: true
    }
  ];

  // Merge actual fund documents dynamically
  documents.forEach((doc, idx) => {
    const docId = `doc_${doc.documentId || idx}`;
    // Assign a topic category based on keywords in title
    let topic: keyof typeof CENTROIDS = "strategy";
    const titleLower = doc.title.toLowerCase();
    if (titleLower.includes("cash") || titleLower.includes("nav") || titleLower.includes("liquidity") || titleLower.includes("flow")) {
      topic = "liquidity";
    } else if (titleLower.includes("rule") || titleLower.includes("risk") || titleLower.includes("compliance") || titleLower.includes("limit")) {
      topic = "compliance";
    } else if (titleLower.includes("market") || titleLower.includes("news") || titleLower.includes("rate")) {
      topic = "market";
    } else if (titleLower.includes("system") || titleLower.includes("log") || titleLower.includes("config")) {
      topic = "system";
    }

    const vector = generateVector(topic);

    nodes.push({
      id: docId,
      name: doc.title.length > 25 ? doc.title.substring(0, 22) + "..." : doc.title,
      topic: "document",
      content: `Uploaded PDF File: ${doc.title}. Storage Location: ${doc.storagePath || "Local Store"}. Ingestion Status: ${doc.status}.`,
      vector: vector,
      isActive: doc.status === "ready",
      status: doc.status,
      docType: doc.docType || "pdf",
      uploadedAt: doc.uploadedAt,
      storagePath: doc.storagePath
    });

    // Add related chunks for parsed documents
    if (doc.status === "ready") {
      const chunk1Id = `chunk_${doc.documentId || idx}_1`;
      const chunk2Id = `chunk_${doc.documentId || idx}_2`;
      
      nodes.push({
        id: chunk1Id,
        name: `Chunk #${idx}-A`,
        topic: topic,
        content: `Segment A from document [${doc.title}]. Primary context addresses core metrics, yields, and operational parameters.`,
        vector: vector.map(v => v + (Math.random() - 0.5) * 0.1), // close to parent
        isActive: true
      });
      nodes.push({
        id: chunk2Id,
        name: `Chunk #${idx}-B`,
        topic: topic,
        content: `Segment B from document [${doc.title}]. Covers disclosure statements, audit findings, and strategy targets.`,
        vector: vector.map(v => v + (Math.random() - 0.5) * 0.1), // close to parent
        isActive: true
      });
    }
  });

  return nodes;
}

export default function AdminAiSimulatorPage() {
  const t = useTranslations("AdminAiSimulator");
  const fundsQuery = useFundsSummary();
  const [selectedFundId, setSelectedFundId] = React.useState<string | null>(null);

  React.useEffect(() => {
    if (!selectedFundId && fundsQuery.data && fundsQuery.data.length > 0) {
      setSelectedFundId(fundsQuery.data[0].fundId);
    }
  }, [selectedFundId, fundsQuery.data]);

  const { data: documents = [], isLoading: loadingDocs } = useFundRagDocuments(selectedFundId ?? undefined);

  // States
  const [simulating, setSimulating] = React.useState(true);
  const [simSpeed, setSimSpeed] = React.useState(3);
  const [particleCount, setParticleCount] = React.useState(4);
  const [similarityThreshold, setSimilarityThreshold] = React.useState(0.80);
  const [activeLayers, setActiveLayers] = React.useState({
    sources: true,     // Finance
    processors: true,  // Compliance
    chunks: true,      // Market
    vectors: true,     // Strategy
    agents: true,      // System logs
  });

  const [selectedNode, setSelectedNode] = React.useState<any | null>(null);

  const graphRef = React.useRef<any>(null);

  // 1. Generate nodes in Vector Space
  const allNodes = React.useMemo(() => {
    return generateEmbeddingSpace(documents);
  }, [documents]);

  // 2. Compute Cosine Similarity Matrix and generate edges on the fly!
  const graphData = React.useMemo(() => {
    const links: any[] = [];
    const n = allNodes.length;

    for (let i = 0; i < n; i++) {
      for (let j = i + 1; j < n; j++) {
        const u = allNodes[i];
        const v = allNodes[j];
        const similarity = cosineSimilarity(u.vector, v.vector);

        // Link nodes if their similarity exceeds the threshold
        if (similarity >= similarityThreshold) {
          links.push({
            source: u.id,
            target: v.id,
            similarity: similarity
          });
        }
      }
    }

    return { nodes: allNodes, links };
  }, [allNodes, similarityThreshold]);

  // 3. Find Nearest Neighbors of selected node
  const nearestNeighborsList = React.useMemo(() => {
    if (!selectedNode) return [];
    
    return allNodes
      .filter((n) => n.id !== selectedNode.id)
      .map((n) => {
        const similarity = cosineSimilarity(selectedNode.vector, n.vector);
        return { node: n, similarity };
      })
      .filter((neighbor) => neighbor.similarity > 0.4) // must have decent similarity
      .sort((a, b) => b.similarity - a.similarity)
      .slice(0, 4); // top 4 neighbors
  }, [selectedNode, allNodes]);

  const handleResetLayout = () => {
    if (graphRef.current) {
      allNodes.forEach((n: any) => {
        n.fx = null;
        n.fy = null;
        n.fz = null;
      });
      graphRef.current.d3ReheatSimulation();
    }
  };

  const handleZoomToFit = () => {
    if (graphRef.current) {
      graphRef.current.zoomToFit(800, 50);
    }
  };

  const toggleLayer = (key: keyof typeof activeLayers) => {
    setActiveLayers((prev) => ({ ...prev, [key]: !prev[key] }));
    if (selectedNode && selectedNode.topic === key) {
      setSelectedNode(null);
    }
  };

  // Format vector as string slice
  const formatVectorPreview = (vector: number[]) => {
    const slice = vector.slice(0, 6);
    const text = slice.map(v => v.toFixed(3)).join(", ");
    return `[${text}, ...] (${vector.length} dimensions)`;
  };

  return (
    <section className="space-y-8 flex flex-col h-[calc(100vh-140px)]">
      {/* Header */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 shrink-0">
        <div className="flex flex-col gap-1">
          <h2 className="mg-heading-lg tracking-tight">{t("title")}</h2>
          <p className="text-sm text-[var(--mg-text-secondary)]">{t("subtitle")}</p>
        </div>
        
        {/* Fund dropdown */}
        <div className="flex items-center gap-3 bg-[var(--mg-bg-subtle)] border border-[var(--mg-border-ghost)] p-3 rounded-2xl">
          <span className="text-xs font-bold text-[var(--mg-text-muted)] uppercase tracking-wider block shrink-0">
            Selected Fund:
          </span>
          <div className="sf-antd-select w-64">
            <Select
              className="w-full"
              showSearch
              placeholder={fundsQuery.isLoading ? "Loading funds..." : "Select Fund"}
              value={selectedFundId ?? undefined}
              onChange={(v) => {
                setSelectedFundId(v);
                setSelectedNode(null); // Clear selected node on fund switch
              }}
              optionFilterProp="label"
              options={(fundsQuery.data ?? []).map((f) => ({
                value: f.fundId,
                label: `${f.fundId} • ${f.name}`,
              }))}
            />
          </div>
        </div>
      </div>

      {/* Main Workspace */}
      <div className="flex flex-1 gap-6 min-h-0">
        {/* Left Space: WebGL Graph */}
        <div className="flex-1 rounded-3xl border border-[var(--mg-border-ghost)] bg-[#080c14] overflow-hidden relative shadow-inner">
          <EtlSimulatorGraph
            graphRef={graphRef}
            graphData={graphData}
            simulating={simulating}
            simSpeed={simSpeed}
            particleCount={particleCount}
            activeLayers={activeLayers}
            onSelectNode={setSelectedNode}
          />

          {/* Floating toolbar */}
          <div className="absolute top-4 left-4 z-10 flex gap-2">
            {simulating ? (
              <Button
                type="primary"
                danger
                icon={<Square className="w-4 h-4" />}
                onClick={() => setSimulating(false)}
                className="flex items-center"
              >
                {t("stopSimulation")}
              </Button>
            ) : (
              <Button
                type="primary"
                icon={<Play className="w-4 h-4" />}
                onClick={() => setSimulating(true)}
                className="flex items-center bg-emerald-600 border-emerald-500 hover:bg-emerald-500"
              >
                {t("runSimulation")}
              </Button>
            )}

            <Button
              icon={<RotateCcw className="w-4 h-4" />}
              onClick={handleResetLayout}
              className="flex items-center border-[var(--mg-border-strong)] text-white hover:text-white"
            >
              {t("resetLayout")}
            </Button>
            
            <Button
              icon={<Maximize className="w-4 h-4" />}
              onClick={handleZoomToFit}
              className="flex items-center border-[var(--mg-border-strong)] text-white hover:text-white"
            >
              {t("zoomToFit")}
            </Button>
          </div>

          <div className="absolute top-4 right-4 z-10 flex items-center gap-2 bg-black/60 backdrop-blur-md px-3 py-1.5 rounded-full border border-white/10 text-xs font-mono">
            <span className="w-2 h-2 rounded-full bg-indigo-500 animate-ping"></span>
            <span className="text-gray-300">Nodes:</span>
            <span className="text-white font-bold">{graphData.nodes.length}</span>
            <span className="text-gray-500">|</span>
            <span className="text-gray-300">Links:</span>
            <span className="text-white font-bold">{graphData.links.length}</span>
          </div>

          {loadingDocs && (
            <div className="absolute bottom-12 left-4 z-10 bg-black/60 backdrop-blur-md px-3 py-1.5 rounded-full border border-white/10 flex items-center gap-2 text-[10px] text-blue-300 font-medium">
              <Activity className="w-3 h-3 animate-spin" />
              Ingesting fund chunks...
            </div>
          )}
        </div>

        {/* Right Side: Filters, Params, Inspector */}
        <div className="w-[380px] flex flex-col gap-6 shrink-0 overflow-y-auto">
          {/* Similarity Threshold and Speed */}
          <Card
            title={
              <div className="flex items-center gap-2 text-[var(--mg-text-primary)]">
                <Settings className="w-4 h-4" />
                <span>Embedding Controller</span>
              </div>
            }
            className="mg-card !bg-[var(--mg-bg-subtle)] !border-[var(--mg-border-ghost)] shrink-0"
          >
            <div className="space-y-6">
              {/* Cosine Similarity Threshold */}
              <div className="space-y-2">
                <div className="flex justify-between text-xs">
                  <span className="text-[var(--mg-text-secondary)] font-medium">
                    {t("similarityThreshold")}
                  </span>
                  <span className="text-indigo-400 font-mono font-bold">
                    &ge; {similarityThreshold.toFixed(2)}
                  </span>
                </div>
                <Slider
                  min={0.70}
                  max={0.98}
                  step={0.01}
                  value={similarityThreshold}
                  onChange={setSimilarityThreshold}
                  tooltip={{ formatter: (v) => `Cosine Similarity \u2265 ${v}` }}
                />
                <div className="text-[10px] text-[var(--mg-text-muted)] leading-relaxed">
                  Higher thresholds isolate semantic groups. Lower thresholds connect broader context lines.
                </div>
              </div>

              {/* Pulse Speed and Particle Count */}
              <div className="border-t border-[var(--mg-border-ghost)] pt-4 space-y-4">
                <div className="space-y-2">
                  <div className="flex justify-between text-xs">
                    <span className="text-[var(--mg-text-secondary)]">{t("simSpeed")}</span>
                    <span className="text-amber-400 font-mono font-bold">{simSpeed}x</span>
                  </div>
                  <Slider
                    min={1}
                    max={10}
                    value={simSpeed}
                    onChange={setSimSpeed}
                    disabled={!simulating}
                  />
                </div>

                <div className="space-y-2">
                  <div className="flex justify-between text-xs">
                    <span className="text-[var(--mg-text-secondary)]">{t("particleCount")}</span>
                    <span className="text-emerald-400 font-mono font-bold">{particleCount} / edge</span>
                  </div>
                  <Slider
                    min={1}
                    max={10}
                    value={particleCount}
                    onChange={setParticleCount}
                    disabled={!simulating}
                  />
                </div>
              </div>
            </div>
          </Card>

          {/* Topic Filters */}
          <Card
            title={
              <div className="flex items-center gap-2 text-[var(--mg-text-primary)]">
                <Layers className="w-4 h-4" />
                <span>{t("filters")}</span>
              </div>
            }
            className="mg-card !bg-[var(--mg-bg-subtle)] !border-[var(--mg-border-ghost)] shrink-0"
          >
            <div className="space-y-4">
              <div className="flex items-center justify-between">
                <span className="text-xs text-[var(--mg-text-secondary)] flex items-center gap-2">
                  <TrendingUp className="w-3.5 h-3.5" style={{ color: COLORS.liquidity }} />
                  {t("toggleSources")}
                </span>
                <Switch size="small" checked={activeLayers.sources} onChange={() => toggleLayer("sources")} />
              </div>
              
              <div className="flex items-center justify-between">
                <span className="text-xs text-[var(--mg-text-secondary)] flex items-center gap-2">
                  <ShieldCheck className="w-3.5 h-3.5" style={{ color: COLORS.compliance }} />
                  {t("toggleProcessors")}
                </span>
                <Switch size="small" checked={activeLayers.processors} onChange={() => toggleLayer("processors")} />
              </div>

              <div className="flex items-center justify-between">
                <span className="text-xs text-[var(--mg-text-secondary)] flex items-center gap-2">
                  <Globe className="w-3.5 h-3.5" style={{ color: COLORS.market }} />
                  {t("toggleChunks")}
                </span>
                <Switch size="small" checked={activeLayers.chunks} onChange={() => toggleLayer("chunks")} />
              </div>

              <div className="flex items-center justify-between">
                <span className="text-xs text-[var(--mg-text-secondary)] flex items-center gap-2">
                  <Compass className="w-3.5 h-3.5" style={{ color: COLORS.strategy }} />
                  {t("toggleVectors")}
                </span>
                <Switch size="small" checked={activeLayers.vectors} onChange={() => toggleLayer("vectors")} />
              </div>

              <div className="flex items-center justify-between">
                <span className="text-xs text-[var(--mg-text-secondary)] flex items-center gap-2">
                  <Activity className="w-3.5 h-3.5" style={{ color: COLORS.system }} />
                  {t("toggleAgents")}
                </span>
                <Switch size="small" checked={activeLayers.agents} onChange={() => toggleLayer("agents")} />
              </div>
            </div>
          </Card>

          {/* Embedding Inspector Drawer */}
          <div className="flex-1 min-h-[280px] flex flex-col">
            <Card
              title={
                <div className="flex items-center gap-2 text-[var(--mg-text-primary)]">
                  <Info className="w-4 h-4" />
                  <span>{t("inspectNode")}</span>
                </div>
              }
              className="mg-card !bg-[var(--mg-bg-subtle)] !border-[var(--mg-border-ghost)] flex-1 flex flex-col"
              bodyStyle={{ flex: 1, display: "flex", flexDirection: "column", overflowY: "auto" }}
            >
              {selectedNode ? (
                <div className="space-y-4 text-xs flex-1">
                  <div className="flex items-start justify-between gap-2">
                    <span className="text-[14px] font-bold text-white tracking-tight leading-tight">
                      {selectedNode.name}
                    </span>
                    <Tag color="purple" className="capitalize shrink-0">
                      {selectedNode.topic}
                    </Tag>
                  </div>

                  <div className="border-t border-[var(--mg-border-ghost)] pt-3 space-y-2">
                    <div className="flex justify-between">
                      <span className="text-[var(--mg-text-muted)]">ID:</span>
                      <span className="font-mono text-gray-300 select-all">{selectedNode.id}</span>
                    </div>

                    {selectedNode.uploadedAt && (
                      <div className="flex justify-between">
                        <span className="text-[var(--mg-text-muted)]">Uploaded:</span>
                        <span className="text-gray-300">
                          {new Date(selectedNode.uploadedAt).toLocaleString()}
                        </span>
                      </div>
                    )}
                  </div>

                  {/* Text Chunk content */}
                  <div className="border-t border-[var(--mg-border-ghost)] pt-3 space-y-1.5">
                    <span className="text-[var(--mg-text-muted)] font-bold uppercase tracking-wider block text-[10px]">
                      {t("payload")}
                    </span>
                    <div className="bg-black/40 border border-white/5 rounded-xl p-3 text-[11px] leading-relaxed text-gray-300 select-all overflow-x-auto whitespace-pre-wrap max-h-24 overflow-y-auto">
                      {selectedNode.content}
                    </div>
                  </div>

                  {/* High Dimensional Vector Preview */}
                  <div className="border-t border-[var(--mg-border-ghost)] pt-3 space-y-1.5">
                    <span className="text-[var(--mg-text-muted)] font-bold uppercase tracking-wider block text-[10px]">
                      {t("vectorPreview")}
                    </span>
                    <div className="bg-black/50 border border-white/5 rounded-xl p-2.5 text-[10px] text-indigo-300 font-mono break-all leading-normal select-all">
                      {formatVectorPreview(selectedNode.vector)}
                    </div>
                  </div>

                  {/* Nearest Semantic Neighbors */}
                  <div className="border-t border-[var(--mg-border-ghost)] pt-3 space-y-2">
                    <span className="text-[var(--mg-text-muted)] font-bold uppercase tracking-wider block text-[10px]">
                      {t("nearestNeighbors")}
                    </span>
                    {nearestNeighborsList.length > 0 ? (
                      <div className="space-y-1.5">
                        {nearestNeighborsList.map((neighbor: any, index: number) => {
                          const percentage = (neighbor.similarity * 100).toFixed(1);
                          return (
                            <div
                              key={index}
                              onClick={() => {
                                // Click to inspect neighbor
                                setSelectedNode(neighbor.node);
                              }}
                              className="flex items-center justify-between p-2 rounded-lg bg-white/5 hover:bg-white/10 cursor-pointer border border-white/5 transition-colors"
                            >
                              <span className="text-[11px] font-semibold text-gray-200 truncate max-w-[200px]">
                                {neighbor.node.name}
                              </span>
                              <span className="font-mono text-[10px] text-emerald-400 font-bold bg-emerald-500/10 px-1.5 py-0.5 rounded border border-emerald-500/20">
                                {percentage}%
                              </span>
                            </div>
                          );
                        })}
                      </div>
                    ) : (
                      <div className="text-[11px] text-[var(--mg-text-muted)] italic">
                        No other nodes meet similarity filters.
                      </div>
                    )}
                  </div>

                  {selectedNode.storagePath && (
                    <div className="border-t border-[var(--mg-border-ghost)] pt-3 space-y-1">
                      <span className="text-[var(--mg-text-muted)] font-bold uppercase tracking-wider block text-[10px]">
                        Storage URI
                      </span>
                      <span className="font-mono break-all text-blue-300/80 block select-all bg-black/30 p-2 rounded-lg border border-white/5">
                        {selectedNode.storagePath}
                      </span>
                    </div>
                  )}
                </div>
              ) : (
                <div className="flex flex-col items-center justify-center text-center p-6 text-[var(--mg-text-muted)] flex-1">
                  <Activity className="w-10 h-10 mb-3 opacity-30 text-[var(--mg-text-muted)] animate-pulse" />
                  <p className="text-xs leading-relaxed max-w-[200px]">{t("emptyLogs")}</p>
                </div>
              )}
            </Card>
          </div>
        </div>
      </div>
    </section>
  );
}
