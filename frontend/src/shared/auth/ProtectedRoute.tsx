import type { ReactNode } from "react";
import { Navigate } from "react-router-dom";
import { useAuth } from "./AuthContext";
import { obterRotaInicial } from "./rotas";

interface ProtectedRouteProps {
  allowedProfiles: string[];
  children: ReactNode;
}

export function ProtectedRoute({ allowedProfiles, children }: ProtectedRouteProps) {
  const { user, loading } = useAuth();

  if (loading) {
    return (
      <div className="min-h-screen bg-ivory flex items-center justify-center text-charcoal-muted text-sm tracking-wide">
        A verificar sessão...
      </div>
    );
  }

  if (!user) {
    return <Navigate to="/login" replace />;
  }

  if (!allowedProfiles.includes(user.perfil)) {
    return <Navigate to={obterRotaInicial(user.perfil)} replace />;
  }

  return <>{children}</>;
}
