import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { useMutation, useQueries, useQuery, useQueryClient } from '@tanstack/react-query';
import { Check, MailPlus, Trash2, UserRound, UserRoundX, Users } from 'lucide-react';
import { adminApi, projectsApi } from '../api/client';
import type { InviteUserRequest, Page, Project, ProjectMember, User } from '../types/api';
import { ErrorBox, PageHead } from '../components/Layout';
import { useAuth } from '../context/AuthContext';
import { usePreferences } from '../context/PreferencesContext';
import { RepositoryLink } from '../components/RepositoryLink';
import { githubRepositoryMessage, isValidGitHubRepositoryUrl } from '../github';

type UserWithActive = User & { isActive?: boolean };

export function TeamPage() {
  const { t } = usePreferences();
  const { user } = useAuth();
  const queryClient = useQueryClient();
  const [searchParams] = useSearchParams();
  const isManager = user?.role?.toLowerCase() === 'owner' || user?.role?.toLowerCase() === 'admin';
  const [inviteOpen, setInviteOpen] = useState(false);
  const [email, setEmail] = useState('');
  const [role, setRole] = useState('Member');
  const [specialty, setSpecialty] = useState('');
  const [projectId, setProjectId] = useState(() => searchParams.get('projectId') || '');
  const [repositoryUrl, setRepositoryUrl] = useState('');
  const [activeOverrides, setActiveOverrides] = useState<Record<string, boolean>>({});
  const [success, setSuccess] = useState('');
  const users = useQuery({ queryKey: ['team'], enabled: isManager, queryFn: async () => (await adminApi.users()).data as User[] });
  const projects = useQuery({ queryKey: ['projects', 1, 100], queryFn: async () => (await projectsApi.list(1, 100)).data as Page<Project> });
  useEffect(() => {
    if (isManager && searchParams.get('invite') === '1') setInviteOpen(true);
  }, [isManager, searchParams]);
  useEffect(() => {
    if (!projectId) return;
    const selectedProject = projects.data?.items.find(project => project.id === projectId);
    if (selectedProject?.repositoryUrl) setRepositoryUrl(current => current || selectedProject.repositoryUrl || '');
  }, [projectId, projects.data]);
  const workspaceMembers = (users.data || []).filter(member => member.role?.toLowerCase() === 'member');
  const projectMemberQueries = useQueries({ queries: !isManager ? (projects.data?.items || []).map(project => ({ queryKey: ['project-members', project.id], queryFn: async () => (await projectsApi.members(project.id)).data as ProjectMember[] })) : [] });
  const invite = useMutation({
    mutationFn: () => adminApi.invite({ email: email.trim(), role, specialty: specialty.trim(), repositoryUrl: repositoryUrl.trim() || undefined, projectId: projectId || null } satisfies InviteUserRequest),
    onSuccess: async () => { setSuccess(t('Invitation sent.')); setInviteOpen(false); setEmail(''); setSpecialty(''); setProjectId(''); setRepositoryUrl(''); await queryClient.invalidateQueries({ queryKey: ['team'] }); },
  });
  const statusAction = useMutation({
    mutationFn: ({ id, active }: { id: string; active: boolean }) => active ? adminApi.activate(id) : adminApi.deactivate(id),
    onSuccess: async (_result, action) => { setActiveOverrides(current => ({ ...current, [action.id]: action.active })); setSuccess(action.active ? t('Account activated.') : t('Account deactivated.')); await queryClient.invalidateQueries({ queryKey: ['team'] }); },
  });
  const changeRole = useMutation({
    mutationFn: ({ id, nextRole }: { id: string; nextRole: string }) => adminApi.role(id, nextRole),
    onSuccess: async () => { setSuccess(t('Role updated.')); await queryClient.invalidateQueries({ queryKey: ['team'] }); },
  });
  const deleteUser = useMutation({
    mutationFn: (id: string) => adminApi.deleteUser(id),
    onSuccess: async () => { setSuccess(t('Member permanently deleted.')); await queryClient.invalidateQueries({ queryKey: ['team'] }); await queryClient.invalidateQueries({ queryKey: ['projects'] }); },
  });
  const deleteMember = (member: User) => {
    if (member.role === 'Owner' || member.id === user?.id) return;
    if (window.confirm(`${t('Permanently delete member')} ${member.name || member.email}? ${t('This cannot be undone.')}`)) deleteUser.mutate(member.id);
  };
  const projectMembersError = projectMemberQueries.find(query => query.error)?.error;
  const deleteMemberStatus = (deleteUser.error as { response?: { status?: number } } | null)?.response?.status;
  const deleteMemberHasTaskConflict = deleteMemberStatus === 400 || deleteMemberStatus === 409;

  return <>
    <PageHead eyebrow={isManager ? t('PEOPLE & PERMISSIONS') : t('YOUR WORKSPACE')} title={isManager ? t('Team & access') : t('Team')} subtitle={isManager ? t('Choose teammates, manage roles, and send invitations.') : t('Your assigned projects and their shared repositories.')} action={isManager && <button className="button primary" onClick={() => setInviteOpen(true)}><MailPlus size={17} />{t('Invite member')}</button>} />
    {success && <div className="success-box"><Check size={16} />{success}<button className="success-dismiss" onClick={() => setSuccess('')} aria-label={t('Dismiss')}>×</button></div>}
    {(users.error || projects.error || projectMembersError || invite.error || statusAction.error || changeRole.error || deleteUser.error) && <ErrorBox error={users.error || projects.error || projectMembersError || invite.error || statusAction.error || changeRole.error || deleteUser.error} />}
    {deleteUser.error && deleteMemberHasTaskConflict && <div className="notice-box" role="alert">{t('This member still has assigned tasks. Reassign those tasks before deleting the member, then try again.')}</div>}
    {isManager ? <section className="content-card team-page-card"><div className="section-head"><div><h2>{t('Workspace members')}</h2><p>{workspaceMembers.length} {t('members')}</p></div></div>
      {users.isLoading && <div className="empty-table">{t('Loading team members…')}</div>}
      {workspaceMembers.length ? <div className="team-card-list">{workspaceMembers.map(member => {
        const reportedStatus = (member as UserWithActive).isActive;
        const currentStatus = activeOverrides[member.id] ?? reportedStatus;
        const protectedAccount = member.role === 'Owner' || member.id === user?.id;
        return <article className="team-person-card" key={member.id}>
          <span className="team-person-avatar">{member.name?.trim()[0]?.toUpperCase() || member.email?.[0]?.toUpperCase() || <UserRound size={19} />}</span>
          <div className="team-person-main"><b>{member.name || t('Workspace member')}</b><span>{member.email}</span><small>{member.role || t('Member')} · {member.specialty || t('Specialty not set')}</small></div>
          <span className={`team-active-state ${currentStatus === true ? 'is-active' : currentStatus === false ? 'is-inactive' : 'is-unknown'}`}>{currentStatus === true ? t('Active') : currentStatus === false ? t('Inactive') : t('Status unavailable')}</span>
          {isManager && <div className="team-card-actions">
            {member.role === 'Owner' ? <span className="role-owner-label">Owner</span> : <label className="compact-field"><span>{t('Role')}</span><select aria-label={`${t('Role')}: ${member.name || member.email}`} value={member.role || 'Member'} disabled={changeRole.isPending} onChange={e => changeRole.mutate({ id: member.id, nextRole: e.target.value })}><option value="Member">{t('Member')}</option><option value="Admin">Admin</option></select></label>}
            {currentStatus === true ? <button className="button ghost small-button danger-button" disabled={statusAction.isPending || protectedAccount} onClick={() => statusAction.mutate({ id: member.id, active: false })}><UserRoundX size={15} />{t('Deactivate')}</button> : currentStatus === false ? <button className="button secondary small-button" disabled={statusAction.isPending} onClick={() => statusAction.mutate({ id: member.id, active: true })}><Check size={15} />{t('Activate')}</button> : <><button className="button ghost small-button danger-button" disabled={statusAction.isPending || protectedAccount} onClick={() => statusAction.mutate({ id: member.id, active: false })}><UserRoundX size={15} />{t('Deactivate')}</button><button className="button secondary small-button" disabled={statusAction.isPending} onClick={() => statusAction.mutate({ id: member.id, active: true })}><Check size={15} />{t('Activate')}</button></>}
            <button className="button ghost small-button danger-button" disabled={deleteUser.isPending || protectedAccount} onClick={() => deleteMember(member)}><Trash2 size={15} />{t('Delete member')}</button>
          </div>}
        </article>;
      })}</div> : !users.isLoading && isManager && <div className="empty-state compact"><h3>{t('No team members found.')}</h3><button className="button primary" onClick={() => setInviteOpen(true)}><MailPlus size={16} />{t('Invite member')}</button></div>}
    </section> : <section className="content-card member-team-card">
      <div className="section-head"><div><h2>{t('Your project teams')}</h2><p>{t('Only projects assigned to you are listed here.')}</p></div></div>
      {projects.isLoading ? <div className="empty-table">{t('Loading projects.')}</div> : projects.data?.items.length ? <div className="member-team-project-grid">{projects.data.items.map((project, index) => {
        const memberQuery = projectMemberQueries[index];
        return <article className="member-team-project" key={project.id}>
          <span className="project-symbol project-folder-icon"><Users size={18} /></span>
          <div className="member-team-project-content"><div className="member-team-project-heading"><h3>{project.name || t('Untitled project')}</h3><RepositoryLink url={project.repositoryUrl} compact /></div>
            {memberQuery?.isLoading ? <small>{t('Loading project members.')}</small> : memberQuery?.data?.length ? <ul className="project-member-list">{memberQuery.data.map(member => <li key={member.userId}><span className="project-member-avatar">{member.fullName.trim()[0]?.toUpperCase() || 'M'}</span><span><b>{member.fullName}</b><small>{member.specialization || t('Specialty not set')} · {t(member.role)}</small></span></li>)}</ul> : <small>{memberQuery?.error ? t('Could not load this project team.') : t('No teammates are assigned to this project yet.')}</small>}
          </div>
        </article>;
      })}</div> : <div className="empty-state compact"><h3>{t('No projects assigned yet')}</h3><p>{t('When a project is assigned to you, it will appear here.')}</p></div>}
    </section>}
    {inviteOpen && <div className="modal-backdrop" onMouseDown={e => e.target === e.currentTarget && setInviteOpen(false)}><section className="modal" role="dialog" aria-modal="true" aria-labelledby="invite-title"><h2 id="invite-title">{t('Invite a teammate')}</h2><form onSubmit={e => { e.preventDefault(); invite.mutate(); }}><label className="field"><span>{t('Email address')}</span><input type="email" autoFocus required value={email} onChange={e => setEmail(e.target.value)} placeholder="teammate@company.com" /></label><label className="field"><span>{t('Workspace role')}</span><select value={role} onChange={e => setRole(e.target.value)}><option value="Member">{t('Member')}</option><option value="Admin">Admin</option></select></label><label className="field"><span>{t('Specialty')}</span><input value={specialty} onChange={e => setSpecialty(e.target.value)} placeholder={t('e.g. Frontend engineering')} /></label><label className="field"><span>{t('Project (optional)')}</span><select value={projectId} onChange={e => { const next = e.target.value; setProjectId(next); setRepositoryUrl(projects.data?.items.find(project => project.id === next)?.repositoryUrl || ''); }}><option value="">{t('None / Workspace only')}</option>{projects.data?.items.map(project => <option key={project.id} value={project.id}>{project.name || t('Untitled project')}</option>)}</select></label><label className="field"><span>{t('GitHub repository URL')} <small>({t('optional')})</small></span><input type="url" inputMode="url" value={repositoryUrl} onChange={e => setRepositoryUrl(e.target.value)} placeholder="https://github.com/owner/repository" aria-invalid={!!repositoryUrl.trim() && !isValidGitHubRepositoryUrl(repositoryUrl)} />{repositoryUrl.trim() && !isValidGitHubRepositoryUrl(repositoryUrl) && <small className="field-error">{t(githubRepositoryMessage)}</small>}</label><div className="notice-box invitation-repository-note">{repositoryUrl.trim() ? <>{t('This GitHub repository URL will be included in the invitation email:')} <RepositoryLink url={repositoryUrl} compact /></> : t('If you add a repository URL, it will be included in the invitation email so the new member can open the team repository.')}</div>{invite.error && <ErrorBox error={invite.error} />}<div className="modal-actions"><button type="button" className="button" onClick={() => setInviteOpen(false)}>{t('Cancel')}</button><button className="button primary" disabled={invite.isPending || !isValidGitHubRepositoryUrl(repositoryUrl)}>{invite.isPending ? t('Sending invitation…') : t('Send invitation')}</button></div></form></section></div>}
  </>;
}


