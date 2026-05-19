"use client";

import * as React from "react";
import { useMarketSymbols } from "@/features/market-data/queries/use-market-symbols";

const MAX_SUGGESTIONS = 8;

function filterSymbolSuggestions(symbols: string[], query: string, limit = MAX_SUGGESTIONS) {
  const normalized = query.trim().toUpperCase();
  if (!normalized) return [];

  return symbols.filter((symbol) => symbol.startsWith(normalized)).slice(0, limit);
}

type SymbolAutocompleteInputProps = {
  value: string;
  onChange: (value: string) => void;
  disabled?: boolean;
  placeholder?: string;
  className?: string;
  id?: string;
  noResultsLabel?: string;
};

export function SymbolAutocompleteInput({
  value,
  onChange,
  disabled = false,
  placeholder,
  className,
  id,
  noResultsLabel,
}: SymbolAutocompleteInputProps) {
  const { data: symbols = [] } = useMarketSymbols();
  const [isOpen, setIsOpen] = React.useState(false);
  const [highlightedIndex, setHighlightedIndex] = React.useState(0);
  const containerRef = React.useRef<HTMLDivElement>(null);
  const listId = React.useId();

  const suggestions = React.useMemo(
    () => filterSymbolSuggestions(symbols, value),
    [symbols, value],
  );

  const showDropdown = isOpen && !disabled && value.trim().length > 0;

  React.useEffect(() => {
    setHighlightedIndex(0);
  }, [value, suggestions.length]);

  React.useEffect(() => {
    const handlePointerDown = (event: MouseEvent) => {
      if (!containerRef.current?.contains(event.target as Node)) {
        setIsOpen(false);
      }
    };
    document.addEventListener("mousedown", handlePointerDown);
    return () => document.removeEventListener("mousedown", handlePointerDown);
  }, []);

  const selectSuggestion = (symbol: string) => {
    onChange(symbol);
    setIsOpen(false);
  };

  const handleKeyDown = (event: React.KeyboardEvent<HTMLInputElement>) => {
    if (!showDropdown && event.key !== "ArrowDown") return;

    if (event.key === "ArrowDown") {
      event.preventDefault();
      if (!isOpen) setIsOpen(true);
      if (suggestions.length === 0) return;
      setHighlightedIndex((index) => (index + 1) % suggestions.length);
      return;
    }

    if (event.key === "ArrowUp") {
      event.preventDefault();
      if (suggestions.length === 0) return;
      setHighlightedIndex((index) => (index - 1 + suggestions.length) % suggestions.length);
      return;
    }

    if (event.key === "Enter" && showDropdown && suggestions.length > 0) {
      event.preventDefault();
      selectSuggestion(suggestions[highlightedIndex]);
      return;
    }

    if (event.key === "Escape") {
      setIsOpen(false);
    }
  };

  return (
    <div ref={containerRef} className="relative">
      <input
        id={id}
        type="text"
        value={value}
        disabled={disabled}
        placeholder={placeholder}
        className={className}
        role="combobox"
        aria-expanded={showDropdown}
        aria-controls={listId}
        aria-autocomplete="list"
        autoComplete="off"
        onChange={(event) => {
          onChange(event.target.value.toUpperCase());
          setIsOpen(true);
        }}
        onFocus={() => {
          if (value.trim()) setIsOpen(true);
        }}
        onKeyDown={handleKeyDown}
      />

      {showDropdown && (
        <ul
          id={listId}
          role="listbox"
          className="absolute left-0 right-0 top-[calc(100%+4px)] z-50 max-h-52 overflow-y-auto rounded-xl border border-[var(--mg-border)] bg-[var(--mg-bg)] py-1 shadow-lg"
        >
          {suggestions.length > 0 ? (
            suggestions.map((symbol, index) => (
              <li key={symbol} role="option" aria-selected={index === highlightedIndex}>
                <button
                  type="button"
                  className={`w-full px-4 py-2 text-left text-sm font-semibold tracking-wider transition-colors ${
                    index === highlightedIndex
                      ? "bg-[var(--mg-accent-start)]/15 text-[var(--mg-accent-start)]"
                      : "text-[var(--mg-text-primary)] hover:bg-[var(--mg-bg-subtle)]"
                  }`}
                  onMouseDown={(event) => event.preventDefault()}
                  onMouseEnter={() => setHighlightedIndex(index)}
                  onClick={() => selectSuggestion(symbol)}
                >
                  {symbol}
                </button>
              </li>
            ))
          ) : (
            <li className="px-4 py-2 text-xs text-[var(--mg-text-muted)]">
              {noResultsLabel ?? "No matching symbols"}
            </li>
          )}
        </ul>
      )}
    </div>
  );
}
