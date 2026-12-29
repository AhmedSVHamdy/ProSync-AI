import { useEffect, useState } from 'react';
import { GitPullRequest } from 'lucide-react';
import { ErrorBox } from './Layout';
import { usePreferences } from '../context/PreferencesContext';
import type { Task } from '../types/api';

const githubPullRequestPattern = /^https:\/\/github\.com\/[\w.-]+\/[\w.-]+\/pull\/\d+\/?$/i;

export function isValidGitHubPullRequestUrl(value: string | null | undefined) {
  return !!value && githubPullRequestPattern.test(value.trim());
}

type Props = {
  task: Task;
  isManager: boolean;
  pending: boolean;
  githubEnabled: boolean;
  error?: unknown;
  showPullRequestField?: boolean;
  onStatus: (status: string) => void;
  onAttachPullRequest: (url: string) => void;
};

export function TaskStatusControl({ task, isManager, pending, githubEnabled, error, showPullRequestField = true, onStatus, onAttachPullRequest }: Props) {
  const { t } = usePreferences();
  const [url, setUrl] = useState(task.pullRequestUrl || '');
  useEffect(() => setUrl(task.pullRequestUrl || ''), [task.pullRequestUrl]);
  const options = ['ToDo', 'InProgress', 'Review', 'Done'];

  return <div className="task-status-control">
    <label className="compact-field"><span>{t('Status')}</span><select value={task.status} disabled={pending || isManager || task.status !== 'ToDo'} onChange={event => {
      const next = event.target.value;
      if (next !== 'InProgress') return;
      onStatus(next);
    }}>
      {options.map(status => <option key={status} value={status} disabled={status === 'Review' || status === 'Done'}>{t(status)}</option>)}
    </select></label>
    {showPullRequestField && task.status === 'InProgress' && <div className="task-pr-editor">
      <label className="compact-field"><span>{t('GitHub PR URL')}</span><input type="url" inputMode="url" placeholder="https://github.com/owner/repo/pull/123" value={url} disabled={pending || isManager || !githubEnabled} onChange={event => setUrl(event.target.value)} /></label>
      <button className="icon-button" aria-label={t('Save pull request URL')} disabled={pending || isManager || task.status !== 'InProgress' || !githubEnabled || !isValidGitHubPullRequestUrl(url)} onClick={() => onAttachPullRequest(url.trim())}><GitPullRequest size={16} /></button>
      {!githubEnabled && <small className="github-disabled-note">{t('GitHub links are disabled on this plan')}</small>}
    </div>}
    {Boolean(error) && <div className="task-status-error"><ErrorBox error={error} /></div>}
  </div>;
}
