import { BrowserRouter, Navigate, Route, Routes } from "react-router-dom";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { AuthProvider } from "./shared/auth/AuthContext";
import { ProtectedRoute } from "./shared/auth/ProtectedRoute";
import {
  PERFIS_MODULO_HOUSEKEEPING,
  PERFIS_MODULO_RESERVAS,
  PERFIS_MODULO_RESTAURANTE,
  PERFIS_MODULO_RH,
} from "./shared/auth/rotas";

// Site público
import { HomePage } from "./pages/public/HomePage";
import { QuartosPage } from "./pages/public/QuartosPage";
import { RestaurantesPage } from "./pages/public/RestaurantesPage";
import { EventosPage } from "./pages/public/EventosPage";
import { JoolPage } from "./pages/public/JoolPage";
import { SpaPage } from "./pages/public/SpaPage";
import { ViagensPage } from "./pages/public/ViagensPage";
import { ContactoPage } from "./pages/public/ContactoPage";
import { NovidadesPage, ServicosPage, SobrePage } from "./pages/public/InstitucionalPages";
import { ReservarPage } from "./pages/public/ReservarPage";
import { ConsultarReservaPage } from "./pages/public/ConsultarReservaPage";
import { VerificarQrPage } from "./pages/public/VerificarQrPage";

// Autenticação e Placeholders
import { LoginPage } from "./pages/LoginPage";
import {
  AdminOverviewPage,
  HousekeepingPlaceholderPage,
  RestaurantePlaceholderPage,
  RhFinanceiroPlaceholderPage,
} from "./modules/placeholders/PlaceholderModules";

// Módulo 1: Reservas e Recepção
import { PainelPage } from "./modules/reservas/PainelPage";
import { MapaQuartosPage } from "./modules/reservas/MapaQuartosPage";
import { DisponibilidadePage } from "./modules/reservas/DisponibilidadePage";
import { ReservasPage } from "./modules/reservas/ReservasPage";
import { CheckinPage } from "./modules/reservas/CheckinPage";
import { CheckoutPage } from "./modules/reservas/CheckoutPage";
import { ClientesPage } from "./modules/reservas/ClientesPage";
import { QuartosTarifasPage } from "./modules/reservas/QuartosTarifasPage";
import { PagamentosPage } from "./modules/reservas/PagamentosPage";
import { RelatoriosPage } from "./modules/reservas/RelatoriosPage";
import { CaixaAuditoriaPage } from "./modules/reservas/CaixaAuditoriaPage";
import { ConfiguracoesPage } from "./modules/reservas/ConfiguracoesPage";
import { ScannerPage } from "./modules/reservas/ScannerPage";
import { SiteInboxPage } from "./modules/reservas/SiteInboxPage";

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: 1,
      refetchOnWindowFocus: false,
    },
  },
});

export function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <BrowserRouter>
          <Routes>
            {/* Site Público */}
            <Route path="/" element={<HomePage />} />
            <Route path="/quartos" element={<QuartosPage />} />
            <Route path="/restaurantes" element={<RestaurantesPage />} />
            <Route path="/jool" element={<JoolPage />} />
            <Route path="/eventos" element={<EventosPage />} />
            <Route path="/spa" element={<SpaPage />} />
            <Route path="/viagens" element={<ViagensPage />} />
            <Route path="/contacto" element={<ContactoPage />} />
            <Route path="/sobre" element={<SobrePage />} />
            <Route path="/servicos" element={<ServicosPage />} />
            <Route path="/novidades" element={<NovidadesPage />} />
            <Route path="/reservar" element={<ReservarPage />} />
            <Route path="/consultar-reserva" element={<ConsultarReservaPage />} />
            <Route path="/r/:codigo" element={<VerificarQrPage />} />

            {/* Autenticação */}
            <Route path="/login" element={<LoginPage />} />

            {/* Administração Geral */}
            <Route
              path="/admin"
              element={
                <ProtectedRoute allowedProfiles={["administrador"]}>
                  <AdminOverviewPage />
                </ProtectedRoute>
              }
            />

            {/* Módulo 1: Reservas e Recepção */}
            <Route
              path="/reservas"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_RESERVAS}>
                  <PainelPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/reservas/mapa"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_RESERVAS}>
                  <MapaQuartosPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/reservas/disponibilidade"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_RESERVAS}>
                  <DisponibilidadePage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/reservas/lista"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_RESERVAS}>
                  <ReservasPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/reservas/checkin"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_RESERVAS}>
                  <CheckinPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/reservas/checkout"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_RESERVAS}>
                  <CheckoutPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/reservas/clientes"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_RESERVAS}>
                  <ClientesPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/reservas/quartos-tarifas"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_RESERVAS}>
                  <QuartosTarifasPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/reservas/pagamentos"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_RESERVAS}>
                  <PagamentosPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/reservas/relatorios"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_RESERVAS}>
                  <RelatoriosPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/reservas/caixa-auditoria"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_RESERVAS}>
                  <CaixaAuditoriaPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/reservas/configuracoes"
              element={
                <ProtectedRoute allowedProfiles={["gestor", "administrador"]}>
                  <ConfiguracoesPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/reservas/scanner"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_RESERVAS}>
                  <ScannerPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/reservas/pedidos-site"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_RESERVAS}>
                  <SiteInboxPage />
                </ProtectedRoute>
              }
            />

            {/* Módulos M2, M3, M4 (Placeholders protegidos por perfil) */}
            <Route
              path="/restaurante"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_RESTAURANTE}>
                  <RestaurantePlaceholderPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/housekeeping"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_HOUSEKEEPING}>
                  <HousekeepingPlaceholderPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="/rh-financeiro"
              element={
                <ProtectedRoute allowedProfiles={PERFIS_MODULO_RH}>
                  <RhFinanceiroPlaceholderPage />
                </ProtectedRoute>
              }
            />

            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        </BrowserRouter>
      </AuthProvider>
    </QueryClientProvider>
  );
}

export default App;
