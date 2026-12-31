import { useEffect, useRef, useState } from 'react';
import { useLocation, useNavigate, useSearchParams } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Archive, Check, ChevronLeft, ChevronRight, FolderKanban, Github, MailPlus, Pencil, Plus, Search, Trash2, X } from 'lucide-react';
import { projectsApi } from '../api/client';
import type { Page, Project } from '../types/api';
import { ErrorBox, PageHead } from '../components/Layout';
import { RepositoryLink } from '../components/RepositoryLink';
import { usePreferences } from '../context/PreferencesContext';
import { useAuth } from '../context/AuthContext';
import { githubRepositoryMessage, isValidGitHubRepositoryUrl } from '../github';

export function ProjectsPage() {
  const { t } = usePreferences();
  const { user } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [searchParams] = useSearchParams();
  const isManager = user?.role?.toLowerCase() === 'owner' || user?.role?.toLowerCase() === 'admin';
  const [page, setPage] = useState(1);
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState<Project | null>(null);
  const [name, setName] = useState('');
  const [repositoryUrl, setRepositoryUrl] = useState('');
  const [status, setStatus] = useState('Active');
  const [search, setSearch] = useState('');
  const [deleteTarget, setDeleteTarget] = useState<Project | null>(null);
  const [toast, setToast] = useState('');
  const [integrationError, setIntegrationError] = useState('');
  const openedCallbackProject = useRef<string | null>(null);
  const queryClient = useQueryClient();
  const projects = useQuery({
    queryKey: ['projects', page],
    queryFn: async () => (await projectsApi.list(page)).data as Page<Project>,
  });
  const save = useMutation({
    mutationFn: async (): Promise<void> => {
      if (editing) await projectsApi.update(editing.id, { name: name.trim(), status, repositoryUrl: repositoryUrl.trim() || null });
      else await projectsApi.create({ name: name.trim(), repositoryUrl: repositoryUrl.trim() || null });
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['projects'] });
      setOpen(false); setEditing(null); setName(''); setRepositoryUrl(''); setStatus('Active');
    },
  });
  const archive = useMutation({
    mutationFn: (project: Project) => projectsApi.update(project.id, { name: project.name || '', status: 'Archived', repositoryUrl: project.repositoryUrl || null }),
    onSuccess: async () => { await queryClient.invalidateQueries({ queryKey: ['projects'] }); setToast(t('Project archived.')); },
  });
  const removeProject = useMutation({
    mutationFn: (id: string) => projectsApi.remove(id),
    onSuccess: async () => {
      const deletedName = deleteTarget?.name || t('Project');
      setDeleteTarget(null);
      setToast(`${t('Project deleted.')}: ${deletedName}`);
      await queryClient.invalidateQueries({ queryKey: ['projects'] });
    },
  });
  const rows = (projects.data?.items || []).filter(p => (p.name || '').toLowerCase().includes(search.toLowerCase()));
  const startEdit = (project: Project) => {
    setEditing(project); setName(project.name || ''); setRepositoryUrl(project.repositoryUrl || ''); setStatus(project.status || 'Active'); setIntegrationError(''); setOpen(true);
  };
  useEffect(() => {
    const projectId = searchParams.get('projectId');
    const project = projects.data?.items.find(item => item.id === projectId);
    if (isManager && projectId && project && openedCallbackProject.current !== projectId) {
      openedCallbackProject.current = projectId;
      startEdit(project);
    }
  }, [isManager, projects.data, searchParams]);
  useEffect(() => {
    if ((location.state as { githubConnected?: boolean } | null)?.githubConnected) {
      void queryClient.refetchQueries({ queryKey: ['projects'] }).finally(() => {
        setToast(t('GitHub App connected successfully.'));
        navigate('/projects', { replace: true, state: null });
      });
    }
  }, [location.state, navigate, queryClient, t]);
  const installGitHubApp = (project: Project, selectedRepositoryUrl = project.repositoryUrl || '') => {
    const slug = import.meta.env.VITE_GITHUB_APP_SLUG?.trim();
    if (!slug) {
      setIntegrationError(t('Set VITE_GITHUB_APP_SLUG in frontend/.env.local to enable GitHub App installation.'));
      return;
    }
    sessionStorage.setItem(`prosync.github.repository.${project.id}`, selectedRepositoryUrl.trim());
    window.location.assign(`https://github.com/apps/${encodeURIComponent(slug)}/installations/new?state=${encodeURIComponent(project.id)}`);
  };
  const startCreate = () => { setEditing(null); setName(''); setRepositoryUrl(''); setStatus('Active'); setOpen(true); };
  const archiveProject = (project: Project) => {
    if (window.confirm(`${t('Archive project')}: ${project.name || ''}?`)) archive.mutate(project);
  };

  return <>
    {toast && <div className="success-box project-toast" role="status"><Check size={16} />{toast}<button className="success-dismiss" onClick={() => setToast('')} aria-label={t('Dismiss')}>×</button></div>}
    <PageHead eyebrow={t('YOUR WORKSPACE')} title={t('Projects')} subtitle={t('Organize the work that moves your team forward.')} action={isManager && (
      <button className="button primary" onClick={startCreate}><Plus size={17} />{t('New project')}</button>
    )} />
    {projects.error && <ErrorBox error={projects.error} />}
    <section className="content-card table-card projects-page-card">
      <div className="table-toolbar">
        <label className="search-box"><Search size={17} /><input aria-label={t('Search projects')} placeholder={t('Search projects')} value={search} onChange={e => setSearch(e.target.value)} /></label>
        <span className="result-count">{projects.data?.totalCount || 0} {t('projects')}</span>
      </div>
      <div className="table-scroll"><table>
        <thead><tr><th>{t('Project')}</th><th>{t('Status')}</th>{isManager && <th>{t('Actions')}</th>}</tr></thead>
        <tbody>{rows.map(project => <tr key={project.id}>
          <td><div className="member-cell project-name-cell"><span className="project-symbol project-folder-icon"><FolderKanban size={19} strokeWidth={2.1} /></span><div><b>{project.name || t('Untitled project')}</b><span className={`github-project-state ${project.hasRepositoryUrl && project.isGitHubAppInstalled ? 'connected' : project.hasRepositoryUrl ? 'needs-install' : 'disconnected'}`}><Github size={13} />{project.hasRepositoryUrl && project.isGitHubAppInstalled ? t('Connected to GitHub') : project.hasRepositoryUrl ? t('Repo linked — Install App') : t('Not connected')}</span><RepositoryLink url={project.repositoryUrl} compact /></div></div></td>
          <td><span className="pill-status"><i />{t(project.status || 'Active')}</span></td>
          {isManager && <td><div className="row-actions">
            <button className="button ghost small-button" onClick={() => navigate(`/team?projectId=${encodeURIComponent(project.id)}&invite=1`)}><MailPlus size={15} />{t('Invite to project')}</button>
            <button className="button ghost small-button" onClick={() => startEdit(project)}><Pencil size={15} />{t('Edit')}</button>
            {!project.isGitHubAppInstalled && <button className="button ghost small-button github-install-button" onClick={() => installGitHubApp(project)}><Github size={15} />{t('Install GitHub App')}</button>}
            <button className="button ghost small-button archive-button" disabled={archive.isPending} onClick={() => archiveProject(project)}><Archive size={15} />{t('Archive')}</button>
            <button className="button ghost small-button danger-button" disabled={removeProject.isPending} onClick={() => { removeProject.reset(); setDeleteTarget(project); }}><Trash2 size={15} />{t('Delete')}</button>
            {archive.error && archive.variables?.id === project.id && <ErrorBox error={archive.error} />}
          </div></td>}
        </tr>)}</tbody>
      </table>{projects.isLoading && <div className="empty-table">{t('Loading projects…')}</div>}{!projects.isLoading && rows.length === 0 && <div className="empty-table">{t('No projects found.')}</div>}</div>
      <div className="pagination"><span>{t('Page')} {projects.data?.pageNumber || page} {t('of')} {Math.max(1, projects.data?.totalPages || 1)} · {projects.data?.totalCount || 0} {t('results')}</span><div>
        <button aria-label={t('Previous page')} disabled={!projects.data?.hasPreviousPage} onClick={() => setPage(p => p - 1)}><ChevronLeft size={18} /></button>
        <button aria-label={t('Next page')} disabled={!projects.data?.hasNextPage} onClick={() => setPage(p => p + 1)}><ChevronRight size={18} /></button>
      </div></div>
    </section>
    {deleteTarget && <div className="modal-backdrop" onMouseDown={e => e.target === e.currentTarget && setDeleteTarget(null)}><section className="modal" role="dialog" aria-modal="true" aria-labelledby="delete-project-title">
      <button className="modal-x" aria-label={t('Close')} onClick={() => setDeleteTarget(null)}><X size={19} /></button>
      <h2 id="delete-project-title">{t('Delete project?')}</h2>
      <p>{t('This will permanently delete the project')} <b>{deleteTarget.name}</b>.</p>
      {removeProject.error && <><ErrorBox error={removeProject.error} /><div className="notice-box">{t('If this project has tasks, use Archive instead to keep its work.')}</div></>}
      <div className="modal-actions"><button type="button" className="button" onClick={() => setDeleteTarget(null)}>{t('Cancel')}</button><button className="button danger-button" disabled={removeProject.isPending} onClick={() => removeProject.mutate(deleteTarget.id)}><Trash2 size={15} />{removeProject.isPending ? t('Deleting...') : t('Delete project')}</button></div>
    </section></div>}
    {open && <div className="modal-backdrop" onMouseDown={e => e.target === e.currentTarget && setOpen(false)}><section className="modal" role="dialog" aria-modal="true" aria-labelledby="project-dialog-title">
      <button className="modal-x" aria-label={t('Close')} onClick={() => setOpen(false)}><X size={19} /></button>
      <h2 id="project-dialog-title">{editing ? t('Edit project') : t('Create a project')}</h2>
      <form onSubmit={e => { e.preventDefault(); save.mutate(); }}>
        <label className="field"><span>{t('Project name')}</span><input autoFocus required maxLength={120} value={name} onChange={e => setName(e.target.value)} placeholder={t('e.g. Website redesign')} /></label>
        {editing && isManager && <section className="github-integration-panel"><div className="github-integration-heading"><span className={`github-project-state ${editing.hasRepositoryUrl && editing.isGitHubAppInstalled ? 'connected' : editing.hasRepositoryUrl ? 'needs-install' : 'disconnected'}`}><Github size={15} />{editing.hasRepositoryUrl && editing.isGitHubAppInstalled ? t('Connected to GitHub') : editing.hasRepositoryUrl ? t('Repo linked — Install App') : t('Not connected')}</span><p>{editing.isGitHubAppInstalled ? t('Project repository and GitHub App connection.') : t('Install the GitHub App to finish connecting this project.')}</p></div>{!editing.isGitHubAppInstalled && <button type="button" className="button secondary" onClick={() => installGitHubApp(editing, repositoryUrl)}><Github size={16} />{t('Install GitHub App')}</button>}{integrationError && <div className="error-box" role="alert">{integrationError}</div>}</section>}
        <label className="field"><span>{t('GitHub repository URL')} <small>({t('optional')})</small></span><input type="url" inputMode="url" value={repositoryUrl} onChange={e => setRepositoryUrl(e.target.value)} placeholder="https://github.com/owner/repository" aria-invalid={!!repositoryUrl.trim() && !isValidGitHubRepositoryUrl(repositoryUrl)} />{repositoryUrl.trim() && !isValidGitHubRepositoryUrl(repositoryUrl) ? <small className="field-error">{t(githubRepositoryMessage)}</small> : <small>{t('This repository will be available to project members.')}</small>}</label>
        {editing && <label className="field"><span>{t('Status')}</span><select value={status} onChange={e => setStatus(e.target.value)}><option value="Active">{t('Active')}</option><option value="OnHold">{t('On hold')}</option><option value="Completed">{t('Completed')}</option><option value="Archived">{t('Archived')}</option></select></label>}
        <div className="modal-actions"><button type="button" className="button" onClick={() => setOpen(false)}>{t('Cancel')}</button><button className="button primary" disabled={save.isPending || !name.trim() || !isValidGitHubRepositoryUrl(repositoryUrl)}>{save.isPending ? t('Saving...') : t('Save project')}</button></div>
        {save.error && <ErrorBox error={save.error} />}
      </form>
    </section></div>}
  </>;
}
