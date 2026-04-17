"use client";

import * as React from "react";
import { useSession } from "next-auth/react";
import { MarketQuote } from "@/lib/api/market-data";

interface QuoteUpdateMessage {
  symbol: string;
  lastPrice: number;
  change: number;
  changePercent: number;
  currency: string;
  tsUtc: string;
  provider?: string;
  providerTsUtc?: string;
  sequence?: number;
  bid?: number;
  ask?: number;
  volume?: number;
}

export function useMarketQuoteStream(symbols: string[]) {
  const { data: session } = useSession();
  const [quotes, setQuotes] = React.useState<Record<string, MarketQuote>>({});
  const [connected, setConnected] = React.useState(false);
  const wsRef = React.useRef<WebSocket | null>(null);

  React.useEffect(() => {
    if (!session?.accessToken || symbols.length === 0) {
      return;
    }

    // For WebSocket, we need to construct the URL
    // Since we're using the gateway, the WebSocket endpoint is at /realtime/market-quotes
    // But WebSocket requires ws:// or wss://
    const protocol = window.location.protocol === "https:" ? "wss:" : "ws:";
    const host = window.location.host;
    const wsUrl = `${protocol}//${host}/realtime/market-quotes`;
    
    const ws = new WebSocket(wsUrl);
    wsRef.current = ws;

    ws.onopen = () => {
      console.log("WebSocket connected");
      setConnected(true);
      
      // Subscribe to symbols
      ws.send(JSON.stringify({
        type: "subscribe",
        symbols: symbols.map(s => s.toUpperCase())
      }));
    };

    ws.onmessage = (event) => {
      try {
        const data = JSON.parse(event.data);
        if (data.type === "QuoteUpdated") {
          const quoteUpdate: QuoteUpdateMessage = data.payload;
          setQuotes(prev => ({
            ...prev,
            [quoteUpdate.symbol]: {
              symbol: quoteUpdate.symbol,
              lastPrice: quoteUpdate.lastPrice,
              change: quoteUpdate.change,
              changePercent: quoteUpdate.changePercent,
              currency: quoteUpdate.currency,
              tsUtc: quoteUpdate.tsUtc,
              provider: quoteUpdate.provider ?? "realtime",
              providerTsUtc: quoteUpdate.providerTsUtc,
              sequence: quoteUpdate.sequence,
              bid: quoteUpdate.bid,
              ask: quoteUpdate.ask,
              volume: quoteUpdate.volume,
            }
          }));
        } else if (data.type === "SubscriptionConfirmed") {
          console.log("Subscription confirmed for", data.symbols);
        }
      } catch (error) {
        console.error("Failed to parse WebSocket message", error);
      }
    };

    ws.onerror = (error) => {
      console.error("WebSocket error", error);
      setConnected(false);
    };

    ws.onclose = () => {
      console.log("WebSocket disconnected");
      setConnected(false);
    };

    return () => {
      if (ws.readyState === WebSocket.OPEN) {
        ws.close();
      }
    };
  }, [session?.accessToken, symbols]);

  const subscribe = React.useCallback((newSymbols: string[]) => {
    if (wsRef.current?.readyState === WebSocket.OPEN) {
      wsRef.current.send(JSON.stringify({
        type: "subscribe",
        symbols: newSymbols.map(s => s.toUpperCase())
      }));
    }
  }, []);

  const unsubscribe = React.useCallback((symbolsToRemove: string[]) => {
    if (wsRef.current?.readyState === WebSocket.OPEN) {
      wsRef.current.send(JSON.stringify({
        type: "unsubscribe",
        symbols: symbolsToRemove.map(s => s.toUpperCase())
      }));
    }
  }, []);

  return {
    quotes,
    connected,
    subscribe,
    unsubscribe,
  };
}
