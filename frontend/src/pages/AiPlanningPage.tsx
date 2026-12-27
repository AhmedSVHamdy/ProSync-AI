import { useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowDown, ArrowUp, Check, Layers, Plus, Search, Sparkles, Trash2, Users } from 'lucide-react';
import { accountApi, adminApi, aiApi, projectsApi } from '../api/client';
import type { Page, PlannedTask, Project, ProjectPlan, SprintPlan, Subscription, User } from '../types/api';
import { ErrorBox, PageHead } from '../components/Layout';
import { useAuth } from '../context/AuthContext';
import { usePreferences } from '../context/PreferencesContext';

const priorities = ['Low', 'Medium', 'High', 'Critical'] as const;
type ApiErrorShape = { response?: { status?: number; data?: { message?: string; title?: string; detail?: string; errors?: Record<string, string[] | string> } }; message?: string };
const apiErrorMessage = (error: unknown, fallback: string) => {
  const value = error as ApiErrorShape;
  const data = value.response?.data;
  const validation = data?.errors ? Object.values(data.errors).flatMap(item => Array.isArray(item) ? item : [item]).filter(Boolean).join(' ') : '';
  return validation || data?.message || data?.detail || data?.title || value.message || fallback;
};
const tempServiceError = '\u0627\u0644\u062e\u062f\u0645\u0629 \u0645\u0636\u063a\u0648\u0637\u0629 \u0645\u0624\u0642\u062a\u0627\u064b\u060c \u062c\u0631\u0651\u0628 \u062a\u0627\u0646\u064a \u0628\u0639\u062f \u0642\u0644\u064a\u0644.';
const today = () => new Date().toISOString().slice(0, 10);

