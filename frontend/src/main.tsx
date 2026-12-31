import React from 'react';
import ReactDOM from 'react-dom/client';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { GoogleOAuthProvider } from '@react-oauth/google';
import { AuthProvider, useAuth } from './context/AuthContext';
import { PreferencesProvider } from './context/PreferencesContext';
import { Layout } from './components/Layout';
import { AcceptInvitation, ForgotPassword, Login, Register, ResetPassword, VerifyOtp } from './pages/AuthPages';
import { SettingsPage } from './pages/WorkspacePages';
import { ProjectsPage } from './pages/ProjectsPage';
import { TasksPage } from './pages/TasksPage';
import { DashboardPage } from './pages/DashboardPage';
import { KanbanPage } from './pages/KanbanPage';
import { NotificationsPage } from './pages/NotificationsPage';
import { AiPlanningPage } from './pages/AiPlanningPage';
import { TeamPage } from './pages/TeamPage';
import { GitHubCallbackPage } from './pages/GitHubCallbackPage';
import './styles.css';
import './polish.css';

const queryClient = new QueryClient({ defaultOptions: { queries: { staleTime: 30_000, retry: 1, refetchOnWindowFocus: false } } });
function Guard({ children }: { children: React.ReactNode }) {
  const { user, loading } = useAuth();
  if (loading) return <div className="auth-loading"><span className="spinner" /> Loading ProSync…</div>;
  return user ? children : <Navigate to="/login" replace />;
}
function ManagerOnly({ children }: { children: React.ReactNode }) {
  const { user } = useAuth();
  const role = user?.role?.toLowerCase();
  return role === 'owner' || role === 'admin' ? children : <Navigate to="/" replace />;
}
function App() {
  return <PreferencesProvider><AuthProvider><Routes>
    <Route path="/login" element={<Login />} /><Route path="/register" element={<Register />} />
    <Route path="/verify-otp" element={<VerifyOtp />} /><Route path="/forgot-password" element={<ForgotPassword />} />
    <Route path="/reset-password" element={<ResetPassword />} /><Route path="/invitations/accept" element={<AcceptInvitation />} />
    <Route path="/accept-invitation" element={<AcceptInvitation />} />
    <Route element={<Guard><Layout /></Guard>}>
      <Route index element={<DashboardPage />} /><Route path="/projects" element={<ProjectsPage />} />
      <Route path="/tasks" element={<TasksPage />} /><Route path="/board" element={<KanbanPage />} />
      <Route path="/integrations/github/callback" element={<GitHubCallbackPage />} />
      <Route path="/ai-planning" element={<ManagerOnly><AiPlanningPage /></ManagerOnly>} /><Route path="/notifications" element={<NotificationsPage />} />
      <Route path="/team" element={<TeamPage />} /><Route path="/settings" element={<SettingsPage />} />
    </Route>
    <Route path="*" element={<Navigate to="/" replace />} />
  </Routes></AuthProvider></PreferencesProvider>;
}
const googleClientId = import.meta.env.VITE_GOOGLE_CLIENT_ID;
ReactDOM.createRoot(document.getElementById('root')!).render(<React.StrictMode><QueryClientProvider client={queryClient}><BrowserRouter>{googleClientId ? <GoogleOAuthProvider clientId={googleClientId}><App /></GoogleOAuthProvider> : <App />}</BrowserRouter></QueryClientProvider></React.StrictMode>);
