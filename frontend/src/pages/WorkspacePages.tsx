import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Bell, Check, GitPullRequest, ShieldCheck, Sparkles, UserRound, Users } from 'lucide-react';
import { accountApi } from '../api/client';
import type { Settings, Subscription } from '../types/api';
import { ErrorBox, PageHead } from '../components/Layout';
import { useAuth } from '../context/AuthContext';
import { usePreferences } from '../context/PreferencesContext';

export function SettingsPage() {
  const { t } = usePreferences();
  const { user } = useAuth();
  const queryClient = useQueryClient();
  const role = user?.role?.toLowerCase();
  const isManager = role === 'owner' || role === 'admin';
  const isMember = role === 'member';
  const isOwner = role === 'owner';
  const settingsQuery = useQuery({ queryKey: ['settings'], queryFn: async () => (await accountApi.settings()).data as Settings });
  const subscriptionQuery = useQuery({ queryKey: ['subscription'], enabled: isManager, queryFn: async () => (await accountApi.subscription()).data as Subscription });
  const [specialty, setSpecialty] = useState(user?.specialty || '');
  const [saved, setSaved] = useState(false);
  useEffect(() => setSpecialty(user?.specialty || ''), [user?.specialty]);

  const preferences = useMutation({
    mutationFn: (value: Settings) => accountApi.updateSettings(value),
    onSuccess: async () => { await queryClient.invalidateQueries({ queryKey: ['settings'] }); setSaved(true); window.setTimeout(() => setSaved(false), 2400); },
  });
  const updateSpecialty = useMutation({
    mutationFn: () => accountApi.specialty(specialty.trim()),
    onSuccess: () => { setSaved(true); window.setTimeout(() => setSaved(false), 2400); },
  });
  const updatePlan = useMutation({
    mutationFn: (tier: string) => accountApi.updatePlan(tier),
    onSuccess: async () => { await queryClient.invalidateQueries({ queryKey: ['subscription'] }); setSaved(true); window.setTimeout(() => setSaved(false), 2400); },
  });

  const setPreference = (key: keyof Settings, value: boolean) => preferences.mutate({
    emailNotifications: settingsQuery.data?.emailNotifications ?? true,
    notificationsEnabled: settingsQuery.data?.notificationsEnabled ?? true,
    [key]: value,
  });

  return <>
    <PageHead eyebrow={t('PREFERENCES')} title={t('Settings')} subtitle={t('Manage your profile and notification preferences.')} />
    {saved && <div className="success-box"><Check size={16} />{t('Settings saved successfully.')}</div>}
    {(settingsQuery.error || subscriptionQuery.error || preferences.error || updateSpecialty.error || updatePlan.error) && <ErrorBox error={settingsQuery.error || subscriptionQuery.error || preferences.error || updateSpecialty.error || updatePlan.error} />}
    <section className="settings-profile-card content-card">
      <span className="settings-profile-avatar"><UserRound size={23} /></span>
      <div><span className="eyebrow">{t('YOUR PROFILE')}</span><h2>{user?.name || t('Workspace member')}</h2><p>{user?.email}</p></div>
      <span className="settings-role-badge"><ShieldCheck size={15} />{t(user?.role || 'Member')}</span>
    </section>
    <div className="settings-layout member-settings-layout">
      <section className="content-card settings-card">
        <div className="settings-section-head"><span className="settings-icon"><Bell size={17} /></span><div><h2>{t('Notifications')}</h2><p>{t('Choose how ProSync keeps you in the loop.')}</p></div></div>
        <Toggle label={t('In-app notifications')} description={t('Show task and project updates in your inbox.')} checked={settingsQuery.data?.notificationsEnabled ?? true} disabled={preferences.isPending} onChange={value => setPreference('notificationsEnabled', value)} />
        <Toggle label={t('Email notifications')} description={t('Send important updates to your email address.')} checked={settingsQuery.data?.emailNotifications ?? true} disabled={preferences.isPending} onChange={value => setPreference('emailNotifications', value)} />
        <div className="settings-divider" />
        <div className="settings-section-head"><span className="settings-icon"><Users size={17} /></span><div><h2>{t('Your specialty')}</h2><p>{t('Help your teammates understand your area of work.')}</p></div></div>
        <label className="field"><span>{t('Specialty')}</span><input value={specialty} readOnly={isMember} onChange={event => setSpecialty(event.target.value)} placeholder={t('No specialty set')} /></label>
        {isMember ? <small className="specialty-managed-note">{t('Your specialty is managed by your Owner or Admin.')}</small> : <button className="button secondary" disabled={!specialty.trim() || updateSpecialty.isPending} onClick={() => updateSpecialty.mutate()}>{updateSpecialty.isPending ? t('Saving...') : t('Save specialty')}</button>}
      </section>
      {isManager && <section className="content-card settings-card subscription-card">
        <div className="settings-section-head"><span className="settings-icon"><Sparkles size={17} /></span><div><h2>{t('Subscription')}</h2><p>{t('Plan details and feature availability.')}</p></div></div>
        <div className="plan-banner"><div><span className="eyebrow">{t('CURRENT PLAN')}</span><h3>{subscriptionQuery.data?.planTier || t('Loading plan')}</h3><p>{t('Built to help your team do its best work.')}</p></div><span className="plan-symbol"><Sparkles size={20} /></span></div>
        <div className="plan-detail"><span>{t('Employee limit')}</span><b>{subscriptionQuery.data?.maxEmployees ?? '—'} {t('seats')}</b></div>
        <div className="plan-detail"><span>{t('GitHub integration')}</span><b className={subscriptionQuery.data?.gitHubEnabled ? 'enabled-label' : 'disabled-label'}>{subscriptionQuery.data?.gitHubEnabled ? t('Enabled') : t('Disabled')}</b></div>
        <div className="plan-detail"><span>{t('AI plan usage')}</span><b>{subscriptionQuery.data?.aiPlansUsed ?? 0} / {subscriptionQuery.data?.maxAiPlansPerMonth ?? 0} {t('this month')}</b></div>
        <div className="usage-bar"><span style={{ width: `${Math.min(100, subscriptionQuery.data?.maxAiPlansPerMonth ? 100 * subscriptionQuery.data.aiPlansUsed / subscriptionQuery.data.maxAiPlansPerMonth : 0)}%` }} /></div>
        {subscriptionQuery.data?.gitHubEnabled ? <div className="feature-note"><GitPullRequest size={15} />{t('GitHub PR links are available on project tasks.')}</div> : <div className="upgrade-note">{t('GitHub PR links are disabled on this plan.')}</div>}
        {isOwner && <label className="field plan-select"><span>{t('Update plan tier')}</span><select value={subscriptionQuery.data?.planTier || ''} disabled={updatePlan.isPending} onChange={event => { if (event.target.value) updatePlan.mutate(event.target.value); }}><option value="" disabled>{t('Select a tier')}</option><option>Free</option><option>Starter</option><option>Pro</option><option>Enterprise</option></select></label>}
      </section>}
    </div>
  </>;
}

function Toggle({ label, description, checked, disabled, onChange }: { label: string; description: string; checked: boolean; disabled?: boolean; onChange: (value: boolean) => void }) {
  return <div className="toggle-row"><div><b>{label}</b><small>{description}</small></div><button type="button" className={`toggle ${checked ? 'on' : ''}`} aria-label={label} aria-pressed={checked} disabled={disabled} onClick={() => onChange(!checked)}><i /></button></div>;
}
