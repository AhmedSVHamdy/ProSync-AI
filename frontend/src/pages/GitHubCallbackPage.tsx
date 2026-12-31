import { useEffect, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { Github, RotateCw } from 'lucide-react';
import { useQueryClient } from '@tanstack/react-query';
import { githubIntegrationApi } from '../api/client';
import { ErrorBox } from '../components/Layout';
import { usePreferences } from '../context/PreferencesContext';

type CallbackStatus = 'loading' | 'success' | 'error';

export function GitHubCallbackPage() {
  const { t } = usePreferences();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [params] = useSearchParams();
  const [attempt, setAttempt] = useState(0);
  const [status, setStatus] = useState<CallbackStatus>('loading');
  const [error, setError] = useState<unknown>(null);
  const projectId = params.get('state') || '';
  const installationId = Number(params.get('installation_id'));
  const setupAction = params.get('setup_action') || 'install';

  useEffect(() => {
    let active = true;
    let successTimer: number | undefined;
    setStatus('loading');
    setError(null);

    if (!Number.isSafeInteger(installationId) || installationId <= 0) {
      setError(new Error(t('GitHub did not return a valid installation ID.')));
      setStatus('error');
      return () => { active = false; };
    }

    const repositoryUrl = projectId ? sessionStorage.getItem(`prosync.github.repository.${projectId}`) || null : null;
    const request = projectId
      ? githubIntegrationApi.connect({ projectId, installationId, setupAction, repositoryUrl })
      : githubIntegrationApi.installation({ installationId });
    request
      .then(async () => {
        await queryClient.refetchQueries({ queryKey: ['projects'], type: 'all' });
        if (projectId) sessionStorage.removeItem(`prosync.github.repository.${projectId}`);
        if (!active) return;
        setStatus('success');
        successTimer = window.setTimeout(() => {
          if (active) navigate(projectId ? `/projects?projectId=${encodeURIComponent(projectId)}` : '/projects', { replace: true, state: { githubConnected: true } });
        }, 700);
      })
      .catch(reason => {
        if (!active) return;
        setError(reason);
        setStatus('error');
      });

    return () => {
      active = false;
      if (successTimer) window.clearTimeout(successTimer);
    };
  }, [attempt, installationId, navigate, projectId, queryClient, setupAction, t]);

  return <section className="content-card github-callback-card" aria-live="polite">
    <span className="github-callback-icon"><Github size={24} /></span>
    {status === 'loading' && <><h1>{t('Connecting GitHub App...')}</h1><p>{t('Please wait while we finish connecting this project.')}</p><span className="spinner" /></>}
    {status === 'success' && <><h1>{t('GitHub connected successfully.')}</h1><p>{t('Returning to project settings.')}</p></>}
    {status === 'error' && <><h1>{t('Could not connect GitHub.')}</h1><p>{t('The backend response is shown below. You can retry or return to Projects.')}</p><ErrorBox error={error} /><div className="modal-actions"><button className="button primary" onClick={() => setAttempt(value => value + 1)}><RotateCw size={16} />{t('Retry')}</button><button className="button" onClick={() => navigate('/projects', { replace: true })}>{t('Back to Projects')}</button></div></>}
  </section>;
}
