import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Check, MailPlus, UserRound, UserRoundX } from 'lucide-react';
import { adminApi } from '../api/client';
import type { InviteUserRequest, User } from '../types/api';
import { ErrorBox, PageHead } from '../components/Layout';
import { useAuth } from '../context/AuthContext';
import { usePreferences } from '../context/PreferencesContext';

type UserWithActive = User & { isActive?: boolean };

export function TeamPage() {
  const { t } = usePreferences();
  const { user } = useAuth();
  const queryClient = useQueryClient();
  const isManager = user?.role?.toLowerCase() === 'owner' || user?.role?.toLowerCase() === 'admin';
  const [inviteOpen, setInviteOpen] = useState(false);
  const [email, setEmail] = useState('');
  const [role, setRole] = useState('Member');
  const [specialty, setSpecialty] = useState('');
  const [activeOverrides, setActiveOverrides] = useState<Record<string, boolean>>({});
  const [success, setSuccess] = useState('');
  const users = useQuery({ queryKey: ['team'], enabled: isManager, queryFn: async () => (await adminApi.users()).data as User[] });
  const invite = useMutation({
    mutationFn: () => adminApi.invite({ email: email.trim(), role, specialty: specialty.trim() } satisfies InviteUserRequest),
    onSuccess: async () => { setSuccess(t('Invitation sent.')); setInviteOpen(false); setEmail(''); setSpecialty(''); await queryClient.invalidateQueries({ queryKey: ['team'] }); },
  });
  const statusAction = useMutation({
    mutationFn: ({ id, active }: { id: string; active: boolean }) => active ? adminApi.activate(id) : adminApi.deactivate(id),
    onSuccess: async (_result, action) => { setActiveOverrides(current => ({ ...current, [action.id]: action.active })); setSuccess(action.active ? t('Account activated.') : t('Account deactivated.')); await queryClient.invalidateQueries({ queryKey: ['team'] }); },
  });
  const changeRole = useMutation({
    mutationFn: ({ id, nextRole }: { id: string; nextRole: string }) => adminApi.role(id, nextRole),
    onSuccess: async () => { setSuccess(t('Role updated.')); await queryClient.invalidateQueries({ queryKey: ['team'] }); },
  });

  return <>
    <PageHead eyebrow={t('PEOPLE & PERMISSIONS')} title={t('Team & access')} subtitle={t('Choose teammates, manage roles, and send invitations.')} action={isManager && <button className="button primary" onClick={() => setInviteOpen(true)}><MailPlus size={17} />{t('Invite member')}</button>} />
    {success && <div className="success-box"><Check size={16} />{success}<button className="success-dismiss" onClick={() => setSuccess('')} aria-label={t('Dismiss')}>×</button></div>}
    {(users.error || invite.error || statusAction.error || changeRole.error) && <ErrorBox error={users.error || invite.error || statusAction.error || changeRole.error} />}
    {!isManager && <div className="notice-box">{t('Only Owners and Admins can manage team access.')}</div>}
    <section className="content-card team-page-card"><div className="section-head"><div><h2>{t('Workspace members')}</h2><p>{users.data?.length || 0} {t('members')}</p></div></div>
      {users.isLoading && <div className="empty-table">{t('Loading team members…')}</div>}
      {users.data?.length ? <div className="team-card-list">{users.data.map(member => {
        const reportedStatus = (member as UserWithActive).isActive;
        const currentStatus = activeOverrides[member.id] ?? reportedStatus;
        const protectedAccount = member.role === 'Owner' || member.id === user?.id;
        return <article className="team-person-card" key={member.id}>
          <span className="team-person-avatar">{member.name?.trim()[0]?.toUpperCase() || member.email?.[0]?.toUpperCase() || <UserRound size={19} />}</span>
          <div className="team-person-main"><b>{member.name || t('Workspace member')}</b><span>{member.email}</span><small>{member.role || t('Member')} · {member.isEmailVerified ? t('Email verified') : t('Email not verified')}</small></div>
          <span className={`team-active-state ${currentStatus === true ? 'is-active' : currentStatus === false ? 'is-inactive' : 'is-unknown'}`}>{currentStatus === true ? t('Active') : currentStatus === false ? t('Inactive') : t('Status unavailable')}</span>
          {isManager && <div className="team-card-actions">
            {member.role === 'Owner' ? <span className="role-owner-label">Owner</span> : <label className="compact-field"><span>{t('Role')}</span><select aria-label={`${t('Role')}: ${member.name || member.email}`} value={member.role || 'Member'} disabled={changeRole.isPending} onChange={e => changeRole.mutate({ id: member.id, nextRole: e.target.value })}><option value="Member">{t('Member')}</option><option value="Admin">Admin</option></select></label>}
            {currentStatus === true ? <button className="button ghost small-button danger-button" disabled={statusAction.isPending || protectedAccount} onClick={() => statusAction.mutate({ id: member.id, active: false })}><UserRoundX size={15} />{t('Deactivate')}</button> : currentStatus === false ? <button className="button secondary small-button" disabled={statusAction.isPending} onClick={() => statusAction.mutate({ id: member.id, active: true })}><Check size={15} />{t('Activate')}</button> : <><button className="button ghost small-button danger-button" disabled={statusAction.isPending || protectedAccount} onClick={() => statusAction.mutate({ id: member.id, active: false })}><UserRoundX size={15} />{t('Deactivate')}</button><button className="button secondary small-button" disabled={statusAction.isPending} onClick={() => statusAction.mutate({ id: member.id, active: true })}><Check size={15} />{t('Activate')}</button></>}
          </div>}
        </article>;
      })}</div> : !users.isLoading && isManager && <div className="empty-state compact"><h3>{t('No team members found.')}</h3><button className="button primary" onClick={() => setInviteOpen(true)}><MailPlus size={16} />{t('Invite member')}</button></div>}
    </section>
    {inviteOpen && <div className="modal-backdrop" onMouseDown={e => e.target === e.currentTarget && setInviteOpen(false)}><section className="modal" role="dialog" aria-modal="true" aria-labelledby="invite-title"><h2 id="invite-title">{t('Invite a teammate')}</h2><form onSubmit={e => { e.preventDefault(); invite.mutate(); }}><label className="field"><span>{t('Email address')}</span><input type="email" autoFocus required value={email} onChange={e => setEmail(e.target.value)} placeholder="teammate@company.com" /></label><label className="field"><span>{t('Workspace role')}</span><select value={role} onChange={e => setRole(e.target.value)}><option value="Member">{t('Member')}</option><option value="Admin">Admin</option></select></label><label className="field"><span>{t('Specialty')}</span><input value={specialty} onChange={e => setSpecialty(e.target.value)} placeholder={t('e.g. Frontend engineering')} /></label>{invite.error && <ErrorBox error={invite.error} />}<div className="modal-actions"><button type="button" className="button" onClick={() => setInviteOpen(false)}>{t('Cancel')}</button><button className="button primary" disabled={invite.isPending}>{invite.isPending ? t('Sending invitation…') : t('Send invitation')}</button></div></form></section></div>}
  </>;
}
