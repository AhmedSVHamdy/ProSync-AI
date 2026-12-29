import { useMemo } from 'react';
import { useQueries, useQuery } from '@tanstack/react-query';
import { ArrowUpRight, Boxes, CalendarClock, CircleCheck, FolderKanban, ListTodo, Plus, Sparkles, Users } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { accountApi, projectsApi, tasksApi } from '../api/client';
import type { Page, Project, Subscription, Task } from '../types/api';
import { ErrorBox, PageHead } from '../components/Layout';
import { usePreferences } from '../context/PreferencesContext';
import { useAuth } from '../context/AuthContext';

export function DashboardPage() {
  const { t } = usePreferences();
  const { user } = useAuth();
  const navigate = useNavigate();
  const isManager = user?.role?.toLowerCase() === 'owner' || user?.role?.toLowerCase() === 'admin';
  const isMember = user?.role?.toLowerCase() === 'member';
  const projectsPageSize = isMember ? 100 : 8;
  const projectsQuery = useQuery({ queryKey: ['projects', 1, projectsPageSize], queryFn: async () => (await projectsApi.list(1, projectsPageSize)).data as Page<Project> });
  const subscriptionQuery = useQuery({ queryKey: ['subscription'], enabled: isManager, queryFn: async () => (await accountApi.subscription()).data as Subscription });
  const projects = projectsQuery.data?.items || [];
  const taskQueries = useQueries({ queries: isMember ? projects.map(project => ({ queryKey: ['tasks', project.id], queryFn: async () => (await tasksApi.list(project.id)).data as Page<Task> })) : [] });
  const memberTasks = useMemo(() => taskQueries.flatMap(query => query.data?.items || []), [taskQueries]);
  const weekRange = useMemo(() => {
    const start = new Date(); start.setHours(0, 0, 0, 0);
    start.setDate(start.getDate() - ((start.getDay() + 6) % 7));
    const end = new Date(start); end.setDate(end.getDate() + 7);
    return { start: start.getTime(), end: end.getTime() };
  }, []);
  const openTaskCount = memberTasks.filter(task => task.status !== 'Done').length;
  const completedThisWeek = memberTasks.filter(task => task.status === 'Done' && new Date(task.lastActivityAt).getTime() >= weekRange.start && new Date(task.lastActivityAt).getTime() < weekRange.end).length;
  const deadlinesThisWeek = memberTasks.filter(task => {
    if (!task.dueDate || task.status === 'Done') return false;
    const due = new Date(task.dueDate).getTime();
    return due >= weekRange.start && due < weekRange.end;
  }).length;
  const memberTasksLoading = projectsQuery.isLoading || taskQueries.some(query => query.isLoading);
  return <>
    <PageHead eyebrow={t('PROSYNC AI WORKSPACE')} title={t('Dashboard')} subtitle={t('Your projects and people, moving together.')} action={isManager && <button className="button primary" onClick={() => navigate('/projects')}><Plus size={17} />{t('New project')}</button>} />
    {(projectsQuery.error || subscriptionQuery.error || taskQueries.find(query => query.error)?.error) && <ErrorBox error={projectsQuery.error || subscriptionQuery.error || taskQueries.find(query => query.error)?.error} />}
    <section className="welcome-hero dashboard-hero"><div className="welcome-copy"><div className="eyebrow">{t('One clear view for your team')}</div><h2>{t('Make ideas move.')}</h2><p>{t('Plan projects, keep work visible, and move tasks forward together.')}</p><button className="button hero-cta" onClick={() => navigate('/tasks')}>{t('Open tasks')} <ArrowUpRight size={16} /></button></div><div className="hero-scene" aria-hidden="true"><div className="hero-orbit" /><div className="hero-orbit two" /><div className="hero-core"><Sparkles size={26} /></div></div></section>
    {isMember ? <section className="stats-grid dashboard-stats member-dashboard-stats"><article className="stat-card"><div className="stat-top"><span>{t('Active projects')}</span><span className="stat-icon lilac"><FolderKanban size={18} /></span></div><strong>{projects.filter(project => (project.status || '').toLowerCase() === 'active').length}</strong><small>{t('Projects assigned to you')}</small></article><article className="stat-card"><div className="stat-top"><span>{t('My open tasks')}</span><span className="stat-icon blue"><ListTodo size={18} /></span></div><strong>{memberTasksLoading ? '-' : openTaskCount}</strong><small>{t('Tasks not completed yet')}</small></article><article className="stat-card"><div className="stat-top"><span>{t('Completed this week')}</span><span className="stat-icon green"><CircleCheck size={18} /></span></div><strong>{memberTasksLoading ? '-' : completedThisWeek}</strong><small>{t('Tasks completed this week')}</small></article><article className="stat-card"><div className="stat-top"><span>{t('Deadlines this week')}</span><span className="stat-icon peach"><CalendarClock size={18} /></span></div><strong>{memberTasksLoading ? '-' : deadlinesThisWeek}</strong><small>{t('Open tasks due this week')}</small></article></section> : <section className="stats-grid dashboard-stats"><article className="stat-card"><div className="stat-top"><span>{t('Active projects')}</span><span className="stat-icon lilac"><FolderKanban size={18} /></span></div><strong>{projectsQuery.data?.totalCount ?? '-'}</strong><small>{t('Projects in your workspace')}</small></article><article className="stat-card"><div className="stat-top"><span>{t('Team capacity')}</span><span className="stat-icon green"><Users size={18} /></span></div><strong>{subscriptionQuery.data?.maxEmployees ?? '-'}</strong><small>{t('Employee seats in your plan')}</small></article><article className="stat-card"><div className="stat-top"><span>{t('AI plan usage')}</span><span className="stat-icon blue"><Sparkles size={18} /></span></div><strong>{subscriptionQuery.data ? `${subscriptionQuery.data.aiPlansUsed} / ${subscriptionQuery.data.maxAiPlansPerMonth}` : '-'}</strong><small>{t('Used')} {subscriptionQuery.data?.aiPlansUsed ?? 0} {t('of')} {subscriptionQuery.data?.maxAiPlansPerMonth ?? 0} {t('AI plans this month')}</small></article><article className="stat-card"><div className="stat-top"><span>{t('Workspace status')}</span><span className="stat-icon peach"><CircleCheck size={18} /></span></div><strong>{t('Ready')}</strong><small>{t('Your workspace is connected')}</small></article></section>}
    <section className="content-card dashboard-projects"><div className="section-head"><div><h2>{t('Recent projects')}</h2><p>{t('Open a project or manage the full list.')}</p></div><button className="button ghost" onClick={() => navigate('/projects')}>{t('View all projects')} <ArrowUpRight size={16} /></button></div>
      {projectsQuery.isLoading ? <div className="empty-table">{t('Loading projects…')}</div> : projects.length ? <div className="dashboard-project-grid">{projects.slice(0, 4).map((project, index) => <button className="dashboard-project" key={project.id} onClick={() => navigate(`/board?project=${project.id}`)}><span className={`project-symbol project-folder-icon ps-${index % 3}`}><FolderKanban size={19} strokeWidth={2.1} /></span><span><b>{project.name || t('Untitled project')}</b><small>{t(project.status || 'Active')}</small></span><ArrowUpRight size={16} /></button>)}</div> : <div className="empty-state"><span className="empty-icon"><Boxes size={23} /></span><h3>{isMember ? t('No projects assigned yet') : t('Your workspace starts here')}</h3><p>{isMember ? t('Projects assigned to you will appear here.') : t('Create a project to give your team a place to plan and ship work.')}</p>{isManager && <button className="button primary" onClick={() => navigate('/projects')}><Plus size={16} />{t('Create project')}</button>}</div>}
    </section>
  </>;
}