export function AiPlanningPage() {
  const { t } = usePreferences();
  const { user } = useAuth();
  const queryClient = useQueryClient();
  const isManager = user?.role?.toLowerCase() === 'owner' || user?.role?.toLowerCase() === 'admin';
  const [projectId, setProjectId] = useState('');
  const [description, setDescription] = useState('');
  const [selectedIds, setSelectedIds] = useState<string[]>([]);
  const [search, setSearch] = useState('');
  const [plan, setPlan] = useState<ProjectPlan | null>(null);
  const [startDate, setStartDate] = useState(today);
  const [confirmed, setConfirmed] = useState(false);

  const projects = useQuery({ queryKey: ['projects', 1], queryFn: async () => (await projectsApi.list(1)).data as Page<Project> });
  const members = useQuery({ queryKey: ['team'], enabled: isManager, queryFn: async () => (await adminApi.users()).data as User[] });
  const subscription = useQuery({ queryKey: ['subscription'], queryFn: async () => (await accountApi.subscription()).data as Subscription });
  const memberOptions = useMemo(() => (members.data || []).filter(member => member.role?.toLowerCase() === 'member'), [members.data]);
  const selectedMembers = useMemo(() => memberOptions.filter(member => selectedIds.includes(member.id)), [memberOptions, selectedIds]);
  const visibleMembers = useMemo(() => memberOptions.filter(member => `${member.name || ''} ${member.specialty || ''}`.toLowerCase().includes(search.toLowerCase())), [memberOptions, search]);

  const preview = useMutation({
    mutationFn: async () => (await aiApi.preview({ projectId, description: description.trim(), teamMemberIds: selectedIds })).data as ProjectPlan,
    onSuccess: async data => {
      let assignmentIndex = 0;
      const normalized: ProjectPlan = {
        ...data,
        sprints: (data.sprints || []).map(sprint => ({
          ...sprint,
          title: sprint.title || '',
          durationDays: sprint.durationDays || 7,
          tasks: (sprint.tasks || []).map(task => {
            const match = selectedMembers.find(member => member.id === task.suggestedAssigneeId)
              || selectedMembers.find(member => member.name?.trim().toLowerCase() === task.suggestedAssigneeName?.trim().toLowerCase())
              || selectedMembers[assignmentIndex % Math.max(1, selectedMembers.length)];
            assignmentIndex += 1;
            return { ...task, title: task.title || '', description: task.description || '', priority: priorities.includes(task.priority as typeof priorities[number]) ? task.priority : 'Medium', estimatedHours: task.estimatedHours > 0 ? task.estimatedHours : 1, suggestedAssigneeId: match?.id, suggestedAssigneeName: match?.name || match?.email || '' };
          }),
        })),
      };
      setPlan(normalized); setConfirmed(false); await queryClient.invalidateQueries({ queryKey: ['subscription'] });
    },
  });
  const confirm = useMutation({
    mutationFn: async () => aiApi.confirm({ projectId, startDate: new Date(`${startDate}T00:00:00.000Z`).toISOString(), sprints: plan?.sprints || [] }),
    onSuccess: async () => { setConfirmed(true); await queryClient.invalidateQueries({ queryKey: ['subscription'] }); await queryClient.invalidateQueries({ queryKey: ['tasks'] }); await queryClient.invalidateQueries({ queryKey: ['sprints'] }); },
  });

  const updateSprint = (sprintIndex: number, patch: Partial<SprintPlan>) => setPlan(current => current && ({ ...current, sprints: current.sprints.map((sprint, index) => index === sprintIndex ? { ...sprint, ...patch } : sprint) }));
  const updateTask = (sprintIndex: number, taskIndex: number, patch: Partial<PlannedTask>) => setPlan(current => current && ({ ...current, sprints: current.sprints.map((sprint, index) => index === sprintIndex ? { ...sprint, tasks: sprint.tasks.map((task, itemIndex) => itemIndex === taskIndex ? { ...task, ...patch } : task) } : sprint) }));
  const moveSprint = (index: number, delta: number) => setPlan(current => {
    if (!current) return current;
    const target = index + delta;
    if (target < 0 || target >= current.sprints.length) return current;
    const sprints = [...current.sprints]; [sprints[index], sprints[target]] = [sprints[target], sprints[index]];
    return { ...current, sprints };
  });
  const moveTask = (sprintIndex: number, taskIndex: number, delta: number) => setPlan(current => {
    if (!current) return current;
    const tasks = [...current.sprints[sprintIndex].tasks];
    const target = taskIndex + delta;
    if (target < 0 || target >= tasks.length) return current;
    [tasks[taskIndex], tasks[target]] = [tasks[target], tasks[taskIndex]];
    return { ...current, sprints: current.sprints.map((sprint, index) => index === sprintIndex ? { ...sprint, tasks } : sprint) };
  });
  const removeTask = (sprintIndex: number, taskIndex: number) => updateSprint(sprintIndex, { tasks: plan?.sprints[sprintIndex].tasks.filter((_, index) => index !== taskIndex) || [] });
  const addTask = (sprintIndex: number) => {
    const assignee = selectedMembers[0];
    if (!assignee) return;
    const task: PlannedTask = { title: '', description: '', priority: 'Medium', estimatedHours: 1, suggestedAssigneeId: assignee.id, suggestedAssigneeName: assignee.name || assignee.email || '' };
    updateSprint(sprintIndex, { tasks: [...(plan?.sprints[sprintIndex].tasks || []), task] });
  };
  const addSprint = () => setPlan(current => current && ({ ...current, sprints: [...current.sprints, { title: `Sprint ${current.sprints.length + 1}`, durationDays: 7, tasks: [{ title: '', description: '', priority: 'Medium', estimatedHours: 1, suggestedAssigneeId: selectedMembers[0]?.id, suggestedAssigneeName: selectedMembers[0]?.name || '' }] }] }));
  const planProblems = useMemo(() => {
    if (!plan) return [];
    const errors: string[] = [];
    plan.sprints.forEach((sprint, sprintIndex) => {
      if (!sprint.title?.trim()) errors.push(`${t('Sprint')} ${sprintIndex + 1}: ${t('Enter a sprint title.')}`);
      if (!Number.isInteger(sprint.durationDays) || sprint.durationDays < 1 || sprint.durationDays > 30) errors.push(`${sprint.title || `${t('Sprint')} ${sprintIndex + 1}`}: ${t('Duration must be between 1 and 30 days.')}`);
      if (sprint.tasks.length === 0) errors.push(`${sprint.title || `${t('Sprint')} ${sprintIndex + 1}`}: ${t('Add at least one task to this sprint.')}`);
      sprint.tasks.forEach((task, taskIndex) => {
        if (!task.title?.trim()) errors.push(`${sprint.title || `${t('Sprint')} ${sprintIndex + 1}`}, ${t('Task')} ${taskIndex + 1}: ${t('Enter a task title.')}`);
        if (!Number.isFinite(task.estimatedHours) || task.estimatedHours <= 0) errors.push(`${task.title || `${t('Task')} ${taskIndex + 1}`}: ${t('Estimated hours must be greater than 0.')}`);
        if (!task.suggestedAssigneeId || !selectedIds.includes(task.suggestedAssigneeId)) errors.push(`${task.title || `${t('Task')} ${taskIndex + 1}`}: ${t('Choose a teammate from the selected list.')}`);
      });
    });
    return errors;
  }, [plan, selectedIds, t]);

  const previewStatus = preview.error as ApiErrorShape | null;
  const previewIsTemporary = previewStatus?.response?.status === 429 || previewStatus?.response?.status === 503;
  const confirmError = confirm.error ? apiErrorMessage(confirm.error, t('Could not save this plan.')) : '';

  return <>
    <PageHead eyebrow={t('AI WORKSPACE')} title={t('AI task breakdown')} subtitle={t('Choose the project and teammates, then review and edit the generated plan before saving.')} />
    {(projects.error || members.error || subscription.error) && <ErrorBox error={projects.error || members.error || subscription.error} />}
    <div className="ai-layout ai-planning-layout">
      <section className="content-card ai-form-card">
        <div className="card-heading"><span className="ai-spark"><Sparkles size={18} /></span><div><h2>{t('Plan a project')}</h2><p>{t('Your selected teammates will be used for task assignment suggestions.')}</p></div></div>
        <label className="field"><span>{t('Project')}</span><select value={projectId} onChange={event => setProjectId(event.target.value)}><option value="">{t('Select a project')}</option>{projects.data?.items.map(project => <option key={project.id} value={project.id}>{project.name}</option>)}</select></label>
        <label className="field"><span>{t('Project brief')}</span><textarea rows={6} value={description} onChange={event => setDescription(event.target.value)} placeholder={t('Describe the outcome, requirements, and constraints for this project.')} /></label>
        <div className="member-picker"><div className="member-picker-head"><div><h3><Users size={17} />{t('Choose teammates')}</h3><p>{selectedIds.length} {t('selected')}</p></div>{memberOptions.length ? <button className="text-button" type="button" onClick={() => setSelectedIds(selectedIds.length === memberOptions.length ? [] : memberOptions.map(member => member.id))}>{selectedIds.length === memberOptions.length ? t('Clear selection') : t('Select all')}</button> : null}</div>
          {isManager && <label className="search-box member-search"><Search size={16} /><input value={search} onChange={event => setSearch(event.target.value)} placeholder={t('Search by name or specialty')} /></label>}
          {members.isLoading && <div className="muted-empty">{t('Loading team members...')}</div>}
          {!isManager && <div className="notice-box">{t('Ask an Owner or Admin to choose teammates. The plan can still use the active team automatically.')}</div>}
          {isManager && !members.isLoading && memberOptions.length === 0 && <div className="muted-empty">{t('No team members found.')}</div>}
          <div className="member-choice-list">{visibleMembers.map(member => <label className={`member-choice ${selectedIds.includes(member.id) ? 'selected' : ''}`} key={member.id}><input type="checkbox" checked={selectedIds.includes(member.id)} onChange={() => setSelectedIds(current => current.includes(member.id) ? current.filter(id => id !== member.id) : [...current, member.id])} /><span className="member-choice-avatar">{member.name?.trim()[0]?.toUpperCase() || 'U'}</span><span className="member-choice-copy"><b>{member.name || t('Workspace member')}</b><small>{member.specialty?.trim() || t('Specialty not set')} - {t('Member')}</small></span>{selectedIds.includes(member.id) && <Check size={17} />}</label>)}</div>
        </div>
        <div className="quota-box"><span className="quota-spark"><Sparkles size={16} /></span><div><b>{t('AI plan allowance')}</b><small>{t('Used')} {subscription.data?.aiPlansUsed || 0} {t('of')} {subscription.data?.maxAiPlansPerMonth || 0} {t('AI plans this month')}</small></div><span className="quota-number">{Math.max(0, (subscription.data?.maxAiPlansPerMonth || 0) - (subscription.data?.aiPlansUsed || 0))} {t('left')}</span></div>
        <button className="button primary full generate-plan-button" disabled={preview.isPending || !projectId || !description.trim() || selectedIds.length === 0} onClick={() => preview.mutate()}>{preview.isPending ? <span className="spinner" /> : <Sparkles size={18} />}{preview.isPending ? t('Generating preview...') : t('Generate plan preview')}</button>
        {!selectedIds.length && isManager && <small className="form-hint">{t('Select at least one teammate to preview assignments.')}</small>}
        {preview.error && <div className="inline-response error-box" role="alert">{previewIsTemporary ? tempServiceError : apiErrorMessage(preview.error, t('Could not generate a preview.'))}{previewIsTemporary && <button className="button ghost retry-button" onClick={() => preview.mutate()}>{t('Try again')}</button>}</div>}
      </section>
      <section className="content-card preview-card"><div className="section-head"><div><h2>{t('Plan preview')}</h2><p>{t('Review and edit sprints and task assignments before creating tasks.')}</p></div><span className={`preview-state ${plan ? 'ready' : ''}`}><i />{plan ? t('Ready to review') : t('Waiting for input')}</span></div>
        {!plan ? <div className="preview-placeholder"><div className="preview-art"><div className="art-card art-back" /><div className="art-card art-mid" /><div className="art-card art-front"><Sparkles size={20} /><span /><span /><span /></div></div><b>{t('Your plan will appear here')}</b><p>{t('Choose a project, teammates, and project brief to get started.')}</p></div> : <>
          <div className="design-box"><span className="eyebrow">{t('SYSTEM DESIGN')}</span><p dir="auto">{plan.systemDesign?.summary || t('No design summary provided.')}</p>{!!plan.systemDesign?.components?.length && <div className="component-chips">{plan.systemDesign.components.map(component => <span dir="auto" key={component}>{component}</span>)}</div>}{plan.systemDesign?.dataFlow && <small dir="auto">{plan.systemDesign.dataFlow}</small>}</div>
          <div className="start-date-field"><label className="field"><span>{t('Project start date')}</span><input type="date" value={startDate} onChange={event => setStartDate(event.target.value)} /></label><p>{t('This date starts the first sprint. Later sprints follow in order.')}</p></div>
          <div className="preview-sprints">{plan.sprints.map((sprint, sprintIndex) => <article className="preview-sprint editable-sprint" key={`sprint-${sprintIndex}`}>
            <div className="sprint-preview-head"><span className="sprint-number" aria-label={`${t('Sprint')} ${sprintIndex + 1}`}><Layers size={17} /><b>{String(sprintIndex + 1).padStart(2, '0')}</b></span><div className="sprint-edit-fields"><label className="field"><span>{t('Sprint title')}</span><textarea className="sprint-title-input" dir="auto" rows={2} value={sprint.title} onChange={event => updateSprint(sprintIndex, { title: event.target.value })} /></label><label className="field duration-field"><span>{t('Days')}</span><input type="number" min={1} max={30} step={1} value={sprint.durationDays} onChange={event => updateSprint(sprintIndex, { durationDays: Number(event.target.value) })} /></label></div><div className="order-actions"><button className="icon-button" aria-label={t('Move sprint up')} title={t('Move up')} disabled={sprintIndex === 0} onClick={() => moveSprint(sprintIndex, -1)}><ArrowUp size={17} /></button><button className="icon-button" aria-label={t('Move sprint down')} title={t('Move down')} disabled={sprintIndex === plan.sprints.length - 1} onClick={() => moveSprint(sprintIndex, 1)}><ArrowDown size={17} /></button></div></div>
            <div className="preview-task-edit-list">{sprint.tasks.map((task, taskIndex) => <article className="preview-task-editor" key={`task-${sprintIndex}-${taskIndex}`}><div className="task-editor-titlebar"><span className="column-dot dot-0" /><strong>{t('Task')} {taskIndex + 1}</strong><div className="order-actions"><button className="icon-button" aria-label={t('Move task up')} title={t('Move up')} disabled={taskIndex === 0} onClick={() => moveTask(sprintIndex, taskIndex, -1)}><ArrowUp size={16} /></button><button className="icon-button" aria-label={t('Move task down')} title={t('Move down')} disabled={taskIndex === sprint.tasks.length - 1} onClick={() => moveTask(sprintIndex, taskIndex, 1)}><ArrowDown size={16} /></button><button className="icon-button danger-icon" aria-label={t('Delete task')} title={t('Delete task')} onClick={() => removeTask(sprintIndex, taskIndex)}><Trash2 size={16} /></button></div></div>
              <div className="task-editor-grid"><label className="field task-title-field"><span>{t('Task title')}</span><input dir="auto" value={task.title || ''} onChange={event => updateTask(sprintIndex, taskIndex, { title: event.target.value })} /></label><label className="field task-description-field"><span>{t('Description')}</span><textarea dir="auto" rows={2} value={task.description || ''} onChange={event => updateTask(sprintIndex, taskIndex, { description: event.target.value })} /></label><label className="field"><span>{t('Priority')}</span><select value={task.priority || 'Medium'} onChange={event => updateTask(sprintIndex, taskIndex, { priority: event.target.value })}>{priorities.map(priority => <option key={priority} value={priority}>{t(priority)}</option>)}</select></label><label className="field"><span>{t('Estimated hours')}</span><input type="number" min="0.1" step="0.5" value={task.estimatedHours || ''} onChange={event => updateTask(sprintIndex, taskIndex, { estimatedHours: Number(event.target.value) })} /></label><label className="field task-assignee-field"><span>{t('Assignee')}</span><select required value={task.suggestedAssigneeId || ''} onChange={event => { const member = selectedMembers.find(candidate => candidate.id === event.target.value); updateTask(sprintIndex, taskIndex, { suggestedAssigneeId: member?.id, suggestedAssigneeName: member?.name || member?.email || '' }); }}>{selectedMembers.map(member => <option key={member.id} value={member.id}>{member.name || member.email} - {member.specialty || t('Specialty not set')}</option>)}</select></label></div>
            </article>)}</div><button className="button ghost add-preview-task" onClick={() => addTask(sprintIndex)} disabled={!selectedMembers.length}><Plus size={16} />{t('Add task to sprint')}</button>
          </article>)}</div>
          <button className="button secondary add-preview-sprint" onClick={addSprint}><Plus size={16} />{t('Add sprint')}</button>
          {planProblems.length > 0 && <div className="inline-response validation-list" role="alert"><b>{t('Fix these items before confirming:')}</b><ul>{planProblems.map((problem, index) => <li key={index}>{problem}</li>)}</ul></div>}
          <button className="button primary full confirm-plan-button" disabled={confirm.isPending || confirmed || planProblems.length > 0 || !startDate} onClick={() => confirm.mutate()}><Check size={18} />{confirmed ? t('Plan confirmed and tasks created') : confirm.isPending ? t('Saving plan...') : t('Confirm and create tasks')}</button>
          {confirm.error && <div className="inline-response error-box" role="alert">{confirmError}</div>}
          {confirmed && <div className="success-box">{t('Tasks and sprints were created and assigned to the selected teammates.')}</div>}
        </>}
      </section>
    </div>
  </>;
}
