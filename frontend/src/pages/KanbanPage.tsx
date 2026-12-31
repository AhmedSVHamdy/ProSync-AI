import { useCallback, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CalendarDays, Check, Plus, Sparkles } from 'lucide-react';
import { accountApi, projectsApi, sprintsApi, tasksApi } from '../api/client';
import type { Page, Project, Sprint, SprintSummary, Subscription, Task } from '../types/api';
import { ErrorBox, PageHead } from '../components/Layout';
import { TaskStatusControl } from '../components/TaskStatusControl';
import { RepositoryLink } from '../components/RepositoryLink';
import { useAuth } from '../context/AuthContext';
import { usePreferences } from '../context/PreferencesContext';
import { useKanban } from '../hooks/useKanban';

const columns = ['ToDo', 'InProgress', 'Review', 'Done'];

export function KanbanPage() {
  const { t } = usePreferences();
  const { user } = useAuth();
  const isManager = user?.role?.toLowerCase() === 'owner' || user?.role?.toLowerCase() === 'admin';
  const queryClient = useQueryClient();
  const [projectId, setProjectId] = useState('');
  const [sprintId, setSprintId] = useState('');
  const [taskOpen, setTaskOpen] = useState(false);
  const [sprintOpen, setSprintOpen] = useState(false);
  const [taskTitle, setTaskTitle] = useState('');
  const [sprintTitle, setSprintTitle] = useState('');
  const [summary, setSummary] = useState<SprintSummary | null>(null);
  const projects = useQuery({ queryKey: ['projects', 1], queryFn: async () => (await projectsApi.list(1)).data as Page<Project> });
  const selected = projectId || projects.data?.items[0]?.id || '';
  const selectedProject = projects.data?.items.find(project => project.id === selected);
  const sprints = useQuery({ queryKey: ['sprints', selected], enabled: !!selected, queryFn: async () => (await sprintsApi.list(selected)).data as Page<Sprint> });
  const tasks = useQuery({ queryKey: ['tasks', selected], enabled: !!selected, queryFn: async () => (await tasksApi.list(selected)).data as Page<Task> });
  const subscription = useQuery({ queryKey: ['subscription'], queryFn: async () => (await accountApi.subscription()).data as Subscription });
  const refresh = useCallback(() => { void queryClient.invalidateQueries({ queryKey: ['tasks', selected] }); }, [queryClient, selected]);
  const onEscalated = useCallback((event: { taskTitle: string }) => window.dispatchEvent(new CustomEvent('toast', { detail: `${t('Task escalated')}: ${event.taskTitle}` })), [t]);
  useKanban(selected, refresh as (task: Task) => void, onEscalated);
  const createTask = useMutation({ mutationFn: () => tasksApi.create({ title: taskTitle.trim(), description: '', priority: 'Medium', projectId: selected, sprintId: sprintId || null, assigneeId: user?.id || '' }), onSuccess: async () => { await refresh(); setTaskOpen(false); setTaskTitle(''); } });
  const move = useMutation({ mutationFn: ({ id, status }: { id: string; status: string }) => tasksApi.status(id, status), onSuccess: refresh });
  const attachPr = useMutation({ mutationFn: ({ id, url }: { id: string; url: string }) => tasksApi.pullRequest(id, url), onSuccess: refresh });
  const createSprint = useMutation({ mutationFn: () => { const start = new Date(); const end = new Date(start); end.setDate(end.getDate() + 14); return sprintsApi.create({ title: sprintTitle.trim(), projectId: selected, startDate: start.toISOString(), endDate: end.toISOString() }); }, onSuccess: async () => { await queryClient.invalidateQueries({ queryKey: ['sprints', selected] }); setSprintOpen(false); setSprintTitle(''); } });
  const closeSprint = useMutation({ mutationFn: async () => (await sprintsApi.close(sprintId)).data as SprintSummary, onSuccess: async data => { setSummary(data); await queryClient.invalidateQueries({ queryKey: ['sprints', selected] }); await refresh(); } });
  const visibleTasks = useMemo(() => (tasks.data?.items || []).filter(task => !sprintId || task.sprintId === sprintId), [tasks.data, sprintId]);
  const selectedSprint = sprints.data?.items.find(s => s.id === sprintId);

  return <>
    <PageHead eyebrow={t('LIVE TEAM VIEW')} title={t('Kanban board')} subtitle={t('Move work forward and see project progress at a glance.')} action={isManager && <button className="button primary" disabled={!selected} onClick={() => setTaskOpen(true)}><Plus size={17} />{t('Add task')}</button>} />
    {(projects.error || sprints.error || tasks.error || createTask.error || createSprint.error || closeSprint.error) && <ErrorBox error={projects.error || sprints.error || tasks.error || createTask.error || createSprint.error || closeSprint.error} />}
    <div className="board-toolbar board-controls"><label className="field"><span>{t('Project')}</span><select value={selected} onChange={e => { setProjectId(e.target.value); setSprintId(''); }}><option value="">{t('Select a project')}</option>{projects.data?.items.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}</select></label><RepositoryLink url={selectedProject?.repositoryUrl} compact /><label className="field"><span>{t('Sprint')}</span><select value={sprintId} onChange={e => setSprintId(e.target.value)}><option value="">{t('All sprints')}</option>{sprints.data?.items.map(s => <option key={s.id} value={s.id}>{s.title}{s.isClosed ? ` · ${t('Closed')}` : ''}</option>)}</select></label>{isManager && <button className="button ghost" disabled={!selected} onClick={() => setSprintOpen(true)}><Plus size={15} />{t('New sprint')}</button>}{isManager && selectedSprint && !selectedSprint.isClosed && <button className="button secondary" disabled={closeSprint.isPending} onClick={() => closeSprint.mutate()}>{t('Close sprint')}</button>}<span className="live-indicator"><i />{t('Live updates')}</span></div>
    <div className="sprint-strip"><span><b>{sprints.data?.totalCount || 0}</b> {t('sprints')}</span><span>{t('Task status updates sync live')}</span></div>
    {!selected && !projects.isLoading ? <div className="content-card empty-table">{t('Create a project before using the board.')}</div> : (
      <div className="kanban-columns">
        {columns.map((status, index) => {
          const statusTasks = visibleTasks.filter(task => task.status === status);
          return <section className="kanban-column" key={status}>
            <header><span className={`column-dot dot-${index}`} /><h2>{t(status)}</h2><span className="column-count">{statusTasks.length}</span></header>
            <div className="kanban-list">
              {statusTasks.map(task => <article className="task-card" key={task.id}>
                <div className="task-card-top"><span className={`priority priority-${task.priority.toLowerCase()}`}>{t(task.priority)}</span></div>
                <h3>{task.title || t('Untitled task')}</h3>
                {task.description && <p>{task.description}</p>}
                <div className="task-card-footer"><span>{task.assigneeName || t('Unassigned')}</span><TaskStatusControl task={task} isManager={isManager} pending={move.isPending || attachPr.isPending} githubEnabled={!!subscription.data?.gitHubEnabled} error={move.variables?.id === task.id ? move.error : attachPr.variables?.id === task.id ? attachPr.error : undefined} onStatus={nextStatus => move.mutate({ id: task.id, status: nextStatus })} onAttachPullRequest={url => attachPr.mutate({ id: task.id, url })} /></div>
                {subscription.data?.gitHubEnabled && task.pullRequestUrl && <a className="task-pr-link" href={task.pullRequestUrl} target="_blank" rel="noreferrer"><Sparkles size={14} />{t('View pull request')}</a>}
              </article>)}
              {statusTasks.length === 0 && <div className="column-empty">{t('No tasks here yet')}</div>}
            </div>
          </section>;
        })}
      </div>
    )}
    {taskOpen && <div className="modal-backdrop" onMouseDown={e => e.target === e.currentTarget && setTaskOpen(false)}><section className="modal" role="dialog" aria-modal="true"><h2>{t('Create task')}</h2><form onSubmit={e => { e.preventDefault(); createTask.mutate(); }}><label className="field"><span>{t('Task title')}</span><input autoFocus required value={taskTitle} onChange={e => setTaskTitle(e.target.value)} /></label><label className="field"><span>{t('Sprint')}</span><select value={sprintId} onChange={e => setSprintId(e.target.value)}><option value="">{t('No sprint')}</option>{sprints.data?.items.filter(s => !s.isClosed).map(s => <option key={s.id} value={s.id}>{s.title}</option>)}</select></label>{createTask.error && <ErrorBox error={createTask.error} />}<div className="modal-actions"><button type="button" className="button" onClick={() => setTaskOpen(false)}>{t('Cancel')}</button><button className="button primary" disabled={createTask.isPending}>{t('Create task')}</button></div></form></section></div>}
    {sprintOpen && <div className="modal-backdrop" onMouseDown={e => e.target === e.currentTarget && setSprintOpen(false)}><section className="modal" role="dialog" aria-modal="true"><h2>{t('Create sprint')}</h2><form onSubmit={e => { e.preventDefault(); createSprint.mutate(); }}><label className="field"><span>{t('Sprint name')}</span><input autoFocus required value={sprintTitle} onChange={e => setSprintTitle(e.target.value)} /></label>{createSprint.error && <ErrorBox error={createSprint.error} />}<div className="modal-actions"><button type="button" className="button" onClick={() => setSprintOpen(false)}>{t('Cancel')}</button><button className="button primary" disabled={createSprint.isPending}>{createSprint.isPending ? t('Creating…') : t('Create sprint')}</button></div></form></section></div>}
    {summary && <div className="modal-backdrop" onMouseDown={e => e.target === e.currentTarget && setSummary(null)}><section className="modal sprint-summary-modal" role="dialog" aria-modal="true"><span className="summary-icon"><Check size={21} /></span><h2>{t('Sprint closed')}</h2><p>{t('Sprint results')}</p><div className="summary-grid"><div><b>{summary.totalTasks}</b><span>{t('Total tasks')}</span></div><div><b>{summary.completedTasks}</b><span>{t('Completed')}</span></div><div><b>{summary.incompleteTasks}</b><span>{t('Incomplete')}</span></div><div><b>{summary.completionPercentage}%</b><span>{t('Completion')}</span></div></div><button className="button primary full" onClick={() => setSummary(null)}>{t('Done')}</button></section></div>}
  </>;
}
