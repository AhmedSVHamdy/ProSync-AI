import { useState } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { Bell, Boxes, ChartNoAxesCombined, ChevronDown, CircleHelp, Kanban, Languages, ListTodo, LogOut, Moon, Settings, Sun, Users, Workflow } from 'lucide-react';
import { useAuth } from '../context/AuthContext';
import { usePreferences } from '../context/PreferencesContext';
import { BrandMark, BrandName } from './BrandMark';

const links = [
  { to: '/', label: 'Overview', icon: ChartNoAxesCombined }, { to: '/projects', label: 'Projects', icon: Boxes },
  { to: '/tasks', label: 'Tasks', icon: ListTodo }, { to: '/board', label: 'Kanban board', icon: Kanban },
  { to: '/ai-planning', label: 'Processing AI', icon: Workflow }, { to: '/notifications', label: 'Notifications', icon: Bell },
  { to: '/team', label: 'Team & access', icon: Users }, { to: '/settings', label: 'Settings', icon: Settings },
];

export function Layout() {
  const { user, logout } = useAuth();
  const { t, theme, toggleTheme, language, toggleLanguage } = usePreferences();
  const navigate = useNavigate();
  const location = useLocation();
  const [workspaceMenuOpen, setWorkspaceMenuOpen] = useState(false);
  const isMember = user?.role?.toLowerCase() === 'member';
  const visibleLinks = links.filter(item => !(isMember && item.to === '/ai-planning')).map(item => item.to === '/team' && isMember ? { ...item, label: 'Team' } : item);
  const workspaceLinks = visibleLinks.filter(item => ['/', '/projects', '/tasks', '/board', '/ai-planning'].includes(item.to));
  const manageLinks = visibleLinks.filter(item => ['/notifications', '/team', '/settings'].includes(item.to));
  const active = visibleLinks.find(x => x.to === location.pathname)?.label || 'Overview';
  return <div className="app-shell">
    <aside className="sidebar"><div className="brand"><BrandMark size={20} /><BrandName /></div>
      <button className={`workspace-switch ${workspaceMenuOpen ? 'open' : ''}`} aria-expanded={workspaceMenuOpen} aria-label={t('Workspace menu')} onClick={() => setWorkspaceMenuOpen(value => !value)}><span className="workspace-avatar">{user?.tenantName?.[0] || 'P'}</span><span className="workspace-copy"><b>{user?.tenantName || t('Your workspace')}</b><small>{user?.role || t('Team workspace')}</small></span><ChevronDown size={16} /></button>
      {workspaceMenuOpen && <div className="workspace-menu"><div><b>{user?.tenantName || t('Your workspace')}</b><small>{user?.email}</small></div><button onClick={() => { setWorkspaceMenuOpen(false); navigate('/team'); }}>{t(isMember ? 'View team' : 'Manage team')}</button><button onClick={() => { setWorkspaceMenuOpen(false); navigate('/settings'); }}>{t('Workspace settings')}</button></div>}
      <div className="nav-caption">{t('WORKSPACE')}</div><nav>{workspaceLinks.map(item => <NavLink key={item.to} to={item.to} end={item.to === '/'} className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}><item.icon size={18} />{t(item.label)}</NavLink>)}</nav>
      <div className="nav-caption nav-lower">{t('MANAGE')}</div><nav>{manageLinks.map(item => <NavLink key={item.to} to={item.to} className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}><item.icon size={18} />{t(item.label)}</NavLink>)}</nav>
      <div className="sidebar-bottom"><div className="help-card"><span className="help-icon"><CircleHelp size={19} /></span><b>{t('Need a hand?')}</b><small>{t('Manage projects and work from one place.')}</small></div>
        <button className="profile-row" onClick={() => navigate('/settings')}><span className="avatar">{user?.name?.[0] || user?.email?.[0] || 'U'}</span><span className="profile-copy"><b>{user?.name || t('Workspace member')}</b><small>{user?.role || t('Member')}</small></span><ChevronDown size={15} /></button>
        <button className="logout" onClick={() => void logout()}><LogOut size={16} />{t('Sign out')}</button>
      </div>
    </aside>
    <main className="main-area"><header className="topbar"><div className="crumb"><span>{t('WORKSPACE')}</span><span className="crumb-slash">/</span><b>{t(active)}</b></div><div className="top-actions"><button className="icon-button preference-button" onClick={toggleLanguage} aria-label={language === 'en' ? 'Switch to Arabic' : 'Switch to English'}><Languages size={17} /><span>{language === 'en' ? 'AR' : 'EN'}</span></button><button className="icon-button preference-button" onClick={toggleTheme} aria-label={theme === 'light' ? 'Enable dark mode' : 'Enable light mode'}>{theme === 'light' ? <Moon size={17} /> : <Sun size={17} />}</button><button className="icon-button" onClick={() => navigate('/notifications')} aria-label={t('Notifications')}><Bell size={18} /></button><button className="avatar avatar-small profile-avatar-button" onClick={() => navigate('/settings')} aria-label={t('Open profile settings')}>{user?.name?.[0] || 'U'}</button></div></header><div className="page-wrap"><Outlet /></div></main>
  </div>;
}

export function PageHead({ eyebrow, title, subtitle, action }: { eyebrow?: string; title: string; subtitle?: string; action?: React.ReactNode }) {
  return <div className="page-head"><div>{eyebrow && <div className="eyebrow">{eyebrow}</div>}<h1>{title}</h1>{subtitle && <p>{subtitle}</p>}</div>{action && <div className="page-action">{action}</div>}</div>;
}
export function Loading() { return <div className="loading"><span className="spinner" />Loading…</div>; }
export function ErrorBox({ error }: { error: unknown }) {
  const e = error as { response?: { status?: number; data?: { message?: string; title?: string; detail?: string; errors?: Record<string, string[] | string> } }; message?: string };
  const data = e.response?.data;
  const validation = data?.errors ? Object.values(data.errors).flatMap(value => Array.isArray(value) ? value : [value]).filter(Boolean).join(' ') : '';
  const fallback = e.response?.status === 401 ? 'Your session may have expired. Sign in again and retry.' : 'Something went wrong. Please try again.';
  return <div className="error-box" role="alert">{validation || data?.message || data?.detail || data?.title || e.message || fallback}</div>;
}
