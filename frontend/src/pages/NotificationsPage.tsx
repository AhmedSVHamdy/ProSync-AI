import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Bell, Check, ChevronLeft, ChevronRight } from 'lucide-react';
import { notificationsApi } from '../api/client';
import type { Notification, Page } from '../types/api';
import { ErrorBox, PageHead } from '../components/Layout';
import { usePreferences } from '../context/PreferencesContext';

export function NotificationsPage() {
  const { t } = usePreferences();
  const [page, setPage] = useState(1);
  const queryClient = useQueryClient();
  const query = useQuery({ queryKey: ['notifications', page], queryFn: async () => (await notificationsApi.list(page)).data as Page<Notification>, refetchInterval: 15000 });
  const markRead = useMutation({ mutationFn: (id: string) => notificationsApi.read(id), onSuccess: async () => { await queryClient.invalidateQueries({ queryKey: ['notifications'] }); } });
  const formatDate = (value: string) => new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
  return <>
    <PageHead eyebrow={t('INBOX')} title={t('Notifications')} subtitle={t('Stay up to date with changes in your workspace.')} />
    {(query.error || markRead.error) && <ErrorBox error={query.error || markRead.error} />}
    <section className="content-card notification-page-card"><div className="section-head notification-heading"><div><h2>{t('Unread updates')}</h2><p>{query.data?.totalCount || 0} {t('unread notifications')}</p></div><span className="unread-badge"><i />{t('Unread')}</span></div>
      {query.isLoading ? <div className="empty-table">{t('Loading notifications…')}</div> : query.data?.items.length ? <div className="notification-list">{query.data.items.map(notification => <article className="notification-row notification-row-clean" key={notification.id}><span className="notification-icon"><Bell size={18} /></span><div className="notification-copy"><div><b>{notification.title || t(notification.type)}</b><time className="notification-time">{formatDate(notification.createdAt)}</time></div><p>{notification.message || t('Workspace update')}</p><small>{t(notification.type)}</small></div><button className="button secondary small-button" disabled={markRead.isPending} onClick={() => markRead.mutate(notification.id)}><Check size={15} />{t('Mark as read')}</button></article>)}</div> : <div className="empty-state compact"><div className="empty-icon"><Check size={20} /></div><h3>{t('You’re all caught up')}</h3><p>{t('New updates will appear here.')}</p></div>}
      <div className="pagination"><span>{t('Page')} {query.data?.pageNumber || page} {t('of')} {Math.max(1, query.data?.totalPages || 1)}</span><div><button aria-label={t('Previous page')} disabled={!query.data?.hasPreviousPage} onClick={() => setPage(value => value - 1)}><ChevronLeft size={18} /></button><button aria-label={t('Next page')} disabled={!query.data?.hasNextPage} onClick={() => setPage(value => value + 1)}><ChevronRight size={18} /></button></div></div>
    </section>
  </>;
}
