import { useQuery } from '@tanstack/react-query';
import { ArrowUpRight, Boxes, CircleCheck, FolderKanban, Plus, Sparkles, Users } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { accountApi, projectsApi } from '../api/client';
import type { Page, Project, Subscription } from '../types/api';
import { ErrorBox, PageHead } from '../components/Layout';
import { usePreferences } from '../context/PreferencesContext';

export function DashboardPage() {
  const { t } = usePreferences();
  const navigate = useNavigate();
  const projectsQuery = useQuery({ queryKey: ['projects', 1], queryFn: async () => (await projectsApi.list(1)).data as Page<Project> });
  const subscriptionQuery = useQuery({ queryKey: ['subscription'], queryFn: async () => (await accountApi.subscription()).data as Subscription });
  const projects = projectsQuery.data?.items || [];
  return <>
    <PageHead eyebrow={t('PROSYNC AI WORKSPACE')} title={t('Dashboard')} subtitle={t('Your projects and people, moving together.')} action={<button className="button primary" onClick={() => navigate('/projects')}><Plus size={17} />{t('New project')}</button>} />
    {(projectsQuery.error || subscriptionQuery.error) && <ErrorBox error={projectsQuery.error || subscriptionQuery.error} />}
    <section className="welcome-hero dashboard-hero"><div className="welcome-copy"><div className="eyebrow">{t('One clear view for your team')}</div><h2>{t('Make ideas move.')}</h2><p>{t('Plan projects, keep work visible, and move tasks forward together.')}</p><button className="button hero-cta" onClick={() => navigate('/tasks')}>{t('Open tasks')} <ArrowUpRight size={16} /></button></div><div className="hero-scene" aria-hidden="true"><div className="hero-orbit" /><div className="hero-orbit two" /><div className="hero-core"><Sparkles size={26} /></div></div></section>
    <section className="stats-grid dashboard-stats"><article className="stat-card"><div className="stat-top"><span>{t('Active projects')}</span><span className="stat-icon lilac"><FolderKanban size={18} /></span></div><strong>{projectsQuery.data?.totalCount ?? '—'}</strong><small>{t('Projects in your workspace')}</small></article><article className="stat-card"><div className="stat-top"><span>{t('Team capacity')}</span><span className="stat-icon green"><Users size={18} /></span></div><strong>{subscriptionQuery.data?.maxEmployees ?? '—'}</strong><small>{t('Employee seats in your plan')}</small></article><article className="stat-card"><div className="stat-top"><span>{t('AI plan usage')}</span><span className="stat-icon blue"><Sparkles size={18} /></span></div><strong>{subscriptionQuery.data ? `${subscriptionQuery.data.aiPlansUsed} / ${subscriptionQuery.data.maxAiPlansPerMonth}` : '—'}</strong><small>{t('Used')} {subscriptionQuery.data?.aiPlansUsed ?? 0} {t('of')} {subscriptionQuery.data?.maxAiPlansPerMonth ?? 0} {t('AI plans this month')}</small></article><article className="stat-card"><div className="stat-top"><span>{t('Workspace status')}</span><span className="stat-icon peach"><CircleCheck size={18} /></span></div><strong>{t('Ready')}</strong><small>{t('Your workspace is connected')}</small></article></section>
    <section className="content-card dashboard-projects"><div className="section-head"><div><h2>{t('Recent projects')}</h2><p>{t('Open a project or manage the full list.')}</p></div><button className="button ghost" onClick={() => navigate('/projects')}>{t('View all projects')} <ArrowUpRight size={16} /></button></div>
      {projectsQuery.isLoading ? <div className="empty-table">{t('Loading projects…')}</div> : projects.length ? <div className="dashboard-project-grid">{projects.slice(0, 4).map((project, index) => <button className="dashboard-project" key={project.id} onClick={() => navigate(`/board?project=${project.id}`)}><span className={`project-symbol project-folder-icon ps-${index % 3}`}><FolderKanban size={19} strokeWidth={2.1} /></span><span><b>{project.name || t('Untitled project')}</b><small>{t(project.status || 'Active')}</small></span><ArrowUpRight size={16} /></button>)}</div> : <div className="empty-state"><span className="empty-icon"><Boxes size={23} /></span><h3>{t('Your workspace starts here')}</h3><p>{t('Create a project to give your team a place to plan and ship work.')}</p><button className="button primary" onClick={() => navigate('/projects')}><Plus size={16} />{t('Create project')}</button></div>}
    </section>
  </>;
}
