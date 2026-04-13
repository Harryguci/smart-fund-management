/** Static sector performance mock until a live sector feed exists. */

export type SectorHeatmapCell = {
  id: string;
  label: string;
  changePercent: number;
  gridClass: string;
};

export const SECTOR_HEATMAP_CELLS: SectorHeatmapCell[] = [
  { id: "tech", label: "Tech", changePercent: 2.8, gridClass: "col-span-2 row-span-2 col-start-1 row-start-1" },
  { id: "health", label: "Health", changePercent: 0.4, gridClass: "col-start-3 row-start-1" },
  { id: "consum", label: "Consum", changePercent: 0.0, gridClass: "col-start-4 row-start-1" },
  { id: "fincl", label: "Fincl", changePercent: -1.2, gridClass: "col-start-3 row-start-2" },
  { id: "utils", label: "Utils", changePercent: -3.1, gridClass: "col-start-4 row-start-2" },
  { id: "energy", label: "Energy", changePercent: 1.1, gridClass: "col-start-1 row-start-3" },
  { id: "basic", label: "Basic", changePercent: -0.2, gridClass: "col-start-2 row-start-3" },
];
