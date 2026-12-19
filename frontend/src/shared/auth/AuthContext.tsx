import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from "react";
import { apiFetch, getStoredToken, setStoredToken } from "../api/client";
import type { LoginResponse, UtilizadorInfo } from "../types";

interface AuthContextValue {
  user: UtilizadorInfo | null;
  loading: boolean;
  login: (username: string, password: string) => Promise<UtilizadorInfo>;
  logout: () => void;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<UtilizadorInfo | null>(null);
  const [loading, setLoading] = useState<boolean>(() => Boolean(getStoredToken()));

  useEffect(() => {
    const token = getStoredToken();
    if (!token) {
      setLoading(false);
      return;
    }

    apiFetch<UtilizadorInfo>("/api/auth/me")
      .then((info) => setUser(info))
      .catch(() => {
        setStoredToken(null);
        setUser(null);
      })
      .finally(() => setLoading(false));
  }, []);

  const login = useCallback(async (username: string, password: string): Promise<UtilizadorInfo> => {
    const data = await apiFetch<LoginResponse>("/api/auth/login", {
      method: "POST",
      auth: false,
      body: { username, password },
    });
    setStoredToken(data.access_token);
    setUser(data.utilizador);
    return data.utilizador;
  }, []);

  const logout = useCallback(() => {
    setStoredToken(null);
    setUser(null);
  }, []);

  return (
    <AuthContext.Provider value={{ user, loading, login, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error("useAuth deve ser utilizado dentro de AuthProvider.");
  }
  return ctx;
}
