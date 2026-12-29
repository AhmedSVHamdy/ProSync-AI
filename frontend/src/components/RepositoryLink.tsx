import { useState } from 'react';
import { Check, Copy, ExternalLink } from 'lucide-react';
import { usePreferences } from '../context/PreferencesContext';
import { isValidGitHubRepositoryUrl } from '../github';

type Props = { url?: string | null; compact?: boolean };

export function RepositoryLink({ url, compact = false }: Props) {
  const { t } = usePreferences();
  const [copied, setCopied] = useState(false);
  if (!url || !isValidGitHubRepositoryUrl(url)) return null;

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(url);
      setCopied(true);
      window.setTimeout(() => setCopied(false), 1800);
    } catch {
      window.dispatchEvent(new CustomEvent('toast', { detail: t('Could not copy repository URL') }));
    }
  };

  return <span className={`repository-link${compact ? ' repository-link-compact' : ''}`}>
    <a href={url} target="_blank" rel="noreferrer"><ExternalLink size={14} />{t('Open GitHub repository')}</a>
    <button type="button" className="icon-button" onClick={() => void copy()} aria-label={copied ? t('Copied') : t('Copy repository URL')} title={copied ? t('Copied') : t('Copy repository URL')}><span className="visually-hidden">{copied ? t('Copied') : t('Copy repository URL')}</span>{copied ? <Check size={15} /> : <Copy size={15} />}</button>
    {!compact && <code dir="ltr">{url}</code>}
  </span>;
}
