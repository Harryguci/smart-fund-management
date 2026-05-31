"use client";

import * as React from "react";
import ForceGraph3D from "react-force-graph-3d";
import * as THREE from "three";

// Colors corresponding to semantic topics (Teal, Amber, Blue, Violet, Cyan, Gray)
const COLORS = {
  liquidity: "#10b981",   // Teal (Finance & Flows)
  compliance: "#f59e0b",  // Amber (Compliance & Risk)
  market: "#3b82f6",      // Blue (Market & News)
  strategy: "#8b5cf6",    // Violet (Strategy & Advisory)
  document: "#06b6d4",    // Cyan (Source PDF Document)
  system: "#94a3b8"       // Gray (System logs/config)
};

interface EtlSimulatorGraphProps {
  graphData: {
    nodes: any[];
    links: any[];
  };
  simulating: boolean;
  simSpeed: number;
  particleCount: number;
  activeLayers: Record<string, boolean>;
  onSelectNode: (node: any) => void;
  graphRef: React.MutableRefObject<any>;
}

export default function EtlSimulatorGraph({
  graphData,
  simulating,
  simSpeed,
  particleCount,
  activeLayers,
  onSelectNode,
  graphRef,
}: EtlSimulatorGraphProps) {
  // Filter nodes & links based on activeLayers configuration
  const filteredData = React.useMemo(() => {
    const nodes = graphData.nodes.filter((node) => {
      if (node.topic === "liquidity" && !activeLayers.sources) return false;
      if (node.topic === "compliance" && !activeLayers.processors) return false;
      if (node.topic === "market" && !activeLayers.chunks) return false;
      if (node.topic === "strategy" && !activeLayers.vectors) return false;
      if (node.topic === "system" && !activeLayers.agents) return false;
      if (node.topic === "document" && !activeLayers.chunks) return false;
      return true;
    });

    const nodeIds = new Set(nodes.map((n) => n.id));
    const links = graphData.links.filter(
      (link) =>
        nodeIds.has(typeof link.source === "object" ? link.source.id : link.source) &&
        nodeIds.has(typeof link.target === "object" ? link.target.id : link.target)
    );

    return { nodes, links };
  }, [graphData, activeLayers]);

  // Memoize ThreeJS shapes to avoid recreation
  const nodeMeshMap = React.useMemo(() => new Map<string, THREE.Group>(), []);

  // Custom node mesh renderer inside 3D space
  const renderNodeMesh = React.useCallback(
    (node: any) => {
      const cacheKey = `${node.id}-${node.topic}-${node.isActive ? "active" : "inactive"}`;
      if (nodeMeshMap.has(cacheKey)) {
        return nodeMeshMap.get(cacheKey)!;
      }

      const group = new THREE.Group();

      // 1. Create Geometry based on Semantic Category
      let geometry: THREE.BufferGeometry;
      switch (node.topic) {
        case "document":
          geometry = new THREE.ConeGeometry(4, 9, 4); // Cone for Document files
          break;
        case "liquidity":
          geometry = new THREE.BoxGeometry(7, 7, 7); // Cube for Finance/Flows
          break;
        case "compliance":
          geometry = new THREE.DodecahedronGeometry(5); // Dodecahedron for Compliance/Risk
          break;
        case "market":
          geometry = new THREE.TorusGeometry(3.5, 1, 8, 16); // Ring for Market/News
          break;
        case "strategy":
          geometry = new THREE.SphereGeometry(5, 16, 16); // Sphere for Strategy/Advisory
          break;
        case "system":
          geometry = new THREE.OctahedronGeometry(5); // Octahedron for Logs/Config
          break;
        default:
          geometry = new THREE.SphereGeometry(4, 12, 12);
      }

      const color = COLORS[node.topic as keyof typeof COLORS] || "#ffffff";
      
      // Create material with glowing emissive intensity to visualize clustering active status
      const material = new THREE.MeshStandardMaterial({
        color: color,
        roughness: 0.15,
        metalness: 0.4,
        emissive: color,
        emissiveIntensity: node.isActive ? 0.8 : 0.1,
      });

      const mesh = new THREE.Mesh(geometry, material);
      group.add(mesh);

      // 2. Create Canvas-based Text Sprite for Node Label
      const canvas = document.createElement("canvas");
      canvas.width = 256;
      canvas.height = 64;
      const ctx = canvas.getContext("2d");
      if (ctx) {
        ctx.clearRect(0, 0, 256, 64);
        ctx.font = "bold 20px Inter, system-ui, sans-serif";
        
        // Semi-transparent label background
        ctx.fillStyle = "rgba(10, 15, 24, 0.8)";
        ctx.roundRect(8, 4, 240, 42, 8);
        ctx.fill();
        
        ctx.fillStyle = "#ffffff";
        ctx.textAlign = "center";
        ctx.textBaseline = "middle";
        ctx.fillText(node.name || node.id, 128, 25);
      }

      const texture = new THREE.CanvasTexture(canvas);
      const spriteMaterial = new THREE.SpriteMaterial({ map: texture, transparent: true });
      const sprite = new THREE.Sprite(spriteMaterial);
      sprite.scale.set(24, 6, 1);
      
      // Offset text above the mesh shape
      sprite.position.y = 8;
      group.add(sprite);

      nodeMeshMap.set(cacheKey, group);
      return group;
    },
    [nodeMeshMap]
  );

  // Apply custom forces on mount or when filteredData changes
  React.useEffect(() => {
    if (graphRef.current) {
      const linkForce: any = graphRef.current.d3Force("link");
      if (linkForce) {
        linkForce.distance((link: any) => {
          // Links with higher similarity pull closer together
          const sim = link.similarity || 0.8;
          return (1 - sim) * 150; // Scale distance inversely with similarity
        });
        linkForce.strength((link: any) => {
          // Stronger links have stronger spring force
          const sim = link.similarity || 0.8;
          return sim * 0.8;
        });
      }
      
      const chargeForce: any = graphRef.current.d3Force("charge");
      if (chargeForce) {
        chargeForce.strength(-60); // Moderate repulsion to make clustering distinct
      }
    }
  }, [graphRef, filteredData]);

  return (
    <div className="w-full h-full relative bg-[#060a10]">
      {/* 3D Force Graph canvas container */}
      <ForceGraph3D
        ref={graphRef}
        graphData={filteredData}
        nodeThreeObject={renderNodeMesh}
        
        // Link color represents connection strength
        linkColor={(link: any) => {
          const sim = link.similarity || 0.8;
          const alpha = Math.max(0.1, (sim - 0.7) * 3);
          return `rgba(201, 211, 228, ${alpha})`;
        }}
        // Link thickness represents connection similarity strength
        linkWidth={(link: any) => {
          const sim = link.similarity || 0.8;
          return Math.max(0.5, (sim - 0.7) * 12);
        }}
        
        // Simulated pulses flowing along similar semantic links
        linkDirectionalParticles={simulating ? particleCount : 0}
        linkDirectionalParticleSpeed={(link: any) => {
          const sim = link.similarity || 0.8;
          return sim * simSpeed * 0.003;
        }}
        linkDirectionalParticleWidth={(link: any) => {
          const sim = link.similarity || 0.8;
          return Math.max(1, (sim - 0.7) * 15);
        }}
        linkDirectionalParticleColor={(link: any) => {
          const targetTopic = link.target?.topic || "strategy";
          return COLORS[targetTopic as keyof typeof COLORS] || "#ffffff";
        }}
        
        // Interaction Handlers (Drag & Drop Pinning)
        onNodeDrag={(node: any) => {
          node.fx = node.x;
          node.fy = node.y;
          node.fz = node.z;
        }}
        onNodeDragEnd={(node: any) => {
          node.fx = node.x;
          node.fy = node.y;
          node.fz = node.z;
        }}
        onNodeClick={(node: any) => {
          onSelectNode(node);
          
          if (graphRef.current) {
            const distance = 80;
            const distRatio = 1 + distance / Math.hypot(node.x, node.y, node.z);
            graphRef.current.cameraPosition(
              { x: node.x * distRatio, y: node.y * distRatio, z: node.z * distRatio },
              node, // lookAt node
              1500  // transition ms
            );
          }
        }}
        onNodeRightClick={(node: any) => {
          // Right-click unpins a node, letting it float back into physics simulation
          node.fx = null;
          node.fy = null;
          node.fz = null;
        }}
        
        // Graph options
        showNavInfo={false}
        backgroundColor="#080c14"
      />
      
      <div className="absolute bottom-4 left-4 text-[10px] text-gray-500 pointer-events-none select-none">
        Left-click + drag to rotate | Right-click + drag to pan | Scroll to zoom | Click node to inspect/center | Right-click node to unpin
      </div>
    </div>
  );
}
