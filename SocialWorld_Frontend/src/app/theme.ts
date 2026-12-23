import { createContext, useContext } from "react";

export type ThemeMode = "system" | "light" | "dark";
export type ThemeContextValue = { mode: ThemeMode; setMode: (mode: ThemeMode) => void; resolved: "light" | "dark" };

export const ThemeContext = createContext<ThemeContextValue | null>(null);

export function useTheme() {
  const context = useContext(ThemeContext);
  if (!context) throw new Error("useTheme must be used within ThemeProvider");
  return context;
}
