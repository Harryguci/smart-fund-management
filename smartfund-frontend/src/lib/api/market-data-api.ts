import { api } from '../api-base';

export interface MarketSymbol {
  symbol: string;
  isActive: boolean;
  pollingTier: string;
  createdAt: string;
}

export interface SchedulerSettings {
  pollingIntervalSeconds: number;
  startTimeUtc: string;
  endTimeUtc: string;
  ignoredDates: string[];
  ignoredDaysOfWeek: number[];
  updatedAt: string;
}

export interface UpdateSchedulerRequest {
  pollingIntervalSeconds?: number;
  startTimeUtc?: string;
  endTimeUtc?: string;
  ignoredDates?: string[];
  ignoredDaysOfWeek?: number[];
}

export const marketDataApi = {
  // Symbols
  getSymbols: async () => {
    const response = await api.get<MarketSymbol[]>('/market-data/api/v1/symbols');
    return response.data;
  },
  upsertSymbol: async (symbol: string, isActive: boolean, tier: string = 'default') => {
    const response = await api.post('/market-data/api/v1/symbols', { symbol, isActive, pollingTier: tier });
    return response.data;
  },
  deleteSymbol: async (symbol: string) => {
    await api.delete(`/market-data/api/v1/symbols/${symbol}`);
  },

  // Scheduler
  getSchedulerSettings: async () => {
    const response = await api.get<SchedulerSettings>('/market-data/api/v1/scheduler/settings');
    return response.data;
  },
  updateSchedulerSettings: async (settings: UpdateSchedulerRequest) => {
    const response = await api.post<SchedulerSettings>('/market-data/api/v1/scheduler/settings', settings);
    return response.data;
  },
};
