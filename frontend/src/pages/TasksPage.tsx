import { useCallback, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Check, ChevronDown, GitPullRequest, Plus, RotateCw } from 'lucide-react';
import { accountApi, adminApi, projectsApi, sprintsApi, tasksApi } from '../api/client';
import type { Page, Project, Sprint, Subscription, Task, User } from '../types/api';
import { ErrorBox, PageHead } from '../components/Layout';
import { isValidGitHubPullRequestUrl, TaskStatusControl } from '../components/TaskStatusControl';
import { RepositoryLink } from '../components/RepositoryLink';
import { useAuth } from '../context/AuthContext';
import { usePreferences } from '../context/PreferencesContext';
import { useKanban } from '../hooks/useKanban';

export function TasksPage() {
  const { t } = usePreferences();
  const { user } = useAuth();
  const queryClient = useQueryClient();
  const [projectId, setProjectId] = useState('');
  const [showCreate, setShowCreate] = useState(false);
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [priority, setPriority] = useState('Medium');
  const [sprintId, setSprintId] = useState('');
  const [assigneeId, setAssigneeId] = useState('');
  const [prDraft, setPrDraft] = useState<Record<string, string>>({});
  const isManager = user?.role?.toLowerCase() === 'owner' || user?.role?.toLowerCase() === 'admin';

  const projectQuery = useQuery({ queryKey: ['projects', 1], queryFn: async () => (await projectsApi.list(1)).data as Page<Project> });
  const membersQuery = useQuery({ queryKey: ['team'], enabled: isManager, queryFn: async () => (await adminApi.users()).data as User[] });
  const assignees = useMemo(() => {
    const list = [...(membersQuery.data || [])];
    if (user && !list.some(member => member.id === user.id)) list.unshift(user);
    return list;
  }, [membersQuery.data, user]);
  const selectedProjectId = projectId || projectQuery.data?.items[0]?.id || '';
  const selectedProject = projectQuery.data?.items.find(project => project.id === selectedProjectId);
  const taskQuery = useQuery({ queryKey: ['tasks', selectedProjectId], enabled: !!selectedProjectId, queryFn: async () => (await tasksApi.list(selectedProjectId)).data as Page<Task> });
  const sprintQuery = useQuery({ queryKey: ['sprints', selectedProjectId], enabled: !!selectedProjectId, queryFn: async () => (await sprintsApi.list(selectedProjectId)).data as Page<Sprint> });
  const subscriptionQuery = useQuery({ queryKey: ['subscription'], queryFn: async () => (await accountApi.subscription()).data as Subscription });

  const refresh = useCallback(() => { void queryClient.invalidateQueries({ queryKey: ['tasks', selectedProjectId] }); }, [queryClient, selectedProjectId]);
  const onEscalated = useCallback((event: { taskTitle: string }) => window.dispatchEvent(new CustomEvent('toast', { detail: `${t('Task escalated')}: ${event.taskTitle}` })), [t]);
  useKanban(selectedProjectId, refresh as (task: Task) => void, onEscalated);
  const createTask = useMutation({
    mutationFn: () => tasksApi.create({ title: title.trim(), description: description.trim(), priority, projectId: selectedProjectId, sprintId: sprintId || null, assigneeId: assigneeId.trim() || user?.id || '' }),
    onSuccess: async () => { await refresh(); setShowCreate(false); setTitle(''); setDescription(''); setPriority('Medium'); setSprintId(''); },
  });
  const moveTask = useMutation({ mutationFn: ({ id, status }: { id: string; status: string }) => tasksApi.status(id, status), onSuccess: refresh });
  const reassign = useMutation({ mutationFn: ({ id, assignee }: { id: string; assignee: string }) => tasksApi.assign(id, assignee), onSuccess: refresh });
  const attachPr = useMutation({ mutationFn: ({ id, url }: { id: string; url: string }) => tasksApi.pullRequest(id, url), onSuccess: refresh });
  const tasks = taskQuery.data?.items || [];

  return <>
    <PageHead eyebrow={t('WORKSPACE')} title={t('Tasks')} subtitle={t('Create, assign, and track work across your projects.')} action={isManager && <button className="button primary" disabled={!selectedProjectId} onClick={() => setShowCreate(true)}><Plus size={17} />{t('New task')}</button>} />
    {(projectQuery.error || membersQuery.error || taskQuery.error || sprintQuery.error || reassign.error) && <ErrorBox error={projectQuery.error || membersQuery.error || taskQuery.error || sprintQuery.error || reassign.error} />}
    <section className="content-card tasks-page-card">
      <div className="tasks-toolbar"><label className="field"><span>{t('Project')}</span><select value={selectedProjectId} onChange={e => setProjectId(e.target.value)}><option value="">{t('Select a project')}</option>{projectQuery.data?.items.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}</select></label><RepositoryLink url={selectedProject?.repositoryUrl} compact /><span className="result-count">{tasks.length} {t('tasks')}</span><button className="button ghost" onClick={() => void refresh()}><RotateCw size={15} />{t('Refresh')}</button></div>
      {!selectedProjectId && !projectQuery.isLoading && <div className="empty-table">{t('Create or select a project to view its tasks.')}</div>}
      {taskQuery.isLoading && <div className="empty-table">{t('Loading tasks…')}</div>}
      {!!selectedProjectId && !taskQuery.isLoading && <div className="task-list">{tasks.map(task => <article className="task-row" key={task.id}>
        <span className={`task-status-mark task-status-${task.status.toLowerCase()}`}>{task.status === 'Done' ? <Check size={16} /> : <span />}</span>
        <div className="task-row-main"><div className="task-row-title"><b>{task.title || t('Untitled task')}</b><span className={`priority-tag priority-${task.priority.toLowerCase()}`}>{t(task.priority)}</span></div><p>{task.description || t('No description')}</p><small>{task.assigneeName || t('Unassigned')} · {task.id.slice(0, 8)}</small></div>
        <TaskStatusControl task={task} isManager={isManager} pending={moveTask.isPending} githubEnabled={!!subscriptionQuery.data?.gitHubEnabled} showPullRequestField={false} error={moveTask.variables?.id === task.id ? moveTask.error : attachPr.variables?.id === task.id ? attachPr.error : undefined} onStatus={status => moveTask.mutate({ id: task.id, status })} onAttachPullRequest={url => attachPr.mutate({ id: task.id, url })} />
        <label className="compact-field assignee-field"><span>{t('Assignee')}</span><select aria-label={`${t('Assignee')}: ${task.title}`} value={task.assigneeId} disabled={reassign.isPending} onChange={e => { if (e.target.value && e.target.value !== task.assigneeId) reassign.mutate({ id: task.id, assignee: e.target.value }); }}><option value="">{t('Unassigned')}</option>{assignees.map(member => <option key={member.id} value={member.id}>{member.name || member.email}</option>)}</select></label>
        <div className="pr-field"><label className="compact-field"><span>{t('GitHub PR URL')}</span><input type="url" inputMode="url" title={task.status !== 'InProgress' ? t('Available when status is InProgress') : ''} placeholder="https://github.com/owner/repo/pull/123" value={prDraft[task.id] ?? task.pullRequestUrl ?? ''} disabled={isManager || task.status !== 'InProgress' || !subscriptionQuery.data?.gitHubEnabled || attachPr.isPending} onChange={e => setPrDraft(current => ({ ...current, [task.id]: e.target.value }))} /></label><button className="icon-button" aria-label={t('Save pull request URL')} disabled={isManager || task.status !== 'InProgress' || !subscriptionQuery.data?.gitHubEnabled || !isValidGitHubPullRequestUrl(prDraft[task.id] ?? task.pullRequestUrl) || attachPr.isPending} onClick={() => attachPr.mutate({ id: task.id, url: (prDraft[task.id] ?? task.pullRequestUrl ?? '').trim() })}><GitPullRequest size={16} /></button></div>
      </article>)}</div>}
      {!taskQuery.isLoading && !taskQuery.error && selectedProjectId && tasks.length === 0 && <div className="empty-table">{isManager ? t('No tasks yet. Add the first task to this project.') : t('No tasks assigned to you. If you expected tasks here, ask an admin to check project task access.')}</div>}
    </section>
    {showCreate && <div className="modal-backdrop" onMouseDown={e => e.target === e.currentTarget && setShowCreate(false)}><section className="modal" role="dialog" aria-modal="true" aria-labelledby="task-dialog-title"><h2 id="task-dialog-title">{t('Create task')}</h2><form onSubmit={e => { e.preventDefault(); createTask.mutate(); }}>
      <label className="field"><span>{t('Task title')}</span><input required autoFocus value={title} onChange={e => setTitle(e.target.value)} /></label>
      <label className="field"><span>{t('Description')}</span><textarea rows={3} value={description} onChange={e => setDescription(e.target.value)} /></label>
      <div className="form-grid"><label className="field"><span>{t('Priority')}</span><select value={priority} onChange={e => setPriority(e.target.value)}><option>Low</option><option>Medium</option><option>High</option><option>Critical</option></select></label><label className="field"><span>{t('Sprint')}</span><select value={sprintId} onChange={e => setSprintId(e.target.value)}><option value="">{t('No sprint')}</option>{sprintQuery.data?.items.filter(s => !s.isClosed).map(s => <option key={s.id} value={s.id}>{s.title}</option>)}</select></label></div>
      <label className="field"><span>{t('Assignee')}</span><select value={assigneeId || user?.id || ''} onChange={e => setAssigneeId(e.target.value)}><option value="">{t('Select a teammate')}</option>{assignees.map(member => <option key={member.id} value={member.id}>{member.name || member.email} · {t(member.role || 'Member')}</option>)}</select></label>
      {createTask.error && <ErrorBox error={createTask.error} />}
      <div className="modal-actions"><button type="button" className="button" onClick={() => setShowCreate(false)}>{t('Cancel')}</button><button className="button primary" disabled={createTask.isPending || !selectedProjectId}>{createTask.isPending ? t('Creating…') : t('Create task')}</button></div>
    </form></section></div>}
  </>;
}


