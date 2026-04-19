"use client";

import {
  createContext,
  useCallback,
  useContext,
  useMemo,
  useState,
  type ReactNode,
} from "react";

type AdminTopBarTitleContextValue = {
  titleOverride: string | null;
  setTitleOverride: (title: string | null) => void;
};

const AdminTopBarTitleContext = createContext<AdminTopBarTitleContextValue | null>(
  null,
);

export function AdminTopBarTitleProvider({ children }: { children: ReactNode }) {
  const [titleOverride, setTitleOverrideState] = useState<string | null>(null);
  const setTitleOverride = useCallback((title: string | null) => {
    setTitleOverrideState(title);
  }, []);

  const value = useMemo(
    () => ({ titleOverride, setTitleOverride }),
    [titleOverride, setTitleOverride],
  );

  return (
    <AdminTopBarTitleContext.Provider value={value}>
      {children}
    </AdminTopBarTitleContext.Provider>
  );
}

export function useOptionalAdminTopBarTitle() {
  return useContext(AdminTopBarTitleContext);
}
